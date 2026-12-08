using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SecretSpot
{
    // Asks a game to open in a window before it starts, using the setting the game itself reads at launch.
    // A window in exclusive fullscreen cannot be moved or resized from outside, so this runs with the game closed.
    internal static class WindowedMode
    {
        public const uint CelesteAppId = 504230;
        private const string UnityFullscreenMode = "Screenmanager Fullscreen mode_h3630240806";
        private const string UnityIsFullscreen = "Screenmanager Is Fullscreen mode_h3981298716";
        private const string UnityWidth = "Screenmanager Resolution Width_h182942802";
        private const string UnityHeight = "Screenmanager Resolution Height_h2627697771";
        private const int UnityWindowed = 3;

        internal static WindowedLaunchResult Prepare(SteamGame game, Size size)
        {
            if (game == null) return WindowedLaunchResult.Unavailable;
            if (!game.IsCustom && game.AppId == BattleBlockDisplayMode.AppId) return BattleBlockDisplayMode.PrepareForWindowedLaunch(size);
            if (!game.IsCustom && game.AppId == DistraintDisplayMode.AppId) return DistraintDisplayMode.PrepareForWindowedLaunch();

            string celeste = CelesteSettings(game);
            if (celeste != null)
                return Running(game) ? WindowedLaunchResult.GameOpen
                    : ReplaceSetting(celeste, @"<Fullscreen>\s*true\s*</Fullscreen>", "<Fullscreen>false</Fullscreen>");

            if (IsMinecraft(game))
            {
                string options = MinecraftOptions();
                if (options == null) return WindowedLaunchResult.Unavailable;
                return Running(game) ? WindowedLaunchResult.GameOpen
                    : ReplaceSetting(options, @"(?m)^fullscreen:true\s*$", "fullscreen:false");
            }

            string unityKey = UnityPreferencesKey(game.InstallDirectory);
            if (unityKey != null)
                return Running(game) ? WindowedLaunchResult.GameOpen : PrepareUnity(unityKey, size);

            return WindowedLaunchResult.Unavailable;
        }

        private static bool Running(SteamGame game)
        {
            return WindowInterop.IsGameRunning(game);
        }

        private static string CelesteSettings(SteamGame game)
        {
            if (string.IsNullOrEmpty(game.InstallDirectory)) return null;
            bool celeste = game.AppId == CelesteAppId || File.Exists(Path.Combine(game.InstallDirectory, "Celeste.exe"));
            string path = Path.Combine(game.InstallDirectory, "Saves", "settings.celeste");
            return celeste && File.Exists(path) ? path : null;
        }

        private static bool IsMinecraft(SteamGame game)
        {
            return Contains(game.Name, "minecraft") || Contains(game.Executable, "minecraft") || Contains(game.TitleFilter, "minecraft");
        }

        private static bool Contains(string text, string value)
        {
            return text != null && text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string MinecraftOptions()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string path = string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, ".minecraft", "options.txt");
            return path != null && File.Exists(path) ? path : null;
        }

        // Unity keeps its screen mode in the player preferences, under the company and product from app.info.
        internal static string UnityPreferencesKey(string installDirectory)
        {
            if (string.IsNullOrEmpty(installDirectory)) return null;
            try
            {
                if (!Directory.Exists(installDirectory)) return null;
                foreach (string data in Directory.EnumerateDirectories(installDirectory, "*_Data"))
                {
                    string info = Path.Combine(data, "app.info");
                    if (!File.Exists(info)) continue;
                    string[] lines = File.ReadAllLines(info).Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
                    if (lines.Length < 2 || lines[0].IndexOfAny(new[] { '\\', '/' }) >= 0
                        || lines[1].IndexOfAny(new[] { '\\', '/' }) >= 0) continue;
                    return @"Software\" + lines[0] + @"\" + lines[1];
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return null;
        }

        private static WindowedLaunchResult PrepareUnity(string keyPath, Size size)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
                {
                    if (key == null) return WindowedLaunchResult.Unavailable;
                    bool windowed = key.GetValue(UnityFullscreenMode) is int && (int)key.GetValue(UnityFullscreenMode) == UnityWindowed
                        && key.GetValue(UnityWidth) is int && (int)key.GetValue(UnityWidth) == size.Width
                        && key.GetValue(UnityHeight) is int && (int)key.GetValue(UnityHeight) == size.Height;
                    if (windowed) return WindowedLaunchResult.AlreadyWindowed;

                    key.SetValue(UnityFullscreenMode, UnityWindowed, RegistryValueKind.DWord);
                    key.SetValue(UnityIsFullscreen, 0, RegistryValueKind.DWord);
                    key.SetValue(UnityWidth, size.Width, RegistryValueKind.DWord);
                    key.SetValue(UnityHeight, size.Height, RegistryValueKind.DWord);
                    return WindowedLaunchResult.Updated;
                }
            }
            catch (IOException) { return WindowedLaunchResult.Unavailable; }
            catch (UnauthorizedAccessException) { return WindowedLaunchResult.Unavailable; }
            catch (SecurityException) { return WindowedLaunchResult.Unavailable; }
        }

        // Rewrites one setting atomically, keeping the file's encoding and every other byte of text.
        internal static WindowedLaunchResult ReplaceSetting(string path, string pattern, string replacement)
        {
            return ReplaceSetting(path, text => Regex.Replace(text, pattern, replacement));
        }

        internal static WindowedLaunchResult ReplaceSetting(string path, Func<string, string> transform)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool created = false;
            try
            {
                byte[] original = File.ReadAllBytes(path);
                Encoding encoding = DetectEncoding(original);
                int preamble = encoding.GetPreamble().Length;
                string text = encoding.GetString(original, preamble, original.Length - preamble);
                string updated = transform(text);
                if (updated == text) return WindowedLaunchResult.AlreadyWindowed;

                byte[] head = encoding.GetPreamble();
                byte[] body = encoding.GetBytes(updated);
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    output.Write(head, 0, head.Length);
                    output.Write(body, 0, body.Length);
                    output.Flush(true);
                }
                if (!File.ReadAllBytes(path).SequenceEqual(original)) return WindowedLaunchResult.Unavailable;
                File.Replace(temporary, path, null);
                created = false;
                return WindowedLaunchResult.Updated;
            }
            catch (IOException) { return WindowedLaunchResult.Unavailable; }
            catch (UnauthorizedAccessException) { return WindowedLaunchResult.Unavailable; }
            catch (SecurityException) { return WindowedLaunchResult.Unavailable; }
            finally
            {
                if (created)
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static Encoding DetectEncoding(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return new UTF8Encoding(true);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return new UnicodeEncoding(false, true);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return new UnicodeEncoding(true, true);
            return new UTF8Encoding(false);
        }
    }
}
