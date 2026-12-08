using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using Microsoft.Win32;

namespace SecretSpot
{
    internal sealed class SteamGame
    {
        public uint AppId { get; set; }
        public string Name { get; set; }
        public string InstallDirectory { get; set; }

        // Games added by path, outside Steam. Steam App IDs never reach this range.
        public bool IsCustom { get { return AppId >= CustomGame.FirstId; } }
        public string Executable { get; set; }
        public string Arguments { get; set; }
        // Optional window identity for launchers that start the game elsewhere (Minecraft runs in javaw).
        public string ProcessName { get; set; }
        public string TitleFilter { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    internal static class SteamCatalog
    {
        private const string RegistryPath = @"Software\Valve\Steam";
        private const string ManifestPrefix = "appmanifest_";
        private const uint CommonRedistributables = 228980;

        public static List<SteamGame> Discover()
        {
            return Discover(null);
        }

        public static List<SteamGame> Discover(string steamRoot)
        {
            if (!string.IsNullOrWhiteSpace(steamRoot))
                return DiscoverInstalledGames(new[] { steamRoot });

            return DiscoverInstalledGames(SteamDirectories());
        }

        internal static string InstalledSteamDirectory()
        {
            return SteamDirectories().Select(GetExistingDirectory)
                .FirstOrDefault(path => path != null && File.Exists(Path.Combine(path, "steam.exe")));
        }

        private static string[] SteamDirectories()
        {
            return new[] {
                ReadRegistryPath(RegistryHive.CurrentUser, RegistryView.Default, "SteamPath"),
                ReadRegistryPath(RegistryHive.LocalMachine, RegistryView.Registry32, "InstallPath"),
                ReadRegistryPath(RegistryHive.LocalMachine, RegistryView.Registry64, "InstallPath"),
                GetDefaultDirectory(Environment.SpecialFolder.ProgramFilesX86),
                GetDefaultDirectory(Environment.SpecialFolder.ProgramFiles)
            };
        }

        public static void Launch(SteamGame game, bool requestWindowed = false)
        {
            if (game == null) throw new ArgumentNullException("game");
            if (!game.IsCustom)
            {
                Launch(game.AppId, requestWindowed);
                return;
            }

            if (string.IsNullOrWhiteSpace(game.Executable) || !File.Exists(game.Executable))
                throw new FileNotFoundException("O executável do jogo não foi encontrado.", game.Executable);
            var startInfo = new ProcessStartInfo
            {
                FileName = game.Executable,
                Arguments = game.Arguments ?? string.Empty,
                WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(game.Executable)),
                UseShellExecute = true
            };
            Process process = Process.Start(startInfo);
            if (process != null)
                process.Dispose();
        }

        public static void Launch(uint appId, bool requestWindowed = false)
        {
            if (appId == 0)
                throw new ArgumentOutOfRangeException("appId");

            string id = appId.ToString(CultureInfo.InvariantCulture);
            var startInfo = new ProcessStartInfo
            {
                FileName = requestWindowed ? "steam://run/" + id + "//-windowed/" : "steam://rungameid/" + id,
                UseShellExecute = true
            };
            Process launcher = Process.Start(startInfo);
            if (launcher != null)
                launcher.Dispose();
        }

        private static List<SteamGame> DiscoverInstalledGames(IEnumerable<string> steamDirectories)
        {
            var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string directory in steamDirectories.Select(GetExistingDirectory))
            {
                if (directory == null)
                    continue;

                libraries.Add(directory);
                foreach (string library in ReadLibraries(directory))
                    libraries.Add(library);
            }

            var games = new Dictionary<uint, SteamGame>();
            foreach (string library in libraries)
            {
                string steamApps = Path.Combine(library, "steamapps");
                foreach (string manifest in FindManifests(steamApps))
                {
                    SteamGame game = ReadManifest(steamApps, manifest);
                    if (game != null && !games.ContainsKey(game.AppId))
                        games.Add(game.AppId, game);
                }
            }

            return games.Values.OrderBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(game => game.AppId).ToList();
        }

        private static IEnumerable<string> ReadLibraries(string steamDirectory)
        {
            var file = ReadVdf(Path.Combine(steamDirectory, "steamapps", "libraryfolders.vdf"));
            var folders = GetValue<Dictionary<string, object>>(file, "libraryfolders");
            if (folders == null)
                yield break;

            foreach (var entry in folders)
            {
                uint folderNumber;
                if (!uint.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out folderNumber))
                    continue;

                var folder = entry.Value as Dictionary<string, object>;
                string rawPath = folder == null ? entry.Value as string : GetValue<string>(folder, "path");
                string directory = GetExistingDirectory(rawPath);
                if (directory != null)
                    yield return directory;
            }
        }

