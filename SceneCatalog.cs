using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace SecretSpot
{
    public enum SceneTheme { Window, Bedroom, Forest, Retro, BlueLake, GreenValley, None, Motion, Custom }

    internal sealed class SceneArtwork : IDisposable
    {
        private const PixelFormat Format = PixelFormat.Format32bppArgb;
        private const int BytesPerPixel = 4;

        public Bitmap Background { get; private set; }
        public Bitmap Foreground { get; private set; }
        public Rectangle Aperture { get; private set; }
        public bool IsAmbient { get; private set; }
        public bool IsAnimated { get; private set; }

        internal static bool IsAmbientTheme(SceneTheme theme)
        {
            return theme == SceneTheme.BlueLake || theme == SceneTheme.GreenValley ||
                theme == SceneTheme.Motion || theme == SceneTheme.Custom;
        }

        private SceneArtwork(Bitmap background, Bitmap foreground, Rectangle aperture)
        {
            Background = background;
            Foreground = foreground;
            Aperture = aperture;
        }

        internal static SceneArtwork Load(SceneTheme theme)
        {
            if (theme == SceneTheme.Motion)
            {
                using (Bitmap background = DarkMotion.CreateBackground(new Size(1920, 1080)))
                    return FromImage(background, theme);
            }
            if (!Enum.IsDefined(typeof(SceneTheme), theme))
                throw new ArgumentOutOfRangeException("theme");

            string resource = "SecretSpot.Scenes." + theme;
            var assembly = typeof(SceneArtwork).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(resource + ".jpg")
                ?? assembly.GetManifestResourceStream(resource + ".png"))
            {
                if (stream == null)
                    throw new IOException("A imagem da cena não foi encontrada.");

                using (Image image = Image.FromStream(stream, false, true))
                    return FromImage(image, theme);
            }
        }

        internal static SceneArtwork LoadCustom(string path)
        {
            using (Stream stream = File.OpenRead(path))
            using (Image image = Image.FromStream(stream, false, true))
                return FromImage(image, SceneTheme.Custom);
        }

        internal static SceneArtwork FromImage(Image image, SceneTheme theme)
        {
            Bitmap background = new Bitmap(image.Width, image.Height, Format);
            Bitmap foreground = null;
            try
            {
                using (Graphics graphics = Graphics.FromImage(background))
                {
                    graphics.CompositingMode = CompositingMode.SourceCopy;
                    graphics.DrawImageUnscaled(image, 0, 0);
                }

                if (IsAmbientTheme(theme))
                {
                    Rectangle area = Rectangle.FromLTRB(background.Width * 41 / 100, background.Height * 33 / 100,
                        background.Width * 94 / 100, background.Height * 86 / 100);
                    return new SceneArtwork(background, null, area) { IsAmbient = true, IsAnimated = theme == SceneTheme.Motion };
                }

                Rectangle aperture;
                Rectangle bounds = new Rectangle(Point.Empty, background.Size);
                BitmapData data = background.LockBits(bounds, ImageLockMode.ReadWrite, Format);
                try
                {
                    aperture = FindAperture(data);
                    if (theme == SceneTheme.Forest)
                        foreground = new Bitmap(aperture.Width, aperture.Height, Format);
                    ApplyChromaKey(data, aperture, foreground);
                }
                finally
                {
                    background.UnlockBits(data);
                }

                return new SceneArtwork(background, foreground, aperture);
            }
            catch
            {
                if (foreground != null) foreground.Dispose();
                background.Dispose();
                throw;
            }
        }

        internal static RectangleF ProjectImage(Size sourceImage, Rectangle monitorBounds, Rectangle sourceAperture)
        {
            if (sourceImage.Width <= 0 || sourceImage.Height <= 0 ||
                monitorBounds.Width <= 0 || monitorBounds.Height <= 0)
                return RectangleF.Empty;

            double scaleX = monitorBounds.Width / (double)sourceImage.Width;
            double scaleY = monitorBounds.Height / (double)sourceImage.Height;
            RectangleF image = CenterImage(sourceImage, monitorBounds, Math.Max(scaleX, scaleY));
            if (sourceAperture.Width > 0 && sourceAperture.Height > 0 &&
                !monitorBounds.Contains(ProjectRectangle(sourceAperture, sourceImage, image)))
                image = CenterImage(sourceImage, monitorBounds, Math.Min(scaleX, scaleY));

            return image;
        }

        internal static Rectangle Project(Rectangle sourceAperture, Size sourceImage, Rectangle monitorBounds)
        {
            RectangleF image = ProjectImage(sourceImage, monitorBounds, sourceAperture);
            if (image.IsEmpty || sourceAperture.Width <= 0 || sourceAperture.Height <= 0)
                return Rectangle.Empty;

            return ProjectRectangle(sourceAperture, sourceImage, image);
        }

        private static RectangleF CenterImage(Size sourceImage, Rectangle monitorBounds, double scale)
        {
            float width = (float)(sourceImage.Width * scale);
            float height = (float)(sourceImage.Height * scale);
            return new RectangleF(monitorBounds.Left + (monitorBounds.Width - width) / 2,
                monitorBounds.Top + (monitorBounds.Height - height) / 2, width, height);
        }

        private static Rectangle ProjectRectangle(Rectangle source, Size sourceImage, RectangleF image)
        {
            float scaleX = image.Width / sourceImage.Width;
            float scaleY = image.Height / sourceImage.Height;
            return Rectangle.FromLTRB((int)Math.Round(image.Left + source.Left * scaleX),
                (int)Math.Round(image.Top + source.Top * scaleY),
                (int)Math.Round(image.Left + source.Right * scaleX),
                (int)Math.Round(image.Top + source.Bottom * scaleY));
        }

        private static Rectangle FindAperture(BitmapData image)
        {
            var rows = new int[image.Height];
            var columns = new int[image.Width];
            var row = new byte[image.Width * BytesPerPixel];
            for (int y = 0; y < image.Height; y++)
            {
                Marshal.Copy(RowAddress(image, y), row, 0, row.Length);
                for (int x = 0; x < image.Width; x++)
                {
                    int i = x * BytesPerPixel;
                    if (MagentaStrength(row[i + 2], row[i + 1], row[i]) < 100) continue;
                    rows[y]++;
                    columns[x]++;
                }
            }

            int left, right, top, bottom;
            if (!FindExtent(columns, out left, out right) || !FindExtent(rows, out top, out bottom)
                || right - left < image.Width / 5 || bottom - top < image.Height / 5)
                throw new IOException("A abertura da cena não pôde ser identificada na imagem.");

            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        private static bool FindExtent(int[] counts, out int first, out int end)
        {
            int peak = 0;
            foreach (int count in counts) peak = Math.Max(peak, count);
            int minimum = Math.Max(4, peak / 16);
            first = 0;
            end = 0;
            int run = 0;
            for (int index = 0; index < counts.Length; index++)
            {
                run = counts[index] >= minimum ? run + 1 : 0;
                if (run < 3) continue;
                if (end == 0) first = index - 2;
                end = index + 1;
            }

            return end != 0;
        }

        private static void ApplyChromaKey(BitmapData image, Rectangle aperture, Bitmap foreground)
        {
            BitmapData overlay = null;
            try
            {
                if (foreground != null)
                    overlay = foreground.LockBits(new Rectangle(Point.Empty, foreground.Size), ImageLockMode.WriteOnly, Format);

                // Keep the game rectangle at the strong key boundary while cleaning its soft raster fringe.
                Rectangle region = Rectangle.Intersect(Rectangle.Inflate(aperture, 3, 3),
                    new Rectangle(0, 0, image.Width, image.Height));
                var row = new byte[region.Width * BytesPerPixel];
                var overlayRow = overlay == null ? null : new byte[aperture.Width * BytesPerPixel];
                int startOffset = region.Left * BytesPerPixel;
                int cropStart = (aperture.Left - region.Left) * BytesPerPixel;
                int cropEnd = cropStart + aperture.Width * BytesPerPixel;
                for (int y = region.Top; y < region.Bottom; y++)
                {
                    IntPtr source = IntPtr.Add(RowAddress(image, y), startOffset);
                    Marshal.Copy(source, row, 0, row.Length);
                    bool copyOverlay = overlay != null && y >= aperture.Top && y < aperture.Bottom;
                    for (int i = 0; i < row.Length; i += BytesPerPixel)
                    {
                        int strength = MagentaStrength(row[i + 2], row[i + 1], row[i]);
                        int opacity = strength <= 45 ? 255 : Math.Max(0, (100 - strength) * 255 / 55);
                        if (opacity < 255)
                        {
                            row[i] = RemoveSpill(row[i], opacity, 255);
                            row[i + 1] = RemoveSpill(row[i + 1], opacity, 0);
                            row[i + 2] = RemoveSpill(row[i + 2], opacity, 255);
                        }

                        if (overlay != null)
                            DespillFoliage(row, i);

                        if (copyOverlay && i >= cropStart && i < cropEnd)
                        {
                            int cropIndex = i - cropStart;
                            overlayRow[cropIndex] = row[i];
                            overlayRow[cropIndex + 1] = row[i + 1];
                            overlayRow[cropIndex + 2] = row[i + 2];
                            overlayRow[cropIndex + 3] = (byte)(row[i + 3] * opacity / 255);
                        }

                        if (opacity < 255)
                        {
                            row[i] = (byte)(row[i] * opacity / 255);
                            row[i + 1] = (byte)(row[i + 1] * opacity / 255);
                            row[i + 2] = (byte)(row[i + 2] * opacity / 255);
                        }
                    }

                    Marshal.Copy(row, 0, source, row.Length);
                    if (copyOverlay)
                        Marshal.Copy(overlayRow, 0, RowAddress(overlay, y - aperture.Top), overlayRow.Length);
                }
            }
            finally
            {
                if (overlay != null) foreground.UnlockBits(overlay);
            }
        }

        private static int MagentaStrength(int red, int green, int blue)
        {
            if (Math.Abs(red - blue) > 115) return 0;
            return Math.Min(red, blue) - green;
        }

        private static byte RemoveSpill(int channel, int opacity, int keyChannel)
        {
            if (opacity == 0) return 0;
            int unmixed = (channel * 255 - keyChannel * (255 - opacity)) / opacity;
            return (byte)Math.Max(0, Math.Min(255, unmixed));
        }

        private static void DespillFoliage(byte[] row, int pixel)
        {
            int green = row[pixel + 1];
            int blue = row[pixel];
            int red = row[pixel + 2];
            int tolerance = Math.Max(5, green / 6);
            if (Math.Min(blue, red) < green - tolerance) return;

            // Keep warm foliage where blue is distinct from green, and remove neutral pink edge spill.
            row[pixel] = (byte)Math.Min(blue, green);
            row[pixel + 2] = (byte)Math.Min(red, green);
        }

        private static IntPtr RowAddress(BitmapData bitmap, int row)
        {
            return IntPtr.Add(bitmap.Scan0, checked(row * bitmap.Stride));
        }

        public void Dispose()
        {
            if (Foreground != null)
            {
                Foreground.Dispose();
                Foreground = null;
            }
            if (Background != null)
            {
                Background.Dispose();
                Background = null;
            }
        }
    }
}
