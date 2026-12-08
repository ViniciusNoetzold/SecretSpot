using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SecretSpot
{
    internal sealed class DesktopSession : ApplicationContext
    {
        private enum Phase { Idle, Launching, Playing, PreparingRecess, Recessing, Recessed, Restoring }

        private const string SettingsFile = "settings.xml";
        private const string RecoveryFile = "window.xml";
        private const string TaskbarRecoveryFile = "taskbar.xml";
        private const string FloatingRecoveryFile = "floating.xml";
        private const string AudioRecoveryFile = "audio.xml";
        private const int ShortcutId = 41;
        private readonly LocalStore store;
        private readonly Settings settings;
        private readonly MainForm form;
        private readonly NotifyIcon tray;
        private readonly ToolStripMenuItem recessItem;
        private readonly ToolStripMenuItem resumeItem;
        private readonly ToolStripMenuItem floatItem;
        private readonly ToolStripMenuItem lockItem;
        private readonly ToolStripMenuItem streamItem;
        private readonly ToolStripMenuItem startupItem;
        private StreamWindow stream;
        private readonly ContextMenuStrip catMenu;
        private readonly Timer timer;
        private readonly Timer saveTimer;
        private readonly Icon icon;
        private readonly WallpaperSpan span = new WallpaperSpan();
        private readonly SceneOverlay overlay = new SceneOverlay();
        private readonly GameTaskbar taskbar = new GameTaskbar();
        private readonly CatInput catInput = new CatInput();
        private readonly GameAudio audio = new GameAudio();
        // Programs a previous run left muted, unmuted as soon as they play again.
        private List<string> audioLeftovers = new List<string>();
        private readonly Timer audioTimer;
        private readonly CatOverlay cat;
        private readonly Dictionary<SceneTheme, SceneArtwork> scenes = new Dictionary<SceneTheme, SceneArtwork>();
        private readonly GameProfile previewProfile = new GameProfile { Preset = WindowPreset.Scene };
        private List<SteamGame> games = new List<SteamGame>();
        private SteamGame game;
        private IntPtr window;
        private static readonly TimeSpan CandidateStableTime = TimeSpan.FromMilliseconds(1500);
        private static readonly TimeSpan CandidateLoadTime = TimeSpan.FromSeconds(8);
        private static readonly TimeSpan RunningGameAge = TimeSpan.FromSeconds(30);
        private IntPtr candidate;
        private DateTime candidateSeen;
        private DateTime candidateStableSince;
        private Rectangle candidateBounds;
        private uint processId;
        private long processStarted;
        private Phase phase;
        private DateTime deadline;
        private DateTime layoutUntil;
        private DateTime layoutRetryAt;
        private DateTime layoutStableSince;
        private Screen gameScreen;
        private Screen coverScreen;
        private SceneArtwork stageArtwork;
        private AmbientComposition ambientScene;
        private Color stageTint = Color.Black;
        private Rectangle stageAperture;
        private Rectangle sceneGameBounds;
        private bool layoutDirty;
        private bool recessOnAttach;
        private bool escapeSentForPause;
        private Keys[] releasedKeys = Array.Empty<Keys>();
        private IntPtr hiddenTaskbarWindow;
        private IntPtr floatedWindow;
        private bool floatingRequested;
        private bool showingScenePreview;
        // The combination registered right now; None while the player picks a new one or when it is taken.
        private Keys shortcut;
        private bool capturingShortcut;
        private string shortcutNotice;
        private bool trayOnly;
        private bool scanning;
        private bool exiting;
        private bool closeAfterRestore;
        private bool covering;
        private bool reattaching;
        private bool resourcesDisposed;
        private bool trayHintShown;
        private bool altEnterSent;
        private string notice;

        public DesktopSession(LocalStore store, bool startInTray)
        {
            this.store = store;
            Settings saved = store.Read<Settings>(SettingsFile);
            settings = saved ?? new Settings();
            if (settings.Upgrade() && saved != null) Save();
            settings.WallpaperDisplays = Math.Max(1, Math.Min(3, settings.WallpaperDisplays));
            cat = new CatOverlay(catInput);
            form = new MainForm();
            MainForm = form;
            icon = DrawIcon();
            form.Icon = icon;

            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir biblioteca", null, delegate { ShowLibrary(); });
            recessItem = (ToolStripMenuItem)menu.Items.Add("Recolher jogo", null, delegate { RequestRecess(); });
            resumeItem = (ToolStripMenuItem)menu.Items.Add("Retomar jogo", null, delegate { Restore(true); });
            menu.Items.Add(new ToolStripSeparator());
            floatItem = (ToolStripMenuItem)menu.Items.Add("Gato/teclas na tela", null, delegate { SetFloating(!settings.CatFloating); });
            lockItem = (ToolStripMenuItem)menu.Items.Add("Travar posição na tela", null, delegate { SetLocked(!settings.CatLocked); });
            streamItem = (ToolStripMenuItem)menu.Items.Add("Janela para OBS", null, delegate { ToggleStream(); });
            menu.Items.Add(new ToolStripSeparator());
            startupItem = (ToolStripMenuItem)menu.Items.Add("Iniciar com o Windows", null, delegate { SetStartWithWindows(!Startup.IsEnabled()); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair do SecretSpot", null, delegate { ExitApplication(); });
            tray = new NotifyIcon { Icon = icon, Text = "SecretSpot", ContextMenuStrip = menu, Visible = true };
            tray.MouseDoubleClick += delegate { ShowLibrary(); };
            catMenu = CreateCatMenu();

            timer = new Timer();
            timer.Tick += delegate { Tick(); };
            saveTimer = new Timer { Interval = 280 };
            saveTimer.Tick += delegate { Save(); };
            audioTimer = new Timer { Interval = 5000 };
            audioTimer.Tick += delegate { RecoverAudio(); };
            form.GameSelected += Select;
            form.RefreshRequested += async delegate { await ScanLibrary(settings.SteamRoot, false); };
            form.SteamFolderRequested += async delegate { await ChooseSteamFolder(); };
            form.AddGameRequested += AddCustomGame;
            form.EditGameRequested += EditCustomGame;
            form.RemoveGameRequested += RemoveCustomGame;
            form.PrimaryActionRequested += PrimaryAction;
            form.TestRequested += Test;
            form.PresetChanged += SetPreset;
            form.MonitorChanged += SetMonitor;
            form.CompactSizeChanged += SetCompactSize;
            form.SceneChanged += SetScene;
            form.BrightnessChanged += SetBrightness;
            form.GameTaskbarVisibilityChanged += SetGameTaskbarHidden;
            form.PreviewSceneRequested += PreviewScene;
            form.PauseModeChanged += SetPause;
            form.MuteOnRecessChanged += SetMuteOnRecess;
            form.WallpaperRequested += ChooseWallpaper;
            form.SceneImageRequested += delegate { if (ChooseWallpaperImage()) SetScene(SceneTheme.Custom); };
            form.PreviewWallpaperRequested += delegate { OpenWallpaper(Screen.FromControl(form)); };
            form.WallpaperDisplaysChanged += value => { settings.WallpaperDisplays = value; Save(); };
            form.CoverDismissed += ShowLibrary;
            form.CatEnabledChanged += value => { settings.CatEnabled = value; Save(); SyncCat(); };
            form.CatPlacementChanged += value => { settings.CatPlacement = value; Save(); SyncCat(); };
            form.CatStyleChanged += SetCatStyle;
            form.CatSizeChanged += SetCatSize;
            form.CatFloatToggled += delegate { SetFloating(!settings.CatFloating); };
            form.CatPreviewRequested += PreviewCat;
            form.CatOpacityChanged += SetOpacity;
            form.CatLockedChanged += SetLocked;
            form.CatKeysRequested += ChooseKeys;
            form.StreamWindowToggled += ToggleStream;
            form.StartWithWindowsChanged += SetStartWithWindows;
            cat.Moved += spot => {
                settings.CatFloatX = spot.X;
                settings.CatFloatY = spot.Y;
                settings.CatFloatPlaced = true;
                Save();
            };
            cat.MenuRequested += where => catMenu.Show(where);
            form.ShortcutPressed += id => { if (id == ShortcutId) OnShortcut(); };
            form.ShortcutCaptureStarted += BeginShortcutCapture;
            form.ShortcutCaptureEnded += EndShortcutCapture;
            form.HandleCreated += delegate {
                shortcut = Keys.None;
                ActivateShortcut();
            };
            form.FormClosing += OnClosing;
            form.Shown += async delegate { await ScanLibrary(settings.SteamRoot, false); };
            SystemEvents.DisplaySettingsChanged += DisplaysChanged;

            AudioRecovery mutedBefore = store.Read<AudioRecovery>(AudioRecoveryFile);
            if (mutedBefore != null && mutedBefore.Sessions != null) audioLeftovers = mutedBefore.Sessions;
            RecoverAudio();
            RestoreGameOrder();
            RecoverWindow();
            RecoverTaskbar();
            LoadWallpaper();
            Startup.Refresh();
            if (startInTray)
            {
                // Opened with Windows: only the tray icon. The window handle still carries the shortcut.
                IntPtr handle = form.Handle;
                if (handle != IntPtr.Zero) form.BeginInvoke(new Action(async () => await ScanLibrary(settings.SteamRoot, false)));
            }
            else form.Show();
            SyncProfile();
            UpdatePreferences();
            UpdateStatus();
            SyncCat();
            if (settings.StreamWindow) OpenStream();
        }

        private async Task ChooseSteamFolder()
        {
            if (scanning) return;
            using (var dialog = new FolderBrowserDialog {
                Description = "Selecione a pasta da Steam ou da sua biblioteca Steam.", ShowNewFolderButton = false
            })
            {
                if (dialog.ShowDialog(form) == DialogResult.OK) await ScanLibrary(dialog.SelectedPath, true);
            }
        }

        private async Task ScanLibrary(string root, bool changeRoot)
        {
            if (scanning) return;
            scanning = true;
            notice = null;
            UpdateStatus();
            try
            {
                List<SteamGame> detected = await Task.Run(() => {
                    List<SteamGame> found = SteamCatalog.Discover(root);
                    return !changeRoot && found.Count == 0 && !string.IsNullOrWhiteSpace(root)
                        ? SteamCatalog.Discover() : found;
                });
                if (exiting || form.IsDisposed) return;
                if (changeRoot)
                {
                    if (detected.Count == 0)
                    {
                        notice = "Nenhum jogo instalado foi encontrado nessa pasta.";
                        return;
                    }
                    settings.SteamRoot = root;
                    Save();
                }
                games = WithCustomGames(detected);
                if (phase == Phase.Idle)
                    game = games.Find(item => item.AppId == settings.SelectedId) ?? (games.Count > 0 ? games[0] : null);
                else if (game != null)
                    game = games.Find(item => item.AppId == game.AppId) ?? game;
                if (game != null && !games.Exists(item => item.AppId == game.AppId)) games.Add(game);
                SyncGame();
            }
            catch (IOException) { notice = "A biblioteca Steam está indisponível. Tente atualizar a lista."; }
            catch (UnauthorizedAccessException) { notice = "A biblioteca Steam está indisponível. Tente atualizar a lista."; }
            finally
            {
                scanning = false;
                if (!exiting && !form.IsDisposed) UpdateStatus();
            }
        }

        private List<SteamGame> WithCustomGames(IEnumerable<SteamGame> steamGames)
        {
            return steamGames.Where(item => !item.IsCustom).Concat(settings.CustomGames.Select(item => item.ToGame()))
                .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(item => item.AppId).ToList();
        }

        private void AddCustomGame()
        {
            CustomGame created = CustomGameDialog.Edit(form, null);
            if (created == null) return;
            created.Id = settings.NextCustomId();
            settings.CustomGames.Add(created);
            Save();
            RefreshCustomGames(created.Id);
        }

        private void EditCustomGame(uint id)
        {
            CustomGame existing = settings.CustomGames.Find(item => item.Id == id);
            if (existing == null) return;
            if (phase != Phase.Idle && game != null && game.AppId == id)
            {
                notice = "Encerre a sessão deste jogo antes de editá-lo.";
                UpdateStatus();
                return;
            }
            CustomGame edited = CustomGameDialog.Edit(form, existing);
            if (edited == null) return;
            existing.Name = edited.Name;
            existing.Executable = edited.Executable;
            existing.Arguments = edited.Arguments;
            existing.ProcessName = edited.ProcessName;
            existing.TitleFilter = edited.TitleFilter;
            Save();
            RefreshCustomGames(id);
        }

        private void RemoveCustomGame(uint id)
        {
            CustomGame existing = settings.CustomGames.Find(item => item.Id == id);
            if (existing == null) return;
            if (phase != Phase.Idle && game != null && game.AppId == id)
            {
                notice = "Encerre a sessão deste jogo antes de removê-lo.";
                UpdateStatus();
                return;
            }
            if (MessageBox.Show(form, "Remover \"" + existing.Name + "\" da biblioteca do SecretSpot? O jogo não é apagado do computador.",
                "Remover jogo", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            settings.CustomGames.Remove(existing);
            settings.Profiles.RemoveAll(item => item.AppId == id);
            Save();
            RefreshCustomGames(game != null && game.AppId == id ? 0 : settings.SelectedId);
        }

        private void RefreshCustomGames(uint select)
        {
            games = WithCustomGames(games);
            if (phase == Phase.Idle)
            {
                game = games.Find(item => item.AppId == select) ?? (games.Count > 0 ? games[0] : null);
                settings.SelectedId = game == null ? 0 : game.AppId;
                Save();
            }
            notice = null;
            SyncGame();
            UpdateStatus();
        }

        private void Select(uint id)
        {
            if (phase != Phase.Idle)
            {
                SyncGame();
                return;
            }
            game = games.Find(item => item.AppId == id);
            settings.SelectedId = game == null ? 0 : game.AppId;
            notice = null;
            Save();
            SyncProfile();
            UpdateStatus();
        }

        private void SyncGame()
        {
            uint id = game == null ? 0 : game.AppId;
            form.SetGames(games, id);
            SyncProfile();
        }

        private void SyncProfile()
        {
            GameProfile profile = CurrentProfile();
            form.SetProfile(profile.Preset, profile.PauseMode,
                profile.Preset == WindowPreset.Scene ? SceneSize(profile) : profile.CompactSize ?? "960x540");
            form.SetSceneOptions(profile.Scene, profile.Brightness);
            form.SetGameTaskbarHidden(profile.HideGameTaskbar);
            form.SetMuteOnRecess(profile.MuteOnRecess);
            Screen[] screens = Displays();
            var options = new List<DisplayOption> {
                new DisplayOption { Id = "", Name = "Auto · tela secundária" }
            };
            const string devicePrefix = @"\\.\DISPLAY";
            for (int index = 0; index < screens.Length; index++)
            {
                Screen screen = screens[index];
                string number = screen.DeviceName.StartsWith(devicePrefix, StringComparison.OrdinalIgnoreCase)
                    ? screen.DeviceName.Substring(devicePrefix.Length).TrimEnd('\0') : (index + 1).ToString();
                options.Add(new DisplayOption {
                    Id = screen.DeviceName,
                    Name = "Tela " + number + (screen.Primary ? " (principal)" : "") + " · "
                        + screen.Bounds.Width + " × " + screen.Bounds.Height
                });
            }
            if (!string.IsNullOrEmpty(profile.MonitorId) && !options.Any(option => option.Id == profile.MonitorId))
                options.Add(new DisplayOption { Id = profile.MonitorId, Name = "Tela salva · desconectada" });
            form.SetMonitors(options, profile.MonitorId ?? "");
        }

        private GameProfile CurrentProfile()
        {
            return game == null ? previewProfile : settings.Profile(game.AppId);
        }

        private void PrimaryAction()
        {
            if (phase == Phase.Idle) Launch();
            else if (phase == Phase.Launching) Reset();
            else if (phase == Phase.Playing)
            {
                if (!layoutDirty || StartLayout()) FocusGame();
            }
            else if (phase == Phase.Recessed) Restore(true);
        }

        private void Launch()
        {
            if (game == null) return;
            notice = null;
            reattaching = false;
            recessOnAttach = false;
            TrackCandidate(WindowInterop.FindGameWindow(game));
            if (candidate == IntPtr.Zero)
            {
                bool requestWindowed;
                if (!PrepareWindowedLaunch(out requestWindowed)) return;
                try { SteamCatalog.Launch(game, requestWindowed); }
                catch (FileNotFoundException)
                {
                    notice = "O executável do jogo não foi encontrado. Use Editar jogo para indicar o arquivo.";
                    UpdateStatus();
                    return;
                }
                catch (Win32Exception)
                {
                    notice = game.IsCustom ? "O Windows não conseguiu abrir o executável do jogo."
                        : "Não foi possível abrir a Steam. Confira se o cliente está instalado.";
                    UpdateStatus();
                    return;
                }
                catch (InvalidOperationException)
                {
                    notice = game.IsCustom ? "O jogo não iniciou. Confira o executável e os argumentos."
                        : "A Steam não iniciou. Abra o cliente e tente novamente.";
                    UpdateStatus();
                    return;
                }
            }
            deadline = DateTime.UtcNow.AddMinutes(2);
            SetPhase(Phase.Launching);
        }

        private bool PrepareWindowedLaunch(out bool requestWindowed)
        {
            requestWindowed = false;
            if (CurrentProfile().Preset == WindowPreset.Original) return true;

            WindowedLaunchResult mode = WindowedMode.Prepare(game, LaunchSize(CurrentProfile()));

            if (mode == WindowedLaunchResult.GameOpen)
                notice = "O jogo ainda está aberto. Feche-o e clique em Jogar para que o SecretSpot aplique o modo janela.";
            else if (mode == WindowedLaunchResult.Unavailable && game.AppId != BattleBlockDisplayMode.AppId && IsConfiguredFullscreen())
                notice = "A preferência de vídeo está indisponível. Feche o jogo e tente novamente para abrir em janela.";
            else
            {
                requestWindowed = game.AppId == BattleBlockDisplayMode.AppId && mode == WindowedLaunchResult.Unavailable;
                return true;
            }
            UpdateStatus();
            return false;
        }

        // The window size the profile asks for, used when the game stores its own window resolution.
        private Size LaunchSize(GameProfile profile)
        {
            Screen target = TargetDisplay(profile);
            if (profile.Preset == WindowPreset.WorkArea && target != null) return target.WorkingArea.Size;
            if (profile.Preset == WindowPreset.Scene && profile.Scene != SceneTheme.None && target != null)
            {
                SceneArtwork scene = GetScene(profile.Scene);
                Rectangle opening = SceneArtwork.Project(scene.Aperture, scene.Background.Size, target.Bounds);
                Rectangle frame = FrameGame(opening, profile);
                if (frame.Width > 0 && frame.Height > 0) return frame.Size;
            }
            return CompactSize(profile.Preset == WindowPreset.Scene ? SceneSize(profile) : profile.CompactSize);
        }

        private bool IsConfiguredFullscreen()
        {
            return game.AppId == BattleBlockDisplayMode.AppId ? BattleBlockDisplayMode.IsConfiguredFullscreen()
                : game.AppId == DistraintDisplayMode.AppId && DistraintDisplayMode.IsConfiguredFullscreen();
        }

        private void Attach(IntPtr handle)
        {
            TrackWindow(handle);
            SetPhase(Phase.Playing);
            if (recessOnAttach)
            {
                recessOnAttach = false;
                // The profile layout is applied when the player brings the game back.
                layoutDirty = true;
                RequestRecess();
                return;
            }
            if (!StartLayout()) return;
            SyncGameTaskbar();
            if (!reattaching && WindowInterop.IsForeground(form.Handle)) FocusGame();
            else
            {
                KeepGameFloating();
                if (!reattaching) form.Hide();
            }
        }

        private static Screen[] Displays()
        {
            return Screen.AllScreens.OrderBy(screen => screen.DeviceName, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static Screen TargetDisplay(GameProfile profile)
        {
            Screen[] screens = Displays();
            return screens.FirstOrDefault(screen => screen.DeviceName == profile.MonitorId)
                ?? screens.FirstOrDefault(screen => !screen.Primary) ?? Screen.PrimaryScreen;
        }

        private static Size CompactSize(GameProfile profile)
        {
            return CompactSize(profile.CompactSize);
        }

        private static Size CompactSize(string size)
        {
            switch (size)
            {
                case "1600x900": return new Size(1600, 900);
                case "1280x720": return new Size(1280, 720);
                case "800x450": return new Size(800, 450);
                case "640x360": return new Size(640, 360);
                case "480x270": return new Size(480, 270);
                case "800x600": return new Size(800, 600);
                case "640x480": return new Size(640, 480);
                default: return new Size(960, 540);
            }
        }

        // BattleBlock Theater restores its window frame whenever it is removed, so it is clipped instead.
        private bool KeepsOwnFrame()
        {
            return game != null && !game.IsCustom && game.AppId == BattleBlockDisplayMode.AppId;
        }

        private static string SceneSize(GameProfile profile)
        {
            // Scenes with a screen to fill (window, TV, monitor) always fill it, whatever size was chosen.
            if (profile.Scene == SceneTheme.Window || profile.Scene == SceneTheme.Bedroom
                || profile.Scene == SceneTheme.Forest || profile.Scene == SceneTheme.Retro) return "Fit";
            if (!string.IsNullOrEmpty(profile.CompactSize)) return profile.CompactSize;
            return SceneArtwork.IsAmbientTheme(profile.Scene) ? "640x360" : "Fit";
        }

        private static Rectangle FrameGame(Rectangle aperture, GameProfile profile)
        {
            string size = SceneSize(profile);
            bool fill = size == "Fit";
            Size preferred = CompactSize(size);
            bool standard = fill ? profile.Scene == SceneTheme.Retro : preferred.Width * 3 == preferred.Height * 4;
            Size ratio = standard ? new Size(4, 3) : new Size(16, 9);
            int units = Math.Min(aperture.Width / ratio.Width, aperture.Height / ratio.Height);
            if (!fill) units = Math.Min(units, preferred.Width / ratio.Width);
            int width = ratio.Width * units;
            int height = ratio.Height * units;
            return new Rectangle(aperture.X + (aperture.Width - width) / 2,
                aperture.Y + (aperture.Height - height) / 2, width, height);
        }

        private SceneArtwork GetScene(SceneTheme theme)
        {
            SceneArtwork artwork;
            if (!scenes.TryGetValue(theme, out artwork))
            {
                if (theme == SceneTheme.Custom)
                {
                    if (string.IsNullOrEmpty(settings.WallpaperPath)) return GetScene(SceneTheme.BlueLake);
                    try { artwork = SceneArtwork.LoadCustom(settings.WallpaperPath); }
                    catch (IOException) { return GetScene(SceneTheme.BlueLake); }
                    catch (UnauthorizedAccessException) { return GetScene(SceneTheme.BlueLake); }
                    catch (ArgumentException) { return GetScene(SceneTheme.BlueLake); }
                    // GDI+ reports some malformed or unsupported images as out of memory.
                    catch (OutOfMemoryException) { return GetScene(SceneTheme.BlueLake); }
                    catch (ExternalException) { return GetScene(SceneTheme.BlueLake); }
                }
                else artwork = SceneArtwork.Load(theme);
                scenes.Add(theme, artwork);
            }
            return artwork;
        }

        private bool StartLayout()
        {
            layoutDirty = true;
            if (phase != Phase.Playing || !WindowIsCurrent() || WindowInterop.IsRecessed(window)) return false;
            GameProfile profile = CurrentProfile();
            Screen target = TargetDisplay(profile);
            if (target == null || GameForcesFullscreen(profile)) return false;
            SceneArtwork selected = profile.Scene == SceneTheme.None ? null : GetScene(profile.Scene);
            if (stageArtwork != selected)
                ClearStage();
            gameScreen = target;
            stageArtwork = selected;
            if (selected == null)
            {
                WindowInterop.RestoreWindowStyle(window);
                stageTint = Color.Black;
                stageAperture = Rectangle.Empty;
                sceneGameBounds = Rectangle.Empty;
            }
            else
            {
                stageAperture = SceneArtwork.Project(selected.Aperture, selected.Background.Size, target.Bounds);
                sceneGameBounds = FrameGame(stageAperture, profile);
            }
            ApplyLayout(profile);
            DateTime now = DateTime.UtcNow;
            layoutUntil = now.AddSeconds(game.AppId == BattleBlockDisplayMode.AppId ? 8 : 3);
            layoutRetryAt = now.AddMilliseconds(520);
            layoutStableSince = DateTime.MinValue;
            timer.Interval = 80;
            notice = null;
            UpdateStatus();
            return true;
        }

        private bool GameForcesFullscreen(GameProfile profile)
        {
            if (profile.Preset == WindowPreset.Original) return false;
            if (game.AppId == BattleBlockDisplayMode.AppId)
            {
                Rectangle bounds = WindowInterop.WindowBounds(window);
                if (bounds.IsEmpty || bounds != Screen.FromRectangle(bounds).Bounds) return false;
            }
            if (!IsConfiguredFullscreen()) return false;

            ClearStage();
            WindowInterop.RestoreWindowStyle(window);
            layoutUntil = DateTime.MinValue;
            timer.Interval = 1000;
            notice = "O jogo está em tela cheia. Feche-o e abra pelo SecretSpot para aplicar o modo janela.";
            UpdateStatus();
            return true;
        }

        private void ClearStage()
        {
            overlay.Hide();
            span.DismissStage();
            if (ambientScene == null) return;
            ambientScene.Dispose();
            ambientScene = null;
        }

        private void ApplyLayout(GameProfile profile)
        {
            if (profile.Preset == WindowPreset.Scene && stageArtwork != null && KeepsOwnFrame())
                WindowInterop.ApplyClippedPlacement(window, sceneGameBounds);
            else if (profile.Preset == WindowPreset.Scene && stageArtwork != null)
                WindowInterop.ApplyScenePlacement(window, sceneGameBounds);
            else WindowInterop.ApplyPreset(window, NativePreset(profile), gameScreen.WorkingArea, CompactSize(profile));
        }

        private bool LayoutMatches(GameProfile profile)
        {
            if (profile.Preset == WindowPreset.Scene && stageArtwork != null && KeepsOwnFrame())
                return WindowInterop.HasClippedPlacement(window, sceneGameBounds);
            return profile.Preset == WindowPreset.Scene && stageArtwork != null
                ? WindowInterop.HasScenePlacement(window, sceneGameBounds)
                : WindowInterop.HasExpectedPlacement(window, NativePreset(profile), gameScreen.WorkingArea, CompactSize(profile));
        }

        private static WindowPreset NativePreset(GameProfile profile)
        {
            return profile.Preset == WindowPreset.Scene && profile.Scene == SceneTheme.None ? WindowPreset.Compact : profile.Preset;
        }

        private void CheckLayout()
        {
            if (layoutUntil == DateTime.MinValue || WindowInterop.IsRecessed(window)) return;
            GameProfile profile = CurrentProfile();
            DateTime now = DateTime.UtcNow;
            RefreshOverlay();
            if (LayoutMatches(profile))
            {
                if (layoutStableSince == DateTime.MinValue) layoutStableSince = now;
                if (now < layoutUntil)
                {
                    if (now - layoutStableSince >= TimeSpan.FromMilliseconds(240)) timer.Interval = 250;
                    return;
                }
                layoutDirty = false;
            }
            else if (now < layoutUntil)
            {
                layoutStableSince = DateTime.MinValue;
                if (now >= layoutRetryAt)
                {
                    ApplyLayout(profile);
                    layoutRetryAt = now.AddMilliseconds(650);
                }
                return;
            }
            else
            {
                Rectangle bounds = WindowInterop.WindowBounds(window);
                bool fullscreen = !bounds.IsEmpty && bounds == Screen.FromRectangle(bounds).Bounds;
                if (fullscreen && !altEnterSent && profile.Preset != WindowPreset.Original && GameInput.SendAltEnter(window))
                {
                    // A game in fullscreen ignores outside resizing. Ask it to switch to a window, then retry.
                    altEnterSent = true;
                    layoutUntil = now.AddSeconds(5);
                    layoutRetryAt = now.AddMilliseconds(1500);
                    layoutStableSince = DateTime.MinValue;
                    return;
                }
                if (fullscreen && profile.Preset != WindowPreset.Original)
                    notice = "O jogo continuou em tela cheia. Escolha o modo janela nas opções de vídeo dele e clique em Mostrar jogo.";
                else if (!bounds.IsEmpty && Screen.FromRectangle(bounds).DeviceName != gameScreen.DeviceName)
                    notice = "O jogo manteve a janela em outro monitor. Feche-o e reabra pelo SecretSpot.";
                else notice = stageArtwork == null ? "O jogo manteve as dimensões próprias da janela."
                    : "O wallpaper acompanhou a janela que o jogo abriu.";
                UpdateStatus();
            }
            layoutUntil = DateTime.MinValue;
            timer.Interval = 1000;
            SyncGameTaskbar(true);
        }

        private void TrackWindow(IntPtr handle)
        {
            if (handle != window)
            {
                RestoreGameOrder();
                escapeSentForPause = false;
                floatingRequested = false;
                altEnterSent = false;
            }
            window = handle;
            processId = WindowInterop.GetProcessId(handle);
            processStarted = StartTime(processId);
            gameScreen = Screen.FromHandle(handle);
        }

        private async void RequestRecess()
        {
            if (phase != Phase.Playing || !WindowIsCurrent()) return;
            IntPtr gameWindow = window;
            uint gameProcess = processId;
            bool sendEscape = CurrentProfile().PauseMode == GamePauseMode.Escape &&
                (!escapeSentForPause || WindowInterop.IsForeground(gameWindow));
            layoutUntil = DateTime.MinValue;
            SetPhase(Phase.PreparingRecess);
            Keys[] held;
            try
            {
                held = await GameInput.PrepareForHide(gameWindow, sendEscape, () =>
                    !exiting && phase == Phase.PreparingRecess && window == gameWindow &&
                    processId == gameProcess && WindowInterop.GetProcessId(gameWindow) == gameProcess);
            }
            catch (Win32Exception) { held = Array.Empty<Keys>(); }
            if (exiting || phase != Phase.PreparingRecess || window != gameWindow) return;
            if (!WindowIsCurrent())
            {
                Reset();
                if (closeAfterRestore) ExitApplication();
                return;
            }
            if (closeAfterRestore)
            {
                SetPhase(Phase.Playing);
                ExitApplication();
                return;
            }
            releasedKeys = held;
            if (Array.IndexOf(held, Keys.Escape) >= 0) escapeSentForPause = true;
            trayOnly = processStarted != 0 && store.Write(RecoveryFile, SnapshotWindow());
            if (!trayOnly)
            {
                notice = "O SecretSpot não conseguiu preparar a recuperação da janela do jogo.";
                SetPhase(Phase.Playing);
                return;
            }
            notice = null;
            MuteGame();
            if (!WindowInterop.RecessWithoutActivation(window, true))
            {
                store.Delete(RecoveryFile);
                notice = "O jogo recusou o recolhimento. Use o modo janela do próprio jogo e tente de novo.";
                SetPhase(Phase.Playing);
                return;
            }
            deadline = DateTime.UtcNow.AddSeconds(2);
            SetPhase(Phase.Recessing);
        }

        private bool RefreshOverlay()
        {
            if (phase != Phase.Playing || WindowInterop.IsRecessed(window))
            {
                overlay.Hide();
                return false;
            }

            GameProfile profile = CurrentProfile();
            Rectangle bounds = KeepsOwnFrame() && WindowInterop.HasClippedPlacement(window, sceneGameBounds)
                ? sceneGameBounds : WindowInterop.WindowBounds(window);
            if (bounds.IsEmpty)
            {
                overlay.Hide();
                return false;
            }

            Bitmap foliage = null;
            int level = Math.Max(0, Math.Min(100, profile.Brightness));
            if (EnsureSessionWallpaper(bounds))
            {
                if (stageArtwork.IsAmbient)
                {
                    bounds = ambientScene.GameBounds;
                    foliage = ambientScene.Feathered;
                }
                else if (bounds == sceneGameBounds && ambientScene.MonitorBounds.Contains(stageAperture))
                {
                    bounds = stageAperture;
                    foliage = stageArtwork.Foreground;
                }
            }

            if (foliage == null && level == 100)
            {
                overlay.Hide();
                return true;
            }
            return overlay.Show(window, bounds, foliage, level, stageTint);
        }

        private bool EnsureSessionWallpaper(Rectangle bounds)
        {
            SceneTheme theme = CurrentProfile().Scene;
            if (theme == SceneTheme.None)
            {
                if (stageArtwork != null) ClearStage();
                stageArtwork = null;
                stageTint = Color.Black;
                return false;
            }
            SceneArtwork artwork = GetScene(theme);
            Screen display = Screen.FromRectangle(bounds);
            Rectangle area = display.Bounds;
            Rectangle visibleGame = Rectangle.Intersect(area, bounds);
            if (visibleGame.Width <= 0 || visibleGame.Height <= 0) return false;
            Rectangle content = Rectangle.Intersect(visibleGame, WindowInterop.ClientBoundsOnScreen(window));
            if (content.Width <= 0 || content.Height <= 0) content = visibleGame;
            if (game.AppId == DistraintDisplayMode.AppId)
            {
                int unit = Math.Min(content.Width / 16, content.Height / 9);
                if (unit > 0)
                    content = new Rectangle(content.X + (content.Width - unit * 16) / 2,
                        content.Y + (content.Height - unit * 9) / 2, unit * 16, unit * 9);
            }
            if (ambientScene == null || ambientScene.MonitorBounds != area || stageArtwork != artwork)
            {
                ClearStage();
                stageArtwork = artwork;
                ambientScene = new AmbientComposition(artwork.Background,
                    SceneArtwork.ProjectImage(artwork.Background.Size, area, artwork.Aperture), area, visibleGame);
                ambientScene.Reframe(visibleGame, content);
                stageTint = artwork.IsAmbient ? ambientScene.Tint : AmbientComposition.RecommendTint(artwork.Background, artwork.Aperture);
            }
            else if (ambientScene.GameBounds != visibleGame || ambientScene.ContentBounds != content)
            {
                ambientScene.Reframe(visibleGame, content);
                if (artwork.IsAmbient) stageTint = ambientScene.Tint;
            }
            return span.ShowStage(display, window, artwork, ambientScene);
        }

        private void Restore(bool allowActivation = false, bool requestFloating = true)
        {
            if (phase != Phase.Recessed || !WindowIsCurrent()) return;
            GameInput.ReleaseHeldKeys(window, releasedKeys);
            floatingRequested = requestFloating && !closeAfterRestore;
            bool floated = floatingRequested && FloatGame(true);
            if (!floated && !WindowInterop.RestoreWithoutActivation(window) &&
                !(allowActivation && WindowInterop.Restore(window, trayOnly)))
            {
                notice = "A janela ainda está recolhida. Use Retomar jogo no menu da bandeja.";
                UpdateStatus();
                return;
            }
            deadline = DateTime.UtcNow.AddSeconds(2);
            SetPhase(Phase.Restoring);
        }

        private void FocusGame()
        {
            if (!WindowIsCurrent()) return;
            CloseWallpaper();
            KeepGameFloating();
            if (WindowInterop.Restore(window, false)) form.Hide();
            else
            {
                notice = "O jogo está aberto. Selecione a janela do jogo na barra de tarefas.";
                UpdateStatus();
            }
        }

        private void OnShortcut()
        {
            if (phase == Phase.Recessed)
            {
                // A minimized window cannot be shown passively, so the shortcut may activate it.
                Restore(WindowInterop.IsMinimized(window));
                return;
            }
            if (phase == Phase.Playing && WindowIsCurrent())
            {
                if (WindowInterop.IsRecessed(window))
                {
                    SetPhase(Phase.Recessed);
                    Restore(WindowInterop.IsMinimized(window));
                }
                else RequestRecess();
                return;
            }
            if (game == null || (phase != Phase.Idle && phase != Phase.Launching && phase != Phase.Playing)) return;
            if (phase == Phase.Launching)
            {
                // Hiding a window that is still loading can break its renderer. Recess right after it settles.
                recessOnAttach = !recessOnAttach;
                UpdateStatus();
                return;
            }
            IntPtr found = WindowInterop.FindGameWindow(game);
            if (found == IntPtr.Zero) return;
            TrackWindow(found);
            SetPhase(Phase.Playing);
            layoutDirty = true;
            RequestRecess();
        }

        private void Tick()
        {
            if (phase == Phase.Launching)
            {
                IntPtr found = WindowInterop.FindGameWindow(game);
                if (found != IntPtr.Zero && found == candidate)
                {
                    // Resizing or restyling a window while the game builds its renderer can crash it
                    // (XNA titles such as Celeste reset the graphics device mid-load). Wait until it settles.
                    if (CandidateSettled(found) || DateTime.UtcNow >= deadline) Attach(found);
                }
                else if (DateTime.UtcNow >= deadline)
                {
                    string failure = reattaching ? "A janela do jogo foi fechada. Você pode iniciar outra sessão."
                        : "Não encontrei a janela do jogo. Finalize a abertura na Steam e tente novamente.";
                    Reset();
                    notice = failure;
                    UpdateStatus();
                }
                else if (found != candidate) TrackCandidate(found);
                return;
            }

            if (!WindowIsCurrent())
            {
                if (phase == Phase.Playing && !closeAfterRestore)
                {
                    RestoreGameOrder();
                    RestoreGameTaskbar();
                    ClearStage();
                    WindowInterop.RestoreWindowStyle(window);
                    layoutUntil = DateTime.MinValue;
                    reattaching = true;
                    candidate = IntPtr.Zero;
                    deadline = DateTime.UtcNow.AddSeconds(15);
                    SetPhase(Phase.Launching);
                    return;
                }
                Reset();
                if (closeAfterRestore) ExitApplication();
                return;
            }
            if (phase == Phase.Playing)
            {
                if (escapeSentForPause && WindowInterop.IsForeground(window)) escapeSentForPause = false;
                if (floatingRequested && !WindowInterop.IsTopmostWindow(window)) FloatGame(false);
                CheckLayout();
                if (layoutUntil == DateTime.MinValue) RefreshOverlay();
            }
            else if (phase == Phase.Recessing && WindowInterop.IsRecessed(window))
            {
                GameInput.ReleaseHeldKeys(window, releasedKeys);
                overlay.Hide();
                SetPhase(Phase.Recessed);
                if (closeAfterRestore) Restore();
            }
            else if (phase == Phase.Restoring && !WindowInterop.IsRecessed(window))
            {
                store.Delete(RecoveryFile);
                trayOnly = false;
                notice = null;
                GameInput.ReleaseHeldKeys(window, releasedKeys);
                releasedKeys = Array.Empty<Keys>();
                SetPhase(Phase.Playing);
                if (!closeAfterRestore)
                {
                    if (floatingRequested && !WindowInterop.IsTopmostWindow(window)) FloatGame(false);
                    ReapplyAfterRestore();
                    SyncGameTaskbar();
                }
                if (closeAfterRestore) ExitApplication();
            }
            else if (phase == Phase.Recessed && !WindowInterop.IsRecessed(window))
            {
                store.Delete(RecoveryFile);
                trayOnly = false;
                GameInput.ReleaseHeldKeys(window, releasedKeys);
                releasedKeys = Array.Empty<Keys>();
                SetPhase(Phase.Playing);
                ReapplyAfterRestore();
                SyncGameTaskbar();
            }
            else if (phase == Phase.Recessing && DateTime.UtcNow >= deadline)
            {
                // Queue the inverse after a slow hide so a late request cannot strand the game.
                if (trayOnly && !WindowInterop.RestoreWithoutActivation(window))
                {
                    closeAfterRestore = false;
                    notice = "A janela demorou a responder. Tente retomar pela bandeja.";
                    SetPhase(Phase.Recessed);
                    return;
                }
                store.Delete(RecoveryFile);
                trayOnly = false;
                notice = "O jogo demorou a responder ao recolhimento.";
                SetPhase(Phase.Playing);
                if (closeAfterRestore) ExitApplication();
            }
            else if (phase == Phase.Restoring && DateTime.UtcNow >= deadline)
            {
                closeAfterRestore = false;
                notice = "O jogo demorou a responder. Tente retomar novamente.";
                SetPhase(Phase.Recessed);
            }
            // A game can open a new sound stream while hidden, for example when headphones are plugged in.
            else if (phase == Phase.Recessed) MuteGame();
        }

        private void TrackCandidate(IntPtr found)
        {
            DateTime now = DateTime.UtcNow;
            candidate = found;
            candidateSeen = now;
            candidateStableSince = now;
            candidateBounds = found == IntPtr.Zero ? Rectangle.Empty : WindowInterop.WindowBounds(found);
            UpdateStatus();
        }

        private bool CandidateSettled(IntPtr found)
        {
            DateTime now = DateTime.UtcNow;
            Rectangle bounds = WindowInterop.WindowBounds(found);
            if (bounds != candidateBounds)
            {
                candidateBounds = bounds;
                candidateStableSince = now;
            }
            if (now - candidateStableSince < CandidateStableTime) return false;
            if (now - candidateSeen >= CandidateLoadTime) return true;

            // A game that has been running for a while is past its startup load.
            long started = StartTime(WindowInterop.GetProcessId(found));
            return started != 0 && now - new DateTime(started, DateTimeKind.Utc) >= RunningGameAge;
        }

        private void ReapplyAfterRestore()
        {
            // Profile or display changes made while the game was recessed still need their layout.
            if (!layoutDirty || !StartLayout()) RefreshOverlay();
        }

        private bool WindowIsCurrent()
        {
            return processId != 0 && WindowInterop.GetProcessId(window) == processId
                && WindowInterop.IsGameWindow(window, game);
        }

        private void Reset()
        {
            recessOnAttach = false;
            escapeSentForPause = false;
            releasedKeys = Array.Empty<Keys>();
            floatingRequested = false;
            RestoreGameOrder();
            RestoreGameTaskbar();
            ClearStage();
            stageTint = Color.Black;
            WindowInterop.RestoreWindowStyle(window);
            layoutUntil = DateTime.MinValue;
            layoutDirty = false;
            store.Delete(RecoveryFile);
            trayOnly = false;
            window = IntPtr.Zero;
            processId = 0;
            notice = null;
            SetPhase(Phase.Idle);
        }

        private void SetPhase(Phase next)
        {
            Phase previous = phase;
            phase = next;
            timer.Stop();
            // The sound comes back with the game, whichever way it came back or went away.
            if (next == Phase.Playing || next == Phase.Idle) UnmuteGame();
            if (next != Phase.Idle && next != Phase.PreparingRecess)
            {
                timer.Interval = next == Phase.Recessing || next == Phase.Restoring ? 15
                    : next == Phase.Launching ? 150 : 1000;
                timer.Start();
                if (previous == Phase.Idle) ActivateShortcut();
            }
            SyncCat();
            UpdateStatus();
        }

        // The overlay leaves with the game: recessing, hiding or restoring takes it away at once, from
        // the desktop too. Over a game it follows the window while the game plays; "Mostrar na tela"
        // keeps it where the player dragged it, with or without a game, and replaces the one in the game.
        private void SyncCat()
        {
            bool gameHidden = phase == Phase.PreparingRecess || phase == Phase.Recessing || phase == Phase.Recessed
                || phase == Phase.Restoring;
            cat.Configure(settings.CatStyle, settings.CatSize, KeyLayout.Normalize(settings.CatKeys), settings.CatOpacity, settings.CatLocked);
            if (settings.CatFloating && !gameHidden)
                cat.Float(settings.CatFloatPlaced ? new Point(settings.CatFloatX, settings.CatFloatY) : (Point?)null);
            else if (!settings.CatFloating && settings.CatEnabled && phase == Phase.Playing && window != IntPtr.Zero && processId != 0)
                cat.Follow(window, CatArea, () => overlay.VisibleWindow, settings.CatPlacement);
            else cat.Stop();
            if (stream != null) stream.SetArt(CurrentArt());
        }

        private void SetCatStyle(CatStyle style)
        {
            settings.CatStyle = style;
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private void SetCatSize(CatSize size)
        {
            settings.CatSize = size;
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private void SetFloating(bool floating)
        {
            settings.CatFloating = floating;
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private void SetLocked(bool locked)
        {
            settings.CatLocked = locked;
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private void SetOpacity(int opacity)
        {
            settings.CatOpacity = Math.Max(20, Math.Min(100, opacity));
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private void ChooseKeys()
        {
            using (var picker = new KeyPicker(settings.CatKeys, OverlayArt.For(settings.CatStyle).Keys))
            {
                // From the overlay menu the library window may be hidden in the tray: stand on its own then.
                bool alone = !form.Visible;
                if (alone)
                {
                    picker.StartPosition = FormStartPosition.CenterScreen;
                    picker.ShowInTaskbar = true;
                }
                if (picker.ShowDialog(alone ? null : form) != DialogResult.OK) return;
                settings.CatKeys = new List<int>(picker.Chosen);
            }
            Save();
            SyncCat();
            UpdatePreferences();
        }

        private OverlayArt CurrentArt()
        {
            return OverlayArt.For(settings.CatStyle, settings.CatKeys);
        }

        private void ToggleStream()
        {
            if (stream != null) stream.Close();
            else OpenStream();
        }

        // The overlay in a normal window on a solid colour, for OBS and other streaming programs.
        private void OpenStream()
        {
            if (stream != null)
            {
                stream.Activate();
                return;
            }
            stream = new StreamWindow(catInput, CurrentArt(), settings.StreamColor);
            var saved = new Rectangle(settings.StreamX, settings.StreamY, settings.StreamWidth, settings.StreamHeight);
            if (saved.Width >= 120 && saved.Height >= 80 && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(saved)))
            {
                stream.StartPosition = FormStartPosition.Manual;
                stream.Bounds = saved;
            }
            stream.ColorChanged += color => { settings.StreamColor = color; Save(); };
            stream.ResizeEnd += delegate { RememberStream(); };
            stream.FormClosed += delegate {
                // A closed window that was shown on its own disposes itself.
                RememberStream();
                stream = null;
                // Closing SecretSpot keeps it for the next start; closing the window itself does not.
                if (!exiting && !resourcesDisposed)
                {
                    settings.StreamWindow = false;
                    Save();
                    UpdatePreferences();
                }
            };
            stream.Show();
            settings.StreamWindow = true;
            Save();
            UpdatePreferences();
        }

        private void RememberStream()
        {
            if (stream == null || stream.WindowState != FormWindowState.Normal) return;
            Rectangle bounds = stream.Bounds;
            settings.StreamX = bounds.X;
            settings.StreamY = bounds.Y;
            settings.StreamWidth = bounds.Width;
            settings.StreamHeight = bounds.Height;
            saveTimer.Stop();
            saveTimer.Start();
        }

        private void SetStartWithWindows(bool enabled)
        {
            if (!Startup.SetEnabled(enabled))
            {
                notice = "O Windows não permitiu mudar a inicialização automática.";
                UpdateStatus();
            }
            UpdatePreferences();
        }

        // The right click menu of the overlay on the desktop.
        private ContextMenuStrip CreateCatMenu()
        {
            var menu = new ContextMenuStrip();
            var catLook = new ToolStripMenuItem("Gato", null, delegate { SetCatStyle(CatStyle.Cat); });
            var boardLook = new ToolStripMenuItem("Só teclas e mouse", null, delegate { SetCatStyle(CatStyle.Board); });
            var sizes = new ToolStripMenuItem("Tamanho");
            string[] names = { "Pequeno", "Médio", "Grande" };
            CatSize[] values = { CatSize.Small, CatSize.Medium, CatSize.Large };
            for (int index = 0; index < values.Length; index++)
            {
                CatSize value = values[index];
                sizes.DropDownItems.Add(new ToolStripMenuItem(names[index], null, delegate { SetCatSize(value); }) { Tag = value });
            }
            var opacity = new ToolStripMenuItem("Transparência");
            for (int index = 0; index < OpacityLevels.Length; index++)
            {
                int value = OpacityLevels[index];
                opacity.DropDownItems.Add(new ToolStripMenuItem(OpacityNames[index], null, delegate { SetOpacity(value); }) { Tag = value });
            }
            menu.Items.Add(catLook);
            menu.Items.Add(boardLook);
            menu.Items.Add(sizes);
            menu.Items.Add(opacity);
            menu.Items.Add("Escolher teclas…", null, delegate { ChooseKeys(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Travar posição (cliques passam)", null, delegate { SetLocked(true); });
            menu.Items.Add("Janela para OBS", null, delegate { OpenStream(); });
            menu.Items.Add("Abrir o SecretSpot", null, delegate { ShowLibrary(); });
            menu.Items.Add("Tirar da tela", null, delegate { SetFloating(false); });
            menu.Opening += delegate {
                catLook.Checked = settings.CatStyle == CatStyle.Cat;
                boardLook.Checked = settings.CatStyle == CatStyle.Board;
                CheckChoice(sizes, item => (CatSize)item.Tag == settings.CatSize);
                CheckChoice(opacity, item => (int)item.Tag == ClosestOpacity(settings.CatOpacity));
            };
            return menu;
        }

        internal static readonly int[] OpacityLevels = { 100, 85, 70, 50 };
        internal static readonly string[] OpacityNames = { "Nenhuma", "Pouca", "Média", "Muita" };

        internal static int ClosestOpacity(int opacity)
        {
            return OpacityLevels.OrderBy(level => Math.Abs(level - opacity)).First();
        }

        private static void CheckChoice(ToolStripMenuItem parent, Func<ToolStripMenuItem, bool> selected)
        {
            foreach (ToolStripItem item in parent.DropDownItems)
            {
                var choice = item as ToolStripMenuItem;
                if (choice != null) choice.Checked = selected(choice);
            }
        }

        // The picture of the game on screen: the client area, or the clipped frame for BattleBlock.
        private Rectangle CatArea()
        {
            if (KeepsOwnFrame() && !sceneGameBounds.IsEmpty && WindowInterop.HasClippedPlacement(window, sceneGameBounds))
                return sceneGameBounds;
            Rectangle bounds = WindowInterop.WindowBounds(window);
            Rectangle client = Rectangle.Intersect(bounds, WindowInterop.ClientBoundsOnScreen(window));
            return client.Width > 0 && client.Height > 0 ? client : bounds;
        }

        private void PreviewCat()
        {
            using (var preview = new CatPreview(catInput, CurrentArt()))
                preview.ShowDialog(form);
        }

        private void UpdateStatus()
        {
            string title = game == null ? "Sua biblioteca Steam" : game.Name;
            string status;
            string action = "Jogar";
            bool enabled = false;
            if (phase == Phase.Launching)
            {
                status = candidate == IntPtr.Zero ? "Aguardando a janela do jogo…"
                    : "O jogo está carregando. O perfil será aplicado em instantes…";
                if (recessOnAttach)
                    status += " " + ShortcutKeys.Describe(settings.RecessShortcut) + " recolhe o jogo assim que ele terminar de carregar.";
                action = "Cancelar espera";
                enabled = true;
            }
            else if (phase == Phase.PreparingRecess || phase == Phase.Recessing) status = "Recolhendo a janela…";
            else if (phase == Phase.Restoring) status = "Restaurando a janela…";
            else if (phase == Phase.Playing || phase == Phase.Recessed)
            {
                action = phase == Phase.Recessed ? "Retomar jogo" : "Mostrar jogo";
                status = phase == Phase.Playing ? "Jogo em execução" : "Janela recolhida";
                enabled = true;
            }
            else if (scanning) status = "Procurando jogos instalados…";
            else if (game == null) status = "Instale um jogo na Steam ou atualize a biblioteca para indicar sua pasta.";
            else
            {
                status = "O jogo será aberto pelo cliente Steam.";
                enabled = true;
            }
            if (!string.IsNullOrEmpty(notice)) status = notice;
            if (shortcut == Keys.None && !capturingShortcut)
                status += " " + ShortcutKeys.Describe(settings.RecessShortcut) + " está em uso por outro programa. "
                    + "Troque o atalho em Sessão ou use a bandeja.";
            form.SetSession(title, status, action, enabled, game != null
                && (phase == Phase.Playing && shortcut != Keys.None || phase == Phase.Idle && !scanning));
            recessItem.Enabled = phase == Phase.Playing;
            resumeItem.Enabled = phase == Phase.Recessed;
        }

        private void Test()
        {
            string key = ShortcutKeys.Describe(settings.RecessShortcut);
            string message = "Pressione " + key + " para recolher o jogo, mesmo com outro aplicativo em primeiro plano. "
                + "Pressione " + key + " novamente para mostrá-lo por cima das outras janelas sem tirar o foco do aplicativo aberto.";
            if (MessageBox.Show(form, message, "Testar atalho", MessageBoxButtons.OKCancel,
                MessageBoxIcon.Information) != DialogResult.OK) return;
            PrimaryAction();
        }

        private void SetPreset(WindowPreset preset)
        {
            if (game == null) return;
            settings.Profile(game.AppId).Preset = preset;
            Save();
            // The size list and its default depend on the preset, so refresh it from the profile.
            SyncProfile();
            StartLayout();
        }

        private void SetMonitor(string id)
        {
            CurrentProfile().MonitorId = id;
            if (game != null) Save();
            StartLayout();
        }

        private void SetCompactSize(string size)
        {
            CurrentProfile().CompactSize = size;
            if (game != null) Save();
            StartLayout();
        }

        private void SetScene(SceneTheme scene)
        {
            if (scene == SceneTheme.Custom && !File.Exists(settings.WallpaperPath) && !ChooseWallpaperImage())
            {
                SyncProfile();
                return;
            }
            CurrentProfile().Scene = scene;
            if (game != null) Save();
            SyncProfile();
            if (phase == Phase.Recessed)
                ClearStage();
            StartLayout();
        }

        private void SetBrightness(int brightness)
        {
            CurrentProfile().Brightness = Math.Max(0, Math.Min(100, brightness));
            if (game != null)
            {
                saveTimer.Stop();
                saveTimer.Start();
            }
            if (phase == Phase.Playing) RefreshOverlay();
        }

        private void SetGameTaskbarHidden(bool hidden)
        {
            if (game == null) return;
            CurrentProfile().HideGameTaskbar = hidden;
            Save();
            if (!hidden && phase != Phase.Recessed && phase != Phase.Recessing) RestoreGameTaskbar();
            else SyncGameTaskbar();
            UpdateStatus();
        }

        private void SetPause(GamePauseMode mode)
        {
            if (game == null) return;
            settings.Profile(game.AppId).PauseMode = mode;
            escapeSentForPause = false;
            Save();
            UpdateStatus();
        }

        private void SetMuteOnRecess(bool mute)
        {
            if (game == null) return;
            settings.Profile(game.AppId).MuteOnRecess = mute;
            Save();
            if (!mute) UnmuteGame();
            else if (phase == Phase.Recessing || phase == Phase.Recessed) MuteGame();
        }

        // Mutes the hidden game and writes the sessions down first, so a crash cannot leave it silent.
        private void MuteGame()
        {
            if (processId == 0 || !CurrentProfile().MuteOnRecess) return;
            if (audio.Mute(processId)) SaveAudioRecovery();
        }

        private void UnmuteGame()
        {
            if (!audio.Any) return;
            foreach (string session in audio.Restore())
                if (!audioLeftovers.Contains(session, StringComparer.OrdinalIgnoreCase)) audioLeftovers.Add(session);
            SaveAudioRecovery();
        }

        private void SaveAudioRecovery()
        {
            List<string> sessions = audio.Sessions.Union(audioLeftovers, StringComparer.OrdinalIgnoreCase).ToList();
            if (sessions.Count == 0) store.Delete(AudioRecoveryFile);
            else store.Write(AudioRecoveryFile, new AudioRecovery { Sessions = sessions });
            if (audioLeftovers.Count > 0) audioTimer.Start();
            else audioTimer.Stop();
        }

        // Gives back the sound an earlier run left muted. Windows keeps a program's mute between runs, so a
        // game that is not playing now is tried again until it is. Never while SecretSpot mutes a game itself.
        private void RecoverAudio()
        {
            if (audioLeftovers.Count == 0 || audio.Any) return;
            int before = audioLeftovers.Count;
            audioLeftovers = GameAudio.Unmute(audioLeftovers);
            if (audioLeftovers.Count != before) SaveAudioRecovery();
            else audioTimer.Enabled = audioLeftovers.Count > 0;
        }

        private void ActivateShortcut()
        {
            if (!capturingShortcut) RegisterShortcut(settings.RecessShortcut);
        }

        private bool RegisterShortcut(Keys keys)
        {
            if (shortcut != Keys.None || !form.IsHandleCreated) return false;
            if (!WindowInterop.RegisterShortcut(form.Handle, ShortcutId, ShortcutKeys.Modifiers(keys), ShortcutKeys.VirtualKey(keys)))
                return false;
            shortcut = keys;
            return true;
        }

        // While the player types the new combination the old one must reach the form as plain keys.
        private void BeginShortcutCapture()
        {
            capturingShortcut = true;
            ReleaseShortcut();
            UpdateStatus();
        }

        private void EndShortcutCapture(Keys chosen)
        {
            capturingShortcut = false;
            Keys previous = settings.RecessShortcut;
            if (chosen != Keys.None && chosen != previous)
            {
                if (notice != null && notice == shortcutNotice) notice = null;
                if (RegisterShortcut(chosen))
                {
                    settings.RecessShortcut = chosen;
                    Save();
                }
                else
                {
                    // Another program holds it: keep the one that works.
                    shortcutNotice = ShortcutKeys.Describe(chosen) + " já é usado por outro programa. O atalho continua "
                        + ShortcutKeys.Describe(previous) + ".";
                    notice = shortcutNotice;
                }
            }
            ActivateShortcut();
            form.SetShortcut(settings.RecessShortcut);
            UpdateStatus();
        }

        private void ReleaseShortcut()
        {
            if (shortcut != Keys.None && form.IsHandleCreated)
                WindowInterop.UnregisterShortcut(form.Handle, ShortcutId);
            shortcut = Keys.None;
        }

        private void ChooseWallpaper()
        {
            if (!ChooseWallpaperImage()) return;
            if (CurrentProfile().Scene == SceneTheme.Custom)
                StartLayout();
        }

        private bool ChooseWallpaperImage()
        {
            using (var dialog = new OpenFileDialog {
                Title = "Escolher papel de parede", Filter = "Imagens (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
            })
            {
                if (dialog.ShowDialog(form) != DialogResult.OK) return false;
                if (!TryLoadWallpaper(dialog.FileName))
                {
                    notice = "Essa imagem não pôde ser aberta. Escolha outro arquivo.";
                    UpdateStatus();
                    return false;
                }
                SceneArtwork previous;
                if (scenes.TryGetValue(SceneTheme.Custom, out previous))
                {
                    if (stageArtwork == previous) ClearStage();
                    scenes.Remove(SceneTheme.Custom);
                    previous.Dispose();
                }
                settings.WallpaperPath = dialog.FileName;
                Save();
                UpdatePreferences();
                return true;
            }
        }

        private void LoadWallpaper()
        {
            if (!TryLoadWallpaper(settings.WallpaperPath))
            {
                settings.WallpaperPath = null;
                span.Load(null);
            }
        }

        private bool TryLoadWallpaper(string path)
        {
            try { span.Load(path); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            catch (OutOfMemoryException) { return false; }
            catch (ExternalException) { return false; }
        }

        private void UpdatePreferences()
        {
            form.SetPreferences(settings.WallpaperPath, settings.WallpaperDisplays);
            form.SetCatOptions(settings.CatEnabled, settings.CatPlacement, settings.CatStyle, settings.CatSize, settings.CatFloating);
            int[] keys = KeyLayout.Normalize(settings.CatKeys);
            form.SetOverlayOptions(ClosestOpacity(settings.CatOpacity), settings.CatLocked, keys.Length, stream != null);
            form.SetShortcut(settings.RecessShortcut);
            bool startup = Startup.IsEnabled();
            form.SetStartWithWindows(startup);
            floatItem.Checked = settings.CatFloating;
            lockItem.Checked = settings.CatLocked;
            streamItem.Checked = stream != null;
            startupItem.Checked = startup;
        }

        private void OpenWallpaper(Screen anchor)
        {
            coverScreen = anchor;
            covering = true;
            showingScenePreview = false;
            if (span.Show(coverScreen, settings.WallpaperDisplays, ShowLibrary)) form.Hide();
            else form.ShowCover();
        }

        private void PreviewScene()
        {
            GameProfile profile = CurrentProfile();
            Screen target = TargetDisplay(profile);
            if (target == null || profile.Scene == SceneTheme.None) return;
            SceneArtwork scene = GetScene(profile.Scene);
            Rectangle opening = SceneArtwork.Project(scene.Aperture, scene.Background.Size, target.Bounds);
            coverScreen = target;
            covering = true;
            showingScenePreview = true;
            span.PreviewScene(target, scene, FrameGame(opening, profile), profile.Brightness, ShowLibrary);
            form.Hide();
        }

        private void CloseWallpaper()
        {
            if (!covering) return;
            covering = false;
            showingScenePreview = false;
            if (span.IsVisible) span.Dismiss();
            else form.DismissCover();
        }

        private void ShowLibrary()
        {
            CloseWallpaper();
            form.Show();
            ActivateShortcut();
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            form.Activate();
        }

        private void DisplaysChanged(object sender, EventArgs e)
        {
            if (!form.IsHandleCreated || form.IsDisposed) return;
            try
            {
                form.BeginInvoke((Action)delegate {
                    SyncProfile();
                    if (phase == Phase.Playing) StartLayout();
                    else if (phase == Phase.Recessed)
                    {
                        ClearStage();
                        layoutDirty = true;
                    }
                    if (covering)
                    {
                        bool wasScenePreview = showingScenePreview;
                        CloseWallpaper();
                        if (wasScenePreview) PreviewScene();
                        else OpenWallpaper(coverScreen);
                    }
                });
            }
            catch (InvalidOperationException) { }
        }

        private void RecoverWindow()
        {
            WindowRecovery recovery = store.Read<WindowRecovery>(RecoveryFile);
            if (recovery == null) return;
            IntPtr handle = new IntPtr(recovery.Handle);
            SteamGame recovered = RecoveredGame(recovery);
            if (WindowInterop.GetProcessId(handle) == recovery.ProcessId && recovery.StartedUtc != 0
                && StartTime(recovery.ProcessId) == recovery.StartedUtc && WindowInterop.IsGameWindow(handle, recovered))
            {
                game = recovered;
                TrackWindow(handle);
                trayOnly = true;
                SetPhase(Phase.Recessed);
                Restore(requestFloating: false);
                return;
            }
            store.Delete(RecoveryFile);
        }

        private void KeepGameFloating()
        {
            floatingRequested = true;
            FloatGame(false);
        }

        private bool FloatGame(bool reveal)
        {
            if (!WindowIsCurrent()) return false;
            if (floatedWindow != window)
            {
                if (floatedWindow != IntPtr.Zero) RestoreGameOrder();
                if (floatedWindow != IntPtr.Zero) return false;
                if (!WindowInterop.IsTopmostWindow(window))
                {
                    if (processStarted == 0 || !store.Write(FloatingRecoveryFile, SnapshotWindow())) return false;
                    floatedWindow = window;
                }
            }
            return reveal ? WindowInterop.RestoreFloatingWithoutActivation(window) : WindowInterop.FloatWithoutActivation(window);
        }

        private void RestoreGameOrder()
        {
            WindowRecovery recovery = store.Read<WindowRecovery>(FloatingRecoveryFile);
            if (recovery != null)
            {
                IntPtr handle = new IntPtr(recovery.Handle);
                SteamGame recovered = RecoveredGame(recovery);
                bool current = WindowInterop.GetProcessId(handle) == recovery.ProcessId && recovery.StartedUtc != 0 &&
                    StartTime(recovery.ProcessId) == recovery.StartedUtc && WindowInterop.IsGameWindow(handle, recovered);
                if (current && !WindowInterop.ClearFloatingWithoutActivation(handle))
                {
                    floatedWindow = handle;
                    return;
                }
                store.Delete(FloatingRecoveryFile);
            }
            floatedWindow = IntPtr.Zero;
        }

        private SteamGame RecoveredGame(WindowRecovery recovery)
        {
            CustomGame custom = settings.CustomGames.Find(item => item.Id == recovery.AppId);
            return custom != null ? custom.ToGame() : recovery.ToGame();
        }

        private WindowRecovery SnapshotWindow()
        {
            return new WindowRecovery {
                Handle = window.ToInt64(), AppId = game.AppId, InstallDirectory = game.InstallDirectory, ProcessName = game.ProcessName, TitleFilter = game.TitleFilter,
                ProcessId = processId, StartedUtc = processStarted
            };
        }

        private void SyncGameTaskbar(bool refresh = false)
        {
            if (phase != Phase.Playing || !WindowIsCurrent()) return;
            if (!CurrentProfile().HideGameTaskbar)
            {
                RestoreGameTaskbar();
                return;
            }
            if (hiddenTaskbarWindow == window)
            {
                if (refresh) taskbar.SetVisible(window, false);
                return;
            }

            RestoreGameTaskbar();
            if (hiddenTaskbarWindow != IntPtr.Zero || processStarted == 0) return;
            if (!store.Write(TaskbarRecoveryFile, SnapshotWindow())) return;

            if (taskbar.SetVisible(window, false)) hiddenTaskbarWindow = window;
            else
            {
                store.Delete(TaskbarRecoveryFile);
                notice = "O Windows manteve o botão do jogo na barra de tarefas.";
                UpdateStatus();
            }
        }

        private void RecoverTaskbar()
        {
            WindowRecovery recovery = store.Read<WindowRecovery>(TaskbarRecoveryFile);
            if (recovery == null) return;
            IntPtr handle = new IntPtr(recovery.Handle);
            SteamGame recovered = RecoveredGame(recovery);
            bool current = WindowInterop.GetProcessId(handle) == recovery.ProcessId && recovery.StartedUtc != 0 &&
                StartTime(recovery.ProcessId) == recovery.StartedUtc && WindowInterop.IsGameWindow(handle, recovered);
            if (current && !taskbar.SetVisible(handle, true)) hiddenTaskbarWindow = handle;
            else
            {
                store.Delete(TaskbarRecoveryFile);
                hiddenTaskbarWindow = IntPtr.Zero;
            }
        }

        private void RestoreGameTaskbar()
        {
            if (hiddenTaskbarWindow != IntPtr.Zero) RecoverTaskbar();
        }

        private static long StartTime(uint id)
        {
            if (id == 0) return 0;
            try { using (Process process = Process.GetProcessById((int)id)) return process.StartTime.ToUniversalTime().Ticks; }
            catch (Win32Exception) { return 0; }
            catch (InvalidOperationException) { return 0; }
            catch (ArgumentException) { return 0; }
        }

        private void Save()
        {
            if (saveTimer != null) saveTimer.Stop();
            if (!store.Write(SettingsFile, settings))
                notice = "As preferências valem para esta sessão. O Windows não permitiu salvá-las.";
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (exiting) return;
            if (e.CloseReason == CloseReason.WindowsShutDown)
            {
                if (trayOnly && WindowIsCurrent()) WindowInterop.RestoreWithoutActivation(window);
                UnmuteGame();
                RestoreGameOrder();
                RestoreGameTaskbar();
                WindowInterop.RestoreWindowStyle(window);
                return;
            }
            e.Cancel = true;
            CloseWallpaper();
            form.Hide();
            if (trayHintShown || e.CloseReason != CloseReason.UserClosing) return;
            trayHintShown = true;
            tray.ShowBalloonTip(4000, "SecretSpot continua aberto",
                (shortcut == Keys.None ? "" : ShortcutKeys.Describe(shortcut) + " segue ativo. ")
                + "Use o ícone da bandeja para abrir a biblioteca ou sair.", ToolTipIcon.Info);
        }

        private void ExitApplication()
        {
            if (phase == Phase.PreparingRecess || phase == Phase.Recessing || phase == Phase.Restoring ||
                phase == Phase.Recessed && WindowIsCurrent())
            {
                closeAfterRestore = true;
                if (phase == Phase.Recessed) Restore();
                return;
            }
            exiting = true;
            if (saveTimer.Enabled) Save();
            RestoreGameOrder();
            RestoreGameTaskbar();
            WindowInterop.RestoreWindowStyle(window);
            form.Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !resourcesDisposed)
            {
                resourcesDisposed = true;
                SystemEvents.DisplaySettingsChanged -= DisplaysChanged;
                ReleaseShortcut();
                UnmuteGame();
                timer.Dispose();
                saveTimer.Dispose();
                audioTimer.Dispose();
                tray.Visible = false;
                tray.ContextMenuStrip.Dispose();
                catMenu.Dispose();
                if (stream != null) stream.Dispose();
                tray.Dispose();
                span.Dispose();
                cat.Dispose();
                catInput.Dispose();
                overlay.Dispose();
                taskbar.Dispose();
                if (ambientScene != null) ambientScene.Dispose();
                foreach (SceneArtwork scene in scenes.Values) scene.Dispose();
                icon.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Icon DrawIcon()
        {
            using (var bitmap = new Bitmap(32, 32))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var amber = new Pen(Color.FromArgb(247, 196, 119), 2.6f))
            using (var dark = new SolidBrush(Color.FromArgb(29, 25, 43)))
            using (var light = new SolidBrush(amber.Color))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillEllipse(dark, 1, 1, 30, 30);
                graphics.DrawEllipse(amber, 4, 4, 24, 24);
                graphics.FillEllipse(light, 12, 12, 8, 8);
                IntPtr handle = bitmap.GetHicon();
                try { return (Icon)Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
