using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SecretSpot
{
    internal sealed class MainForm : Form
    {
        private static readonly Color Background = Color.FromArgb(29, 25, 43);
        private static readonly Color Surface = Color.FromArgb(40, 34, 57);
        private static readonly Color Raised = Color.FromArgb(55, 45, 72);
        private static readonly Color Line = Color.FromArgb(76, 64, 89);
        private static readonly Color TextLight = Color.FromArgb(250, 244, 239);
        private static readonly Color TextMuted = Color.FromArgb(200, 187, 212);
        private static readonly Color Amber = Color.FromArgb(247, 196, 119);
        private static readonly SizeChoice[] CompactSizes = {
            new SizeChoice("Fit", null), new SizeChoice("1600x900", "16:9"), new SizeChoice("1280x720", "16:9"),
            new SizeChoice("960x540", "16:9"), new SizeChoice("800x450", "16:9"), new SizeChoice("640x360", "16:9"),
            new SizeChoice("480x270", "16:9"),
            new SizeChoice("800x600", "4:3"), new SizeChoice("640x480", "4:3")
        };
        private static readonly WindowPreset[] Presets = { WindowPreset.Original, WindowPreset.Compact,
            WindowPreset.WorkArea, WindowPreset.Scene };
        private static readonly GamePauseMode[] PauseModes = { GamePauseMode.Escape, GamePauseMode.FocusLoss, GamePauseMode.None };
        private static readonly CatPlacement[] CatPlacements = { CatPlacement.BottomRight, CatPlacement.BottomLeft,
            CatPlacement.TopRight, CatPlacement.TopLeft, CatPlacement.BesideRight, CatPlacement.BesideLeft };
        private static readonly CatSize[] CatSizes = { CatSize.Small, CatSize.Medium, CatSize.Large };
        private static readonly CatStyle[] CatStyles = { CatStyle.Cat, CatStyle.Board };
        private static readonly int[] CatOpacities = { 100, 85, 70, 50 };
        private static readonly SceneTheme[] Scenes = { SceneTheme.BlueLake, SceneTheme.GreenValley, SceneTheme.Motion,
            SceneTheme.Custom, SceneTheme.None, SceneTheme.Window, SceneTheme.Bedroom, SceneTheme.Forest, SceneTheme.Retro };

        private readonly TableLayoutPanel libraryView;
        private readonly WallpaperPanel hero;
        private readonly WallpaperPanel cover;
        private readonly ListBox games;
        private readonly Label gameTitle;
        private readonly Label statusText;
        private readonly Button primary;
        private readonly Button test;
        private readonly ComboBox preset;
        private readonly ComboBox monitor;
        private readonly ComboBox compactSize;
        private readonly ComboBox pauseMode;
        private readonly CheckBox hideGameTaskbar;
        private readonly CheckBox muteGame;
        private readonly ComboBox wallpaperDisplays;
        private readonly ComboBox sceneTheme;
        private readonly TrackBar brightness;
        private readonly Label brightnessValue;
        private readonly Label sceneHint;
        private readonly Button sceneImage;
        private readonly Button scenePreview;
        private readonly Button backFromCover;
        private readonly ShortcutBox shortcutBox;
        private readonly CheckBox showCat;
        private readonly ComboBox catPlacement;
        private readonly ComboBox catStyle;
        private readonly ComboBox catSize;
        private readonly Button catFloat;
        private readonly Button catKeys;
        private readonly ComboBox catOpacity;
        private readonly CheckBox catLocked;
        private readonly Button streamButton;
        private readonly CheckBox startWithWindows;
        private string shortcutName = ShortcutKeys.Describe(Settings.DefaultShortcut);
        private Image artwork;
        private string artworkPath;
        private string configuredCompactSize;
        private bool applyingSettings;
        private bool showingCover;

        public event Action<uint> GameSelected = delegate { };
        public event Action RefreshRequested = delegate { };
        public event Action SteamFolderRequested = delegate { };
        public event Action AddGameRequested = delegate { };
        public event Action<uint> EditGameRequested = delegate { };
        public event Action<uint> RemoveGameRequested = delegate { };
        public event Action PrimaryActionRequested = delegate { };
        public event Action WallpaperRequested = delegate { };
        public event Action PreviewWallpaperRequested = delegate { };
        public event Action<WindowPreset> PresetChanged = delegate { };
        public event Action<string> MonitorChanged = delegate { };
        public event Action<string> CompactSizeChanged = delegate { };
        public event Action<GamePauseMode> PauseModeChanged = delegate { };
        public event Action<int> WallpaperDisplaysChanged = delegate { };
        public event Action<SceneTheme> SceneChanged = delegate { };
        public event Action<int> BrightnessChanged = delegate { };
        public event Action SceneImageRequested = delegate { };
        public event Action PreviewSceneRequested = delegate { };
        public event Action CoverDismissed = delegate { };
        public event Action<bool> GameTaskbarVisibilityChanged = delegate { };
        public event Action<bool> MuteOnRecessChanged = delegate { };
        public event Action<int> CatOpacityChanged = delegate { };
        public event Action<bool> CatLockedChanged = delegate { };
        public event Action CatKeysRequested = delegate { };
        public event Action StreamWindowToggled = delegate { };
        public event Action<bool> StartWithWindowsChanged = delegate { };
        public event Action TestRequested = delegate { };
        public event Action<int> ShortcutPressed = delegate { };
        public event Action ShortcutCaptureStarted = delegate { };
        // The combination the player chose, or Keys.None when the choice was cancelled.
        public event Action<Keys> ShortcutCaptureEnded = delegate { };
        public event Action<bool> CatEnabledChanged = delegate { };
        public event Action<CatPlacement> CatPlacementChanged = delegate { };
        public event Action<CatStyle> CatStyleChanged = delegate { };
        public event Action<CatSize> CatSizeChanged = delegate { };
        public event Action CatFloatToggled = delegate { };
        public event Action CatPreviewRequested = delegate { };

        public MainForm()
        {
            SuspendLayout();
            Text = "SecretSpot";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1056, 668);
            MinimumSize = new Size(800, 568);
            BackColor = Background;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            DoubleBuffered = true;

            libraryView = new TableLayoutPanel();
            libraryView.Dock = DockStyle.Fill;
            libraryView.Padding = new Padding(22, 0, 22, 22);
            libraryView.ColumnCount = 2;
            libraryView.RowCount = 2;
            libraryView.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            libraryView.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            libraryView.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            libraryView.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(libraryView);

            Panel header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            header.Controls.Add(new BrandMark { Location = new Point(0, 21), Size = new Size(34, 34) });
            Label brand = CreateLabel("SecretSpot", 22F, TextLight, FontStyle.Bold);
            brand.Location = new Point(45, 17);
            brand.Size = new Size(250, 39);
            header.Controls.Add(brand);
            libraryView.Controls.Add(header, 0, 0);
            libraryView.SetColumnSpan(header, 2);

            TableLayoutPanel library = CreateLibraryPanel();
            games = new ListBox();
            games.AccessibleName = "Jogos instalados da Steam";
            games.BackColor = Surface;
            games.ForeColor = TextLight;
            games.BorderStyle = BorderStyle.None;
            games.Dock = DockStyle.Fill;
            games.DrawMode = DrawMode.OwnerDrawFixed;
            games.IntegralHeight = false;
            games.ItemHeight = 38;
            games.Margin = Padding.Empty;
            games.DisplayMember = "Name";
            games.DrawItem += DrawGame;
            games.SelectedIndexChanged += OnGameSelected;
            games.ContextMenuStrip = CreateGameMenu();
            games.MouseDown += (sender, e) => {
                if (e.Button != MouseButtons.Right) return;
                int index = games.IndexFromPoint(e.Location);
                if (index >= 0 && index != games.SelectedIndex) games.SelectedIndex = index;
            };
            games.DoubleClick += delegate {
                SteamGame game = games.SelectedItem as SteamGame;
                if (game != null && game.IsCustom) EditGameRequested(game.AppId);
            };
            library.Controls.Add(games, 0, 2);
            library.SetColumnSpan(games, 2);
            libraryView.Controls.Add(library, 0, 1);

            TableLayoutPanel details = new TableLayoutPanel();
            details.Dock = DockStyle.Fill;
            details.Margin = Padding.Empty;
            details.ColumnCount = 1;
            details.RowCount = 2;
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            details.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 280F));
            libraryView.Controls.Add(details, 1, 1);

            hero = new WallpaperPanel(true);
            hero.Dock = DockStyle.Fill;
            hero.Margin = new Padding(0, 0, 0, 14);
            details.Controls.Add(hero, 0, 0);
            gameTitle = CreateLabel("Prepare sua sessão", 25F, TextLight, FontStyle.Regular, "Georgia");
            gameTitle.AutoEllipsis = true;
            gameTitle.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            statusText = CreateLabel("Selecione um jogo instalado.", 10F, TextMuted);
            statusText.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            statusText.AutoEllipsis = true;
            statusText.TextAlign = ContentAlignment.TopLeft;
            primary = CreateButton("Jogar", true);
            primary.Enabled = false;
            primary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            primary.Click += delegate { PrimaryActionRequested(); };
            test = CreateButton("Testar atalho", false);
            test.Enabled = false;
            test.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            test.Click += delegate { TestRequested(); };
            hero.Controls.Add(gameTitle);
            hero.Controls.Add(statusText);
            hero.Controls.Add(primary);
            hero.Controls.Add(test);
            hero.Resize += delegate { PositionHeroContent(); };
            PositionHeroContent();

            TableLayoutPanel settings = CreateSettingsPanel();
            preset = CreateChoice("Janela original", "Compacta", "Maximizada", "Compacta no wallpaper");
            preset.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && preset.SelectedIndex >= 0)
                {
                    UpdateProfileAvailability();
                    PresetChanged(Presets[preset.SelectedIndex]);
                }
            };
            PlaceSetting(settings, "Janela do jogo", preset, 0, 0, 1);

            monitor = CreateChoice();
            monitor.SelectedIndexChanged += delegate
            {
                DisplayOption option = monitor.SelectedItem as DisplayOption;
                if (!applyingSettings && option != null)
                    MonitorChanged(option.Id);
            };
            PlaceSetting(settings, "Monitor do jogo", monitor, 1, 0, 1);

            compactSize = CreateChoice();
            compactSize.SelectedIndexChanged += delegate
            {
                SizeChoice choice = compactSize.SelectedItem as SizeChoice;
                if (!applyingSettings && choice != null)
                {
                    configuredCompactSize = choice.Id;
                    CompactSizeChanged(choice.Id);
                }
            };
            PlaceSetting(settings, "Tamanho da tela", compactSize, 2, 0, 1);

            shortcutBox = new ShortcutBox();
            shortcutBox.CaptureStarted += delegate { ShortcutCaptureStarted(); };
            shortcutBox.CaptureEnded += chosen => ShortcutCaptureEnded(chosen);
            PlaceSetting(settings, "Atalho para recolher e retomar", shortcutBox, 0, 3, 1);

            pauseMode = CreateChoice("Enviar Esc", "Pausa do jogo ao perder foco", "Sem pausa automática");
            pauseMode.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && pauseMode.SelectedIndex >= 0)
                    PauseModeChanged(PauseModes[pauseMode.SelectedIndex]);
            };
            PlaceSetting(settings, "Pausa ao recolher", pauseMode, 1, 3, 2);
            hideGameTaskbar = CreateCheckBox("Ocultar o jogo na barra de tarefas",
                delegate(bool value) { GameTaskbarVisibilityChanged(value); });
            hideGameTaskbar.AccessibleDescription = "Oculta o botão na barra mesmo durante a partida.";
            settings.Controls.Add(hideGameTaskbar, 0, 2);
            muteGame = CreateCheckBox("Silenciar o jogo ao recolher",
                delegate(bool value) { MuteOnRecessChanged(value); });
            muteGame.AccessibleDescription = "Corta o som do jogo enquanto ele está recolhido e devolve o volume ao retomar.";
            muteGame.Margin = new Padding(12, 0, 0, 0);
            settings.Controls.Add(muteGame, 1, 2);
            settings.SetColumnSpan(muteGame, 2);
            FlowLayoutPanel wallpaperActions = new FlowLayoutPanel();
            wallpaperActions.Dock = DockStyle.Fill;
            wallpaperActions.Margin = new Padding(12, 5, 0, 0);
            wallpaperActions.WrapContents = false;
            Button wallpaperButton = CreateButton("Trocar wallpaper", false);
            wallpaperButton.Size = new Size(122, 34);
            wallpaperButton.Margin = new Padding(0, 0, 6, 0);
            wallpaperButton.Click += delegate { WallpaperRequested(); };
            wallpaperActions.Controls.Add(wallpaperButton);
            Button preview = CreateButton("Prévia", false);
            preview.AccessibleName = "Prévia do wallpaper";
            preview.Size = new Size(65, 34);
            preview.Margin = Padding.Empty;
            preview.Click += delegate { PreviewWallpaperRequested(); };
            wallpaperActions.Controls.Add(preview);
            settings.Controls.Add(wallpaperActions, 1, 6);
            settings.SetColumnSpan(wallpaperActions, 2);
            wallpaperDisplays = CreateChoice("Uma tela", "Duas telas", "Três telas");
            wallpaperDisplays.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && wallpaperDisplays.SelectedIndex >= 0)
                    WallpaperDisplaysChanged(wallpaperDisplays.SelectedIndex + 1);
            };
            PlaceSetting(settings, "Monitores da prévia", wallpaperDisplays, 0, 5, 1);
            startWithWindows = CreateCheckBox("Iniciar com o Windows, na bandeja",
                delegate(bool value) { StartWithWindowsChanged(value); });
            startWithWindows.AccessibleDescription = "Abre o SecretSpot minimizado na bandeja ao ligar o PC, com o atalho e o gato na tela já ativos.";
            startWithWindows.Margin = new Padding(12, 0, 0, 0);
            settings.Controls.Add(startWithWindows, 1, 5);
            settings.SetColumnSpan(startWithWindows, 2);

            TableLayoutPanel scenes = CreateScenePanel();
            sceneTheme = CreateChoice("Lago azul", "Vale verde", "Escuro em movimento", "Minha imagem", "Sem wallpaper",
                "Janela", "Quarto", "Floresta", "TV retrô · 4:3");
            sceneTheme.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && sceneTheme.SelectedIndex >= 0)
                {
                    SceneTheme selected = Scenes[sceneTheme.SelectedIndex];
                    UpdateSceneHint(selected);
                    SceneChanged(selected);
                }
            };
            PlaceSetting(scenes, "Tema do wallpaper", sceneTheme, 0, 0, 1);
            sceneImage = CreateButton("Escolher imagem…", false);
            sceneImage.AccessibleName = "Escolher imagem do wallpaper do jogo";
            sceneImage.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            sceneImage.Size = new Size(148, 30);
            sceneImage.Margin = new Padding(12, 2, 0, 0);
            sceneImage.Visible = false;
            sceneImage.Click += delegate { SceneImageRequested(); };
            scenes.Controls.Add(sceneImage, 1, 1);

            Label brightnessLabel = CreateLabel("Brilho da área do jogo", 9F, TextMuted);
            brightnessLabel.Dock = DockStyle.Fill;
            brightnessLabel.Margin = new Padding(0, 10, 0, 0);
            scenes.Controls.Add(brightnessLabel, 0, 2);
            brightnessValue = CreateLabel("100%", 9F, TextLight, FontStyle.Bold);
            brightnessValue.Dock = DockStyle.Fill;
            brightnessValue.TextAlign = ContentAlignment.MiddleRight;
            brightnessValue.Margin = new Padding(0, 10, 0, 0);
            scenes.Controls.Add(brightnessValue, 1, 2);
            brightness = new TrackBar();
            brightness.AccessibleName = brightnessLabel.Text;
            brightness.AccessibleDescription = "Ajuste entre 0 e 100 por cento com as setas.";
            brightness.Minimum = 0;
            brightness.Maximum = 100;
            brightness.SmallChange = 1;
            brightness.LargeChange = 10;
            brightness.Value = 100;
            brightness.TickStyle = TickStyle.None;
            brightness.AutoSize = false;
            brightness.BackColor = Surface;
            brightness.Dock = DockStyle.Fill;
            brightness.Margin = new Padding(0, 2, 0, 4);
            brightness.ValueChanged += delegate
            {
                brightnessValue.Text = brightness.Value + "%";
                if (!applyingSettings)
                    BrightnessChanged(brightness.Value);
            };
            scenes.Controls.Add(brightness, 0, 3);
            scenes.SetColumnSpan(brightness, 2);
            scenePreview = CreateButton("Prévia do tema", false);
            scenePreview.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            scenePreview.Size = new Size(148, 34);
            scenePreview.Margin = new Padding(0, 3, 0, 3);
            scenePreview.Click += delegate { PreviewSceneRequested(); };
            scenes.Controls.Add(scenePreview, 0, 4);
            sceneHint = CreateLabel(SceneHintText(true), 9F, TextMuted);
            sceneHint.Dock = DockStyle.Fill;
            sceneHint.Margin = new Padding(12, 3, 0, 3);
            scenes.Controls.Add(sceneHint, 1, 4);

            TableLayoutPanel cat = CreateCatPanel();
            showCat = CreateCheckBox("Mostrar no canto do jogo durante a partida",
                delegate(bool value) { CatEnabledChanged(value); });
            showCat.AccessibleDescription = "O gato, ou as teclas e o mouse, tocam junto com você e somem junto com o jogo ao recolher.";
            cat.Controls.Add(showCat, 0, 0);
            cat.SetColumnSpan(showCat, 3);
            catPlacement = CreateChoice("Dentro · canto inferior direito", "Dentro · canto inferior esquerdo",
                "Dentro · canto superior direito", "Dentro · canto superior esquerdo",
                "Ao lado do jogo · direita", "Ao lado do jogo · esquerda");
            catPlacement.AccessibleDescription = "Ao lado do jogo usa o espaço livre do monitor e volta para dentro quando não cabe.";
            catPlacement.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && catPlacement.SelectedIndex >= 0)
                    CatPlacementChanged(CatPlacements[catPlacement.SelectedIndex]);
            };
            PlaceSetting(cat, "Posição no jogo", catPlacement, 0, 1, 1);
            catStyle = CreateChoice("Gato", "Só teclas e mouse");
            catStyle.AccessibleDescription = "O gato tocando teclado e mouse, ou um quadro mais simples só com as teclas e o mouse.";
            catStyle.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && catStyle.SelectedIndex >= 0)
                    CatStyleChanged(CatStyles[catStyle.SelectedIndex]);
            };
            PlaceSetting(cat, "Estilo", catStyle, 1, 1, 1);
            catSize = CreateChoice("Pequeno", "Médio", "Grande");
            catSize.AccessibleDescription = "O tamanho acompanha o tamanho da janela do jogo ou do monitor.";
            catSize.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && catSize.SelectedIndex >= 0)
                    CatSizeChanged(CatSizes[catSize.SelectedIndex]);
            };
            PlaceSetting(cat, "Tamanho", catSize, 2, 1, 1);
            catKeys = CreateButton("Padrão · escolher…", false);
            catKeys.AccessibleDescription = "Escolha as teclas que aparecem, para jogos que usam outras teclas.";
            catKeys.Click += delegate { CatKeysRequested(); };
            PlaceSetting(cat, "Teclas mostradas", catKeys, 0, 3, 1);
            catOpacity = CreateChoice("Nenhuma", "Pouca", "Média", "Muita");
            catOpacity.AccessibleDescription = "Deixa o quadro mais transparente no jogo e na tela.";
            catOpacity.SelectedIndexChanged += delegate
            {
                if (!applyingSettings && catOpacity.SelectedIndex >= 0)
                    CatOpacityChanged(CatOpacities[catOpacity.SelectedIndex]);
            };
            PlaceSetting(cat, "Transparência", catOpacity, 1, 3, 1);
            catLocked = CreateCheckBox("Travar posição", delegate(bool value) { CatLockedChanged(value); });
            catLocked.AccessibleDescription = "Na tela, os cliques passam através do quadro e ele não pode ser arrastado.";
            Label lockLabel = CreateLabel("Na tela", 9F, TextMuted);
            lockLabel.Dock = DockStyle.Fill;
            lockLabel.Margin = new Padding(12, 0, 0, 1);
            catLocked.Margin = new Padding(12, 2, 0, 0);
            cat.Controls.Add(lockLabel, 2, 3);
            cat.Controls.Add(catLocked, 2, 4);
            FlowLayoutPanel catActions = new FlowLayoutPanel();
            catActions.Dock = DockStyle.Fill;
            catActions.Margin = new Padding(0, 9, 0, 0);
            catActions.WrapContents = false;
            catFloat = CreateButton("Mostrar na tela", false);
            catFloat.AccessibleDescription = "Deixa o quadro por cima de tudo, mesmo sem jogo. Arraste para onde quiser.";
            catFloat.Size = new Size(138, 34);
            catFloat.Margin = new Padding(0, 0, 6, 0);
            catFloat.Click += delegate { CatFloatToggled(); };
            catActions.Controls.Add(catFloat);
            Button catPreview = CreateButton("Prévia", false);
            catPreview.AccessibleName = "Prévia do gato ou das teclas";
            catPreview.AccessibleDescription = "Abre uma janela para testar com o teclado e o mouse.";
            catPreview.Size = new Size(78, 34);
            catPreview.Margin = new Padding(0, 0, 6, 0);
            catPreview.Click += delegate { CatPreviewRequested(); };
            streamButton = CreateButton("Janela para OBS", false);
            streamButton.AccessibleDescription = "Abre uma janela com fundo verde para capturar no OBS com o filtro Chroma Key.";
            streamButton.Size = new Size(138, 34);
            streamButton.Margin = new Padding(0, 0, 6, 0);
            streamButton.Click += delegate { StreamWindowToggled(); };
            catActions.Controls.Add(streamButton);
            catActions.Controls.Add(catPreview);
            cat.Controls.Add(catActions, 0, 5);
            cat.SetColumnSpan(catActions, 3);
            Label catHint = CreateLabel("Na tela fica por cima de tudo, mesmo sem jogo: arraste e use o botão direito. Travado, os cliques "
                + "passam através. No OBS, capture a janela e aplique o filtro Chroma Key.", 9F, TextMuted);
            catHint.Dock = DockStyle.Fill;
            catHint.TextAlign = ContentAlignment.TopLeft;
            catHint.Margin = new Padding(0, 4, 0, 0);
            cat.Controls.Add(catHint, 0, 6);
            cat.SetColumnSpan(catHint, 3);
            details.Controls.Add(CreateSettingsView(settings, scenes, cat), 0, 1);

            cover = new WallpaperPanel(false);
            cover.Dock = DockStyle.Fill;
            cover.Visible = false;
            backFromCover = CreateButton("Voltar à biblioteca", false);
            backFromCover.Location = new Point(22, 22);
            backFromCover.Size = new Size(158, 36);
            backFromCover.Click += delegate { CoverDismissed(); };
            cover.Controls.Add(backFromCover);
            Controls.Add(cover);

            SetArtwork(null);
            SetProfile(WindowPreset.Original, GamePauseMode.Escape, null);
            ResumeLayout(true);
        }

        public void SetGames(IList<SteamGame> available, uint selectedId)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            games.BeginUpdate();
            try
            {
                games.Items.Clear();
                int selection = -1;
                foreach (SteamGame game in available)
                {
                    int index = games.Items.Add(game);
                    if (game.AppId == selectedId)
                        selection = index;
                }
                games.SelectedIndex = selection;
                games.Visible = available.Count > 0;
                UpdateProfileAvailability();
            }
            finally
            {
                games.EndUpdate();
                applyingSettings = wasApplying;
            }
        }

        public void SetProfile(WindowPreset value, GamePauseMode pause, string size)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try
            {
                configuredCompactSize = size;
                preset.SelectedIndex = Math.Max(0, Array.IndexOf(Presets, value));
                pauseMode.SelectedIndex = Math.Max(0, Array.IndexOf(PauseModes, pause));
                UpdateProfileAvailability();
            }
            finally { applyingSettings = wasApplying; }
        }

        public void SetMonitors(IList<DisplayOption> options, string selected)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            monitor.BeginUpdate();
            try
            {
                monitor.Items.Clear();
                int selection = 0;
                foreach (DisplayOption option in options)
                {
                    int index = monitor.Items.Add(option);
                    if (string.Equals(option.Id, selected, StringComparison.OrdinalIgnoreCase))
                        selection = index;
                }
                monitor.SelectedIndex = monitor.Items.Count == 0 ? -1 : selection;
                UpdateProfileAvailability();
            }
            finally
            {
                monitor.EndUpdate();
                applyingSettings = wasApplying;
            }
        }

        public void SetPreferences(string wallpaperPath, int displays)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try
            {
                wallpaperDisplays.SelectedIndex = Math.Max(1, Math.Min(displays, 3)) - 1;
                SetArtwork(wallpaperPath);
            }
            finally { applyingSettings = wasApplying; }
        }

        public void SetGameTaskbarHidden(bool hidden)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try { hideGameTaskbar.Checked = hidden; }
            finally { applyingSettings = wasApplying; }
        }

        public void SetMuteOnRecess(bool mute)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try { muteGame.Checked = mute; }
            finally { applyingSettings = wasApplying; }
        }

        public void SetCatOptions(bool enabled, CatPlacement placement, CatStyle style, CatSize size, bool floating)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try
            {
                showCat.Checked = enabled;
                catPlacement.SelectedIndex = Math.Max(0, Array.IndexOf(CatPlacements, placement));
                catStyle.SelectedIndex = Math.Max(0, Array.IndexOf(CatStyles, style));
                catSize.SelectedIndex = Math.Max(0, Array.IndexOf(CatSizes, size));
                catFloat.Text = floating ? "Tirar da tela" : "Mostrar na tela";
            }
            finally { applyingSettings = wasApplying; }
        }

        public void SetOverlayOptions(int opacity, bool locked, int customKeys, bool streamOpen)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try
            {
                catOpacity.SelectedIndex = Math.Max(0, Array.IndexOf(CatOpacities, opacity));
                catLocked.Checked = locked;
                catKeys.Text = customKeys == 0 ? "Padrão · escolher…"
                    : (customKeys == 1 ? "1 tecla" : customKeys + " teclas") + " · escolher…";
                streamButton.Text = streamOpen ? "Fechar janela OBS" : "Janela para OBS";
            }
            finally { applyingSettings = wasApplying; }
        }

        public void SetStartWithWindows(bool enabled)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try { startWithWindows.Checked = enabled; }
            finally { applyingSettings = wasApplying; }
        }

        public void SetShortcut(Keys keys)
        {
            shortcutName = ShortcutKeys.Describe(keys);
            shortcutBox.Value = keys;
            pauseMode.AccessibleDescription = "Escolha como o SecretSpot solicita a pausa ao recolher o jogo com " + shortcutName + ".";
            test.AccessibleDescription = "Abre o jogo para testar " + shortcutName + ".";
            UpdateSceneHint(Scenes[Math.Max(0, sceneTheme.SelectedIndex)]);
        }

        public void SetSceneOptions(SceneTheme theme, int level)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            try
            {
                sceneTheme.SelectedIndex = Math.Max(0, Array.IndexOf(Scenes, theme));
                brightness.Value = Math.Max(brightness.Minimum, Math.Min(brightness.Maximum, level));
                UpdateSceneHint(Scenes[sceneTheme.SelectedIndex]);
            }
            finally { applyingSettings = wasApplying; }
        }

        private void UpdateSceneHint(SceneTheme theme)
        {
            bool hasWallpaper = theme != SceneTheme.None;
            scenePreview.Enabled = hasWallpaper;
            sceneImage.Visible = theme == SceneTheme.Custom;
            sceneHint.Text = SceneHintText(hasWallpaper);
        }

        private string SceneHintText(bool hasWallpaper)
        {
            return shortcutName + (hasWallpaper ? " recolhe e retoma o jogo. O tema aparece atrás da janela durante a partida."
                : " recolhe e retoma o jogo. A partida abre sem wallpaper do SecretSpot.");
        }

        public void SetSession(string title, string status, string primaryButton, bool canUsePrimary, bool canTest)
        {
            gameTitle.Text = string.IsNullOrWhiteSpace(title) || title == "Biblioteca Steam" ? "Prepare sua sessão" : title;
            statusText.Text = status ?? string.Empty;
            primary.Text = primaryButton;
            primary.Enabled = canUsePrimary;
            test.Enabled = canTest;
            UpdateProfileAvailability();
        }

        public void ShowCover()
        {
            showingCover = true;
            cover.BringToFront();
            cover.Show();
            libraryView.Hide();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Show();
            Activate();
            backFromCover.Focus();
        }

        public void DismissCover()
        {
            if (!showingCover)
                return;
            showingCover = false;
            libraryView.Show();
            cover.Hide();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (showingCover && keyData == Keys.Escape)
            {
                CoverDismissed();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message message)
        {
            const int WmHotkey = 0x0312;
            if (message.Msg == WmHotkey)
            {
                ShortcutPressed(message.WParam.ToInt32());
                return;
            }
            base.WndProc(ref message);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (SystemInformation.HighContrast)
                return;

            const int immersiveDark = 20;
            const int immersiveDarkLegacy = 19;
            int enabled = 1;
            if (DwmSetWindowAttribute(Handle, immersiveDark, ref enabled, sizeof(int)) < 0)
                DwmSetWindowAttribute(Handle, immersiveDarkLegacy, ref enabled, sizeof(int));

            const int captionColor = 35;
            const int captionTextColor = 36;
            int background = ColorTranslator.ToWin32(Background);
            int foreground = ColorTranslator.ToWin32(TextLight);
            DwmSetWindowAttribute(Handle, captionColor, ref background, sizeof(int));
            DwmSetWindowAttribute(Handle, captionTextColor, ref foreground, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);

        protected override void Dispose(bool disposing)
        {
            if (disposing && artwork != null)
            {
                artwork.Dispose();
                artwork = null;
            }
            base.Dispose(disposing);
        }

        private TableLayoutPanel CreateLibraryPanel()
        {
            TableLayoutPanel library = new TableLayoutPanel();
            library.BackColor = Surface;
            library.Dock = DockStyle.Fill;
            library.Margin = new Padding(0, 0, 14, 0);
            library.Padding = new Padding(14);
            library.ColumnCount = 2;
            library.RowCount = 3;
            library.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            library.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76F));
            library.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
            library.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            library.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label title = CreateLabel("Biblioteca", 11F, TextLight, FontStyle.Bold);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.TopLeft;
            title.Margin = new Padding(3, 6, 0, 0);
            library.Controls.Add(title, 0, 0);
            Button refresh = CreateButton("Atualizar", false);
            refresh.AccessibleName = "Atualizar biblioteca da Steam";
            refresh.Dock = DockStyle.Top;
            refresh.Height = 30;
            refresh.Margin = Padding.Empty;
            refresh.Click += delegate { RefreshRequested(); };
            library.Controls.Add(refresh, 1, 0);
            FlowLayoutPanel links = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
            links.Controls.Add(CreateLink("Pasta da Steam", "Escolher pasta da Steam", delegate { SteamFolderRequested(); }));
            links.Controls.Add(CreateLink("+ Adicionar jogo", "Adicionar jogo de fora da Steam", delegate { AddGameRequested(); }));
            library.Controls.Add(links, 0, 1);
            library.SetColumnSpan(links, 2);
            return library;
        }

        private static LinkLabel CreateLink(string text, string accessibleName, Action clicked)
        {
            LinkLabel link = new LinkLabel();
            link.Text = text;
            link.AccessibleName = accessibleName;
            link.LinkColor = TextMuted;
            link.ActiveLinkColor = Amber;
            link.VisitedLinkColor = TextMuted;
            link.AutoSize = true;
            link.Margin = new Padding(3, 4, 10, 0);
            link.LinkClicked += delegate { clicked(); };
            return link;
        }

        private ContextMenuStrip CreateGameMenu()
        {
            var menu = new ContextMenuStrip();
            ToolStripItem edit = menu.Items.Add("Editar jogo…", null, delegate {
                SteamGame game = games.SelectedItem as SteamGame;
                if (game != null && game.IsCustom) EditGameRequested(game.AppId);
            });
            ToolStripItem remove = menu.Items.Add("Remover da biblioteca", null, delegate {
                SteamGame game = games.SelectedItem as SteamGame;
                if (game != null && game.IsCustom) RemoveGameRequested(game.AppId);
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Adicionar jogo…", null, delegate { AddGameRequested(); });
            menu.Opening += delegate {
                SteamGame game = games.SelectedItem as SteamGame;
                bool custom = game != null && game.IsCustom;
                edit.Visible = custom;
                remove.Visible = custom;
                menu.Items[2].Visible = custom;
            };
            return menu;
        }

        private static Control CreateSettingsView(Control session, Control scenes, Control cat)
        {
            TableLayoutPanel view = new TableLayoutPanel();
            view.BackColor = Surface;
            view.Dock = DockStyle.Fill;
            view.Margin = Padding.Empty;
            view.Padding = new Padding(18, 12, 18, 10);
            view.ColumnCount = 1;
            view.RowCount = 2;
            view.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            view.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
            view.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            FlowLayoutPanel tabs = new FlowLayoutPanel();
            tabs.AccessibleName = "Seções de configuração";
            tabs.Dock = DockStyle.Fill;
            tabs.Margin = Padding.Empty;
            tabs.WrapContents = false;
            RadioButton sessionTab = CreateSettingsTab("Sessão", 75);
            RadioButton[] tabButtons = { sessionTab, CreateSettingsTab("Wallpaper do jogo", 148), CreateSettingsTab("Gato e teclas", 118) };
            Control[] sections = { session, scenes, cat };
            Panel pages = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            for (int index = 0; index < tabButtons.Length; index++)
            {
                tabs.Controls.Add(tabButtons[index]);
                pages.Controls.Add(sections[index]);
            }
            view.Controls.Add(tabs, 0, 0);
            view.Controls.Add(pages, 0, 1);

            EventHandler showSelected = delegate
            {
                for (int index = 0; index < tabButtons.Length; index++)
                {
                    bool selected = tabButtons[index].Checked;
                    sections[index].Visible = selected;
                    if (selected) sections[index].BringToFront();
                    tabButtons[index].ForeColor = selected ? Amber : TextMuted;
                }
            };
            foreach (RadioButton tab in tabButtons) tab.CheckedChanged += showSelected;
            sessionTab.Checked = true;
            showSelected(sessionTab, EventArgs.Empty);
            return view;
        }

        private static RadioButton CreateSettingsTab(string title, int width)
        {
            RadioButton tab = new RadioButton();
            tab.Appearance = Appearance.Button;
            tab.FlatStyle = FlatStyle.Flat;
            tab.UseVisualStyleBackColor = false;
            tab.Text = title;
            tab.TextAlign = ContentAlignment.MiddleCenter;
            tab.BackColor = Surface;
            tab.ForeColor = TextMuted;
            tab.Size = new Size(width, 31);
            tab.Margin = new Padding(0, 0, 8, 0);
            tab.FlatAppearance.BorderColor = Line;
            tab.FlatAppearance.CheckedBackColor = Raised;
            tab.FlatAppearance.MouseOverBackColor = Raised;
            return tab;
        }

        private static TableLayoutPanel CreateSettingsPanel()
        {
            TableLayoutPanel settings = new TableLayoutPanel();
            settings.BackColor = Surface;
            settings.Dock = DockStyle.Fill;
            settings.Margin = Padding.Empty;
            settings.ColumnCount = 3;
            settings.RowCount = 7;
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            return settings;
        }

        private static TableLayoutPanel CreateCatPanel()
        {
            TableLayoutPanel cat = new TableLayoutPanel();
            cat.BackColor = Surface;
            cat.Dock = DockStyle.Fill;
            cat.Margin = Padding.Empty;
            cat.ColumnCount = 3;
            cat.RowCount = 7;
            cat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            cat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            cat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            cat.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
            cat.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            return cat;
        }

        private static TableLayoutPanel CreateScenePanel()
        {
            TableLayoutPanel scenes = new TableLayoutPanel();
            scenes.BackColor = Surface;
            scenes.Dock = DockStyle.Fill;
            scenes.Margin = Padding.Empty;
            scenes.ColumnCount = 2;
            scenes.RowCount = 5;
            scenes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
            scenes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57F));
            scenes.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            scenes.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            scenes.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            scenes.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            scenes.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            return scenes;
        }

        private static void PlaceSetting(TableLayoutPanel settings, string name, Control input, int column, int row, int span)
        {
            int left = column == 0 ? 0 : 12;
            Label label = CreateLabel(name, 9F, TextMuted);
            label.AutoEllipsis = true;
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(left, 0, 0, 1);
            input.AccessibleName = name;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(left, 2, 0, 0);
            settings.Controls.Add(label, column, row);
            settings.Controls.Add(input, column, row + 1);
            settings.SetColumnSpan(label, span);
            settings.SetColumnSpan(input, span);
        }

        private static Label CreateLabel(string text, float size, Color color,
            FontStyle style = FontStyle.Regular, string family = "Segoe UI")
        {
            return new Label
            {
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = color,
                Font = new Font(family, size, style),
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
        }

        private static Button CreateButton(string text, bool highlighted)
        {
            Button button = new PaletteButton();
            button.Text = text;
            button.UseMnemonic = false;
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.Font = new Font("Segoe UI", 9.5F, highlighted ? FontStyle.Bold : FontStyle.Regular);
            button.ForeColor = highlighted ? Background : TextLight;
            button.BackColor = highlighted ? Amber : Raised;
            button.FlatAppearance.BorderColor = highlighted ? Amber : Line;
            button.FlatAppearance.MouseOverBackColor = highlighted ? Color.FromArgb(255, 213, 151) : Line;
            return button;
        }

        private static ComboBox CreateChoice(params string[] choices)
        {
            ComboBox choice = new PaletteComboBox();
            choice.DropDownStyle = ComboBoxStyle.DropDownList;
            choice.FlatStyle = FlatStyle.Flat;
            choice.DrawMode = DrawMode.OwnerDrawFixed;
            choice.ItemHeight = 23;
            choice.BackColor = Raised;
            choice.ForeColor = TextLight;
            choice.Items.AddRange(choices);
            if (choice.Items.Count > 0)
                choice.SelectedIndex = 0;
            choice.DrawItem += DrawChoice;
            return choice;
        }

        private static void DrawChoice(object sender, DrawItemEventArgs e)
        {
            ComboBox choice = (ComboBox)sender;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool inField = (e.State & DrawItemState.ComboBoxEdit) != 0;
            Color fillColor = selected && !inField ? Line : Raised;
            Color textColor = choice.Enabled ? TextLight : TextMuted;
            if (SystemInformation.HighContrast)
            {
                fillColor = selected ? SystemColors.Highlight : SystemColors.Window;
                textColor = selected ? SystemColors.HighlightText : SystemColors.WindowText;
            }
            using (SolidBrush fill = new SolidBrush(fillColor))
                e.Graphics.FillRectangle(fill, e.Bounds);
            if (e.Index >= 0 && e.Index < choice.Items.Count)
            {
                Rectangle text = e.Bounds;
                text.Inflate(-4, 0);
                TextRenderer.DrawText(e.Graphics, choice.GetItemText(choice.Items[e.Index]), choice.Font, text,
                    textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
            if ((e.State & DrawItemState.Focus) != 0)
                ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, TextLight, Raised);
        }

        private CheckBox CreateCheckBox(string text, Action<bool> onChange)
        {
            CheckBox option = new PaletteCheckBox();
            option.Text = text;
            option.UseMnemonic = false;
            option.AutoSize = false;
            option.Dock = DockStyle.Fill;
            option.Margin = Padding.Empty;
            option.ForeColor = TextLight;
            option.UseVisualStyleBackColor = false;
            option.CheckedChanged += delegate
            {
                if (!applyingSettings)
                    onChange(option.Checked);
            };
            return option;
        }

        private void UpdateProfileAvailability()
        {
            bool hasSelection = games.SelectedIndex >= 0;
            WindowPreset current = Presets[Math.Max(0, preset.SelectedIndex)];
            preset.Enabled = hasSelection;
            monitor.Enabled = hasSelection && monitor.Items.Count > 1;
            compactSize.Enabled = hasSelection && (current == WindowPreset.Compact || current == WindowPreset.Scene);
            SyncCompactSizes(current == WindowPreset.Scene);
            pauseMode.Enabled = hasSelection;
            hideGameTaskbar.Enabled = hasSelection;
            muteGame.Enabled = hasSelection;
        }

        private void SyncCompactSizes(bool includeFit)
        {
            bool wasApplying = applyingSettings;
            applyingSettings = true;
            int start = includeFit ? 0 : 1;
            try
            {
                if (compactSize.Items.Count != CompactSizes.Length - start)
                {
                    compactSize.BeginUpdate();
                    try
                    {
                        compactSize.Items.Clear();
                        for (int index = start; index < CompactSizes.Length; index++)
                            compactSize.Items.Add(CompactSizes[index]);
                    }
                    finally { compactSize.EndUpdate(); }
                }

                int selection = Array.FindIndex(CompactSizes, size => size.Id == configuredCompactSize);
                if (selection < start)
                    selection = includeFit ? 0 : Array.FindIndex(CompactSizes, size => size.Id == "960x540");
                compactSize.SelectedIndex = selection - start;
            }
            finally { applyingSettings = wasApplying; }
        }

        private void PositionHeroContent()
        {
            int inset = hero.ScaleValue(22);
            int actionHeight = hero.ScaleValue(39);
            int actionY = Math.Max(inset, hero.ClientSize.Height - inset - actionHeight);
            int titleWidth = Math.Max(0, hero.ClientSize.Width - inset * 2);
            gameTitle.SetBounds(inset, Math.Max(0, actionY - hero.ScaleValue(100)), titleWidth, hero.ScaleValue(47));
            statusText.SetBounds(inset + 1, Math.Max(0, actionY - hero.ScaleValue(49)), Math.Max(0, titleWidth - 1), hero.ScaleValue(42));
            primary.SetBounds(inset, actionY, hero.ScaleValue(142), actionHeight);
            test.SetBounds(inset + hero.ScaleValue(152), actionY, hero.ScaleValue(126), actionHeight);
        }

        private void OnGameSelected(object sender, EventArgs e)
        {
            SteamGame game = games.SelectedItem as SteamGame;
            if (!applyingSettings && game != null)
                GameSelected(game.AppId);
        }

        private static void DrawGame(object sender, DrawItemEventArgs e)
        {
            ListBox list = (ListBox)sender;
            if (e.Index < 0 || e.Index >= list.Items.Count)
                return;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool focused = (e.State & DrawItemState.Focus) != 0;
            using (SolidBrush fill = new SolidBrush(selected ? Raised : Surface))
                e.Graphics.FillRectangle(fill, e.Bounds);
            if (selected)
            {
                using (SolidBrush bar = new SolidBrush(Amber))
                    e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 7, 2, e.Bounds.Height - 14);
            }
            Rectangle text = e.Bounds;
            text.Inflate(-11, 0);
            SteamGame item = list.Items[e.Index] as SteamGame;
            if (item != null && item.IsCustom)
            {
                // Games added by path carry a small tag so they read apart from the Steam library.
                using (var small = new Font(list.Font.FontFamily, 7.5F, FontStyle.Bold))
                {
                    Size tag = TextRenderer.MeasureText("PC", small);
                    var badge = new Rectangle(text.Right - tag.Width - 4, e.Bounds.Y + (e.Bounds.Height - tag.Height) / 2,
                        tag.Width + 4, tag.Height);
                    using (var border = new Pen(Line)) e.Graphics.DrawRectangle(border, badge);
                    TextRenderer.DrawText(e.Graphics, "PC", small, badge, TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    text.Width -= badge.Width + 8;
                }
            }
            TextRenderer.DrawText(e.Graphics, list.GetItemText(list.Items[e.Index]), list.Font, text,
                selected ? TextLight : TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, TextLight, Raised);
        }

        private void SetArtwork(string path)
        {
            path = path ?? string.Empty;
            if (string.Equals(artworkPath, path, StringComparison.OrdinalIgnoreCase))
                return;

            Image replacement = null;
            if (path.Length != 0)
            {
                try
                {
                    using (Image original = Image.FromFile(path))
                        replacement = new Bitmap(original);
                }
                catch (ArgumentException) { }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (OutOfMemoryException) { }
                catch (System.Runtime.InteropServices.ExternalException) { }
            }
            if (replacement == null)
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SecretSpot.Wallpaper.png"))
                {
                    if (stream != null)
                    {
                        using (Image original = Image.FromStream(stream))
                            replacement = new Bitmap(original);
                    }
                }
            }

            Image previous = artwork;
            artwork = replacement;
            artworkPath = path;
            hero.Artwork = artwork;
            cover.Artwork = artwork;
            if (previous != null)
                previous.Dispose();
        }

        // Shows the recess shortcut. A click, Enter or Space starts listening: the next combination
        // becomes the shortcut, Esc cancels and Backspace or Delete go back to the default.
        private sealed class ShortcutBox : Control
        {
            private const int KeyUpMessage = 0x0101;
            private const int SystemKeyUpMessage = 0x0105;
            private const int SystemCharMessage = 0x0106;
            private readonly Font hintFont = new Font("Segoe UI", 8.5F);
            private Keys current = Settings.DefaultShortcut;
            private Keys held;
            private string problem;
            private bool capturing;
            private bool muteAltRelease;

            public ShortcutBox()
            {
                SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = true;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
                BackColor = Raised;
                ForeColor = TextLight;
                Value = Settings.DefaultShortcut;
            }

            public event Action CaptureStarted = delegate { };
            public event Action<Keys> CaptureEnded = delegate { };

            public Keys Value
            {
                get { return current; }
                set
                {
                    current = value;
                    string name = ShortcutKeys.Describe(value);
                    AccessibleDescription = "Atual: " + name + ". Pressione Enter e depois a nova combinação. Esc cancela e "
                        + "Backspace volta para " + ShortcutKeys.Describe(Settings.DefaultShortcut) + ".";
                    Invalidate();
                    if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
                }
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
            {
                if (!capturing)
                {
                    if (keyData != Keys.Enter && keyData != Keys.Space) return base.ProcessCmdKey(ref msg, keyData);
                    Begin();
                    return true;
                }

                // While listening every key is ours, Tab and Alt combinations included.
                Keys key = keyData & Keys.KeyCode;
                Keys modifiers = keyData & Keys.Modifiers;
                if (modifiers == Keys.None && key == Keys.Escape) End(Keys.None);
                else if (modifiers == Keys.None && (key == Keys.Back || key == Keys.Delete)) End(Settings.DefaultShortcut);
                else if (ShortcutKeys.IsModifier(key))
                {
                    held = modifiers;
                    problem = null;
                    Invalidate();
                }
                else
                {
                    problem = ShortcutKeys.Problem(keyData);
                    if (problem == null) End(keyData);
                    else
                    {
                        held = modifiers;
                        Invalidate();
                    }
                }
                return true;
            }

            protected override void WndProc(ref Message message)
            {
                if (message.Msg == KeyUpMessage || message.Msg == SystemKeyUpMessage)
                {
                    if (capturing)
                    {
                        held = ModifierKeys;
                        Invalidate();
                    }
                    // Alt released after choosing would open the window menu.
                    if (message.Msg == SystemKeyUpMessage && (capturing || muteAltRelease))
                    {
                        if ((ModifierKeys & Keys.Alt) == 0) muteAltRelease = false;
                        return;
                    }
                }
                else if (message.Msg == SystemCharMessage && capturing) return;
                base.WndProc(ref message);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                if (!Focused) Focus();
                if (capturing) End(Keys.None);
                else Begin();
            }

            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);
                Invalidate();
            }

            protected override void OnLostFocus(EventArgs e)
            {
                End(Keys.None);
                base.OnLostFocus(e);
                Invalidate();
            }

            protected override void OnEnabledChanged(EventArgs e)
            {
                if (!Enabled) End(Keys.None);
                base.OnEnabledChanged(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                bool contrast = SystemInformation.HighContrast;
                Color fill = contrast ? SystemColors.Window : capturing ? Line : Raised;
                Color border = contrast ? SystemColors.WindowText : capturing || Focused && ShowFocusCues ? Amber : Line;
                e.Graphics.Clear(fill);
                using (Pen pen = new Pen(border))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

                string text;
                Color color = TextLight;
                if (!capturing) text = ShortcutKeys.Describe(current);
                else if (problem != null)
                {
                    text = problem;
                    color = Amber;
                }
                else if (held != Keys.None) text = ShortcutKeys.Describe(held) + " + …";
                else
                {
                    text = "Pressione a combinação…";
                    color = TextMuted;
                }
                string side = capturing ? "Esc cancela" : "Alterar";
                if (contrast) color = SystemColors.WindowText;

                const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                    | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
                int inset = LogicalToDeviceUnits(9);
                int sideWidth = TextRenderer.MeasureText(e.Graphics, side, hintFont, Size.Empty, flags).Width;
                Rectangle sideArea = new Rectangle(Math.Max(inset, Width - inset - sideWidth), 0, sideWidth, Height);
                Rectangle textArea = new Rectangle(inset, 0, Math.Max(0, sideArea.Left - inset - LogicalToDeviceUnits(6)), Height);
                TextRenderer.DrawText(e.Graphics, text, Font, textArea, color, flags | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(e.Graphics, side, hintFont, sideArea, contrast ? SystemColors.WindowText : TextMuted, flags);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) hintFont.Dispose();
                base.Dispose(disposing);
            }

            private void Begin()
            {
                if (capturing) return;
                capturing = true;
                held = ModifierKeys;
                problem = null;
                Invalidate();
                CaptureStarted();
            }

            private void End(Keys chosen)
            {
                if (!capturing) return;
                capturing = false;
                muteAltRelease = (ModifierKeys & Keys.Alt) != 0;
                held = Keys.None;
                problem = null;
                Invalidate();
                CaptureEnded(chosen);
            }
        }

        private sealed class PaletteButton : Button
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Enabled || SystemInformation.HighContrast)
                {
                    base.OnPaint(e);
                    return;
                }

                e.Graphics.Clear(Surface);
                using (Pen border = new Pen(Line))
                    e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class PaletteCheckBox : CheckBox
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Enabled || SystemInformation.HighContrast)
                {
                    base.OnPaint(e);
                    return;
                }

                e.Graphics.Clear(Surface);
                int side = LogicalToDeviceUnits(12);
                Rectangle mark = new Rectangle(1, (Height - side) / 2, side, side);
                using (Pen pen = new Pen(Line))
                    e.Graphics.DrawRectangle(pen, mark);
                if (Checked)
                {
                    mark.Inflate(-3, -3);
                    using (SolidBrush fill = new SolidBrush(TextMuted))
                        e.Graphics.FillRectangle(fill, mark);
                }

                int inset = side + LogicalToDeviceUnits(7);
                Rectangle label = new Rectangle(inset, 0, Math.Max(0, Width - inset), Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, label, TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class PaletteComboBox : ComboBox
        {
            protected override void OnDropDown(EventArgs e)
            {
                int menuWidth = Width;
                foreach (object item in Items)
                    menuWidth = Math.Max(menuWidth, TextRenderer.MeasureText(GetItemText(item), Font).Width + LogicalToDeviceUnits(20));
                DropDownWidth = menuWidth;
                base.OnDropDown(e);
            }

            protected override void WndProc(ref Message message)
            {
                base.WndProc(ref message);
                const int wmPaint = 0x000F;
                const int wmPrint = 0x0317;
                const int wmPrintClient = 0x0318;
                if (!IsHandleCreated || SystemInformation.HighContrast || ClientSize.Width <= 1 || ClientSize.Height <= 1)
                    return;

                if (message.Msg == wmPaint)
                {
                    using (Graphics graphics = Graphics.FromHwnd(Handle))
                        DrawField(graphics);
                }
                else if ((message.Msg == wmPrint || message.Msg == wmPrintClient) && message.WParam != IntPtr.Zero)
                {
                    using (Graphics graphics = Graphics.FromHdc(message.WParam))
                        DrawField(graphics);
                }
            }

            private void DrawField(Graphics graphics)
            {
                Color foreground = Enabled ? TextLight : TextMuted;
                using (SolidBrush fill = new SolidBrush(Enabled ? Raised : Surface))
                    graphics.FillRectangle(fill, ClientRectangle);
                using (Pen border = new Pen(Focused && ShowFocusCues ? Amber : Line))
                    graphics.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

                int inset = LogicalToDeviceUnits(9);
                int arrowWidth = LogicalToDeviceUnits(24);
                Rectangle label = new Rectangle(inset, 0, Math.Max(0, ClientSize.Width - inset - arrowWidth), ClientSize.Height);
                SizeChoice size = SelectedItem as SizeChoice;
                string value = size == null ? GetItemText(SelectedItem) : size.Label;
                TextRenderer.DrawText(graphics, value, Font, label, foreground,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine
                    | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

                int arrowX = ClientSize.Width - arrowWidth / 2;
                int arrowY = ClientSize.Height / 2;
                int half = LogicalToDeviceUnits(4);
                int rise = LogicalToDeviceUnits(2);
                using (Pen arrow = new Pen(foreground, 1.4F))
                    graphics.DrawLines(arrow, new Point[] { new Point(arrowX - half, arrowY - rise),
                        new Point(arrowX, arrowY + rise), new Point(arrowX + half, arrowY - rise) });
            }
        }

        private sealed class SizeChoice
        {
            public readonly string Id;
            public readonly string Label;
            private readonly string description;

            public SizeChoice(string id, string ratio)
            {
                Id = id;
                Label = ratio == null ? "Preencher abertura" : id.Replace("x", " × ");
                description = ratio == null ? Label : Label + " · " + ratio;
            }

            public override string ToString()
            {
                return description;
            }
        }

        private sealed class WallpaperPanel : Panel
        {
            private readonly bool shadeText;
            private Image artwork;

            public WallpaperPanel(bool shadeText)
            {
                this.shadeText = shadeText;
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = Background;
            }

            public Image Artwork
            {
                set { artwork = value; Invalidate(true); }
            }

            public int ScaleValue(int value)
            {
                return (int)Math.Round(value * DeviceDpi / 96.0);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                Rectangle canvas = ClientRectangle;
                if (canvas.Width == 0 || canvas.Height == 0)
                    return;
                if (artwork == null)
                {
                    DrawFallback(e.Graphics, canvas);
                }
                else
                {
                    float scale = Math.Max((float)canvas.Width / artwork.Width, (float)canvas.Height / artwork.Height);
                    float width = artwork.Width * scale;
                    float height = artwork.Height * scale;
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.DrawImage(artwork, (canvas.Width - width) / 2F, (canvas.Height - height) / 2F, width, height);
                }

                if (shadeText)
                {
                    int topOpacity = canvas.Height < ScaleValue(210) ? 132 : 12;
                    using (LinearGradientBrush shade = new LinearGradientBrush(canvas,
                        Color.FromArgb(topOpacity, 22, 18, 33), Color.FromArgb(251, 22, 18, 33), LinearGradientMode.Vertical))
                    {
                        shade.Blend = new Blend { Positions = new[] { 0F, 0.32F, 0.70F, 1F }, Factors = new[] { 0F, 0.12F, 0.84F, 1F } };
                        e.Graphics.FillRectangle(shade, canvas);
                    }
                }
            }

            private static void DrawFallback(Graphics graphics, Rectangle canvas)
            {
                GraphicsState state = graphics.Save();
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush sky = new LinearGradientBrush(canvas,
                    Color.FromArgb(33, 32, 61), Color.FromArgb(157, 90, 106), LinearGradientMode.ForwardDiagonal))
                    graphics.FillRectangle(sky, canvas);

                float width = canvas.Width;
                float height = canvas.Height;
                float moon = Math.Min(width, height) * 0.26F;
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(239, 178, 136)))
                    graphics.FillEllipse(glow, width * 0.71F, height * 0.17F, moon, moon);

                PointF[] far = { new PointF(0, height * 0.62F), new PointF(width * 0.24F, height * 0.46F),
                    new PointF(width * 0.35F, height * 0.56F), new PointF(width * 0.57F, height * 0.37F),
                    new PointF(width * 0.79F, height * 0.53F), new PointF(width, height * 0.43F),
                    new PointF(width, height), new PointF(0, height) };
                PointF[] near = { new PointF(0, height * 0.69F), new PointF(width * 0.24F, height * 0.57F),
                    new PointF(width * 0.48F, height * 0.72F), new PointF(width * 0.74F, height * 0.59F),
                    new PointF(width, height * 0.68F), new PointF(width, height), new PointF(0, height) };
                using (SolidBrush hills = new SolidBrush(Color.FromArgb(92, 63, 100)))
                    graphics.FillPolygon(hills, far);
                using (SolidBrush hills = new SolidBrush(Color.FromArgb(48, 39, 70)))
                    graphics.FillPolygon(hills, near);
                graphics.Restore(state);
            }
        }

        private sealed class BrandMark : Control
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                float unit = Math.Min(Width, Height) / 34F;
                using (Pen ring = new Pen(Amber, 1.65F * unit))
                    e.Graphics.DrawArc(ring, unit * 4, unit * 4, unit * 24, unit * 24, 36, 295);
                using (SolidBrush center = new SolidBrush(Amber))
                    e.Graphics.FillEllipse(center, unit * 17, unit * 14, unit * 5, unit * 5);
            }
        }
    }
}
