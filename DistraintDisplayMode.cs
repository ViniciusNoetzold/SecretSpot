using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;

namespace SecretSpot
{
    internal enum WindowedLaunchResult { AlreadyWindowed, Updated, GameOpen, Unavailable }

    internal static class DistraintDisplayMode
    {
        public const uint AppId = 395170;
        private static readonly char[] Newlines = { '\r', '\n' };

        public static WindowedLaunchResult PrepareForWindowedLaunch()
        {
            return PrepareForWindowedLaunch(SettingsPath(), GetGameState);
        }

        public static bool IsConfiguredFullscreen()
        {
            string path = SettingsPath();
            if (path == null) return false;

            try
            {
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    byte[] settings = ReadSettings(source);
                    int position = FindMode(settings);
                    return position >= 0 && settings[position] == '0';
                }
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
        }

        internal static WindowedLaunchResult PrepareForWindowedLaunch(string path, Func<bool?> gameIsOpen)
        {
            if (path == null) return WindowedLaunchResult.Unavailable;

            try
            {
                // Deny in-place writes while reading. Shared delete permits the final atomic replacement.
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    byte[] settings = ReadSettings(source);
                    int position = FindMode(settings);
                    if (position < 0) return WindowedLaunchResult.Unavailable;
                    if (settings[position] == '1') return WindowedLaunchResult.AlreadyWindowed;

                    return ReplaceMode(path, settings, position, gameIsOpen);
                }
            }
            catch (IOException) { return WindowedLaunchResult.Unavailable; }
            catch (UnauthorizedAccessException) { return WindowedLaunchResult.Unavailable; }
            catch (SecurityException) { return WindowedLaunchResult.Unavailable; }
        }

        private static string SettingsPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, "distraint", "settings.ini");
        }

        private static bool? GetGameState()
        {
            try
            {
                Process[] games = Process.GetProcessesByName("distraint");
                foreach (Process process in games) process.Dispose();
                return games.Length != 0;
            }
            catch (Win32Exception) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
        }

        private static WindowedLaunchResult ReplaceMode(string path, byte[] original, int position, Func<bool?> gameIsOpen)
        {
            bool? running = gameIsOpen();
            if (running != false)
                return running == true ? WindowedLaunchResult.GameOpen : WindowedLaunchResult.Unavailable;

            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool created = false;
            try
            {
                byte[] updated = (byte[])original.Clone();
                updated[position] = (byte)'1';
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    output.Write(updated, 0, updated.Length);
                    output.Flush(true);
                }

                // The shared source handle also permits an external atomic replacement of its pathname.
                if (!File.ReadAllBytes(path).SequenceEqual(original)) return WindowedLaunchResult.Unavailable;
                running = gameIsOpen();
                if (running != false)
                    return running == true ? WindowedLaunchResult.GameOpen : WindowedLaunchResult.Unavailable;

                File.Replace(temporary, path, null);
                created = false;
                return WindowedLaunchResult.Updated;
            }
            finally
            {
                if (created)
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (SecurityException) { }
                }
            }
        }

        private static byte[] ReadSettings(FileStream stream)
        {
            if (stream.Length > int.MaxValue) throw new IOException();
            var bytes = new byte[(int)stream.Length];
            for (int offset = 0; offset < bytes.Length;)
            {
                int length = stream.Read(bytes, offset, bytes.Length - offset);
                if (length == 0) throw new EndOfStreamException();
                offset += length;
            }

            return bytes;
        }

        private static int FindMode(byte[] bytes)
        {
            int prefix = 0;
            int stride = 1;
            bool bigEndian = false;

            if (StartsWith(bytes, 0x00, 0x00, 0xFE, 0xFF) || StartsWith(bytes, 0xFF, 0xFE, 0x00, 0x00))
            {
                stride = prefix = 4;
                bigEndian = bytes[0] == 0;
            }
            else if (StartsWith(bytes, 0xFF, 0xFE) || StartsWith(bytes, 0xFE, 0xFF))
            {
                stride = prefix = 2;
                bigEndian = bytes[0] == 0xFE;
            }
            else if (StartsWith(bytes, 0xEF, 0xBB, 0xBF))
            {
                prefix = 3;
            }

            if ((bytes.Length - prefix) % stride != 0) return -1;
            int digitOffset = bigEndian ? stride - 1 : 0;
            var chars = new char[(bytes.Length - prefix) / stride];
            // Match the ASCII INI keys in an indexed view, then patch the original bytes without re-encoding.
            for (int index = 0, start = prefix; index < chars.Length; index++, start += stride)
            {
                byte symbol = bytes[start + digitOffset];
                bool ascii = symbol <= 127;
                for (int offset = 0; offset < stride; offset++)
                    if (offset != digitOffset && bytes[start + offset] != 0) ascii = false;
                chars[index] = ascii ? (char)symbol : '\uFFFD';
            }

            int position = FindModeLine(new string(chars));
            return position < 0 ? -1 : prefix + position * stride + digitOffset;
        }

        private static bool StartsWith(byte[] bytes, params byte[] prefix)
        {
            if (bytes.Length < prefix.Length) return false;
            for (int index = 0; index < prefix.Length; index++)
                if (bytes[index] != prefix[index]) return false;
            return true;
        }

        private static int FindModeLine(string text)
        {
            bool inSettings = false;
            int position = -1;
            for (int start = 0; start < text.Length;)
            {
                int end = text.IndexOfAny(Newlines, start);
                if (end < 0) end = text.Length;
                string line = text.Substring(start, end - start);
                string clean = line.Trim();
                if (clean.StartsWith("[", StringComparison.Ordinal))
                {
                    int closing = clean.IndexOf(']');
                    inSettings = closing > 0 && clean.Substring(1, closing - 1).Trim().Equals("settings", StringComparison.OrdinalIgnoreCase)
                        && EmptyOrComment(clean, closing + 1);
                }
                else if (inSettings)
                {
                    int equals = line.IndexOf('=');
                    if (equals > 0 && line.Substring(0, equals).Trim().Equals("screen_mode", StringComparison.OrdinalIgnoreCase))
                    {
                        int value = equals + 1;
                        while (value < line.Length && char.IsWhiteSpace(line[value])) value++;
                        if (position >= 0 || value == line.Length || (line[value] != '0' && line[value] != '1')
                            || !EmptyOrComment(line, value + 1)) return -1;

                        position = start + value;
                    }
                }

                start = end + 1;
            }

            return position;
        }

        private static bool EmptyOrComment(string line, int start)
        {
            while (start < line.Length && char.IsWhiteSpace(line[start])) start++;
            return start == line.Length || line[start] == ';' || line[start] == '#';
        }
    }
}
