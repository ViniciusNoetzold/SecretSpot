using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace SecretSpot
{
    internal sealed class WallpaperSpan : IDisposable
    {
        private readonly List<MonitorWallpaper> windows = new List<MonitorWallpaper>();
        private Bitmap image;
        private MonitorWallpaper stage;
        private SceneArtwork stageArtwork;
        private AmbientComposition stageComposition;
        private AmbientComposition previewComposition;

        internal bool IsVisible { get { return windows.Count != 0; } }
        internal bool HasStage { get { return stage != null; } }

        internal void Load(string path)
        {
            using (Stream stream = string.IsNullOrEmpty(path)
                ? Assembly.GetExecutingAssembly().GetManifestResourceStream("SecretSpot.Wallpaper.png")
                : File.OpenRead(path))
            {
                if (stream == null) throw new IOException("O papel de parede padrão está indisponível.");
                using (Image source = Image.FromStream(stream, false, true))
                {
                    Bitmap loaded = new Bitmap(source);
                    Dismiss();
                    if (image != null) image.Dispose();
                    image = loaded;
                }
            }
        }

        internal bool ShowStage(Screen display, IntPtr game, SceneArtwork artwork, AmbientComposition composition)
        {
            if (artwork == null || display == null) return false;
            Rectangle bounds = display.Bounds;
            if (stage != null && (stage.Bounds != bounds || stageArtwork != artwork || stageComposition != composition))
                DismissStage();
            if (stage == null)
            {
                stageArtwork = artwork;
                stageComposition = composition;
                stage = composition == null ? new MonitorWallpaper(bounds, artwork.Background,
                    SceneArtwork.ProjectImage(artwork.Background.Size, bounds, artwork.Aperture), null, false, artwork.IsAnimated)
                    : new MonitorWallpaper(bounds, composition.Canvas, bounds, null, false, artwork.IsAnimated);
            }
            if (composition != null) stage.SetProtectedArea(composition.GameBounds);
            if (WindowInterop.PlaceSessionWallpaper(stage.Handle, game, bounds)) return true;
            DismissStage();
            return false;
        }

        internal void DismissStage()
        {
            if (stage == null) return;
            stage.Dispose();
            stage = null;
            stageArtwork = null;
            stageComposition = null;
        }

        internal void PreviewScene(Screen display, SceneArtwork artwork, Rectangle gameBounds, int brightness, Action dismiss)
        {
            Dismiss();
            Rectangle bounds = display.Bounds;
            RectangleF projection = SceneArtwork.ProjectImage(artwork.Background.Size, bounds, artwork.Aperture);
            if (artwork.IsAmbient)
                previewComposition = new AmbientComposition(artwork.Background, projection, bounds, gameBounds);
            var preview = previewComposition == null ? new MonitorWallpaper(bounds, artwork.Background, projection, dismiss, true, artwork.IsAnimated)
                : new MonitorWallpaper(bounds, previewComposition.Canvas, bounds, dismiss, true, artwork.IsAnimated);
            if (previewComposition == null)
            {
                Rectangle opening = SceneArtwork.Project(artwork.Aperture, artwork.Background.Size, bounds);
                Color tint = AmbientComposition.RecommendTint(artwork.Background, artwork.Aperture);
                preview.SetSample(image, gameBounds, artwork.Foreground, opening, brightness, tint);
            }
            else
            {
                // Show the game area as it appears in a session: sample, dimming, then the feathered edge.
                preview.SetSample(image, gameBounds, previewComposition.Feathered, gameBounds, brightness, previewComposition.Tint);
                preview.SetProtectedArea(gameBounds);
            }
            windows.Add(preview);
            preview.Show();
            preview.Activate();
        }

        internal bool Show(Screen anchor, int count, Action dismiss)
        {
            Dismiss();
            List<Screen> selected = SelectScreens(anchor, count);
            if (selected.Count == 0 || image == null) return false;

            Rectangle desktop = selected.Select(screen => screen.Bounds).Aggregate(Rectangle.Union);
            RectangleF scene = Cover(desktop, image.Size);
            foreach (Screen screen in selected)
            {
                var window = new MonitorWallpaper(screen.Bounds, image, scene, dismiss, screen == selected[0]);
                windows.Add(window);
            }
            foreach (MonitorWallpaper window in windows) window.Show();
            windows[0].Activate();
            return true;
        }

        private static List<Screen> SelectScreens(Screen anchor, int count)
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0) return new List<Screen>();
            Screen first = screens.FirstOrDefault(screen => anchor != null && screen.DeviceName == anchor.DeviceName) ?? Screen.PrimaryScreen;
            var selected = new List<Screen> { first };
            while (selected.Count < Math.Min(count, screens.Length))
            {
                Screen next = screens.Where(screen => !selected.Contains(screen))
                    .OrderBy(screen => selected.Min(current => Separation(screen.Bounds, current.Bounds)))
                    .ThenBy(screen => Separation(screen.Bounds, first.Bounds))
                    .ThenBy(screen => CenterSeparation(screen.Bounds, first.Bounds))
                    .ThenBy(screen => screen.DeviceName, StringComparer.Ordinal).First();
                selected.Add(next);
            }

            return selected;
        }

        internal static RectangleF Cover(Rectangle desktop, Size picture)
        {
            double scale = Math.Max(desktop.Width / (double)picture.Width, desktop.Height / (double)picture.Height);
            float width = (float)(picture.Width * scale);
            float height = (float)(picture.Height * scale);
            return new RectangleF(desktop.X + (desktop.Width - width) / 2,
                desktop.Y + (desktop.Height - height) / 2, width, height);
        }

        private static long Separation(Rectangle first, Rectangle second)
        {
            long x = Math.Max(0, Math.Max(first.Left - second.Right, second.Left - first.Right));
            long y = Math.Max(0, Math.Max(first.Top - second.Bottom, second.Top - first.Bottom));
            return x * x + y * y;
        }

        private static long CenterSeparation(Rectangle first, Rectangle second)
        {
            long x = (long)first.Left + first.Right - second.Left - second.Right;
            long y = (long)first.Top + first.Bottom - second.Top - second.Bottom;
            return x * x + y * y;
        }

        internal void Dismiss()
        {
            foreach (MonitorWallpaper window in windows) window.Dispose();
            windows.Clear();
            if (previewComposition != null)
            {
                previewComposition.Dispose();
                previewComposition = null;
            }
        }

        public void Dispose()
        {
            Dismiss();
            DismissStage();
            if (image != null) image.Dispose();
        }

        private sealed class MonitorWallpaper : Form
        {
            private static readonly Stopwatch MotionClock = Stopwatch.StartNew();
            private readonly Bitmap image;
            private readonly RectangleF scene;
            private readonly Action dismiss;
            private readonly bool interactive;
            private Bitmap sample;
            private Bitmap foreground;
            private Rectangle sampleBounds;
            private Rectangle aperture;
            private int brightness;
            private Color sampleTint;
            private Timer motionTimer;
            private Rectangle protectedArea;

            internal MonitorWallpaper(Rectangle bounds, Bitmap image, RectangleF scene, Action dismiss, bool interactive, bool animated = false)
            {
                this.image = image;
                this.scene = scene;
                this.dismiss = dismiss;
                this.interactive = interactive;
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                ShowInTaskbar = false;
                AutoScaleMode = AutoScaleMode.None;
                DoubleBuffered = true;
                Bounds = bounds;
                if (animated)
                {
                    motionTimer = new Timer { Interval = 66 };
                    motionTimer.Tick += delegate { Invalidate(); };
                    motionTimer.Start();
                }
                BackColor = Color.FromArgb(29, 25, 43);
                Text = "Papel de parede do SecretSpot";
                if (interactive)
                {
                    var button = new Button {
                        Text = "Voltar ao SecretSpot", AutoSize = true, BackColor = BackColor,
                        ForeColor = Color.FromArgb(250, 244, 239), FlatStyle = FlatStyle.Flat,
                        Location = new Point(24, 24), Padding = new Padding(12, 5, 12, 5)
                    };
                    button.Click += delegate { dismiss(); };
                    Controls.Add(button);
                }
            }

            protected override bool ShowWithoutActivation { get { return !interactive; } }

            internal void SetProtectedArea(Rectangle screenArea)
            {
                screenArea.Offset(-Left, -Top);
                protectedArea = Rectangle.Intersect(ClientRectangle, screenArea);
            }

            internal void SetSample(Bitmap picture, Rectangle gameBounds, Bitmap front, Rectangle opening, int level, Color tint)
            {
                sample = picture;
                sampleBounds = gameBounds;
                foreground = front;
                aperture = opening;
                brightness = Math.Max(0, Math.Min(100, level));
                sampleTint = tint;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams parameters = base.CreateParams;
                    if (dismiss == null) parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                    return parameters;
                }
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.PageUnit = GraphicsUnit.Pixel;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                var destination = new RectangleF(scene.X - Left, scene.Y - Top, scene.Width, scene.Height);
                if (destination.Left > 0 || destination.Top > 0
                    || destination.Right < ClientSize.Width || destination.Bottom < ClientSize.Height)
                    e.Graphics.Clear(Color.FromArgb(12, 13, 12));
                if (destination.Location == PointF.Empty && destination.Size == image.Size)
                    e.Graphics.DrawImageUnscaled(image, 0, 0);
                else using (var edgeMode = new System.Drawing.Imaging.ImageAttributes())
                {
                    edgeMode.SetWrapMode(WrapMode.TileFlipXY);
                    e.Graphics.DrawImage(image, new[] { destination.Location,
                        new PointF(destination.Right, destination.Top), new PointF(destination.Left, destination.Bottom) },
                        new RectangleF(0, 0, image.Width, image.Height), GraphicsUnit.Pixel, edgeMode);
                }
                if (motionTimer != null)
                    DarkMotion.Draw(e.Graphics, ClientRectangle, protectedArea, MotionClock.Elapsed.TotalSeconds);
                if (sample == null || sampleBounds.IsEmpty) return;
                Rectangle viewport = sampleBounds;
                viewport.Offset(-Left, -Top);
                Rectangle opening = aperture;
                opening.Offset(-Left, -Top);
                GraphicsState state = e.Graphics.Save();
                e.Graphics.SetClip(viewport);
                e.Graphics.DrawImage(sample, Cover(viewport, sample.Size));
                e.Graphics.Restore(state);
                if (brightness < 100)
                    using (var tint = new SolidBrush(Color.FromArgb((100 - brightness) * 255 / 100, sampleTint)))
                        e.Graphics.FillRectangle(tint, opening);
                if (foreground != null)
                    e.Graphics.DrawImage(foreground, opening);
            }

            protected override bool ProcessCmdKey(ref Message message, Keys keyData)
            {
                if (keyData == Keys.Escape && dismiss != null)
                {
                    dismiss();
                    return true;
                }
                return base.ProcessCmdKey(ref message, keyData);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && motionTimer != null)
                {
                    motionTimer.Dispose();
                    motionTimer = null;
                }
                base.Dispose(disposing);
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing && dismiss != null)
                {
                    e.Cancel = true;
                    BeginInvoke(dismiss);
                }
                base.OnFormClosing(e);
            }
        }
    }
}