        private static SteamGame ReadManifest(string steamApps, string manifest)
        {
            if (!Path.GetExtension(manifest).Equals(".acf", StringComparison.OrdinalIgnoreCase))
                return null;

            string fileName = Path.GetFileNameWithoutExtension(manifest);
            uint manifestId;
            if (fileName.Length <= ManifestPrefix.Length ||
                !fileName.StartsWith(ManifestPrefix, StringComparison.OrdinalIgnoreCase) ||
                !uint.TryParse(fileName.Substring(ManifestPrefix.Length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out manifestId) ||
                manifestId == 0 || manifestId == CommonRedistributables)
                return null;

            var state = GetValue<Dictionary<string, object>>(ReadVdf(manifest), "AppState");
            string name = GetValue<string>(state, "name");
            string folder = GetValue<string>(state, "installdir");
            uint appId;
            if (!uint.TryParse(GetValue<string>(state, "appid"), NumberStyles.None,
                CultureInfo.InvariantCulture, out appId) || appId != manifestId ||
                string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(folder) ||
                folder.EndsWith(".", StringComparison.Ordinal) || folder.EndsWith(" ", StringComparison.Ordinal) ||
                folder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return null;

            string installDirectory = GetExistingDirectory(Path.Combine(steamApps, "common", folder));
            if (installDirectory == null)
                return null;

            return new SteamGame { AppId = appId, Name = name, InstallDirectory = installDirectory };
        }

        private static string[] FindManifests(string steamApps)
        {
            try
            {
                if (Directory.Exists(steamApps))
                    return Directory.GetFiles(steamApps, ManifestPrefix + "*.acf", SearchOption.TopDirectoryOnly);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }

            return new string[0];
        }

        private static string GetExistingDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                // A drive-relative path such as D:Steam depends on the current process directory.
                string root = Path.GetPathRoot(path);
                if (string.IsNullOrEmpty(root) || root.Length < 3)
                    return null;

                string fullPath = Path.GetFullPath(path);
                if (Directory.Exists(fullPath))
                {
                    if (fullPath.Length == Path.GetPathRoot(fullPath).Length)
                        return fullPath;

                    return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (IOException) { }
            catch (SecurityException) { }

            return null;
        }

        private static string GetDefaultDirectory(Environment.SpecialFolder folder)
        {
            string path = Environment.GetFolderPath(folder);
            return string.IsNullOrEmpty(path) ? null : Path.Combine(path, "Steam");
        }

        private static string ReadRegistryPath(RegistryHive hive, RegistryView view, string name)
        {
            try
            {
                using (var root = RegistryKey.OpenBaseKey(hive, view))
                using (var key = root.OpenSubKey(RegistryPath))
                    return key == null ? null : key.GetValue(name) as string;
            }
            catch (SecurityException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (IOException) { return null; }
        }

        private static T GetValue<T>(Dictionary<string, object> values, string key) where T : class
        {
            object value;
            return values != null && values.TryGetValue(key, out value) ? value as T : null;
        }

        private static Dictionary<string, object> ReadVdf(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream))
                    return new VdfReader(reader.ReadToEnd()).ReadEntries(false, 0);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
            catch (FormatException) { return null; }
        }

        private sealed class VdfReader
        {
            private readonly string text;
            private int position;

            public VdfReader(string text)
            {
                this.text = text;
            }

            public Dictionary<string, object> ReadEntries(bool nested, int depth)
            {
                if (depth > 32)
                    throw new FormatException();

                var entries = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                SkipWhitespace();
                while (position < text.Length && text[position] != '}')
                {
                    string key = ReadText();
                    SkipWhitespace();
                    if (position < text.Length && text[position] == '{')
                    {
                        position++;
                        entries[key] = ReadEntries(true, depth + 1);
                    }
                    else
                    {
                        entries[key] = ReadText();
                    }

                    SkipWhitespace();
                }

                if (nested != (position < text.Length))
                    throw new FormatException();

                if (nested)
                    position++;

                return entries;
            }

            private string ReadText()
            {
                if (position < text.Length && text[position] == '"')
                    return ReadQuotedText();

                int start = position;
                while (position < text.Length && !char.IsWhiteSpace(text[position]) &&
                    text[position] != '{' && text[position] != '}' && text[position] != '"')
                    position++;

                if (start == position)
                    throw new FormatException();

                return text.Substring(start, position - start);
            }

            private string ReadQuotedText()
            {
                position++;
                var value = new StringBuilder();
                while (position < text.Length)
                {
                    char character = text[position++];
                    if (character == '"')
                        return value.ToString();

                    if (character == '\\' && position < text.Length &&
                        (text[position] == '"' || text[position] == '\\'))
                        character = text[position++];

                    value.Append(character);
                }

                throw new FormatException();
            }

            private void SkipWhitespace()
            {
                while (position < text.Length)
                {
                    if (char.IsWhiteSpace(text[position]))
                    {
                        position++;
                    }
                    else if (text[position] == '/' && position + 1 < text.Length && text[position + 1] == '/')
                    {
                        while (position < text.Length && text[position] != '\n')
                            position++;
                    }
                    else
                    {
                        return;
                    }
                }
            }
        }
    }
}
