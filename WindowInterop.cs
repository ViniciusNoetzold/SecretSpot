using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace SecretSpot
{
    internal static class WindowInterop
    {
        private const uint QueryLimitedInformation = 0x1000;
        private const int InsufficientBuffer = 122;
        private const uint NextWindow = 2;
        private const uint PreviousWindow = 3;
        private const uint GetOwner = 4;
        private const int WindowStyle = -16;
        private const int ExtendedWindowStyle = -20;
        private const int TransparentStyle = 0x00000020;
        private const int ToolWindow = 0x00000080;
        private const int TopmostStyle = 0x00000008;
        private const int NoActivateStyle = 0x08000000;
        private const int Caption = 0x00C00000;
        private const int Decorations = Caption | 0x00040000 | 0x00080000 | 0x00020000 | 0x00010000;
        private const int ExtendedFrameAttribute = 9;
        private const int CloakedAttribute = 14;
        private const uint NearestMonitor = 2;
        private const uint NoSize = 0x0001;
        private const uint NoMove = 0x0002;
        private const uint NoZOrder = 0x0004;
        private const uint NoActivate = 0x0010;
        private const uint FrameChanged = 0x0020;
        private const uint ShowWindowFlag = 0x0040;
        private const uint HideWindowFlag = 0x0080;
        private const uint NoOwnerZOrder = 0x0200;
        private const uint NoSendChanging = 0x0400;
        private const uint AsyncWindowPosition = 0x4000;
        private const uint PassivePositionFlags = NoSize | NoMove | NoActivate | NoOwnerZOrder | AsyncWindowPosition;
        private const uint NoKeyRepeat = 0x4000;
        private const int Hide = 0;
        private const int Maximize = 3;
        private const int Show = 5;
        private const int Minimize = 6;
        private const int RestoreNormal = 9;

        private static readonly IntPtr Topmost = new IntPtr(-1);
        private static readonly IntPtr NotTopmost = new IntPtr(-2);
        private static readonly IntPtr Bottom = new IntPtr(1);
        private static readonly Dictionary<IntPtr, SceneStyle> SceneStyles = new Dictionary<IntPtr, SceneStyle>();

        private static readonly HashSet<string> HelperExecutables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "steam", "steamwebhelper", "steamerrorreporter", "steamerrorreporter64",
            "launcher", "setup", "CrashReportClient", "CrashReportClientEditor",
            "UnityCrashHandler32", "UnityCrashHandler64", "crashpad_handler",
            "EasyAntiCheat_Setup", "EasyAntiCheat_EOS_Setup"
        };

        public static IntPtr FindGameWindow(SteamGame game)
        {
            GameMatcher matcher = GameMatcher.For(game);
            if (matcher == null)
                return IntPtr.Zero;

            IntPtr foreground = GetForegroundWindow();
            NativeRectangle foregroundArea;
            if (TryGetCandidateArea(foreground, out foregroundArea) && matcher.MatchesProcess(GetProcessId(foreground))
                && matcher.MatchesTitle(foreground))
                return foreground;

            IntPtr bestWindow = IntPtr.Zero;
            long bestArea = 0;
            var processMatches = new Dictionary<uint, bool>();
            EnumWindows(delegate(IntPtr window, IntPtr unused)
            {
                NativeRectangle area;
                if (!TryGetCandidateArea(window, out area))
                    return true;

                long size = (long)area.Width * area.Height;
                if (size <= bestArea)
                    return true;

                uint processId = GetProcessId(window);
                bool matches;
                if (!processMatches.TryGetValue(processId, out matches))
                {
                    matches = matcher.MatchesProcess(processId);
                    processMatches.Add(processId, matches);
                }

                if (matches && matcher.MatchesTitle(window))
                {
                    bestArea = size;
                    bestWindow = window;
                }

                return true;
            }, IntPtr.Zero);

            return bestWindow;
        }

        public static bool IsGameWindow(IntPtr window, SteamGame game)
        {
            GameMatcher matcher = GameMatcher.For(game);
            return matcher != null && IsWindow(window) && matcher.MatchesProcess(GetProcessId(window)) && matcher.MatchesTitle(window);
        }

        // Visible top-level windows large enough to be a game, in z-order.
        public static List<IntPtr> ApplicationWindows()
        {
            var windows = new List<IntPtr>();
            EnumWindows(delegate(IntPtr window, IntPtr unused)
            {
                NativeRectangle area;
                if (TryGetCandidateArea(window, out area)) windows.Add(window);
                return true;
            }, IntPtr.Zero);
            return windows;
        }

        public static string ProcessImage(uint processId)
        {
            return processId == 0 ? null : GetProcessImage(processId);
        }

        public static bool IsGameRunning(SteamGame game)
        {
            GameMatcher matcher = GameMatcher.For(game);
            if (matcher == null) return false;
            System.Diagnostics.Process[] processes = System.Diagnostics.Process.GetProcesses();
            try
            {
                foreach (System.Diagnostics.Process process in processes)
                    if (matcher.MatchesProcess((uint)process.Id)) return true;
                return false;
            }
            finally
            {
                foreach (System.Diagnostics.Process process in processes) process.Dispose();
            }
        }

        public static string WindowTitle(IntPtr window)
        {
            int length = GetWindowTextLength(window);
            if (length <= 0) return string.Empty;
            var title = new StringBuilder(length + 1);
            GetWindowText(window, title, title.Capacity);
            return title.ToString();
        }

        private sealed class GameMatcher
        {
            private string directory;
            private string process;
            private string title;

            internal static GameMatcher For(SteamGame game)
            {
                if (game == null) return null;
                var matcher = new GameMatcher {
                    directory = GetDirectoryPrefix(game),
                    process = NormalizeProcess(game.ProcessName),
                    title = string.IsNullOrWhiteSpace(game.TitleFilter) ? null : game.TitleFilter.Trim()
                };
                return matcher.directory == null && matcher.process == null ? null : matcher;
            }

            internal bool MatchesProcess(uint processId)
            {
                if (process == null) return WindowInterop.MatchesProcess(processId, directory);
                if (processId == 0 || processId == GetCurrentProcessId()) return false;
                string image = GetProcessImage(processId);
                return image != null && string.Equals(Path.GetFileNameWithoutExtension(image), process, StringComparison.OrdinalIgnoreCase);
            }

            internal bool MatchesTitle(IntPtr window)
            {
                return title == null || WindowTitle(window).IndexOf(title, StringComparison.CurrentCultureIgnoreCase) >= 0;
            }

            private static string NormalizeProcess(string name)
            {
                if (string.IsNullOrWhiteSpace(name)) return null;
                name = name.Trim();
                try { name = Path.GetFileName(name); }
                catch (ArgumentException) { return null; }
                return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
            }
        }

        public static uint GetProcessId(IntPtr window)
        {
            uint processId;
            GetWindowThreadProcessId(window, out processId);
            return processId;
        }

        public static bool IsForeground(IntPtr window)
        {
            return window != IntPtr.Zero && GetForegroundWindow() == window;
        }

        public static bool IsTopmostWindow(IntPtr hwnd)
        {
            return IsWindow(hwnd) && (GetWindowLong(hwnd, ExtendedWindowStyle) & TopmostStyle) != 0;
        }

        public static bool IsMinimized(IntPtr window)
        {
            return IsWindow(window) && IsIconic(window);
        }

        public static bool IsRecessed(IntPtr window)
        {
            return IsWindow(window) && (IsIconic(window) || !IsWindowVisible(window));
        }

        public static IntPtr ForegroundGameWindow(SteamGame game)
        {
            IntPtr window = GetForegroundWindow();
            return IsGameWindow(window, game) ? window : IntPtr.Zero;
        }

        public static bool Recess(IntPtr window, bool hideFromTaskbar)
        {
            if (!IsWindow(window))
                return false;

            if (IsRecessed(window))
                return true;

            if (hideFromTaskbar && ShowWindowAsync(window, Hide))
                return true;

            return ShowWindowAsync(window, Minimize);
        }

        public static bool Restore(IntPtr window, bool wasHidden)
        {
            if (!IsWindow(window))
                return false;

            if (IsIconic(window))
                return ShowWindowAsync(window, RestoreNormal);

            if (wasHidden || !IsWindowVisible(window))
                return ShowWindowAsync(window, Show);

            return IsForeground(window) || SetForegroundWindow(window);
        }

        public static bool RecessWithoutActivation(IntPtr game, bool hide)
        {
            if (!hide || !IsWindow(game) || IsIconic(game)) return false;
            if (!IsWindowVisible(game)) return true;

            return SetWindowPos(game, IntPtr.Zero, 0, 0, 0, 0, PassivePositionFlags | NoZOrder | HideWindowFlag);
        }

        public static bool RestoreWithoutActivation(IntPtr game)
        {
            // Restoring an iconic window can raise it or activate it if Windows restores it maximized.
            if (!IsWindow(game) || IsIconic(game)) return false;

            // Queue the show even when the HWND appears visible: an earlier hide may still be pending.
            return SetWindowPos(game, IntPtr.Zero, 0, 0, 0, 0, PassivePositionFlags | NoZOrder | ShowWindowFlag);
        }

        public static bool FloatWithoutActivation(IntPtr hwnd)
        {
            return IsWindow(hwnd) && IsWindowVisible(hwnd) && !IsIconic(hwnd)
                && SetWindowPos(hwnd, Topmost, 0, 0, 0, 0, PassivePositionFlags);
        }

        public static bool RestoreFloatingWithoutActivation(IntPtr hwnd)
        {
            return IsWindow(hwnd) && !IsIconic(hwnd)
                && SetWindowPos(hwnd, Topmost, 0, 0, 0, 0, PassivePositionFlags | ShowWindowFlag);
        }

        public static bool ClearFloatingWithoutActivation(IntPtr hwnd)
        {
            // The session tracks the original band. Queue the inverse even if promotion is still pending.
            return IsWindow(hwnd) && SetWindowPos(hwnd, NotTopmost, 0, 0, 0, 0, PassivePositionFlags);
        }

        public static bool ApplyPreset(IntPtr window, WindowPreset preset, Rectangle workArea, Size compactSize)
        {
            if (workArea.Width <= 0 || workArea.Height <= 0)
                return false;

            if (preset == WindowPreset.Scene)
                return compactSize.Width > 0 && compactSize.Height > 0
                    && ApplyScenePlacement(window, FitIn(workArea, compactSize));

            if (!IsWindow(window) || IsRecessed(window) || IsHungAppWindow(window) || !RestoreSceneStyle(window))
                return false;

            NativeRectangle bounds;
            if (!GetWindowRect(window, out bounds))
                return false;

            bool maximized = IsZoomed(window);
            bool preserveMaximized = maximized && preset == WindowPreset.Original;
            Rectangle placement;
            if (preset == WindowPreset.Original)
            {
                IntPtr source = MonitorFromWindow(window, NearestMonitor);
                IntPtr target = MonitorOf(workArea);
                if (source == target)
                    return source != IntPtr.Zero;

                MonitorInfo sourceInfo;
                MonitorInfo targetInfo;
                int style = GetWindowLong(window, WindowStyle);
                if ((style & Caption) == 0 && TryGetMonitor(source, out sourceInfo)
                    && AlmostEqual(bounds.ToDrawingRectangle(), sourceInfo.MonitorArea.ToDrawingRectangle())
                    && TryGetMonitor(target, out targetInfo))
                {
                    placement = targetInfo.MonitorArea.ToDrawingRectangle();
                    preserveMaximized = false;
                }
                else
                {
                    placement = FitIn(workArea, bounds.ToDrawingRectangle().Size);
                }
            }
            else if (preset == WindowPreset.WorkArea)
            {
                placement = workArea;
            }
            else if (preset == WindowPreset.Compact)
            {
                if (compactSize.Width <= 0 || compactSize.Height <= 0)
                    return false;

                placement = FitIn(workArea, compactSize);
            }
            else
            {
                return false;
            }

            if (!maximized && AlmostEqual(bounds.ToDrawingRectangle(), placement))
                return true;

            return MoveWindowTo(window, placement, maximized, preserveMaximized, false);
        }

        public static bool ApplyScenePlacement(IntPtr window, Rectangle exactBounds)
        {
            if (!IsWindow(window) || IsRecessed(window) || IsHungAppWindow(window)
                || exactBounds.Width <= 0 || exactBounds.Height <= 0)
                return false;

            NativeRectangle bounds;
            bool frameChanged;
            if (!GetWindowRect(window, out bounds) || !RemoveSceneStyle(window, out frameChanged))
                return false;

            bool maximized = IsZoomed(window);
            if (!frameChanged && !maximized && bounds.ToDrawingRectangle() == exactBounds)
                return true;

            return MoveWindowTo(window, exactBounds, maximized, false, frameChanged);
        }

        private static bool MoveWindowTo(IntPtr window, Rectangle placement, bool maximized, bool preserveMaximized, bool frameChanged)
        {
            // A maximized window needs to leave that state before it can honor explicit bounds.
            if (maximized && !ShowWindowAsync(window, RestoreNormal))
            {
                if (frameChanged)
                    RestoreSceneStyle(window);
                return false;
            }

            uint flags = NoZOrder | NoActivate | AsyncWindowPosition;
            if (frameChanged)
                flags |= FrameChanged;

            bool positioned = SetWindowPos(window, IntPtr.Zero, placement.X, placement.Y, placement.Width, placement.Height, flags);
            if (!positioned && frameChanged)
                RestoreSceneStyle(window);

            if (positioned && preserveMaximized)
                return ShowWindowAsync(window, Maximize);

            return positioned;
        }

        public static bool HasExpectedPlacement(IntPtr window, WindowPreset preset, Rectangle workArea, Size compactSize)
        {
            if (!IsWindow(window) || IsRecessed(window) || workArea.Width <= 0 || workArea.Height <= 0)
                return false;

            if (preset == WindowPreset.Scene)
                return compactSize.Width > 0 && compactSize.Height > 0
                    && HasScenePlacement(window, FitIn(workArea, compactSize));

            if (preset == WindowPreset.Original)
                return !SceneStyles.ContainsKey(window) && MonitorFromWindow(window, NearestMonitor) == MonitorOf(workArea);

            if (SceneStyles.ContainsKey(window))
                return false;

            NativeRectangle bounds;
            if (!GetWindowRect(window, out bounds))
                return false;

            if (preset == WindowPreset.WorkArea)
                return AlmostEqual(bounds.ToDrawingRectangle(), workArea);

            return preset == WindowPreset.Compact
                && compactSize.Width > 0 && compactSize.Height > 0
                && AlmostEqual(bounds.ToDrawingRectangle(), FitIn(workArea, compactSize));
        }

        // For games that put their frame back whenever it is removed: keep the frame, place the client
        // area on the exact bounds and clip the window to it, so only the game picture shows.
        public static bool ApplyClippedPlacement(IntPtr window, Rectangle exactBounds)
        {
            if (!IsWindow(window) || IsRecessed(window) || IsHungAppWindow(window)
                || exactBounds.Width <= 0 || exactBounds.Height <= 0)
                return false;
            var frame = new NativeRectangle { Left = 0, Top = 0, Right = exactBounds.Width, Bottom = exactBounds.Height };
            if (!AdjustWindowRectEx(ref frame, GetWindowLong(window, WindowStyle), false, GetWindowLong(window, ExtendedWindowStyle)))
                return false;
            if (!HasClippedPlacement(window, exactBounds) && !SetWindowPos(window, IntPtr.Zero, exactBounds.X + frame.Left, exactBounds.Y + frame.Top,
                frame.Right - frame.Left, frame.Bottom - frame.Top, NoZOrder | NoActivate | AsyncWindowPosition))
                return false;
            IntPtr region = CreateRectRgn(-frame.Left, -frame.Top, -frame.Left + exactBounds.Width, -frame.Top + exactBounds.Height);
            if (region == IntPtr.Zero) return false;
            if (SetWindowRgn(window, region, true) == 0)
            {
                DeleteObject(region);
                return false;
            }
            ClippedWindows.Add(window);
            return true;
        }

        public static bool HasClippedPlacement(IntPtr window, Rectangle exactBounds)
        {
            return IsWindow(window) && !IsRecessed(window) && ClientBoundsOnScreen(window) == exactBounds;
        }

        public static void ClearClip(IntPtr window)
        {
            if (ClippedWindows.Remove(window) && IsWindow(window)) SetWindowRgn(window, IntPtr.Zero, true);
        }

        private static readonly HashSet<IntPtr> ClippedWindows = new HashSet<IntPtr>();

        [DllImport("user32.dll")]
        private static extern bool AdjustWindowRectEx(ref NativeRectangle rect, int style, bool menu, int extendedStyle);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr handle);

        public static bool HasScenePlacement(IntPtr window, Rectangle exactBounds)
        {
            NativeRectangle bounds;
            return IsWindow(window) && !IsRecessed(window) && exactBounds.Width > 0 && exactBounds.Height > 0
                && (GetWindowLong(window, WindowStyle) & Decorations) == 0
                && GetWindowRect(window, out bounds) && bounds.ToDrawingRectangle() == exactBounds;
        }

        public static Rectangle WindowBounds(IntPtr window)
        {
            NativeRectangle bounds;
            return GetWindowRect(window, out bounds) ? bounds.ToDrawingRectangle() : Rectangle.Empty;
        }

        public static void RestoreWindowStyle(IntPtr window)
        {
            ClearClip(window);
            RestoreSceneStyle(window);
        }

        public static bool PlaceSessionWallpaper(IntPtr background, IntPtr game, Rectangle displayBounds)
        {
            if (background == game || !IsWindow(background) || !IsWindow(game)
                || displayBounds.Width <= 0 || displayBounds.Height <= 0)
                return false;

            const uint flags = NoSize | NoMove | NoActivate | NoOwnerZOrder;
            if ((GetWindowLong(background, ExtendedWindowStyle) & TopmostStyle) != 0
                && !SetWindowPos(background, NotTopmost, 0, 0, 0, 0, flags))
                return false;

            IntPtr shell = GetShellWindow();
            uint process = GetCurrentProcessId();
            var name = new StringBuilder(64);
            var visited = new HashSet<IntPtr>();
            IntPtr lowest = IntPtr.Zero;
            bool backgroundBelow = false;
            for (IntPtr window = GetTopWindow(IntPtr.Zero); window != IntPtr.Zero && visited.Add(window);
                window = GetWindow(window, NextWindow))
            {
                if (window == background)
                {
                    backgroundBelow = true;
                    continue;
                }

                if (!IsApplicationOnDisplay(window, shell, process, displayBounds, name)) continue;
                lowest = window;
                backgroundBelow = false;
            }

            if (lowest == IntPtr.Zero)
                return IsWindowVisible(background)
                    || SetWindowPos(background, IntPtr.Zero, 0, 0, 0, 0, flags | ShowWindowFlag);

            if (backgroundBelow && (shell == IntPtr.Zero || IsAheadOf(background, shell)))
                return IsWindowVisible(background)
                    || SetWindowPos(background, IntPtr.Zero, 0, 0, 0, 0, flags | NoZOrder | ShowWindowFlag);

            if (!SetWindowPos(background, lowest, 0, 0, 0, 0, flags) || !IsAheadOf(lowest, background))
            {
                // A protected app can reject acting as an insertion point. Try the bottom of
                // the normal band and show it only after checking the actual resulting order.
                if (!SetWindowPos(background, Bottom, 0, 0, 0, 0, flags) || !IsAheadOf(lowest, background))
                    return false;
            }

            return (shell == IntPtr.Zero || IsAheadOf(background, shell))
                && SetWindowPos(background, IntPtr.Zero, 0, 0, 0, 0, flags | NoZOrder | ShowWindowFlag);
        }

        private static bool IsAheadOf(IntPtr first, IntPtr second)
        {
            var visited = new HashSet<IntPtr>();
            for (IntPtr next = GetWindow(first, NextWindow); next != IntPtr.Zero && visited.Add(next);
                next = GetWindow(next, NextWindow))
                if (next == second) return true;
            return false;
        }

        private static bool IsApplicationOnDisplay(IntPtr window, IntPtr shell, uint process, Rectangle display, StringBuilder name)
        {
            if (!IsWindowVisible(window) || IsIconic(window)) return false;

            int style = GetWindowLong(window, ExtendedWindowStyle);
            const int passThroughTool = TransparentStyle | ToolWindow | NoActivateStyle;
            if ((style & TopmostStyle) != 0 || (style & passThroughTool) == passThroughTool
                || ((style & NoActivateStyle) != 0 && GetProcessId(window) == process))
                return false;

            uint cloaked;
            if (DwmGetWindowAttribute(window, CloakedAttribute, out cloaked, sizeof(uint)) == 0 && cloaked != 0)
                return false;

            NativeRectangle bounds;
            if (DwmGetWindowBounds(window, ExtendedFrameAttribute, out bounds, Marshal.SizeOf(typeof(NativeRectangle))) != 0
                && !GetWindowRect(window, out bounds))
                return false;

            return bounds.ToDrawingRectangle().IntersectsWith(display) && !IsDesktopSurface(window, shell, name);
        }

        private static bool IsDesktopSurface(IntPtr window, IntPtr shell, StringBuilder name)
        {
            if (window == shell) return true;

            name.Clear();
            GetClassName(window, name, name.Capacity);
            switch (name.ToString())
            {
                case "Progman":
                case "WorkerW":
                case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd":
                    return true;
                default:
                    return false;
            }
        }

        public static Rectangle ClientBoundsOnScreen(IntPtr window)
        {
            NativeRectangle client;
            if (!GetClientRect(window, out client)) return Rectangle.Empty;
            Point origin = Point.Empty;
            return ClientToScreen(window, ref origin) ? new Rectangle(origin, client.ToDrawingRectangle().Size) : Rectangle.Empty;
        }

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr window, ref Point origin);

        internal static bool PlaceAbove(IntPtr overlay, IntPtr anchor, Point location)
        {
            if (overlay == anchor || !IsWindow(overlay) || !IsWindow(anchor) || IsRecessed(anchor))
                return false;

            IntPtr previous = GetWindow(anchor, PreviousWindow);
            bool anchorTopmost = (GetWindowLong(anchor, ExtendedWindowStyle) & TopmostStyle) != 0;
            bool overlayTopmost = (GetWindowLong(overlay, ExtendedWindowStyle) & TopmostStyle) != 0;
            IntPtr bandTop = anchorTopmost ? Topmost : overlayTopmost ? NotTopmost : IntPtr.Zero;
            const uint flags = NoSize | NoActivate | NoOwnerZOrder;

            if (previous == overlay && anchorTopmost == overlayTopmost)
                return SetWindowPos(overlay, IntPtr.Zero, location.X, location.Y, 0, 0, flags | NoZOrder | ShowWindowFlag);

            if (anchorTopmost)
            {
                if (previous == IntPtr.Zero || previous == overlay)
                    previous = Topmost;
            }
            else if (previous == IntPtr.Zero || previous == overlay
                || (GetWindowLong(previous, ExtendedWindowStyle) & TopmostStyle) != 0)
            {
                // The anchor is at the top of the normal band. Stay below every topmost window.
                previous = bandTop;
            }

            if (SetWindowPos(overlay, previous, location.X, location.Y, 0, 0, flags)
                && GetWindow(anchor, PreviousWindow) == overlay)
                return SetWindowPos(overlay, IntPtr.Zero, 0, 0, 0, 0, flags | NoMove | NoZOrder | ShowWindowFlag);

            if (IsWindowVisible(overlay)
                && !SetWindowPos(overlay, IntPtr.Zero, 0, 0, 0, 0, flags | NoMove | NoZOrder | HideWindowFlag))
                return false;

            if (!TrySwapOverlayAbove(overlay, anchor, location, anchorTopmost)
                && (previous == bandTop || !SetWindowPos(overlay, bandTop, location.X, location.Y, 0, 0, flags)
                    || GetWindow(anchor, PreviousWindow) != overlay))
                return false;

            return SetWindowPos(overlay, IntPtr.Zero, 0, 0, 0, 0, flags | NoMove | NoZOrder | ShowWindowFlag);
        }

        private static bool TrySwapOverlayAbove(IntPtr overlay, IntPtr anchor, Point location, bool anchorTopmost)
        {
            if (IsHungAppWindow(anchor)) return false;

            const uint flags = NoSize | NoActivate | NoOwnerZOrder;
            bool overlayTopmost = (GetWindowLong(overlay, ExtendedWindowStyle) & TopmostStyle) != 0;
            if (overlayTopmost != anchorTopmost
                && !SetWindowPos(overlay, anchorTopmost ? Topmost : NotTopmost, location.X, location.Y, 0, 0, flags))
                return false;

            // A protected predecessor may reject relative insertion. Swap only the two known
            // adjacent windows, leaving every unrelated window in its existing order.
            if (!SetWindowPos(overlay, anchor, location.X, location.Y, 0, 0, flags)
                || GetWindow(anchor, NextWindow) != overlay
                || ((GetWindowLong(overlay, ExtendedWindowStyle) & TopmostStyle) != 0) != anchorTopmost
                || ((GetWindowLong(anchor, ExtendedWindowStyle) & TopmostStyle) != 0) != anchorTopmost)
                return false;

            return SetWindowPos(anchor, overlay, 0, 0, 0, 0, flags | NoMove | NoSendChanging)
                && GetWindow(anchor, PreviousWindow) == overlay;
        }

        private static Rectangle FitIn(Rectangle area, Size size)
        {
            double scale = Math.Min(1, Math.Min(area.Width / (double)size.Width, area.Height / (double)size.Height));
            int width = Math.Max(1, (int)Math.Round(size.Width * scale));
            int height = Math.Max(1, (int)Math.Round(size.Height * scale));
            return new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        }

        private static bool AlmostEqual(Rectangle first, Rectangle second)
        {
            const int edgeTolerance = 1;
            return Math.Abs(first.Left - second.Left) <= edgeTolerance && Math.Abs(first.Top - second.Top) <= edgeTolerance
                && Math.Abs(first.Right - second.Right) <= edgeTolerance && Math.Abs(first.Bottom - second.Bottom) <= edgeTolerance;
        }

        private static IntPtr MonitorOf(Rectangle area)
        {
            var bounds = new NativeRectangle { Left = area.Left, Top = area.Top, Right = area.Right, Bottom = area.Bottom };
            return MonitorFromRect(ref bounds, NearestMonitor);
        }

        private static bool TryGetMonitor(IntPtr monitor, out MonitorInfo info)
        {
            info = new MonitorInfo { Size = (uint)Marshal.SizeOf(typeof(MonitorInfo)) };
            return monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info);
        }

        private static bool RemoveSceneStyle(IntPtr window, out bool frameChanged)
        {
            int style = GetWindowLong(window, WindowStyle);
            int removed = style & Decorations;
            frameChanged = removed != 0;
            if (!frameChanged)
                return true;

            uint process = GetProcessId(window);
            if (process == 0 || !WriteStyle(window, style & ~Decorations))
                return false;

            SceneStyle existing;
            if (!SceneStyles.TryGetValue(window, out existing) || existing.ProcessId != process)
                SceneStyles[window] = new SceneStyle { ProcessId = process, Decorations = removed };

            return true;
        }

        private static bool RestoreSceneStyle(IntPtr window)
        {
            SceneStyle original;
            if (!SceneStyles.TryGetValue(window, out original))
                return true;

            if (GetProcessId(window) != original.ProcessId)
            {
                SceneStyles.Remove(window);
                return true;
            }

            if (IsHungAppWindow(window))
                return false;

            int style = GetWindowLong(window, WindowStyle);
            if (!WriteStyle(window, style | original.Decorations))
                return false;

            if (!SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0,
                NoSize | NoMove | NoZOrder | NoActivate | FrameChanged | AsyncWindowPosition))
                return false;

            SceneStyles.Remove(window);
            return true;
        }

        private static bool WriteStyle(IntPtr window, int style)
        {
            SetLastError(0);
            return SetWindowLong(window, WindowStyle, style) != 0 || Marshal.GetLastWin32Error() == 0;
        }

        public static bool RegisterShortcut(IntPtr owner, int id, uint modifiers, uint virtualKey)
        {
            return RegisterHotKey(owner, id, modifiers | NoKeyRepeat, virtualKey);
        }

        public static void UnregisterShortcut(IntPtr owner, int id)
        {
            UnregisterHotKey(owner, id);
        }

        private static bool TryGetCandidateArea(IntPtr window, out NativeRectangle area)
        {
            area = new NativeRectangle();
            if (window == IntPtr.Zero || IsRecessed(window) || GetWindow(window, GetOwner) != IntPtr.Zero)
                return false;

            if ((GetWindowLong(window, ExtendedWindowStyle) & ToolWindow) != 0)
                return false;

            uint cloaked;
            if (DwmGetWindowAttribute(window, CloakedAttribute, out cloaked, sizeof(uint)) == 0 && cloaked != 0)
                return false;

            return GetClientRect(window, out area) && area.Width >= 200 && area.Height >= 120;
        }

        private static string GetDirectoryPrefix(SteamGame game)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.InstallDirectory))
                return null;

            try
            {
                string directory = RemoveLongPathPrefix(game.InstallDirectory);
                if (!Path.IsPathRooted(directory))
                    return null;

                return Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
            }
            catch (ArgumentException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (PathTooLongException) { return null; }
            catch (SecurityException) { return null; }
        }

        private static bool MatchesProcess(uint processId, string directory)
        {
            if (processId == 0 || processId == GetCurrentProcessId())
                return false;

            string image = GetProcessImage(processId);
            return image != null && image.StartsWith(directory, StringComparison.OrdinalIgnoreCase)
                && !HelperExecutables.Contains(Path.GetFileNameWithoutExtension(image));
        }

        private static string GetProcessImage(uint processId)
        {
            using (SafeProcessHandle process = OpenProcess(QueryLimitedInformation, false, processId))
            {
                if (process.IsInvalid)
                    return null;

                int capacity = 1024;
                var path = new StringBuilder(capacity);
                if (QueryFullProcessImageName(process, 0, path, ref capacity))
                    return RemoveLongPathPrefix(path.ToString());

                if (Marshal.GetLastWin32Error() != InsufficientBuffer)
                    return null;

                capacity = 32768;
                path.EnsureCapacity(capacity);
                return QueryFullProcessImageName(process, 0, path, ref capacity)
                    ? RemoveLongPathPrefix(path.ToString()) : null;
            }
        }

        private static string RemoveLongPathPrefix(string path)
        {
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                return @"\\" + path.Substring(8);

            if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
                return path.Substring(4);

            return path;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
            public Rectangle ToDrawingRectangle() { return Rectangle.FromLTRB(Left, Top, Right, Bottom); }
        }

        private struct SceneStyle
        {
            public uint ProcessId;
            public int Decorations;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public uint Size;
            public NativeRectangle MonitorArea;
            public NativeRectangle WorkArea;
            public uint Flags;
        }

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr state);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr state);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll")]
        private static extern IntPtr GetTopWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder buffer, int capacity);

        [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
        private static extern int GetWindowTextLength(IntPtr window);

        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder buffer, int capacity);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out NativeRectangle rectangle);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativeRectangle rectangle);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsHungAppWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromRect(ref NativeRectangle rect, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out uint value, int size);

        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int DwmGetWindowBounds(IntPtr window, int attribute, out NativeRectangle value, int size);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        private static extern void SetLastError(uint error);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeProcessHandle OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

        [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, StringBuilder image, ref int size);
    }
}
