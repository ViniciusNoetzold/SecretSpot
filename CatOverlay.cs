using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SecretSpot
{
    // Where the overlay sits over a game. On the desktop it stays where the player drags it.
    public enum CatPlacement { BottomRight, BottomLeft, TopRight, TopLeft, BesideRight, BesideLeft }
    public enum CatSize { Small, Medium, Large }

    // Turns input into the cat's pose, with easing so the paws travel instead of teleporting.
    internal sealed class CatRig
    {
        private readonly CatPose rendered = new CatPose();
        private readonly Random random = new Random();
        private bool started;
        private bool everRendered;
        private int lastTick;
        private int keyPresses;
        private int clicks;
        private float driftX;
        private float driftY;
        private int blinkAt;
        private int nextBlink;

        public CatRig()
        {
            Pose = new CatPose();
        }

        public CatPose Pose { get; private set; }

        public void Reset()
        {
            Pose = new CatPose();
            started = false;
            everRendered = false;
            driftX = 0;
            driftY = 0;
        }

        // Returns true when the pose moved enough since the last frame that was drawn.
        public bool Update(CatInput input, int[] tracked, bool active, Rectangle cursorArea, int now)
        {
            float elapsed = started ? Math.Max(0, Math.Min(0.1f, unchecked(now - lastTick) / 1000f)) : 0.016f;
            if (!started)
            {
                keyPresses = input.KeyPresses;
                clicks = input.Clicks;
                nextBlink = now + random.Next(2000, 5000);
            }
            started = true;
            lastTick = now;
            input.Pump(now, tracked);

            CatPose pose = Pose;
            pose.LitKeys.Clear();
            int key = active ? input.LatestKey(tracked, pose.LitKeys) : 0;
            bool newKey = input.KeyPresses != keyPresses && active;
            bool newClick = input.Clicks != clicks && active;
            keyPresses = input.KeyPresses;
            clicks = input.Clicks;

            PointF paw = CatArt.RestPaw, center;
            float lift = 1;
            if (key != 0 && CatArt.TryGetPawTarget(key, out paw, out center))
            {
                lift = 0;
                if (newKey)
                {
                    pose.Tap = 1;
                    pose.TapX = center.X;
                    pose.TapY = center.Y;
                }
            }
            else paw = CatArt.RestPaw;
            float follow = Ease(elapsed, 30);
            pose.PawX += (paw.X - pose.PawX) * follow;
            pose.PawY += (paw.Y - pose.PawY) * follow;
            // The paw slams down fast and lifts back a little slower.
            pose.PawLift += (lift - pose.PawLift) * Ease(elapsed, lift < pose.PawLift ? 34 : 12);
            pose.Tap = Math.Max(0, pose.Tap - elapsed * 5.5f);
            pose.Squint = newKey || newClick ? 1 : Math.Max(0, pose.Squint - elapsed * 2.8f);

            pose.LeftButton = active && input.IsButtonDown(0);
            pose.RightButton = active && input.IsButtonDown(1);
            pose.MiddleButton = active && input.IsButtonDown(2);
            pose.BackButton = active && input.IsButtonDown(3);
            pose.ForwardButton = active && input.IsButtonDown(4);
            pose.Wheel = active ? input.WheelDirection(now) : 0;
            float pressing = pose.LeftButton || pose.RightButton || pose.MiddleButton || pose.BackButton || pose.ForwardButton ? 1 : 0;
            pose.MousePress += (pressing - pose.MousePress) * Ease(elapsed, 40);

            int dx, dy;
            input.TakeMouseDelta(out dx, out dy);
            float targetX = 0, targetY = 0;
            Point cursor;
            if (active && cursorArea.Width > 0 && cursorArea.Height > 0 && VisibleCursor(out cursor))
            {
                // A visible cursor is followed for real: the mouse sits where the cursor is in the game.
                targetX = Clamp((cursor.X - cursorArea.X) / (float)cursorArea.Width * 2 - 1);
                targetY = Clamp((cursor.Y - cursorArea.Y) / (float)cursorArea.Height * 2 - 1);
                driftX = targetX;
                driftY = targetY;
            }
            else if (active)
            {
                // Hidden cursor (camera control in 3D games): move with the motion, then drift back to centre.
                float decay = (float)Math.Exp(-elapsed * 4.5);
                driftX = Clamp(driftX * decay + dx / 360f);
                driftY = Clamp(driftY * decay + dy / 360f);
                targetX = driftX;
                targetY = driftY;
            }
            else
            {
                driftX = 0;
                driftY = 0;
            }
            float glide = Ease(elapsed, 22);
            pose.MouseX += (targetX - pose.MouseX) * glide;
            pose.MouseY += (targetY - pose.MouseY) * glide;

            if (unchecked(now - nextBlink) >= 0)
            {
                blinkAt = now;
                nextBlink = now + random.Next(2600, 6500);
            }
            pose.EyesClosed = unchecked(now - blinkAt) < 140 && unchecked(now - blinkAt) >= 0 && blinkAt != 0;

            if (everRendered && pose.LooksLike(rendered)) return false;
            pose.CopyTo(rendered);
            everRendered = true;
            return true;
        }

        private static float Ease(float elapsed, float rate)
        {
            return 1 - (float)Math.Exp(-elapsed * rate);
        }

        private static float Clamp(float value)
        {
            return Math.Max(-1, Math.Min(1, value));
        }

        private static bool VisibleCursor(out Point position)
        {
            var info = new CursorInfo { Size = Marshal.SizeOf(typeof(CursorInfo)) };
            bool shown = GetCursorInfo(ref info) && (info.Flags & 1) != 0 && info.Cursor != IntPtr.Zero;
            position = new Point(info.X, info.Y);
            return shown;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CursorInfo
        {
            public int Size;
            public int Flags;
            public IntPtr Cursor;
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref CursorInfo info);
    }

    // The overlay window, in one of two modes.
    // Game: a click-through layered window kept just above the game window (and above the wallpaper
    // overlay), so it hides, floats and restores together with the game.
    // Desktop ("Mostrar na tela"): above every window, even with no game open, reacting to any input.
    // It can be dragged anywhere and a right click asks for its menu.
    internal sealed class CatOverlay : IDisposable
    {
        private enum Mode { Off, Game, Desktop }

        private const int FrameInterval = 15;
        private const int OrderCheckInterval = 200;
        private const int TopmostCheckInterval = 1000;
        private const int HideWindow = 0;
        private static readonly IntPtr TopmostWindow = new IntPtr(-1);
        private const uint NoSize = 0x0001;
        private const uint NoMove = 0x0002;
        private const uint NoActivate = 0x0010;
        private const uint ShowFlag = 0x0040;
        private readonly CatInput input;
        private readonly CatRig rig = new CatRig();
        private readonly Timer timer;
        private LayeredWindow window;
        private NativeWindow menuOwner;
        private CatSurface surface;
        private Mode mode;
        private IntPtr game;
        private uint gameProcess;
        private Func<Rectangle> gameArea;
        private Func<IntPtr> anchor;
        private CatPlacement placement;
        private CatSize size;
        private OverlayArt art = OverlayArt.Cat;
        private byte alpha = 255;
        private bool locked;
        private Point location;
        private Point desktopSpot;
        private bool shown;
        private bool painted;
        private int nextOrderCheck;
        private bool disposed;

        // The top-left corner the player dropped the desktop overlay at.
        public event Action<Point> Moved = delegate { };
        // A right click on the desktop overlay, with the cursor position.
        public event Action<Point> MenuRequested = delegate { };

        public CatOverlay(CatInput input)
        {
            this.input = input;
            timer = new Timer { Interval = FrameInterval };
            timer.Tick += delegate { Step(); };
        }

        // How it looks wherever it is: style, size, the keys it shows, opacity in percent and, on the
        // desktop, whether it is locked in place with every click going through it.
        public void Configure(CatStyle style, CatSize scale, int[] keys, int opacity, bool locks)
        {
            if (disposed) return;
            size = scale;
            if (!art.Matches(style, keys))
            {
                art = OverlayArt.For(style, keys);
                if (surface != null) surface.Dispose();
                surface = null;
                painted = false;
            }
            byte next = (byte)Math.Round(255 * Math.Max(20, Math.Min(100, opacity)) / 100.0);
            if (next != alpha)
            {
                alpha = next;
                painted = false;
            }
            if (locks != locked)
            {
                locked = locks;
                // The window styles decide whether clicks reach it, so a new window takes the change.
                if (mode == Mode.Desktop) Rebuild();
            }
        }

        public void Follow(IntPtr gameWindow, Func<Rectangle> area, Func<IntPtr> above, CatPlacement where)
        {
            if (disposed || gameWindow == IntPtr.Zero) return;
            Enter(Mode.Game);
            gameArea = area;
            anchor = above;
            placement = where;
            if (game != gameWindow)
            {
                game = gameWindow;
                gameProcess = WindowInterop.GetProcessId(gameWindow);
                rig.Reset();
                painted = false;
            }
            nextOrderCheck = Environment.TickCount;
            Step();
        }

        // Puts the overlay on the desktop with its top-left corner at spot, or above the taskbar at
        // the bottom right when there is none. While it stays out, later calls keep where it was dragged.
        public void Float(Point? spot)
        {
            if (disposed) return;
            if (mode != Mode.Desktop)
            {
                Enter(Mode.Desktop);
                desktopSpot = spot ?? DefaultSpot(size, art);
                rig.Reset();
                painted = false;
            }
            nextOrderCheck = Environment.TickCount;
            Step();
        }

        public void Stop()
        {
            Enter(Mode.Off);
        }

        public void Dispose()
        {
            if (disposed) return;
            Stop();
            disposed = true;
            timer.Dispose();
            if (surface != null) surface.Dispose();
            surface = null;
            if (window != null) window.DestroyHandle();
            window = null;
            if (menuOwner != null) menuOwner.DestroyHandle();
            menuOwner = null;
        }

        internal static Rectangle Layout(Rectangle area, Rectangle display, CatPlacement placement, CatSize scale, OverlayArt look)
        {
            double factor = scale == CatSize.Small ? 0.17 : scale == CatSize.Large ? 0.31 : 0.23;
            double reference = Math.Min(area.Width, area.Height * 16.0 / 9.0);
            int width = (int)Math.Round(Math.Max(150, Math.Min(560, reference * factor)));
            int margin = Math.Max(4, width / 40);
            bool beside = placement == CatPlacement.BesideRight || placement == CatPlacement.BesideLeft;
            if (!beside) width = Math.Min(width, Math.Max(60, area.Width - 2 * margin));
            int height = (int)Math.Round(width * look.Height / look.Width);
            if (!beside && height > area.Height - 2 * margin)
            {
                height = Math.Max(40, area.Height - 2 * margin);
                width = (int)Math.Round(height * look.Width / look.Height);
            }

            int bottom = area.Bottom - height - margin;
            if (placement == CatPlacement.BesideRight && area.Right + margin + width <= display.Right)
                return new Rectangle(area.Right + margin, Math.Max(display.Top, area.Bottom - height), width, height);
            if (placement == CatPlacement.BesideLeft && area.Left - margin - width >= display.Left)
                return new Rectangle(area.Left - margin - width, Math.Max(display.Top, area.Bottom - height), width, height);
            // No room beside the game on this monitor: sit inside the matching bottom corner instead.
            switch (placement)
            {
                case CatPlacement.BottomLeft:
                case CatPlacement.BesideLeft:
                    return new Rectangle(area.Left + margin, bottom, width, height);
                case CatPlacement.TopRight:
                    return new Rectangle(area.Right - width - margin, area.Top + margin, width, height);
                case CatPlacement.TopLeft:
                    return new Rectangle(area.Left + margin, area.Top + margin, width, height);
                default:
                    return new Rectangle(area.Right - width - margin, bottom, width, height);
            }
        }

        // On the desktop the size follows the monitor, a little smaller than over a game.
        internal static Size DesktopSize(Rectangle display, CatSize scale, OverlayArt look)
        {
            double factor = scale == CatSize.Small ? 0.12 : scale == CatSize.Large ? 0.22 : 0.16;
            double reference = Math.Min(display.Width, display.Height * 16.0 / 9.0);
            int width = (int)Math.Round(Math.Max(150, Math.Min(560, reference * factor)));
            return new Size(width, (int)Math.Round(width * look.Height / look.Width));
        }

        // Whole on one monitor: a drop half off the screen, or a monitor that went away, pulls it back.
        internal static Rectangle KeepOnScreen(Rectangle bounds, Rectangle display)
        {
            int x = Math.Max(display.Left, Math.Min(bounds.X, display.Right - bounds.Width));
            int y = Math.Max(display.Top, Math.Min(bounds.Y, display.Bottom - bounds.Height));
            return new Rectangle(x, y, bounds.Width, bounds.Height);
        }

        private static Point DefaultSpot(CatSize scale, OverlayArt look)
        {
            Screen screen = Screen.PrimaryScreen;
            Rectangle free = screen.WorkingArea;
            Size wanted = DesktopSize(screen.Bounds, scale, look);
            int margin = Math.Max(8, wanted.Width / 16);
            return new Point(free.Right - wanted.Width - margin, free.Bottom - wanted.Height - margin);
        }

        private void Enter(Mode next)
        {
            if (mode == next) return;
            Mode previous = mode;
            mode = next;
            if (previous == Mode.Off)
            {
                input.Acquire();
                timer.Start();
            }
            else Rebuild();
            if (next == Mode.Off)
            {
                timer.Stop();
                input.Release();
            }
            game = IntPtr.Zero;
            gameProcess = 0;
        }

        // Each mode has its own window: click-through over a game, draggable on the desktop unless locked.
        private void Rebuild()
        {
            Hide();
            if (window != null) window.DestroyHandle();
            window = null;
            painted = false;
        }

        private void Step()
        {
            if (disposed || mode == Mode.Off) return;
            int now = Environment.TickCount;
            try
            {
                if (mode == Mode.Desktop) StepDesktop(now);
                else StepGame(now);
            }
            catch (Win32Exception) { Hide(); }
            catch (ArgumentException) { Hide(); }
            catch (ExternalException) { Hide(); }
            catch (OutOfMemoryException) { Hide(); }
        }

        private void StepGame(int now)
        {
            if (WindowInterop.GetProcessId(game) != gameProcess || gameProcess == 0 || WindowInterop.IsRecessed(game))
            {
                // The recess shortcut, minimize or a closed game: the overlay leaves with the window and returns with it.
                Hide();
                nextOrderCheck = now;
                return;
            }
            Rectangle area = gameArea == null ? Rectangle.Empty : gameArea();
            if (area.Width < 80 || area.Height < 60)
            {
                Hide();
                nextOrderCheck = now;
                return;
            }

            bool beside = placement == CatPlacement.BesideRight || placement == CatPlacement.BesideLeft;
            Rectangle bounds = Layout(area, beside ? Screen.FromRectangle(area).Bounds : area, placement, size, art);
            if (!Render(bounds, ForegroundProcess() == gameProcess, area, now, false))
            {
                Hide();
                return;
            }

            // Stacking is checked a few times per second; a refused attempt waits for the next check.
            if (unchecked(now - nextOrderCheck) >= 0)
            {
                IntPtr target = anchor == null ? IntPtr.Zero : anchor();
                if (target == IntPtr.Zero) target = game;
                shown = WindowInterop.PlaceAbove(window.Handle, target, bounds.Location);
                // The wallpaper overlay can vanish between frames; stack on the game itself then.
                if (!shown && target != game) shown = WindowInterop.PlaceAbove(window.Handle, game, bounds.Location);
                nextOrderCheck = now + OrderCheckInterval;
                if (!shown) Hide();
            }
        }

        private void StepDesktop(int now)
        {
            Rectangle current;
            bool dragging = window != null && window.Moving;
            // While the player drags it, the window position belongs to Windows: follow it, never fight it.
            if (dragging && TryGetBounds(window.Handle, out current)) desktopSpot = current.Location;
            Size last = surface == null ? new Size(200, 120) : surface.Size;
            Screen screen = Screen.FromPoint(new Point(desktopSpot.X + last.Width / 2, desktopSpot.Y + last.Height / 2));
            var bounds = new Rectangle(desktopSpot, DesktopSize(screen.Bounds, size, art));
            if (!dragging)
            {
                bounds = KeepOnScreen(bounds, screen.Bounds);
                desktopSpot = bounds.Location;
            }
            if (!Render(bounds, true, screen.Bounds, now, dragging))
            {
                Hide();
                return;
            }
            if (!shown || unchecked(now - nextOrderCheck) >= 0)
            {
                // Checked again every second: another always-on-top window may have covered it.
                shown = SetWindowPos(window.Handle, TopmostWindow, 0, 0, 0, 0, NoMove | NoSize | NoActivate | ShowFlag);
                nextOrderCheck = now + TopmostCheckInterval;
            }
        }

        // Draws the pose when it changed and hands the frame to the window. In place keeps the window
        // where it is (during a drag); otherwise it goes to bounds.
        private bool Render(Rectangle bounds, bool active, Rectangle cursorArea, int now, bool inPlace)
        {
            bool changed = rig.Update(input, art.Keys, active, cursorArea, now);
            if (window == null)
            {
                window = new LayeredWindow(mode == Mode.Desktop, mode == Mode.Desktop && !locked);
                window.MoveEnded += OnMoveEnded;
                window.MenuRequested += RequestMenu;
                shown = false;
                painted = false;
            }
            if (surface == null || surface.Size != bounds.Size)
            {
                if (surface != null) surface.Dispose();
                surface = null;
                surface = new CatSurface(bounds.Size, art);
                painted = false;
            }

            bool moved = bounds.Location != location;
            if (!painted || changed) surface.Paint(rig.Pose);
            if (painted && !changed && !moved) return true;
            if (!surface.Present(window.Handle, inPlace ? (Point?)null : bounds.Location, alpha)) return false;
            painted = true;
            location = bounds.Location;
            return true;
        }

        // Like the tray icon: a menu only closes on a click elsewhere when a window of ours is in the
        // foreground, and the overlay itself never takes it. A hidden helper window does.
        private void RequestMenu()
        {
            if (menuOwner == null)
            {
                menuOwner = new NativeWindow();
                menuOwner.CreateHandle(new CreateParams());
            }
            SetForegroundWindow(menuOwner.Handle);
            MenuRequested(Cursor.Position);
        }

        private void OnMoveEnded()
        {
            Rectangle current;
            if (mode != Mode.Desktop || window == null || !TryGetBounds(window.Handle, out current)) return;
            desktopSpot = KeepOnScreen(current, Screen.FromRectangle(current).Bounds).Location;
            location = current.Location;
            Step();
            Moved(desktopSpot);
        }

        private void Hide()
        {
            shown = false;
            if (window != null && IsWindowVisible(window.Handle)) ShowWindow(window.Handle, HideWindow);
        }

        private static bool TryGetBounds(IntPtr handle, out Rectangle bounds)
        {
            NativeRectangle area;
            bool found = GetWindowRect(handle, out area);
            bounds = found ? Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom) : Rectangle.Empty;
            return found;
        }

        private static uint ForegroundProcess()
        {
            IntPtr foreground = GetForegroundWindow();
            return foreground == IntPtr.Zero ? 0 : WindowInterop.GetProcessId(foreground);
        }

        // Never activated and absent from Alt+Tab. Over a game every click goes through it; on the
        // desktop it is always on top and the whole picture works as a title bar for dragging, unless
        // the player locked it: then clicks go through it there too.
        private sealed class LayeredWindow : NativeWindow
        {
            private const int Popup = unchecked((int)0x80000000);
            private const int Topmost = 0x00000008;
            private const int Transparent = 0x00000020;
            private const int ToolWindow = 0x00000080;
            private const int Layered = 0x00080000;
            private const int NoActivateStyle = 0x08000000;
            private const int ContextMenu = 0x007B;
            private const int NonClientHitTest = 0x0084;
            private const int MouseActivate = 0x0021;
            private const int NonClientLeftDoubleClick = 0x00A3;
            private const int NonClientRightDown = 0x00A4;
            private const int NonClientRightUp = 0x00A5;
            private const int EnterSizeMove = 0x0231;
            private const int ExitSizeMove = 0x0232;
            private const int Caption = 2;
            private const int PassThrough = -1;
            private const int ActivateNever = 3;
            private readonly bool movable;

            public LayeredWindow(bool topmost, bool movable)
            {
                this.movable = movable;
                int extended = ToolWindow | Layered | NoActivateStyle | (topmost ? Topmost : 0) | (movable ? 0 : Transparent);
                CreateHandle(new CreateParams { Style = Popup, ExStyle = extended, Width = 1, Height = 1 });
            }

            public event Action MoveEnded = delegate { };
            public event Action MenuRequested = delegate { };
            public bool Moving { get; private set; }

            protected override void WndProc(ref Message message)
            {
                switch (message.Msg)
                {
                    case NonClientHitTest:
                        message.Result = new IntPtr(movable ? Caption : PassThrough);
                        return;
                    case MouseActivate:
                        message.Result = new IntPtr(ActivateNever);
                        return;
                    case EnterSizeMove:
                        Moving = true;
                        break;
                    case ExitSizeMove:
                        Moving = false;
                        base.WndProc(ref message);
                        MoveEnded();
                        return;
                    // No window menu and no maximize on double click: the right click opens our menu.
                    case NonClientRightDown:
                    case NonClientLeftDoubleClick:
                    case ContextMenu:
                        return;
                    case NonClientRightUp:
                        MenuRequested();
                        return;
                }
                base.WndProc(ref message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativeRectangle area);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
    }

    // A 32-bit premultiplied surface kept between frames. The still parts are drawn once per size.
    internal sealed class CatSurface : IDisposable
    {
        private const uint PerPixelAlpha = 2;
        private static readonly IntPtr InvalidGdiObject = new IntPtr(-1);
        private readonly IntPtr memory;
        private readonly IntPtr section;
        private readonly IntPtr previous;
        private readonly Bitmap canvas;
        private readonly Bitmap still;
        private readonly OverlayArt art;

        public CatSurface(Size size, OverlayArt art)
        {
            Size = size;
            this.art = art;
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) throw new Win32Exception();
            try
            {
                memory = CreateCompatibleDC(screen);
                if (memory == IntPtr.Zero) throw new Win32Exception();
                var info = new BitmapInfoHeader {
                    HeaderSize = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader)),
                    Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32
                };
                IntPtr pixels;
                section = CreateDIBSection(screen, ref info, 0, out pixels, IntPtr.Zero, 0);
                if (section == IntPtr.Zero || pixels == IntPtr.Zero)
                {
                    DeleteDC(memory);
                    throw new Win32Exception();
                }
                previous = SelectObject(memory, section);
                if (previous == IntPtr.Zero || previous == InvalidGdiObject)
                {
                    DeleteObject(section);
                    DeleteDC(memory);
                    throw new Win32Exception();
                }
                canvas = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, pixels);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }

            still = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            using (Graphics graphics = Graphics.FromImage(still))
            {
                graphics.Clear(Color.Transparent);
                graphics.ScaleTransform(size.Width / art.Width, size.Height / art.Height);
                art.DrawBase(graphics);
            }
        }

        public Size Size { get; private set; }

        public void Paint(CatPose pose)
        {
            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.DrawImageUnscaled(still, 0, 0);
                graphics.CompositingMode = CompositingMode.SourceOver;
                graphics.ScaleTransform(Size.Width / art.Width, Size.Height / art.Height);
                art.DrawPose(graphics, pose);
            }
        }

        // Without a position the window keeps its place, which is how a drag in progress stays smooth.
        public bool Present(IntPtr window, Point? at, byte alpha)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return false;
            try
            {
                Size size = Size;
                Point origin = Point.Empty;
                var blend = new BlendFunction { ConstantAlpha = alpha, AlphaFormat = 1 };
                if (!at.HasValue)
                    return UpdateLayeredWindowInPlace(window, screen, IntPtr.Zero, ref size, memory, ref origin, 0, ref blend, PerPixelAlpha);
                Point destination = at.Value;
                return UpdateLayeredWindow(window, screen, ref destination, ref size, memory, ref origin, 0, ref blend, PerPixelAlpha);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }

        public void Dispose()
        {
            canvas.Dispose();
            still.Dispose();
            SelectObject(memory, previous);
            DeleteObject(section);
            DeleteDC(memory);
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

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr desktop, ref Point destination,
            ref Size size, IntPtr source, ref Point origin, uint colorKey, ref BlendFunction blend, uint flags);

        [DllImport("user32.dll", SetLastError = true, EntryPoint = "UpdateLayeredWindow")]
        private static extern bool UpdateLayeredWindowInPlace(IntPtr window, IntPtr desktop, IntPtr destination,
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

    // A window to try the overlay before a session: it reacts while this window has the focus.
    internal sealed class CatPreview : Form
    {
        private const int SystemCommand = 0x0112;
        private const int KeyMenu = 0xF100;
        private readonly CatInput input;
        private readonly OverlayArt art;
        private readonly CatRig rig = new CatRig();
        private readonly Timer timer;
        private readonly Label hint;
        private Bitmap still;
        private Rectangle stage;

        public CatPreview(CatInput input, OverlayArt art)
        {
            this.input = input;
            this.art = art;
            Text = art.Style == CatStyle.Board ? "Prévia das teclas e do mouse" : "Prévia do gato";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(640, 470);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(29, 25, 43);
            ForeColor = Color.FromArgb(200, 187, 212);
            Font = new Font("Segoe UI", 9.5F);
            DoubleBuffered = true;
            KeyPreview = true;
            hint = new Label {
                Dock = DockStyle.Bottom, Height = 58, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false,
                Text = (art.Custom ? "Experimente as teclas escolhidas" : "Experimente WASD, Espaço, Shift, Ctrl, números")
                    + " e o mouse: mover, clicar, rodinha e botões laterais.\n"
                    + "No jogo, fica no canto e some junto com o jogo ao recolher. Esc fecha esta prévia."
            };
            Controls.Add(hint);
            timer = new Timer { Interval = 15 };
            timer.Tick += delegate { Step(); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Arrange();
            input.Acquire();
            timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            input.Release();
            base.OnFormClosed(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }

        protected override void WndProc(ref Message message)
        {
            // Alt alone would open the window menu and swallow the next keys.
            if (message.Msg == SystemCommand && (message.WParam.ToInt64() & 0xFFF0) == KeyMenu) return;
            base.WndProc(ref message);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (stage.Width <= 0 || stage.Height <= 0) return;
            if (still == null || still.Size != stage.Size)
            {
                if (still != null) still.Dispose();
                still = new Bitmap(stage.Width, stage.Height, PixelFormat.Format32bppPArgb);
                using (Graphics graphics = Graphics.FromImage(still))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.ScaleTransform(stage.Width / art.Width, stage.Height / art.Height);
                    art.DrawBase(graphics);
                }
            }
            e.Graphics.DrawImageUnscaled(still, stage.Location);
            GraphicsState state = e.Graphics.Save();
            e.Graphics.TranslateTransform(stage.X, stage.Y);
            e.Graphics.ScaleTransform(stage.Width / art.Width, stage.Height / art.Height);
            art.DrawPose(e.Graphics, rig.Pose);
            e.Graphics.Restore(state);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (still != null) still.Dispose();
                still = null;
            }
            base.Dispose(disposing);
        }

        private void Arrange()
        {
            int margin = LogicalToDeviceUnits(20);
            int width = Math.Max(1, ClientSize.Width - 2 * margin);
            int height = (int)Math.Round(width * art.Height / art.Width);
            int room = Math.Max(1, ClientSize.Height - hint.Height - 2 * margin);
            if (height > room)
            {
                height = room;
                width = (int)Math.Round(height * art.Width / art.Height);
            }
            // Centred in the room above the hint, whatever the shape of the picture.
            stage = new Rectangle((ClientSize.Width - width) / 2, margin + (room - height) / 2, width, height);
            Invalidate();
        }

        private void Step()
        {
            bool active = ActiveForm == this;
            if (rig.Update(input, art.Keys, active, RectangleToScreen(stage), Environment.TickCount)) Invalidate(stage);
        }
    }
}
