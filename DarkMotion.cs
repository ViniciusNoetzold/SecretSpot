using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SecretSpot
{
    internal static class DarkMotion
    {
        private const PixelFormat Format = PixelFormat.Format32bppPArgb;
        private const double Turn = 2 * Math.PI;

        public static Bitmap CreateBackground(Size size)
        {
            if (size.Width <= 0 || size.Height <= 0) throw new ArgumentOutOfRangeException("size");

            var background = new Bitmap(size.Width, size.Height, Format);
            try
            {
                FillBackground(background);
                return background;
            }
            catch
            {
                background.Dispose();
                throw;
            }
        }

        public static void Draw(Graphics graphics, Rectangle displayBounds, Rectangle protectedArea, double seconds)
        {
            if (graphics == null) throw new ArgumentNullException("graphics");
            if (displayBounds.Width <= 0 || displayBounds.Height <= 0) return;
            if (double.IsNaN(seconds) || double.IsInfinity(seconds)) seconds = 0;

            int shortSide = Math.Min(displayBounds.Width, displayBounds.Height);
            int margin = Math.Max(12, Math.Min(26, shortSide / 56));
            Rectangle guard = Rectangle.Empty;
            if (protectedArea.Width > 0 && protectedArea.Height > 0)
            {
                guard = Rectangle.Inflate(protectedArea, margin, margin);
                if (guard.Contains(displayBounds)) return;
            }

            // These transparent ribbons have intentionally soft detail, so a smaller raster keeps
            // painting lightweight. The separate background is rendered directly at monitor size.
            double scale = Math.Min(1, 768.0 / Math.Max(displayBounds.Width, displayBounds.Height));
            int width = Math.Max(1, (int)Math.Round(displayBounds.Width * scale));
            int height = Math.Max(1, (int)Math.Round(displayBounds.Height * scale));
            using (var ribbons = new Bitmap(width, height, Format))
            {
                FillRibbons(ribbons, displayBounds, guard, Math.Max(52, Math.Min(112, shortSide / 10)), seconds);
                GraphicsState state = graphics.Save();
                try
                {
                    graphics.SetClip(displayBounds, CombineMode.Intersect);
                    if (!guard.IsEmpty) graphics.SetClip(guard, CombineMode.Exclude);
                    graphics.CompositingMode = CompositingMode.SourceOver;
                    graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.DrawImage(ribbons, displayBounds, 0, 0, width, height, GraphicsUnit.Pixel);
                }
                finally
                {
                    graphics.Restore(state);
                }
            }
        }

        private static void FillBackground(Bitmap image)
        {
            var row = new byte[checked(image.Width * 4)];
            BitmapData target = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.WriteOnly, Format);
            try
            {
                for (int y = 0; y < target.Height; y++)
                {
                    double v = (y + 0.5) / target.Height;
                    for (int x = 0; x < target.Width; x++)
                    {
                        double u = (x + 0.5) / target.Width;
                        double indigo = Glow(u, v, 0.24, 0.34, 0.57, 0.73);
                        double teal = Glow(u, v, 0.79, 0.73, 0.46, 0.54);
                        double blue = Glow(u, v, 0.63, 0.51, 0.58, 0.74);
                        double vignette = 1.35 * Square(u - 0.5) + 1.5 * Square(v - 0.5);
                        double dither = (((x * 43) ^ (y * 59)) & 15) / 16.0 - 0.5;

                        int pixel = x * 4;
                        row[pixel] = ToByte(29 + 15 * indigo + 12 * teal + 10 * blue - 12 * vignette + dither);
                        row[pixel + 1] = ToByte(19 + 4 * indigo + 14 * teal + 7 * blue - 9 * vignette + dither);
                        row[pixel + 2] = ToByte(15 + 9 * indigo + 2 * teal + blue - 6 * vignette + dither);
                        row[pixel + 3] = 255;
                    }
                    Marshal.Copy(row, 0, IntPtr.Add(target.Scan0, checked(y * target.Stride)), row.Length);
                }
            }
            finally
            {
                image.UnlockBits(target);
            }
        }

        private static void FillRibbons(Bitmap image, Rectangle display, Rectangle guard, int fade, double seconds)
        {
            var row = new byte[checked(image.Width * 4)];
            var columns = RibbonsByColumn(image.Width, display, guard, seconds);
            BitmapData target = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.WriteOnly, Format);
            try
            {
                for (int y = 0; y < target.Height; y++)
                {
                    Array.Clear(row, 0, row.Length);
                    double v = (y + 0.5) / target.Height;
                    double verticalDistance = guard.IsEmpty ? fade : Distance(display.Top + v * display.Height, guard.Top, guard.Bottom);
                    for (int x = 0; x < target.Width; x++)
                    {
                        RibbonColumn curve = columns[x];
                        double distanceSquared = Square(curve.GuardDistance) + Square(verticalDistance);
                        if (distanceSquared == 0) continue;

                        double cyanDelta = v - curve.Cyan;
                        double silverDelta = cyanDelta + curve.Width * 0.43;
                        double lavenderDelta = v - curve.Lavender;
                        double cyan = 0.080 * Band(cyanDelta, curve.Width * 2.6)
                            + 0.21 * Band(cyanDelta, curve.Width);
                        double lavender = 0.07 * Band(lavenderDelta, 0.14) + 0.15 * Band(lavenderDelta, 0.048)
                            + 0.044 * Band(lavenderDelta - 0.018, 0.014);
                        double silver = curve.Highlight * (0.16 * Band(silverDelta, 0.012) + 0.065 * Band(silverDelta, 0.039));
                        if (cyan + lavender + silver == 0) continue;

                        double mask = curve.Envelope;
                        if (distanceSquared < fade * fade) mask *= Ease(Math.Sqrt(distanceSquared) / fade);
                        int pixel = x * 4;
                        row[pixel] = ToByte(mask * (cyan * 150 + lavender * 174 + silver * 184));
                        row[pixel + 1] = ToByte(mask * (cyan * 127 + lavender * 103 + silver * 155));
                        row[pixel + 2] = ToByte(mask * (cyan * 53 + lavender * 115 + silver * 112));
                        row[pixel + 3] = ToByte(mask * (cyan + lavender + silver) * 255);
                    }
                    Marshal.Copy(row, 0, IntPtr.Add(target.Scan0, checked(y * target.Stride)), row.Length);
                }
            }
            finally
            {
                image.UnlockBits(target);
            }
        }

        private static RibbonColumn[] RibbonsByColumn(int width, Rectangle display, Rectangle guard, double seconds)
        {
            double current = Math.Sin((seconds % 29) * Turn / 29);
            double drift = Math.Cos((seconds % 24) * Turn / 24);
            var result = new RibbonColumn[width];
            for (int x = 0; x < width; x++)
            {
                double u = (x + 0.5) / width;
                result[x] = new RibbonColumn
                {
                    Cyan = 0.59 + 0.105 * Math.Sin(u * 5.2 + 0.42 + 0.28 * current) - 0.13 * (u - 0.42) + 0.013 * drift,
                    Lavender = 0.584 + 0.126 * Math.Sin(u * 5.9 + 1.83 - 0.24 * drift) + 0.09 * (u - 0.50) + 0.012 * current,
                    Width = 0.044 + 0.017 * Math.Cos(u * 5.8 + 0.5 * drift),
                    Highlight = Band(u - 0.72 - 0.04 * current, 0.37),
                    Envelope = Ease((u + 0.03) / 0.43) * Ease((1.08 - u) / 0.38),
                    GuardDistance = guard.IsEmpty ? 0 : Distance(display.Left + u * display.Width, guard.Left, guard.Right)
                };
            }

            return result;
        }

        private static double Glow(double x, double y, double centerX, double centerY, double radiusX, double radiusY)
        {
            return Math.Exp(-Square((x - centerX) / radiusX) - Square((y - centerY) / radiusY));
        }

        private static double Band(double offset, double width)
        {
            return Ease(1 - Math.Abs(offset) / width);
        }

        private static double Ease(double value)
        {
            if (value <= 0) return 0;
            if (value >= 1) return 1;
            return value * value * (3 - 2 * value);
        }

        private static double Distance(double value, int first, int last)
        {
            return Math.Max(0, Math.Max(first - value, value - last));
        }

        private static double Square(double value) { return value * value; }

        private static byte ToByte(double value) { return (byte)Math.Max(0, Math.Min(255, value + 0.5)); }

        private struct RibbonColumn
        {
            public double Cyan;
            public double Lavender;
            public double Width;
            public double Highlight;
            public double Envelope;
            public double GuardDistance;
        }
    }
}
