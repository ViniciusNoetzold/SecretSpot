using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SecretSpot
{
    internal static class GameInput
    {
        private const uint KeyDown = 0x0100;
        private const uint KeyUp = 0x0101;
        private const uint VirtualKeyToExtendedScanCode = 4;
        private const uint Keyboard = 1;
        private const uint ExtendedKey = 0x0001;
        private const uint ReleaseKey = 0x0002;
        private const uint UseScanCode = 0x0008;
        private static readonly Keys[] NoKeys = new Keys[0];
        private static readonly Keys[] GameplayKeys = BuildGameplayKeys();
        private static readonly HashSet<Keys> ReleaseKeys = new HashSet<Keys>(GameplayKeys);
        private static readonly ConditionalWeakTable<Keys[], WindowIdentity> InputSnapshots =
            new ConditionalWeakTable<Keys[], WindowIdentity>();

        public static Task<Keys[]> PrepareForHide(IntPtr game, bool pauseWithEscape, Func<bool> isCurrent)
        {
            return PrepareForHide(game, pauseWithEscape, isCurrent, IsDown, true);
        }

        internal static async Task<Keys[]> PrepareForHide(IntPtr game, bool pauseWithEscape, Func<bool> isCurrent,
            Func<Keys, bool> isDown, bool sendNativeReleases)
        {
            if (isCurrent == null || !isCurrent()) return NoKeys;
            WindowIdentity target = WindowIdentity.Capture(game);
            if (target == null) return NoKeys;

            var held = new List<Keys>();
            CaptureHeld(held, isDown);
            bool pressEscape = pauseWithEscape && !isDown(Keys.Escape);
            if (held.Count != 0 && isCurrent())
            {
                Release(target, held);
                if (sendNativeReleases) ReleaseForegroundState(target, held, isCurrent);
                await Task.Delay(16);
            }

            if (pressEscape && isCurrent() && !isDown(Keys.Escape) && target.Matches())
            {
                if (PostKey(target, Keys.Escape, true, GetKeyboardLayout(target.ThreadId)))
                {
                    held.Add(Keys.Escape);
                    try
                    {
                        await Task.Delay(32);
                    }
                    finally
                    {
                        // Finish the pair on the original game even if foreground or session state changed.
                        if (target.Matches())
                            PostKey(target, Keys.Escape, false, GetKeyboardLayout(target.ThreadId));
                    }
                    await Task.Delay(20);
                }
            }

            if (isCurrent())
            {
                CaptureHeld(held, isDown);
                if (held.Count != 0)
                {
                    // A key still held by the player can repeat while the pause message settles.
                    Release(target, held);
                    if (sendNativeReleases) ReleaseForegroundState(target, held, isCurrent);
                }
            }

            if (held.Count == 0) return NoKeys;
            Keys[] snapshot = held.ToArray();
            InputSnapshots.Add(snapshot, target);
            return snapshot;
        }

        public static void ReleaseHeldKeys(IntPtr game, Keys[] keys)
        {
            WindowIdentity target;
            if (keys == null || !InputSnapshots.TryGetValue(keys, out target) || target.Handle != game) return;
            Release(target, keys);
        }

        private static bool IsDown(Keys key)
        {
            return GetAsyncKeyState((int)key) < 0;
        }

        private static void CaptureHeld(List<Keys> held, Func<Keys, bool> isDown)
        {
            foreach (Keys key in GameplayKeys)
                if (isDown(key) && !held.Contains(key)) held.Add(key);
        }

        private static void Release(WindowIdentity target, IList<Keys> keys)
        {
            if (!target.Matches()) return;
            IntPtr layout = GetKeyboardLayout(target.ThreadId);
            foreach (Keys key in keys)
            {
                if (ReleaseKeys.Contains(key) && !PostKey(target, key, false, layout)) break;
            }
        }

        private static bool PostKey(WindowIdentity target, Keys key, bool down, IntPtr layout)
        {
            if (!target.MatchesWindow()) return false;

            uint scan = MapVirtualKeyEx((uint)key, VirtualKeyToExtendedScanCode, layout);
            uint flags = 1 | ((scan & 0xFF) << 16);
            if (IsExtendedKey(key, scan)) flags |= 0x01000000;
            if (!down) flags |= 0xC0000000;

            // A directed message cannot follow focus to an unrelated window after an input check.
            return PostMessage(target.Handle, down ? KeyDown : KeyUp,
                new IntPtr((int)MessageKey(key)), new IntPtr(unchecked((int)flags)));
        }

        private static void ReleaseForegroundState(WindowIdentity target, IList<Keys> keys, Func<bool> isCurrent)
        {
            if (GetForegroundWindow() != target.Handle) return;

            var releases = new List<Input>();
            IntPtr layout = GetKeyboardLayout(target.ThreadId);
            foreach (Keys key in keys)
            {
                if (!IsMovementKey(key) || !IsDown(key)) continue;
                uint scan = MapVirtualKeyEx((uint)key, VirtualKeyToExtendedScanCode, layout);
                if ((scan & 0xFF) == 0) continue;

                uint flags = UseScanCode | ReleaseKey;
                if (IsExtendedKey(key, scan)) flags |= ExtendedKey;
                releases.Add(new Input {
                    Type = Keyboard,
                    Data = new InputData { Keyboard = new KeyboardInput { ScanCode = (ushort)(scan & 0xFF), Flags = flags } }
                });
            }

            if (releases.Count == 0) return;
            Input[] batch = releases.ToArray();
            // Polling games can miss WM_KEYUP. Emit only releases, with an exact foreground check at dispatch.
            if (isCurrent() && target.Matches() && GetForegroundWindow() == target.Handle)
                SendInput((uint)batch.Length, batch, Marshal.SizeOf(typeof(Input)));
        }

        // Alt+Enter is the common fullscreen toggle (DXGI, Unity, Unreal, GameMaker and others).
        // It is only sent while the game itself is in the foreground, so no other window receives it.
        public static bool SendAltEnter(IntPtr game)
        {
            if (game == IntPtr.Zero || GetForegroundWindow() != game) return false;
            uint process;
            IntPtr layout = GetKeyboardLayout(GetWindowThreadProcessId(game, out process));
            Input[] batch = {
                KeyInput(Keys.Menu, false, layout), KeyInput(Keys.Enter, false, layout),
                KeyInput(Keys.Enter, true, layout), KeyInput(Keys.Menu, true, layout)
            };
            return GetForegroundWindow() == game
                && SendInput((uint)batch.Length, batch, Marshal.SizeOf(typeof(Input))) == batch.Length;
        }

        private static Input KeyInput(Keys key, bool release, IntPtr layout)
        {
            uint scan = MapVirtualKeyEx((uint)key, VirtualKeyToExtendedScanCode, layout);
            return new Input {
                Type = Keyboard,
                Data = new InputData { Keyboard = new KeyboardInput {
                    VirtualKey = (ushort)key, ScanCode = (ushort)(scan & 0xFF), Flags = release ? ReleaseKey : 0
                } }
            };
        }

        private static bool IsMovementKey(Keys key)
        {
            return (key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9)
                || (key >= Keys.NumPad0 && key <= Keys.NumPad9) || (key >= Keys.Left && key <= Keys.Down) || key == Keys.Space;
        }

        private static bool IsExtendedKey(Keys key, uint scan)
        {
            uint prefix = scan & 0xFF00;
            return prefix == 0xE000 || prefix == 0xE100 || (key >= Keys.PageUp && key <= Keys.Down)
                || key == Keys.Insert || key == Keys.Delete || key == Keys.RControlKey || key == Keys.Divide;
        }

        private static Keys MessageKey(Keys key)
        {
            if (key == Keys.LShiftKey || key == Keys.RShiftKey) return Keys.ShiftKey;
            if (key == Keys.LControlKey || key == Keys.RControlKey) return Keys.ControlKey;
            return key;
        }

        private static Keys[] BuildGameplayKeys()
        {
            var keys = new List<Keys> {
                Keys.Left, Keys.Up, Keys.Right, Keys.Down, Keys.Space, Keys.Enter, Keys.Tab, Keys.Back,
                Keys.PageUp, Keys.PageDown, Keys.End, Keys.Home, Keys.Insert, Keys.Delete,
                Keys.LShiftKey, Keys.RShiftKey, Keys.LControlKey, Keys.RControlKey,
                Keys.Multiply, Keys.Add, Keys.Subtract, Keys.Decimal, Keys.Divide
            };
            for (int key = (int)Keys.A; key <= (int)Keys.Z; key++) keys.Add((Keys)key);
            for (int key = (int)Keys.D0; key <= (int)Keys.D9; key++) keys.Add((Keys)key);
            for (int key = (int)Keys.NumPad0; key <= (int)Keys.NumPad9; key++) keys.Add((Keys)key);
            return keys.ToArray();
        }

        private sealed class WindowIdentity
        {
            internal readonly IntPtr Handle;
            internal readonly uint ThreadId;
            private readonly uint processId;
            private readonly long started;

            private WindowIdentity(IntPtr handle, uint threadId, uint processId, long started)
            {
                Handle = handle;
                ThreadId = threadId;
                this.processId = processId;
                this.started = started;
            }

            internal static WindowIdentity Capture(IntPtr handle)
            {
                if (handle == IntPtr.Zero) return null;
                uint process;
                uint thread = GetWindowThreadProcessId(handle, out process);
                if (thread == 0 || process == 0) return null;
                long started = ProcessStartTime(process);
                return started == 0 ? null : new WindowIdentity(handle, thread, process, started);
            }

            internal bool Matches()
            {
                return MatchesWindow() && ProcessStartTime(processId) == started;
            }

            internal bool MatchesWindow()
            {
                uint process;
                return GetWindowThreadProcessId(Handle, out process) == ThreadId && process == processId;
            }

            private static long ProcessStartTime(uint id)
            {
                try
                {
                    using (Process process = Process.GetProcessById((int)id))
                        return process.StartTime.ToUniversalTime().Ticks;
                }
                catch (Win32Exception) { return 0; }
                catch (InvalidOperationException) { return 0; }
                catch (ArgumentException) { return 0; }
                catch (UnauthorizedAccessException) { return 0; }
                catch (System.Security.SecurityException) { return 0; }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            internal uint Type;
            internal InputData Data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputData
        {
            [FieldOffset(0)] internal KeyboardInput Keyboard;
            // The mouse member defines the size and alignment of the native INPUT union.
            [FieldOffset(0)] internal MouseInput Mouse;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            internal ushort VirtualKey, ScanCode;
            internal uint Flags, Time;
            internal UIntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            internal int X, Y;
            internal uint Data, Flags, Time;
            internal UIntPtr ExtraInfo;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint thread);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyExW")]
        private static extern uint MapVirtualKeyEx(uint key, uint mapType, IntPtr layout);

        [DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, [In] Input[] input, int size);
    }
}
