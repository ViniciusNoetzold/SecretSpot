using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Windows.Forms;

namespace SecretSpot
{
    public enum GamePauseMode { Escape, FocusLoss, None }
    public enum StreamColor { Green, Blue, Magenta }
    public enum WindowPreset { Original, Compact, WorkArea, Scene }

    internal sealed class DisplayOption
    {
        public string Id { get; set; }
        public string Name { get; set; }

        public override string ToString() { return Name; }
    }

    public sealed class GameProfile
    {
        public GameProfile()
        {
            Scene = SceneTheme.BlueLake;
            Brightness = 100;
            MuteOnRecess = true;
        }

        public uint AppId { get; set; }
        public WindowPreset Preset { get; set; }
        public bool PauseOnFocusLoss { get; set; }
        public GamePauseMode PauseMode { get; set; }
        public bool ShouldSerializePauseOnFocusLoss() { return false; }
        public string MonitorId { get; set; }
        public string CompactSize { get; set; }
        public SceneTheme Scene { get; set; }
        public int Brightness { get; set; }
        public bool HideGameTaskbar { get; set; }
        // Silences the game's sound while it is recessed and gives it back on resume.
        public bool MuteOnRecess { get; set; }
    }

    public sealed class CustomGame
    {
        public const uint FirstId = 0xF0000000;

        public uint Id { get; set; }
        public string Name { get; set; }
        public string Executable { get; set; }
        public string Arguments { get; set; }
        public string ProcessName { get; set; }
        public string TitleFilter { get; set; }

        internal SteamGame ToGame()
        {
            string folder = null;
            try { folder = string.IsNullOrWhiteSpace(Executable) ? null : Path.GetDirectoryName(Path.GetFullPath(Executable)); }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (PathTooLongException) { }
            return new SteamGame {
                AppId = Id, Name = Name, InstallDirectory = folder, Executable = Executable, Arguments = Arguments,
                ProcessName = ProcessName, TitleFilter = TitleFilter
            };
        }
    }

    public sealed class Settings
    {
        public const Keys DefaultShortcut = Keys.F1;

        public Settings()
        {
            Profiles = new List<GameProfile>();
            CustomGames = new List<CustomGame>();
            WallpaperDisplays = 1;
            CatSize = CatSize.Medium;
            CatKeys = new List<int>();
            CatOpacity = 100;
        }

        public List<GameProfile> Profiles { get; set; }
        public List<CustomGame> CustomGames { get; set; }

        internal uint NextCustomId()
        {
            uint id = CustomGame.FirstId;
            foreach (CustomGame game in CustomGames) if (game.Id >= id) id = game.Id + 1;
            return id;
        }
        public int Version { get; set; }
        public uint SelectedId { get; set; }
        public string SteamRoot { get; set; }
        public string WallpaperPath { get; set; }
        public int WallpaperDisplays { get; set; }
        // The corner cat is the same in every game, so it lives with the global preferences.
        public bool CatEnabled { get; set; }
        public CatPlacement CatPlacement { get; set; }
        public CatSize CatSize { get; set; }
        public CatStyle CatStyle { get; set; }
        // Shown on the desktop even without a game, where the player last dragged it.
        public bool CatFloating { get; set; }
        public bool CatFloatPlaced { get; set; }
        public int CatFloatX { get; set; }
        public int CatFloatY { get; set; }
        // Locked on the desktop: clicks go through it and it cannot be dragged.
        public bool CatLocked { get; set; }
        // Opacity in percent, from 20 to 100.
        public int CatOpacity { get; set; }
        // The keys it shows, as virtual keys. Empty keeps the style's own keys.
        public List<int> CatKeys { get; set; }
        public bool ShouldSerializeCatKeys() { return CatKeys != null && CatKeys.Count > 0; }
        // The window for streaming programs: open or not, where, and its solid background colour.
        public bool StreamWindow { get; set; }
        public int StreamX { get; set; }
        public int StreamY { get; set; }
        public int StreamWidth { get; set; }
        public int StreamHeight { get; set; }
        public StreamColor StreamColor { get; set; }
        // The recess shortcut as a Keys value with its Ctrl, Alt and Shift bits; 0 keeps the default.
        // Stored as a number because Keys mixes flags and plain values, which XmlSerializer cannot name.
        public int Shortcut { get; set; }
        public bool ShouldSerializeShortcut() { return Shortcut != 0; }

        internal Keys RecessShortcut
        {
            get
            {
                Keys keys = (Keys)Shortcut;
                return Shortcut != 0 && ShortcutKeys.IsAllowed(keys) ? keys : DefaultShortcut;
            }
            set { Shortcut = value == DefaultShortcut ? 0 : (int)value; }
        }

        internal bool Upgrade()
        {
            if (Version >= 6) return false;
            if (Version < 2)
                foreach (GameProfile profile in Profiles)
                    if (profile.Preset == WindowPreset.Original) profile.Preset = WindowPreset.Scene;
            if (Version < 4)
                foreach (GameProfile profile in Profiles)
                    if (profile.Scene == SceneTheme.Bedroom || (profile.AppId == DistraintDisplayMode.AppId && profile.Preset == WindowPreset.Scene))
                        profile.Scene = SceneTheme.BlueLake;
            foreach (GameProfile profile in Profiles)
            {
                if (Version < 5 && profile.AppId == DistraintDisplayMode.AppId) profile.HideGameTaskbar = true;
                if (profile.PauseOnFocusLoss) profile.PauseMode = GamePauseMode.FocusLoss;
            }
            Version = 6;
            return true;
        }

        internal GameProfile Profile(uint id)
        {
            GameProfile profile = Profiles.Find(item => item.AppId == id);
            if (profile == null)
            {
                profile = new GameProfile { AppId = id, Preset = WindowPreset.Scene };
                if (id != 0) Profiles.Add(profile);
            }
            return profile;
        }
    }

    public sealed class WindowRecovery
    {
        public long Handle { get; set; }
        public uint ProcessId { get; set; }
        public long StartedUtc { get; set; }
        public uint AppId { get; set; }
        public string InstallDirectory { get; set; }
        public string ProcessName { get; set; }
        public string TitleFilter { get; set; }

        internal SteamGame ToGame()
        {
            return new SteamGame { AppId = AppId, InstallDirectory = InstallDirectory, Name = "Jogo",
                ProcessName = ProcessName, TitleFilter = TitleFilter };
        }
    }

    // Audio sessions SecretSpot muted and has not unmuted yet, so a later run can give the sound back.
    public sealed class AudioRecovery
    {
        public AudioRecovery() { Sessions = new List<string>(); }

        public List<string> Sessions { get; set; }
    }

    internal sealed class LocalStore
    {
        private readonly string folder;

        internal LocalStore(string folder) { this.folder = folder; }

        internal T Read<T>(string name) where T : class
        {
            try
            {
                var serializer = new XmlSerializer(typeof(T));
                using (FileStream stream = File.OpenRead(Path.Combine(folder, name)))
                    return (T)serializer.Deserialize(stream);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        internal bool Write<T>(string name, T value)
        {
            string path = Path.Combine(folder, name);
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(folder);
                using (FileStream stream = File.Create(temporary))
                    new XmlSerializer(typeof(T)).Serialize(stream, value);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        internal void Delete(string name)
        {
            try { File.Delete(Path.Combine(folder, name)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
