using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SecretSpot
{
    // Reads the keyboard and mouse through Raw Input, the same channel games use. Nothing is hooked,
    // injected or blocked: other programs receive every key as usual. Input is only read while the cat
    // is on screen (in a session or in its preview); the registration is removed as soon as it leaves.
    internal sealed class CatInput : IDisposable
    {
        private const int InputMessage = 0x00FF;
        private const uint InputCommand = 0x10000003;
        private const uint MouseType = 0;
        private const uint KeyboardType = 1;
        private const uint BackgroundInput = 0x00000100;
        private const uint RemoveDevice = 0x00000001;
        private const ushort KeyRelease = 0x0001;
        private const ushort ExtendedKey = 0x0002;
        private const ushort AbsoluteMouse = 0x0001;
        private const ushort WheelTurned = 0x0400;
        // How long one notch of the wheel stays visible.
        private const int WheelVisible = 160;
        // A tap shorter than this is still shown long enough to be seen.
        private const int MinimumVisible = 75;
        private const int StuckCheckDelay = 450;
        private static readonly int[] ButtonKeys = { 0x01, 0x02, 0x04, 0x05, 0x06 };

        private readonly Held[] keys = new Held[256];
        private readonly Held[] buttons = new Held[ButtonKeys.Length];
        private InputWindow window;
        private byte[] buffer = new byte[64];
        private int users;
        private bool registered;
        private int order;
        private int deltaX;
        private int deltaY;
        private int wheel;
        private int wheelAt;
        private bool disposed;

        public int KeyPresses { get; private set; }
        public int Clicks { get; private set; }

        // Each user (session overlay, preview) acquires once; input is read while at least one is active.
        public void Acquire()
        {
            if (disposed) return;
            users++;
            if (users == 1) Register();
        }

        public void Release()
        {
            if (users == 0) return;
            users--;
            if (users == 0) Unregister();
        }

        // Settles the keys and, without Raw Input, reads the state of the tracked keys.
        public void Pump(int now, IEnumerable<int> tracked)
        {
            for (int index = 0; index < keys.Length; index++) Settle(ref keys[index], index, now);
            for (int index = 0; index < buttons.Length; index++) Settle(ref buttons[index], ButtonKeys[index], now);
            if (registered || users == 0) return;

            // Raw Input was refused: fall back to the key state, which is enough to show held keys.
            foreach (int key in tracked)
            {
                if (key <= 0 || key >= keys.Length) continue;
                if (IsDownNow(key)) Press(keys, key, now, false);
                else Lift(keys, key, now);
            }
            for (int index = 0; index < buttons.Length; index++)
            {
                if (IsDownNow(ButtonKeys[index])) Press(buttons, index, now, true);
                else Lift(buttons, index, now);
            }
        }

        // The most recently pressed key that is still down; every held key goes into lit.
        public int LatestKey(IEnumerable<int> tracked, ICollection<int> lit)
        {
            int latest = 0, latestOrder = int.MinValue;
            foreach (int key in tracked)
            {
                if (key <= 0 || key >= keys.Length || !keys[key].Down) continue;
                lit.Add(key);
                if (keys[key].Order > latestOrder)
                {
                    latestOrder = keys[key].Order;
                    latest = key;
                }
            }
            return latest;
        }

        public bool IsButtonDown(int index)
        {
            return index >= 0 && index < buttons.Length && buttons[index].Down;
        }

        // 1 while the wheel turns away from the player (scroll up), -1 towards, 0 when still.
        public int WheelDirection(int now)
        {
            return wheel != 0 && unchecked(now - wheelAt) < WheelVisible ? wheel : 0;
        }

        public void TakeMouseDelta(out int x, out int y)
        {
            x = deltaX;
            y = deltaY;
            deltaX = 0;
            deltaY = 0;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            users = 0;
            Unregister();
            if (window != null)
            {
                window.DestroyHandle();
                window = null;
            }
        }

        private void Register()
        {
            try
            {
                if (window == null) window = new InputWindow(this);
                var devices = new[] {
                    new RawInputDevice { UsagePage = 1, Usage = 6, Flags = BackgroundInput, Target = window.Handle },
                    new RawInputDevice { UsagePage = 1, Usage = 2, Flags = BackgroundInput, Target = window.Handle }
                };
                registered = RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf(typeof(RawInputDevice)));
            }
            catch (System.ComponentModel.Win32Exception) { registered = false; }
        }

        private void Unregister()
        {
            if (registered)
            {
                var devices = new[] {
                    new RawInputDevice { UsagePage = 1, Usage = 6, Flags = RemoveDevice, Target = IntPtr.Zero },
                    new RawInputDevice { UsagePage = 1, Usage = 2, Flags = RemoveDevice, Target = IntPtr.Zero }
                };
                RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf(typeof(RawInputDevice)));
                registered = false;
            }
            Array.Clear(keys, 0, keys.Length);
            Array.Clear(buttons, 0, buttons.Length);
            deltaX = 0;
            deltaY = 0;
            wheel = 0;
        }

        private void Read(IntPtr handle)
        {
            uint header = (uint)(8 + 2 * IntPtr.Size);
            uint size = 0;
            if (GetRawInputData(handle, InputCommand, null, ref size, header) != 0 || size < header) return;
            if (buffer.Length < size) buffer = new byte[size];
            if (GetRawInputData(handle, InputCommand, buffer, ref size, header) != size) return;

            int data = (int)header;
            int now = Environment.TickCount;
            uint type = BitConverter.ToUInt32(buffer, 0);
            if (type == KeyboardType && size >= header + 8)
            {
                ushort makeCode = BitConverter.ToUInt16(buffer, data);
                ushort flags = BitConverter.ToUInt16(buffer, data + 2);
                int key = BitConverter.ToUInt16(buffer, data + 6);
                bool extended = (flags & ExtendedKey) != 0;
                if (key == 0xFF || key == 0) return;
                if (key == 0x10)
                {
                    // Windows adds an extended "fake" Shift around some navigation keys; it is not the player's.
                    if (extended) return;
                    key = makeCode == 0x36 ? 0xA1 : 0xA0;
                }
                else if (key == 0x11) key = extended ? 0xA3 : 0xA2;
                else if (key == 0x12) key = extended ? 0xA5 : 0xA4;
                if (key >= keys.Length) return;
                if ((flags & KeyRelease) != 0) Lift(keys, key, now);
                else Press(keys, key, now, false);
            }
            else if (type == MouseType && size >= header + 20)
            {
                ushort mouseFlags = BitConverter.ToUInt16(buffer, data);
                ushort buttonFlags = BitConverter.ToUInt16(buffer, data + 4);
                if ((mouseFlags & AbsoluteMouse) == 0)
                {
                    // Relative motion keeps working in games that hide and recentre the cursor.
                    deltaX = Clamp(deltaX + BitConverter.ToInt32(buffer, data + 12));
                    deltaY = Clamp(deltaY + BitConverter.ToInt32(buffer, data + 16));
                }
                if ((buttonFlags & WheelTurned) != 0)
                {
                    short notches = BitConverter.ToInt16(buffer, data + 6);
                    if (notches != 0)
                    {
                        wheel = notches > 0 ? 1 : -1;
                        wheelAt = now;
                    }
                }
                for (int index = 0; index < buttons.Length; index++)
                {
                    int down = 1 << (index * 2), up = down << 1;
                    if ((buttonFlags & down) != 0) Press(buttons, index, now, true);
                    if ((buttonFlags & up) != 0) Lift(buttons, index, now);
                }
            }
        }

        private void Press(Held[] states, int index, int now, bool click)
        {
            if (states[index].Down && !states[index].Releasing) return;
            states[index].Down = true;
            states[index].Releasing = false;
            states[index].Since = now;
            states[index].Order = ++order;
            if (click) Clicks++;
            else KeyPresses++;
        }

        private static void Lift(Held[] states, int index, int now)
        {
            if (!states[index].Down) return;
            if (unchecked(now - states[index].Since) < MinimumVisible) states[index].Releasing = true;
            else states[index] = new Held();
        }

        private void Settle(ref Held state, int key, int now)
        {
            if (!state.Down) return;
            int age = unchecked(now - state.Since);
            if (state.Releasing)
            {
                if (age >= MinimumVisible) state = new Held();
                return;
            }
            // A release can be lost (secure desktop, a game that grabs input). Trust the key state then.
            if (registered && age >= StuckCheckDelay && !IsDownNow(key)) state = new Held();
        }

        private static bool IsDownNow(int key)
        {
            return GetAsyncKeyState(key) < 0;
        }

        private static int Clamp(int value)
        {
            return Math.Max(-100000, Math.Min(100000, value));
        }

        private struct Held
        {
            public bool Down;
            public bool Releasing;
            public int Since;
            public int Order;
        }

        private sealed class InputWindow : NativeWindow
        {
            private readonly CatInput owner;

            public InputWindow(CatInput owner)
            {
                this.owner = owner;
                // A message-only window: never shown, only receives the input notifications.
                CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
            }

            protected override void WndProc(ref Message message)
            {
                if (message.Msg == InputMessage && message.LParam != IntPtr.Zero) owner.Read(message.LParam);
                base.WndProc(ref message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawInputDevice
        {
            public ushort UsagePage;
            public ushort Usage;
            public uint Flags;
            public IntPtr Target;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices([In] RawInputDevice[] devices, uint count, uint size);

        [DllImport("user32.dll")]
        private static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref uint size, uint headerSize);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);
    }
}
