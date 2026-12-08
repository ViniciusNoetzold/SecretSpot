using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace SecretSpot
{
    // Silences a recessed game the way the Windows volume mixer mutes one program, then unmutes exactly
    // the sessions it muted: a session the player had muted already stays muted. The game's own process
    // and the processes it started count, because engines such as NW.js play sound from a child process.
    // Windows keeps a program's mute between runs, so the caller writes the sessions down and unmutes them
    // again with Unmute if SecretSpot closes before giving the sound back.
    internal sealed class GameAudio
    {
        private const int RenderFlow = 0;
        private const int ActiveDevices = 1;
        private const int AllContexts = 23;

        // Instance identifier (one stream of one run) to session identifier (the program on that device).
        private readonly Dictionary<string, string> muted = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal bool Any { get { return muted.Count > 0; } }

        internal List<string> Sessions
        {
            get { return muted.Values.Distinct(StringComparer.OrdinalIgnoreCase).ToList(); }
        }

        // Mutes every audible session of the process and its descendants. True when it muted a new one.
        internal bool Mute(uint processId)
        {
            if (processId == 0) return false;
            HashSet<uint> family = ProcessFamily(processId);
            bool added = false;
            Visit(delegate(string instance, string session, uint process, ISimpleAudioVolume volume)
            {
                if (!family.Contains(process) || muted.ContainsKey(instance)) return;
                bool already;
                if (volume.GetMute(out already) != 0 || already) return;
                if (volume.SetMute(true, IntPtr.Zero) != 0) return;
                muted[instance] = session;
                added = true;
            });
            return added;
        }

        // Unmutes what Mute muted and forgets it. Returns the sessions it could not reach, to retry later.
        internal List<string> Restore()
        {
            if (muted.Count == 0) return new List<string>();
            var pending = new Dictionary<string, string>(muted, StringComparer.OrdinalIgnoreCase);
            muted.Clear();
            Visit(delegate(string instance, string session, uint process, ISimpleAudioVolume volume)
            {
                if (!pending.ContainsKey(instance)) return;
                if (volume.SetMute(false, IntPtr.Zero) == 0) pending.Remove(instance);
            });
            return pending.Values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Unmutes these programs after a run that could not give their sound back. Returns the ones not seen.
        internal static List<string> Unmute(IEnumerable<string> sessions)
        {
            var pending = new HashSet<string>(sessions ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (pending.Count == 0) return new List<string>();
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Visit(delegate(string instance, string session, uint process, ISimpleAudioVolume volume)
            {
                if (!pending.Contains(session)) return;
                bool silent;
                if (volume.GetMute(out silent) != 0) return;
                if (!silent || volume.SetMute(false, IntPtr.Zero) == 0) done.Add(session);
            });
            pending.ExceptWith(done);
            return pending.ToList();
        }

        private delegate void SessionVisitor(string instance, string session, uint process, ISimpleAudioVolume volume);

        // Calls the visitor for each session of a single process on every active output device.
        private static void Visit(SessionVisitor visitor)
        {
            var created = new List<object>();
            try
            {
                var enumerator = (IMMDeviceEnumerator)Keep(created, new MMDeviceEnumerator());
                IMMDeviceCollection devices;
                if (enumerator.EnumAudioEndpoints(RenderFlow, ActiveDevices, out devices) != 0) return;
                Keep(created, devices);
                uint count;
                if (devices.GetCount(out count) != 0) return;
                Guid managerId = typeof(IAudioSessionManager2).GUID;
                for (uint index = 0; index < count; index++)
                {
                    IMMDevice device;
                    if (devices.Item(index, out device) != 0) continue;
                    Keep(created, device);
                    object activated;
                    if (device.Activate(ref managerId, AllContexts, IntPtr.Zero, out activated) != 0) continue;
                    var manager = (IAudioSessionManager2)Keep(created, activated);
                    IAudioSessionEnumerator sessions;
                    if (manager.GetSessionEnumerator(out sessions) != 0) continue;
                    Keep(created, sessions);
                    int total;
                    if (sessions.GetCount(out total) != 0) continue;
                    for (int item = 0; item < total; item++)
                    {
                        object session;
                        if (sessions.GetSession(item, out session) != 0) continue;
                        Keep(created, session);
                        var control = session as IAudioSessionControl2;
                        var volume = session as ISimpleAudioVolume;
                        if (control == null || volume == null) continue;
                        // A session shared by several processes answers with a success code other than S_OK.
                        uint process;
                        string instance, program;
                        if (control.GetProcessId(out process) != 0 || process == 0) continue;
                        if (control.GetSessionInstanceIdentifier(out instance) != 0 || string.IsNullOrEmpty(instance)) continue;
                        if (control.GetSessionIdentifier(out program) != 0 || string.IsNullOrEmpty(program)) continue;
                        visitor(instance, program, process, volume);
                    }
                }
            }
            // The sound is a courtesy: no audio failure may stop the game from hiding or coming back.
            catch (COMException) { }
            catch (InvalidCastException) { }
            catch (InvalidComObjectException) { }
            catch (NotSupportedException) { }
            catch (NotImplementedException) { }
            catch (TypeLoadException) { }
            finally
            {
                for (int index = created.Count - 1; index >= 0; index--)
                    if (created[index] != null && Marshal.IsComObject(created[index])) Marshal.ReleaseComObject(created[index]);
            }
        }

        private static object Keep(List<object> created, object item)
        {
            created.Add(item);
            return item;
        }

        // The process and every process that descends from it.
        internal static HashSet<uint> ProcessFamily(uint root)
        {
            var family = new HashSet<uint> { root };
            var links = new List<KeyValuePair<uint, uint>>();
            IntPtr snapshot = CreateToolhelp32Snapshot(SnapshotProcesses, 0);
            if (snapshot == InvalidHandle || snapshot == IntPtr.Zero) return family;
            try
            {
                var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf(typeof(ProcessEntry)) };
                for (bool more = Process32FirstW(snapshot, ref entry); more; more = Process32NextW(snapshot, ref entry))
                    links.Add(new KeyValuePair<uint, uint>(entry.ProcessId, entry.ParentProcessId));
            }
            finally { CloseHandle(snapshot); }
            for (bool grew = true; grew; )
            {
                grew = false;
                foreach (KeyValuePair<uint, uint> link in links)
                    if (link.Key != 0 && link.Key != link.Value && family.Contains(link.Value) && family.Add(link.Key))
                        grew = true;
            }
            return family;
        }

        private const uint SnapshotProcesses = 0x2;
        private static readonly IntPtr InvalidHandle = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessEntry
        {
            public uint Size;
            public uint Usage;
            public uint ProcessId;
            public IntPtr DefaultHeapId;
            public uint ModuleId;
            public uint Threads;
            public uint ParentProcessId;
            public int PriorityClassBase;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32FirstW(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32NextW(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        // Core Audio, declared up to the last method used. Unused slots keep their place in the table.
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int Item(uint index, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid id, int context, IntPtr parameters,
                [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl();
            [PreserveSig] int GetSimpleAudioVolume();
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
        }

        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState();
            [PreserveSig] int GetDisplayName();
            [PreserveSig] int SetDisplayName();
            [PreserveSig] int GetIconPath();
            [PreserveSig] int SetIconPath();
            [PreserveSig] int GetGroupingParam();
            [PreserveSig] int SetGroupingParam();
            [PreserveSig] int RegisterAudioSessionNotification();
            [PreserveSig] int UnregisterAudioSessionNotification();
            [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string identifier);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string identifier);
            [PreserveSig] int GetProcessId(out uint processId);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume();
            [PreserveSig] int GetMasterVolume();
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr eventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
    }
}
