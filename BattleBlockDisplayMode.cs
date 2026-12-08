using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SecretSpot
{
    internal static class BattleBlockDisplayMode
    {
        private enum DisplayMode { Windowed, Fullscreen, Borderless }

        public const uint AppId = 238460;
        private const string AppFolder = "238460";
        private const string ConfigFile = "BattleBlockTheaterConfig";
        private const string ActiveProcessKey = @"Software\Valve\Steam\ActiveProcess";
        private static readonly byte[] Fullscreen = Encoding.ASCII.GetBytes("-fullscreen");
        private static readonly byte[] Windowed = Encoding.ASCII.GetBytes("-windowed");
        private static readonly byte[] Borderless = Encoding.ASCII.GetBytes("-borderless");

        // Current builds keep the display mode in local\save\preferences.xml; older ones read the launch
        // arguments in remote\BattleBlockTheaterConfig. Both are switched to a window when present.
        public static WindowedLaunchResult PrepareForWindowedLaunch(Size size)
        {
            string path = SettingsPath();
            WindowedLaunchResult legacy = PrepareForWindowedLaunch(path, () =>
                string.Equals(path, SettingsPath(), StringComparison.OrdinalIgnoreCase) ? GameIsOpen() : null);
            if (legacy == WindowedLaunchResult.GameOpen) return legacy;

            string preferences = PreferencesPath();
            if (preferences == null) return legacy;
            WindowedLaunchResult current = PreparePreferences(preferences, size, GameIsOpen);
            if (current == WindowedLaunchResult.Updated || legacy == WindowedLaunchResult.Updated) return WindowedLaunchResult.Updated;
            return current;
        }

        internal static WindowedLaunchResult PreparePreferences(string path, Size size, Func<bool?> gameIsOpen)
        {
            if (string.IsNullOrWhiteSpace(path) || gameIsOpen == null) return WindowedLaunchResult.Unavailable;
            string text;
            try { text = File.ReadAllText(path); }
            catch (IOException) { return WindowedLaunchResult.Unavailable; }
            catch (UnauthorizedAccessException) { return WindowedLaunchResult.Unavailable; }
            catch (SecurityException) { return WindowedLaunchResult.Unavailable; }
            if (PreferenceValue(text, "windowisfullscreen") == null || PreferenceValue(text, "windowiswindowmode") == null)
                return WindowedLaunchResult.Unavailable;

            bool? running = gameIsOpen();
            if (running != false) return running == true ? WindowedLaunchResult.GameOpen : WindowedLaunchResult.Unavailable;

            return WindowedMode.ReplaceSetting(path, content =>
            {
                content = SetPreference(content, "windowisfullscreen", "0");
                content = SetPreference(content, "windowiswindowmode", "1");
                if (size.Width > 0 && size.Height > 0)
                {
                    content = SetPreference(content, "windowwidth", size.Width.ToString(CultureInfo.InvariantCulture));
                    content = SetPreference(content, "windowheight", size.Height.ToString(CultureInfo.InvariantCulture));
                }
                return content;
            });
        }

        public static bool IsConfiguredFullscreen()
        {
            string preferences = PreferencesPath();
            if (preferences != null)
            {
                try
                {
                    string value = PreferenceValue(File.ReadAllText(preferences), "windowisfullscreen");
                    if (value != null) return value != "0";
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (SecurityException) { }
            }

            string path = SettingsPath();
            if (path == null) return false;

            try
            {
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    DisplayMode mode;
                    return FindMode(ReadSettings(source), out mode) >= 0 && mode != DisplayMode.Windowed;
                }
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (SecurityException) { return false; }
        }

        internal static WindowedLaunchResult PrepareForWindowedLaunch(string path, Func<bool?> gameIsOpen)
        {
            if (string.IsNullOrWhiteSpace(path) || gameIsOpen == null) return WindowedLaunchResult.Unavailable;

            try
            {
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    byte[] original = ReadSettings(source);
                    DisplayMode mode;
                    int position = FindMode(original, out mode);
                    if (position < 0) return WindowedLaunchResult.Unavailable;
                    if (mode == DisplayMode.Windowed) return WindowedLaunchResult.AlreadyWindowed;

                    int tokenLength = mode == DisplayMode.Fullscreen ? Fullscreen.Length : Borderless.Length;
                    return ReplaceMode(path, original, position, tokenLength, gameIsOpen);
                }
            }
            catch (IOException) { return WindowedLaunchResult.Unavailable; }
            catch (UnauthorizedAccessException) { return WindowedLaunchResult.Unavailable; }
            catch (SecurityException) { return WindowedLaunchResult.Unavailable; }
        }

        private static string SettingsPath()
        {
            return FindSettingsPath(SteamCatalog.InstalledSteamDirectory(), SteamActiveUser());
        }

        private static string PreferencesPath()
        {
            string app = FindAppDirectory(SteamCatalog.InstalledSteamDirectory(), SteamActiveUser());
            if (app == null) return null;
            string path = Path.Combine(app, "local", "save", "preferences.xml");
            try { return File.Exists(path) ? path : null; }
            catch (SecurityException) { return null; }
        }

        private static Regex PreferencePattern(string name)
        {
            return new Regex(@"(<param\s+type=""" + Regex.Escape(name) + @"""\s+value="")([^""]*)("")", RegexOptions.IgnoreCase);
        }

        internal static string PreferenceValue(string text, string name)
        {
            Match match = PreferencePattern(name).Match(text);
            return match.Success ? match.Groups[2].Value : null;
        }

        // Changes only the first occurrence: the first <display> block holds the system settings.
        private static string SetPreference(string text, string name, string value)
        {
            return PreferencePattern(name).Replace(text, m => m.Groups[1].Value + value + m.Groups[3].Value, 1);
        }

        internal static string FindSettingsPath(string steamDirectory, uint activeUser)
        {
            string app = FindAppDirectory(steamDirectory, activeUser);
            if (app == null) return null;
            try
            {
                string config = Path.Combine(app, "remote", ConfigFile);
                return File.Exists(config) ? config : null;
            }
            catch (SecurityException) { return null; }
        }

        internal static string FindAppDirectory(string steamDirectory, uint activeUser)
        {
            if (string.IsNullOrWhiteSpace(steamDirectory)) return null;

            try
            {
                string userdata = Path.Combine(steamDirectory, "userdata");
                string profile = null;
                if (activeUser != 0)
                {
                    profile = Path.Combine(userdata, activeUser.ToString(CultureInfo.InvariantCulture));
                }
                else if (Directory.Exists(userdata))
                {
                    foreach (string directory in Directory.EnumerateDirectories(userdata))
                    {
                        string name = Path.GetFileName(directory);
                        uint account;
                        if (!uint.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out account) || account == 0 ||
                            name != account.ToString(CultureInfo.InvariantCulture)) continue;

                        if (profile != null) return null;
                        profile = directory;
                    }
                }

                if (profile == null) return null;
                string app = Path.Combine(profile, AppFolder);
                return Directory.Exists(app) ? app : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
        }

        private static uint SteamActiveUser()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ActiveProcessKey))
                {
                    object value = key == null ? null : key.GetValue("ActiveUser");
                    return value is int ? unchecked((uint)(int)value) : 0;
                }
            }
            catch (IOException) { return 0; }
            catch (UnauthorizedAccessException) { return 0; }
            catch (SecurityException) { return 0; }
        }

        private static bool? GameIsOpen()
        {
            try
            {
                Process[] games = Process.GetProcessesByName("BattleBlockTheater");
                foreach (Process game in games) game.Dispose();
                return games.Length != 0;
            }
            catch (Win32Exception) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
        }

        private static WindowedLaunchResult ReplaceMode(string path, byte[] original, int position, int tokenLength, Func<bool?> gameIsOpen)
        {
            bool? running = gameIsOpen();
            if (running != false) return running == true ? WindowedLaunchResult.GameOpen : WindowedLaunchResult.Unavailable;

            string temporary = Path.Combine(Path.GetDirectoryName(path), Path.GetRandomFileName());
            bool created = false;
            try
            {
                byte[] updated = new byte[original.Length - tokenLength + Windowed.Length];
                Buffer.BlockCopy(original, 0, updated, 0, position);
                Buffer.BlockCopy(Windowed, 0, updated, position, Windowed.Length);
                int suffix = position + tokenLength;
                Buffer.BlockCopy(original, suffix, updated, position + Windowed.Length, original.Length - suffix);

                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    output.Write(updated, 0, updated.Length);
                    output.Flush(true);
                }

                running = gameIsOpen();
                if (running != false) return running == true ? WindowedLaunchResult.GameOpen : WindowedLaunchResult.Unavailable;
                if (!File.ReadAllBytes(path).SequenceEqual(original)) return WindowedLaunchResult.Unavailable;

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

        private static int FindMode(byte[] bytes, out DisplayMode display)
        {
            display = DisplayMode.Windowed;
            if (bytes.Length == 0 || bytes[bytes.Length - 1] != 0) return -1;

            int end = bytes.Length;
            while (end > 0 && bytes[end - 1] == 0) end--;
            for (int index = 0; index < end; index++)
                if (bytes[index] == 0 || bytes[index] > 127) return -1;

            int mode = -1;
            for (int index = 0; index < end;)
            {
                if (IsSpace(bytes[index])) { index++; continue; }

                int start = index;
                bool quoted = false;
                int backslashes = 0;
                while (index < end && (quoted || !IsSpace(bytes[index])))
                {
                    byte value = bytes[index++];
                    if (value == '"' && backslashes % 2 == 0) quoted = !quoted;
                    backslashes = value == '\\' ? backslashes + 1 : 0;
                }
                if (quoted) return -1;

                DisplayMode token;
                if (TokenEquals(bytes, start, index, Fullscreen)) token = DisplayMode.Fullscreen;
                else if (TokenEquals(bytes, start, index, Borderless)) token = DisplayMode.Borderless;
                else if (TokenEquals(bytes, start, index, Windowed)) token = DisplayMode.Windowed;
                else continue;
                if (mode >= 0) return -1;

                mode = start;
                display = token;
            }

            return mode;
        }

        private static bool TokenEquals(byte[] bytes, int start, int end, byte[] token)
        {
            if (end - start != token.Length) return false;
            for (int index = 0; index < token.Length; index++)
            {
                int actual = bytes[start + index];
                if (actual >= 'A' && actual <= 'Z') actual += 'a' - 'A';
                if (actual != token[index]) return false;
            }
            return true;
        }

        private static bool IsSpace(byte value)
        {
            return value == ' ' || (value >= '\t' && value <= '\r');
        }
    }
}
