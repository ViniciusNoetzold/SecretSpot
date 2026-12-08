using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace SecretSpot
{
    internal sealed class GameTaskbar : IDisposable
    {
        private ITaskbarList taskbar;
        private IntPtr shellWindow;
        private bool disposed;

        public bool SetVisible(IntPtr hwnd, bool visible)
        {
            if (disposed || hwnd == IntPtr.Zero || Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                return false;

            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (!IsWindow(hwnd)) return false;

                IntPtr currentShell = GetShellWindow();
                if (currentShell != shellWindow)
                {
                    ReleaseTaskbar();
                    shellWindow = currentShell;
                }
                if (shellWindow == IntPtr.Zero) return false;

                try
                {
                    if (taskbar == null) taskbar = Open();
                    if (taskbar == null) return false;

                    int result = visible ? taskbar.AddTab(hwnd) : taskbar.DeleteTab(hwnd);
                    if (result >= 0) return true;
                }
                catch (COMException) { }
                catch (InvalidComObjectException) { }
                catch (InvalidCastException) { }
                catch (UnauthorizedAccessException) { }

                // Explorer can replace the Shell object while a game remains open.
                ReleaseTaskbar();
            }

            return false;
        }

        public void Dispose()
        {
            disposed = true;
            ReleaseTaskbar();
        }

        private static ITaskbarList Open()
        {
            object pending = null;
            try
            {
                pending = new TaskbarListClass();
                var result = (ITaskbarList)pending;
                if (result.HrInit() < 0) return null;

                pending = null;
                return result;
            }
            finally
            {
                Release(pending);
            }
        }

        private void ReleaseTaskbar()
        {
            ITaskbarList previous = taskbar;
            taskbar = null;
            Release(previous);
        }

        private static void Release(object instance)
        {
            if (instance == null) return;
            try { Marshal.ReleaseComObject(instance); }
            catch (InvalidComObjectException) { }
        }

        [ComImport]
        [Guid("56FDF344-FD6D-11D0-958A-006097C9A090")]
        private class TaskbarListClass { }

        [ComImport]
        [Guid("56FDF342-FD6D-11D0-958A-006097C9A090")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ITaskbarList
        {
            [PreserveSig]
            int HrInit();

            [PreserveSig]
            int AddTab(IntPtr hwnd);

            [PreserveSig]
            int DeleteTab(IntPtr hwnd);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hwnd);
    }
}
