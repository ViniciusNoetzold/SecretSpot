using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SecretSpot
{
    internal sealed class AmbientComposition : IDisposable
    {
        private const PixelFormat Format = PixelFormat.Format32bppPArgb;
        private const int BytesPerPixel = 4;

        public Bitmap Canvas { get; private set; }
        public Bitmap Feathered { get; private set; }
        public Bitmap Opaque { get; private set; }
        public Color Tint { get; private set; }
        public Rectangle MonitorBounds { get; private set; }
        public Rectangle GameBounds { get; private set; }
        public Rectangle ContentBounds { get; private set; }

        public AmbientComposition(Bitmap background, RectangleF projectedImage, Rectangle monitorBounds, Rectangle gameBounds)
        {
            if (background == null) throw new ArgumentNullException("background");
            if (monitorBounds.Width <= 0 || monitorBounds.Height <= 0) throw new ArgumentOutOfRangeException("monitorBounds");
            if (gameBounds.Width <= 0 || gameBounds.Height <= 0 || !monitorBounds.Contains(gameBounds))
                throw new ArgumentOutOfRangeException("gameBounds");
            if (projectedImage.IsEmpty) throw new ArgumentOutOfRangeException("projectedImage");

            MonitorBounds = monitorBounds;
            try
            {
                Canvas = new Bitmap(monitorBounds.Width, monitorBounds.Height, Format);
                DrawCanvas(background, projectedImage, monitorBounds.Location);
                Reframe(gameBounds);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Reframe(Rectangle gameBounds)
        {
            Reframe(gameBounds, gameBounds);
        }

        public void Reframe(Rectangle gameBounds, Rectangle contentBounds)
        {
            contentBounds = Rectangle.Intersect(gameBounds, contentBounds);
            if (contentBounds.Width <= 0 || contentBounds.Height <= 0) contentBounds = gameBounds;
            if (GameBounds == gameBounds && ContentBounds == contentBounds) return;
            if (gameBounds.Width <= 0 || gameBounds.Height <= 0 || !MonitorBounds.Contains(gameBounds))
                throw new ArgumentOutOfRangeException("gameBounds");
            Rectangle local = gameBounds;
            local.Offset(-MonitorBounds.Left, -MonitorBounds.Top);
            Rectangle content = contentBounds;
            content.Offset(-gameBounds.Left, -gameBounds.Top);
            Bitmap opaque = Canvas.Clone(local, Format);
            Bitmap feathered = null;
            Color tint;
            try
            {
                feathered = opaque.Clone(new Rectangle(Point.Empty, opaque.Size), Format);
                FeatherEdges(feathered, content);
                tint = RecommendTint(Canvas, local);
            }
            catch
            {
                if (feathered != null) feathered.Dispose();
                opaque.Dispose();
                throw;
            }
            if (Opaque != null) Opaque.Dispose();
            if (Feathered != null) Feathered.Dispose();
            Opaque = opaque;
            Feathered = feathered;
            Tint = tint;
            GameBounds = gameBounds;
            ContentBounds = contentBounds;
        }

        public static Color RecommendTint(Bitmap background, Rectangle sourceAperture)
        {
            if (background == null) throw new ArgumentNullException("background");

            var imageBounds = new Rectangle(Point.Empty, background.Size);
            Rectangle area = Rectangle.Intersect(imageBounds, sourceAperture);
            if (area.Width <= 0 || area.Height <= 0) area = imageBounds;

            int distance = Math.Max(1, Math.Min(area.Width, area.Height) / 48);
            int left = Math.Max(0, area.Left - distance);
            int top = Math.Max(0, area.Top - distance);
            int right = Math.Min(imageBounds.Right - 1, area.Right - 1 + distance);
            int bottom = Math.Min(imageBounds.Bottom - 1, area.Bottom - 1 + distance);
            const int samplesPerEdge = 32;
            int red = 0, green = 0, blue = 0, count = 0;
            Action<Color> add = sample =>
            {
                if (sample.A < 128) return;
                red += sample.R;
                green += sample.G;
                blue += sample.B;
                count++;
            };

            for (int sample = 0; sample < samplesPerEdge; sample++)
            {
                int x = area.Left + (2 * sample + 1) * area.Width / (2 * samplesPerEdge);
                int y = area.Top + (2 * sample + 1) * area.Height / (2 * samplesPerEdge);
                add(background.GetPixel(x, top));
                add(background.GetPixel(x, bottom));
                add(background.GetPixel(left, y));
                add(background.GetPixel(right, y));
            }

            if (count == 0) return Color.Black;
            double shade = 0.45 / count;
            return Color.FromArgb((int)Math.Round(red * shade), (int)Math.Round(green * shade), (int)Math.Round(blue * shade));
        }

        private void DrawCanvas(Bitmap background, RectangleF projectedImage, Point origin)
        {
            projectedImage.Offset(-origin.X, -origin.Y);
            using (Graphics graphics = Graphics.FromImage(Canvas))
            {
                graphics.Clear(Color.FromArgb(12, 13, 12));
                graphics.PageUnit = GraphicsUnit.Pixel;
                if (projectedImage.Size == background.Size && projectedImage.X == Math.Floor(projectedImage.X)
                    && projectedImage.Y == Math.Floor(projectedImage.Y))
                {
                    graphics.DrawImageUnscaled(background, (int)projectedImage.X, (int)projectedImage.Y);
                    return;
                }

                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                using (var edges = new ImageAttributes())
                {
                    edges.SetWrapMode(WrapMode.TileFlipXY);
                    graphics.DrawImage(background, new[] { projectedImage.Location,
                        new PointF(projectedImage.Right, projectedImage.Top), new PointF(projectedImage.Left, projectedImage.Bottom) },
                        new RectangleF(0, 0, background.Width, background.Height), GraphicsUnit.Pixel, edges);
                }
            }
        }

        private static void FeatherEdges(Bitmap image, Rectangle content)
        {
            int shortestSide = Math.Min(content.Width, content.Height);
            int band = Math.Min(Math.Min(32, Math.Max(24, shortestSide / 20)), Math.Max(1, shortestSide / 2));
            var opacity = new byte[band + 1];
            for (int distance = 0; distance < band; distance++)
            {
                double t = distance / (double)band;
                double smooth = t * t * (3 - 2 * t);
                opacity[distance] = (byte)Math.Round(255 * (1 - smooth));
            }

            var row = new byte[checked(image.Width * BytesPerPixel)];
            BitmapData data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadWrite, Format);
            try
            {
                for (int y = 0; y < data.Height; y++)
                {
                    IntPtr address = IntPtr.Add(data.Scan0, checked(y * data.Stride));
                    Marshal.Copy(address, row, 0, row.Length);
                    int verticalDistance = Math.Min(y - content.Top, content.Bottom - y - 1);
                    for (int x = 0; x < data.Width; x++)
                    {
                        int edgeDistance = Math.Min(verticalDistance, Math.Min(x - content.Left, content.Right - x - 1));
                        int alpha = opacity[Math.Max(0, Math.Min(band, edgeDistance))];
                        int offset = x * BytesPerPixel;
                        row[offset] = (byte)((row[offset] * alpha + 127) / 255);
                        row[offset + 1] = (byte)((row[offset + 1] * alpha + 127) / 255);
                        row[offset + 2] = (byte)((row[offset + 2] * alpha + 127) / 255);
                        row[offset + 3] = (byte)alpha;
                    }
                    Marshal.Copy(row, 0, address, row.Length);
                }
            }
            finally
            {
                image.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            if (Feathered != null) Feathered.Dispose();
            if (Opaque != null) Opaque.Dispose();
            if (Canvas != null) Canvas.Dispose();
            Feathered = null;
            Opaque = null;
            Canvas = null;
        }
    }
}
