using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SecretSpot
{
    internal sealed class SceneOverlay : IDisposable
    {
        private const uint PerPixelAlpha = 2;
        private const byte SourceHasAlpha = 1;
        private const int HideWindow = 0;
        private static readonly IntPtr InvalidGdiObject = new IntPtr(-1);

        private OverlayWindow window;
        private Size surfaceSize;
        private Bitmap surfaceForeground;
        private int surfaceBrightness;
        private int surfaceTint;
        private bool hasSurface;
        private bool disposed;

        public bool Show(IntPtr game, Rectangle bounds, Bitmap foreground, int brightness)
        {
            return Show(game, bounds, foreground, brightness, Color.Black);
        }

        public bool Show(IntPtr game, Rectangle bounds, Bitmap foreground, int brightness, Color tint)
        {
            if (disposed || game == IntPtr.Zero || bounds.Width <= 0 || bounds.Height <= 0)
            {
                Hide();
                return false;
            }

            brightness = Math.Max(0, Math.Min(100, brightness));
            if (foreground == null && brightness == 100)
            {
                Hide();
                return true;
            }

            int tintRgb = brightness == 100 ? 0 : tint.ToArgb() & 0x00FFFFFF;
            try
            {
                if (window == null)
                    window = new OverlayWindow();

                if (!hasSurface || surfaceSize != bounds.Size || surfaceForeground != foreground
                    || surfaceBrightness != brightness || surfaceTint != tintRgb)
                {
                    if (!Upload(bounds, foreground, brightness, tint))
                    {
                        Hide();
                        return false;
                    }

                    hasSurface = true;
                    surfaceSize = bounds.Size;
                    surfaceForeground = foreground;
                    surfaceBrightness = brightness;
                    surfaceTint = tintRgb;
                }

                if (WindowInterop.PlaceAbove(window.Handle, game, bounds.Location))
                    return true;
            }
            catch (Win32Exception) { }
            catch (ArgumentException) { }
            catch (ExternalException) { }
            catch (OutOfMemoryException) { }

            Hide();
            return false;
        }

        // The overlay window while it is on screen, so the corner cat can stack right above it.
        public IntPtr VisibleWindow
        {
            get { return window != null && IsWindowVisible(window.Handle) ? window.Handle : IntPtr.Zero; }
        }

        public void Hide()
        {
            if (window != null && IsWindowVisible(window.Handle))
                ShowWindow(window.Handle, HideWindow);
        }

        public void Dispose()
        {
            if (window != null)
            {
                window.DestroyHandle();
                window = null;
            }

            surfaceForeground = null;
            disposed = true;
        }

        private bool Upload(Rectangle bounds, Bitmap foreground, int brightness, Color tint)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero)
                return false;

            IntPtr surface = IntPtr.Zero;
            IntPtr previous = IntPtr.Zero;
            IntPtr memory = CreateCompatibleDC(screen);
            try
            {
                if (memory == IntPtr.Zero)
                    return false;

                var info = new BitmapInfoHeader
                {
                    HeaderSize = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader)),
                    Width = bounds.Width,
                    Height = -bounds.Height,
                    Planes = 1,
                    BitCount = 32
                };
                IntPtr pixels;
                surface = CreateDIBSection(screen, ref info, 0, out pixels, IntPtr.Zero, 0);
                if (surface == IntPtr.Zero || pixels == IntPtr.Zero)
                    return false;

                using (var canvas = new Bitmap(bounds.Width, bounds.Height, bounds.Width * 4, PixelFormat.Format32bppPArgb, pixels))
                    PaintSurface(canvas, foreground, brightness, tint);

                previous = SelectObject(memory, surface);
                if (previous == IntPtr.Zero || previous == InvalidGdiObject)
                    return false;

                var destination = bounds.Location;
                var size = bounds.Size;
                var origin = Point.Empty;
                var blend = new BlendFunction { ConstantAlpha = 255, AlphaFormat = SourceHasAlpha };
                return UpdateLayeredWindow(window.Handle, screen, ref destination, ref size,
                    memory, ref origin, 0, ref blend, PerPixelAlpha);
            }
            finally
            {
                if (previous != IntPtr.Zero && previous != InvalidGdiObject)
                    SelectObject(memory, previous);
                if (surface != IntPtr.Zero)
                    DeleteObject(surface);
                if (memory != IntPtr.Zero)
                    DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }

        private static void PaintSurface(Bitmap canvas, Bitmap foreground, int brightness, Color tint)
        {
            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                int opacity = ((100 - brightness) * 255 + 50) / 100;
                graphics.Clear(Color.FromArgb(opacity, tint));
                if (foreground == null)
                    return;

                if (foreground.Size == canvas.Size)
                {
                    graphics.DrawImageUnscaled(foreground, 0, 0);
                }
                else
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    var destination = new Rectangle(Point.Empty, canvas.Size);
                    graphics.DrawImage(foreground, destination, 0, 0, foreground.Width, foreground.Height, GraphicsUnit.Pixel);
                }
            }
        }

        private sealed class OverlayWindow : NativeWindow
        {
            private const int Popup = unchecked((int)0x80000000);
            private const int Transparent = 0x00000020;
            private const int ToolWindow = 0x00000080;
            private const int Layered = 0x00080000;
            private const int NoActivate = 0x08000000;
            private const int NonClientHitTest = 0x0084;
            private const int MouseActivate = 0x0021;
            private const int HitTransparent = -1;
            private const int DoNotActivate = 3;

            public OverlayWindow()
            {
                CreateHandle(new CreateParams
                {
                    Style = Popup,
                    ExStyle = Transparent | ToolWindow | Layered | NoActivate,
                    Width = 1,
                    Height = 1
                });
            }

            protected override void WndProc(ref Message message)
            {
                if (message.Msg == NonClientHitTest)
                    message.Result = new IntPtr(HitTransparent);
                else if (message.Msg == MouseActivate)
                    message.Result = new IntPtr(DoNotActivate);
                else
                    base.WndProc(ref message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public uint HeaderSize;
            public int Width;
            public int Height;
            public ushort Planes;
            public ushort BitCount;
            public uint Compression;
            public uint ImageSize;
            public int XResolution;
            public int YResolution;
            public uint ColorsUsed;
            public uint ImportantColors;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BlendFunction
        {
            public byte Operation;
            public byte Flags;
            public byte ConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr deviceContext);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr desktop, ref Point destination,
            ref Size size, IntPtr source, ref Point origin, uint colorKey, ref BlendFunction blend, uint flags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr deviceContext);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateDIBSection(IntPtr deviceContext, ref BitmapInfoHeader info, uint usage,
            out IntPtr pixels, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr item);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr item);
    }
}
