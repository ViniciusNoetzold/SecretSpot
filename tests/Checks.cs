using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SecretSpot.Tests
{
    // The automatic checks: shortcut rules, saved settings, key layouts, overlay placement, drawing,
    // and on Windows the process tree and audio calls used to mute a game. Built with the program's
    // own sources by test.cmd and run in CI. The only argument is an empty folder for temporary files.
    internal static class Checks
    {
        private static int failures;
        private static int passed;

        [STAThread]
        private static int Main(string[] args)
        {
            // The CI log is UTF-8; the console's own code page would garble the accents.
            try { Console.OutputEncoding = new UTF8Encoding(false); }
            catch (IOException) { }
            string folder = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "SecretSpotChecks");
            Directory.CreateDirectory(folder);
            Run("Atalho", ShortcutRules);
            Run("Configurações", () => SettingsFiles(folder));
            Run("Teclado", KeyboardLayout);
            Run("Quadro", BoardLayouts);
            Run("Posição do overlay", OverlayPlacement);
            Run("Desenho", Drawing);
            Run("Seletor de teclas", Picker);
            Run("Áudio e processos", AudioAndProcesses);
            Run("Iniciar com o Windows", StartWithWindows);
            Run("Versão", Versions);
            Console.WriteLine();
            Console.WriteLine(failures == 0 ? "Todas as " + passed + " verificações passaram."
                : failures + " de " + (passed + failures) + " verificações falharam.");
            return failures == 0 ? 0 : 1;
        }

        private static void Run(string group, Action checks)
        {
            Console.WriteLine("== " + group);
            try { checks(); }
            catch (Exception error)
            {
                failures++;
                Console.WriteLine("FALHA exceção: " + error);
            }
        }

        private static void Expect(bool condition, string what)
        {
            if (condition) passed++;
            else failures++;
            Console.WriteLine((condition ? "ok    " : "FALHA ") + what);
        }

        private static bool OnWindows
        {
            get { return Environment.OSVersion.Platform == PlatformID.Win32NT; }
        }

        private static void ShortcutRules()
        {
            Expect(ShortcutKeys.Problem(Keys.F1) == null, "F1 sozinho é permitido");
            Expect(ShortcutKeys.Problem(Keys.F8 | Keys.Shift) == null, "Shift + F8 é permitido");
            Expect(ShortcutKeys.Problem(Keys.Pause) == null, "Pause sozinho é permitido");
            Expect(ShortcutKeys.Problem(Keys.F12) == "F12 é do Windows", "F12 é recusado");
            Expect(ShortcutKeys.Problem(Keys.H) == "Combine com Ctrl ou Alt", "H sozinho é recusado");
            Expect(ShortcutKeys.Problem(Keys.H | Keys.Shift) == "Combine com Ctrl ou Alt", "Shift + H é recusado");
            Expect(ShortcutKeys.Problem(Keys.H | Keys.Control | Keys.Shift) == null, "Ctrl + Shift + H é permitido");
            Expect(ShortcutKeys.Problem(Keys.D1 | Keys.Alt) == null, "Alt + 1 é permitido");
            Expect(ShortcutKeys.Problem(Keys.Tab | Keys.Alt) == "Atalho do Windows", "Alt + Tab é recusado");
            Expect(ShortcutKeys.Problem(Keys.F4 | Keys.Alt) == "Atalho do Windows", "Alt + F4 é recusado");
            Expect(ShortcutKeys.Problem(Keys.Delete | Keys.Control | Keys.Alt) == "Atalho do Windows", "Ctrl + Alt + Del é recusado");
            Expect(ShortcutKeys.Problem(Keys.Escape | Keys.Control) == "Tecla não suportada", "Ctrl + Esc é recusado");
            Expect(ShortcutKeys.Problem(Keys.ControlKey | Keys.Control) == "Falta a tecla", "só Ctrl é recusado");
            Expect(ShortcutKeys.Problem(Keys.Space | Keys.Control) == null, "Ctrl + Espaço é permitido");
            Expect(ShortcutKeys.Describe(Keys.H | Keys.Control | Keys.Shift) == "Ctrl + Shift + H", "nome Ctrl + Shift + H");
            Expect(ShortcutKeys.Describe(Keys.D5 | Keys.Alt) == "Alt + 5", "nome Alt + 5");
            Expect(ShortcutKeys.Describe(Keys.NumPad3 | Keys.Control) == "Ctrl + Num 3", "nome Ctrl + Num 3");
            Expect(ShortcutKeys.Describe(Keys.F10) == "F10", "nome F10");
            Expect(ShortcutKeys.Describe(Keys.Control | Keys.Alt) == "Ctrl + Alt", "nome parcial Ctrl + Alt");
            Expect(ShortcutKeys.Modifiers(Keys.H | Keys.Control | Keys.Shift | Keys.Alt) == 7, "modificadores para o RegisterHotKey");
            Expect(ShortcutKeys.VirtualKey(Keys.H | Keys.Control) == 0x48, "tecla virtual sem os modificadores");
            Expect(ShortcutKeys.TypedCharacter(0x41) == null, "letras não usam o caractere do layout");
        }

        private static void SettingsFiles(string folder)
        {
            var store = new LocalStore(folder);
            File.WriteAllText(Path.Combine(folder, "old.xml"), "<?xml version=\"1.0\"?><Settings><Version>6</Version>"
                + "<Profiles><GameProfile><AppId>570</AppId><Preset>Scene</Preset></GameProfile></Profiles>"
                + "<CatEnabled>true</CatEnabled></Settings>");
            Settings old = store.Read<Settings>("old.xml");
            Expect(old != null, "arquivo da versão anterior é lido");
            Expect(old.RecessShortcut == Keys.F1 && old.CatStyle == CatStyle.Cat && !old.CatFloating, "arquivo antigo: F1, gato, fora da tela");
            Expect(old.CatOpacity == 100 && !old.CatLocked && old.CatKeys.Count == 0 && !old.StreamWindow,
                "arquivo antigo: opaco, solto, teclas do estilo, sem janela OBS");
            Expect(old.Profile(570).MuteOnRecess, "perfil antigo silencia ao recolher");

            old.RecessShortcut = Keys.H | Keys.Control | Keys.Shift;
            old.CatStyle = CatStyle.Board;
            old.CatFloating = true;
            old.CatFloatPlaced = true;
            old.CatFloatX = -1500;
            old.CatFloatY = 820;
            old.CatLocked = true;
            old.CatOpacity = 70;
            old.CatKeys = new List<int> { 0x57, 0x41, 0x53, 0x44, 0x20 };
            old.StreamWindow = true;
            old.StreamColor = StreamColor.Magenta;
            old.StreamX = 40;
            old.StreamWidth = 640;
            old.Profile(570).MuteOnRecess = false;
            Expect(store.Write("new.xml", old), "configurações são gravadas");
            string xml = File.ReadAllText(Path.Combine(folder, "new.xml"));
            Settings back = store.Read<Settings>("new.xml");
            Expect(back.RecessShortcut == (Keys.H | Keys.Control | Keys.Shift), "atalho gravado e lido");
            Expect(xml.Contains("<Shortcut>196680</Shortcut>"), "atalho fica no XML como número");
            Expect(back.CatStyle == CatStyle.Board && back.CatFloating && back.CatFloatPlaced && back.CatFloatX == -1500
                && back.CatFloatY == 820, "estilo e posição na tela gravados");
            Expect(back.CatLocked && back.CatOpacity == 70 && back.CatKeys.SequenceEqual(new[] { 0x57, 0x41, 0x53, 0x44, 0x20 }),
                "trava, transparência e teclas gravadas");
            Expect(back.StreamWindow && back.StreamColor == StreamColor.Magenta && back.StreamX == 40 && back.StreamWidth == 640,
                "janela OBS gravada");
            Expect(!back.Profile(570).MuteOnRecess, "silenciar desligado por jogo é gravado");

            back.RecessShortcut = Keys.F1;
            back.CatKeys.Clear();
            store.Write("default.xml", back);
            string plain = File.ReadAllText(Path.Combine(folder, "default.xml"));
            Expect(!plain.Contains("<Shortcut>") && !plain.Contains("<CatKeys"), "valores padrão não ocupam o arquivo");
            File.WriteAllText(Path.Combine(folder, "bad.xml"), "<?xml version=\"1.0\"?><Settings><Shortcut>72</Shortcut></Settings>");
            Expect(store.Read<Settings>("bad.xml").RecessShortcut == Keys.F1, "atalho inválido salvo volta para F1");
            File.WriteAllText(Path.Combine(folder, "broken.xml"), "<Settings><Version>");
            Expect(store.Read<Settings>("broken.xml") == null, "arquivo corrompido é ignorado");

            var audio = new AudioRecovery { Sessions = new List<string> { "{0.0.0.00000000}.{device}|\\Device\\game.exe%b{00000000}" } };
            Expect(store.Write("audio.xml", audio) && store.Read<AudioRecovery>("audio.xml").Sessions.SequenceEqual(audio.Sessions),
                "sessões de áudio silenciadas são gravadas para recuperação");
        }

        private static void KeyboardLayout()
        {
            var codes = KeyLayout.All.Where(spot => spot.Code != 0).Select(spot => spot.Code).ToList();
            Expect(codes.Count == codes.Distinct().Count(), "cada tecla do teclado tem um código só seu");
            Expect(codes.Count >= 100, "o teclado completo tem " + codes.Count + " teclas que podem aparecer");
            Expect(KeyLayout.All.All(spot => spot.Bounds.Right <= KeyLayout.Width + 0.01f && spot.Bounds.Bottom <= KeyLayout.Height + 0.01f),
                "todas as teclas cabem no teclado");
            Expect(!Overlaps(KeyLayout.All.Select(spot => spot.Bounds).ToList()), "nenhuma tecla se sobrepõe a outra");
            Expect(CatArt.DefaultKeys.All(KeyLayout.Contains) && BoardLayout.Default.Codes.All(KeyLayout.Contains),
                "as teclas padrão do gato e do quadro existem no teclado");
            Expect(CatArt.DefaultKeys.Length == 32 && BoardLayout.Default.Codes.Length == 27, "32 teclas no gato e 27 no quadro por padrão");
            Expect(KeyLayout.Normalize(new[] { 0x20, 0x57, 0x9999, 0x57, 0x1B }).SequenceEqual(new[] { 0x1B, 0x57, 0x20 }),
                "lista de teclas sem repetidas nem desconhecidas, em ordem de leitura");
            Expect(KeyLayout.Normalize(null).Length == 0, "sem lista, nenhuma tecla");
            Expect(KeyLayout.All.Where(spot => spot.Code != 0).All(spot => CatArt.HasKey(spot.Code)), "o gato pode tocar qualquer tecla escolhida");
        }

        private static void BoardLayouts()
        {
            BoardLayout standard = BoardLayout.Default;
            Expect(Math.Abs(standard.Width - 355.5f) < 0.6f && Math.Abs(standard.Height - 174) < 0.01f, "quadro padrão mantém 356 × 174");
            Expect(!Overlaps(standard.Keys.Select(key => key.Bounds).ToList()), "teclas do quadro padrão não se sobrepõem");
            Expect(standard.Keys.All(key => key.Bounds.Right < standard.Pad.Left), "o mouse fica à direita das teclas");

            BoardLayout wasd = BoardLayout.For(new[] { 0x57, 0x41, 0x53, 0x44, 0x20 });
            Expect(wasd.Keys.Length == 5 && Math.Abs(wasd.Height - 144) < 0.01f, "WASD e Espaço: 5 teclas em 3 linhas, mouse com altura mínima");
            BoardKey w = wasd.Keys.First(key => key.Code == 0x57), s = wasd.Keys.First(key => key.Code == 0x53);
            Expect(w.Bounds.Bottom <= s.Bounds.Top + 0.01f && w.Bounds.Left > wasd.Keys.First(key => key.Code == 0x41).Bounds.Left,
                "W fica acima, entre A e S, como no teclado");

            BoardLayout spread = BoardLayout.For(new[] { 0x57, 0x41, 0x53, 0x44, 0x26, 0x25, 0x28, 0x27, 0x6B, 0x60, 0x1B, 0x7B });
            Expect(!Overlaps(spread.Keys.Select(key => key.Bounds).ToList()), "teclas espalhadas não se sobrepõem");
            Expect(spread.Width < BoardLayout.Unit * 18, "espaços vazios entre grupos são encurtados (" + spread.Width + ")");
            Expect(spread.Keys.All(key => key.Bounds.Right < spread.Pad.Left && key.Bounds.Bottom <= spread.Height),
                "as teclas ficam dentro do quadro");

            var random = new Random(7);
            int[] all = KeyLayout.All.Where(spot => spot.Code != 0).Select(spot => spot.Code).ToArray();
            bool clean = true;
            for (int round = 0; round < 200 && clean; round++)
            {
                int[] pick = all.Where(code => random.Next(4) == 0).ToArray();
                if (pick.Length == 0) continue;
                BoardLayout layout = BoardLayout.For(pick);
                clean = layout.Keys.Length == pick.Distinct().Count() && !Overlaps(layout.Keys.Select(key => key.Bounds).ToList())
                    && layout.Keys.All(key => key.Bounds.Left >= 0 && key.Bounds.Right < layout.Pad.Left && key.Bounds.Bottom <= layout.Height);
            }
            Expect(clean, "200 escolhas aleatórias de teclas montam quadros sem sobreposição");

            Expect(OverlayArt.For(CatStyle.Board, new int[0]) == OverlayArt.Board && OverlayArt.For(CatStyle.Cat, null) == OverlayArt.Cat,
                "sem escolha, cada estilo usa as próprias teclas");
            OverlayArt custom = OverlayArt.For(CatStyle.Board, new[] { 0x20, 0x57 });
            Expect(custom.Custom && custom.Keys.SequenceEqual(new[] { 0x57, 0x20 }) && custom.Matches(CatStyle.Board, new[] { 0x57, 0x20 })
                && !custom.Matches(CatStyle.Cat, new[] { 0x57, 0x20 }) && OverlayArt.Board.Matches(CatStyle.Board, null),
                "a arte é refeita só quando o estilo ou as teclas mudam");
        }

        private static void OverlayPlacement()
        {
            var display = new Rectangle(0, 0, 1920, 1080);
            Rectangle board = CatOverlay.Layout(new Rectangle(100, 100, 1280, 720), display, CatPlacement.BottomRight, CatSize.Medium, OverlayArt.Board);
            Expect(board.Right <= 1380 && board.Bottom <= 820 && Math.Abs(board.Width / (double)board.Height - BoardArt.Width / BoardArt.Height) < 0.02,
                "quadro dentro do jogo com a proporção certa");
            Rectangle beside = CatOverlay.Layout(new Rectangle(0, 0, 1280, 720), display, CatPlacement.BesideRight, CatSize.Medium, OverlayArt.Cat);
            Expect(beside.Left >= 1280 && beside.Right <= 1920, "ao lado do jogo usa o espaço livre do monitor");
            Rectangle full = CatOverlay.Layout(display, display, CatPlacement.BesideLeft, CatSize.Medium, OverlayArt.Cat);
            Expect(display.Contains(full), "sem espaço ao lado, volta para dentro do jogo");
            Size cat = CatOverlay.DesktopSize(display, CatSize.Medium, OverlayArt.Cat);
            Size wide = CatOverlay.DesktopSize(display, CatSize.Medium, OverlayArt.Board);
            Expect(cat.Width == 307 && wide.Width == 307, "na tela, o tamanho segue o monitor");
            Expect(CatOverlay.KeepOnScreen(new Rectangle(1800, 1000, 300, 150), display) == new Rectangle(1620, 930, 300, 150), "solto meio fora volta para a tela");
            Expect(CatOverlay.KeepOnScreen(new Rectangle(-1500, 820, 300, 150), display) == new Rectangle(0, 820, 300, 150), "monitor que sumiu traz de volta");
            Expect(CatOverlay.KeepOnScreen(new Rectangle(40, 50, 300, 150), display) == new Rectangle(40, 50, 300, 150), "posição válida é mantida");
        }

        private static void Drawing()
        {
            var pose = new CatPose { LeftButton = true, RightButton = true, MiddleButton = true, BackButton = true, ForwardButton = true,
                Wheel = 1, MouseX = 0.8f, MouseY = -0.9f, Tap = 1, Squint = 1, EyesClosed = true };
            foreach (int code in new[] { 0x57, 0x20, 0xA0, 0x26, 0x6B, 0x1B }) pose.LitKeys.Add(code);
            var arts = new[] {
                OverlayArt.Cat, OverlayArt.Board, OverlayArt.For(CatStyle.Cat, new[] { 0x49, 0x4D }),
                OverlayArt.For(CatStyle.Board, KeyLayout.All.Select(spot => spot.Code))
            };
            foreach (OverlayArt art in arts)
            {
                foreach (int width in new[] { 150, 560 })
                {
                    int height = Math.Max(1, (int)Math.Round(width * art.Height / art.Width));
                    using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.ScaleTransform(width / art.Width, height / art.Height);
                        art.DrawBase(graphics);
                        art.DrawPose(graphics, pose);
                        pose.Wheel = -pose.Wheel;
                        art.DrawPose(graphics, pose);
                    }
                }
            }
            Expect(true, "gato e quadro, padrão e com teclas escolhidas, são desenhados em dois tamanhos");

            var rig = new CatRig();
            using (var input = new CatInput())
            {
                bool moved = rig.Update(input, OverlayArt.Board.Keys, true, Rectangle.Empty, 1000);
                rig.Update(input, OverlayArt.Board.Keys, false, Rectangle.Empty, 1016);
                Expect(moved && rig.Pose.LitKeys.Count == 0 && rig.Pose.Wheel == 0, "sem entrada, o gato descansa");
            }
        }

        private static void Picker()
        {
            int[] defaults = OverlayArt.Board.Keys;
            using (var picker = new KeyPicker(new int[0], defaults))
                Expect(picker.Chosen.Length == 0, "abrir e confirmar sem mudar mantém as teclas do estilo");
            using (var picker = new KeyPicker(new[] { 0x49, 0x57 }, defaults))
                Expect(picker.Chosen.SequenceEqual(new[] { 0x57, 0x49 }), "a escolha volta em ordem de leitura");
            using (var picker = new KeyPicker(defaults.Reverse(), defaults))
                Expect(picker.Chosen.Length == 0, "escolher as mesmas teclas do estilo volta ao padrão");
        }

        private static void AudioAndProcesses()
        {
            uint self = (uint)Process.GetCurrentProcess().Id;
            if (!OnWindows)
            {
                Console.WriteLine("       (fora do Windows: só a parte sem Windows)");
                Expect(new GameAudio().Mute(0) == false, "nenhum processo, nada a silenciar");
                return;
            }
            Expect(GameAudio.ProcessFamily(self).Contains(self), "o processo faz parte da própria família");
            var start = new ProcessStartInfo("cmd.exe", "/c ping -n 6 127.0.0.1 > nul") { UseShellExecute = false, CreateNoWindow = true };
            using (Process child = Process.Start(start))
            {
                try
                {
                    HashSet<uint> family = GameAudio.ProcessFamily(self);
                    Expect(family.Contains((uint)child.Id), "um processo aberto pelo jogo também é silenciado");
                    Expect(!family.Contains(4), "processos de fora não entram");
                    // The runner may have no sound device; the calls must still succeed and change nothing.
                    var audio = new GameAudio();
                    Expect(!audio.Mute((uint)child.Id) && !audio.Any, "um processo sem som não é silenciado");
                    Expect(audio.Restore().Count == 0, "nada a devolver quando nada foi silenciado");
                    Expect(GameAudio.Unmute(new[] { "sessão que não existe" }).Count == 1, "sessão que não está tocando fica para depois");
                }
                finally
                {
                    if (!child.HasExited) child.Kill();
                }
            }
        }

        private static void StartWithWindows()
        {
            Expect(Startup.Command.StartsWith("\"") && Startup.Command.EndsWith("\" " + Startup.TrayArgument),
                "o Windows abre o programa entre aspas, na bandeja");
            // Only on the CI machine: on a player's PC this would change their own startup list.
            if (!OnWindows || Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return;
            bool before = Startup.IsEnabled();
            Expect(Startup.SetEnabled(true) && Startup.IsEnabled(), "ligar a inicialização com o Windows");
            Expect(Startup.SetEnabled(false) && !Startup.IsEnabled(), "desligar a inicialização com o Windows");
            if (before) Startup.SetEnabled(true);
        }

        private static void Versions()
        {
            Version assembly = typeof(Settings).Assembly.GetName().Version;
            string file = ((AssemblyFileVersionAttribute)Attribute.GetCustomAttribute(typeof(Settings).Assembly,
                typeof(AssemblyFileVersionAttribute))).Version;
            Expect(assembly.ToString() == file, "versão do assembly e do arquivo iguais (" + assembly + ")");
            string manifest = Path.Combine(Environment.CurrentDirectory, "app.manifest");
            if (!File.Exists(manifest)) return;
            Match identity = Regex.Match(File.ReadAllText(manifest), "assemblyIdentity\\s+version=\"([0-9.]+)\"");
            Expect(identity.Success && identity.Groups[1].Value == assembly.ToString(), "app.manifest tem a mesma versão");
        }

        private static bool Overlaps(IList<RectangleF> areas)
        {
            for (int first = 0; first < areas.Count; first++)
                for (int second = first + 1; second < areas.Count; second++)
                {
                    RectangleF overlap = RectangleF.Intersect(areas[first], areas[second]);
                    if (overlap.Width > 0.01f && overlap.Height > 0.01f) return true;
                }
            return false;
        }
    }
}
