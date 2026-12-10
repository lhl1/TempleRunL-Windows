using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace TempleRunPCMod
{
    public static class Win32Window
    {
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;

        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_POPUP = unchecked((int)0x80000000);

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        private static readonly IntPtr HWND_TOP = new IntPtr(0);
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool AdjustWindowRectEx(ref RECT lpRect, int dwStyle, bool bMenu, int dwExStyle);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetWindowTextW(IntPtr hWnd, string lpString);

        private static IntPtr s_cachedHwnd = IntPtr.Zero;
        private static int s_savedWindowStyle = 0;
        private static bool s_isBorderless = false;

        public static IntPtr GetMainWindowHandle()
        {
            if (s_cachedHwnd != IntPtr.Zero && IsWindowVisible(s_cachedHwnd))
            {
                return s_cachedHwnd;
            }
            uint myPid = GetCurrentProcessId();
            IntPtr found = IntPtr.Zero;
            IntPtr fallback = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid != myPid || !IsWindowVisible(hWnd)) return true;

                StringBuilder cls = new StringBuilder(64);
                GetClassNameW(hWnd, cls, cls.Capacity);
                string clsName = cls.ToString();
                if (clsName == "UnityWndClass")
                {
                    found = hWnd;
                    return false;
                }
                if (fallback == IntPtr.Zero) fallback = hWnd;
                return true;
            }, IntPtr.Zero);

            s_cachedHwnd = (found != IntPtr.Zero) ? found : fallback;
            if (s_cachedHwnd != IntPtr.Zero && s_savedWindowStyle == 0)
            {
                s_savedWindowStyle = GetWindowLong(s_cachedHwnd, GWL_STYLE);
            }
            return s_cachedHwnd;
        }

        public static void SetTitle(string title)
        {
            try
            {
                IntPtr hwnd = GetMainWindowHandle();
                if (hwnd != IntPtr.Zero) SetWindowTextW(hwnd, title);
            }
            catch {}
        }

        public static void SetAlwaysOnTop(bool topMost)
        {
            try
            {
                IntPtr hwnd = GetMainWindowHandle();
                if (hwnd == IntPtr.Zero) return;
                SetWindowPos(hwnd, topMost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch {}
        }

        public static bool GetCurrentMonitorSize(out int w, out int h)
        {
            w = 1920;
            h = 1080;
            try
            {
                IntPtr hwnd = GetMainWindowHandle();
                if (hwnd == IntPtr.Zero) return false;
                IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (GetMonitorInfo(mon, ref mi))
                {
                    w = mi.rcMonitor.Right - mi.rcMonitor.Left;
                    h = mi.rcMonitor.Bottom - mi.rcMonitor.Top;
                    return true;
                }
            }
            catch {}
            return false;
        }

        public static void ApplyBorderless(bool enable, int clientW, int clientH, bool topMost)
        {
            try
            {
                IntPtr hwnd = GetMainWindowHandle();
                if (hwnd == IntPtr.Zero) return;

                if (s_savedWindowStyle == 0)
                {
                    s_savedWindowStyle = GetWindowLong(hwnd, GWL_STYLE);
                }

                IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                GetMonitorInfo(mon, ref mi);

                if (enable)
                {
                    int curStyle = GetWindowLong(hwnd, GWL_STYLE);
                    if (!s_isBorderless && (curStyle & WS_CAPTION) != 0)
                    {
                        s_savedWindowStyle = curStyle;
                    }
                    int borderlessStyle = (curStyle & ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU)) | WS_POPUP;
                    SetWindowLong(hwnd, GWL_STYLE, borderlessStyle);
                    int mw = mi.rcMonitor.Right - mi.rcMonitor.Left;
                    int mh = mi.rcMonitor.Bottom - mi.rcMonitor.Top;
                    SetWindowPos(hwnd, topMost ? HWND_TOPMOST : HWND_TOP,
                        mi.rcMonitor.Left, mi.rcMonitor.Top, mw, mh, SWP_FRAMECHANGED);
                    s_isBorderless = true;
                }
                else
                {
                    int restoreStyle = s_savedWindowStyle;
                    if (restoreStyle == 0)
                    {
                        restoreStyle = GetWindowLong(hwnd, GWL_STYLE) | WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_SYSMENU;
                    }
                    restoreStyle &= ~WS_POPUP;
                    SetWindowLong(hwnd, GWL_STYLE, restoreStyle);
                    s_isBorderless = false;
                    CenterWindowOnMonitor(hwnd, mi, restoreStyle, clientW, clientH, topMost);
                }
            }
            catch {}
        }

        public static void CenterWindow(int clientW, int clientH, bool topMost)
        {
            try
            {
                if (s_isBorderless) return;
                IntPtr hwnd = GetMainWindowHandle();
                if (hwnd == IntPtr.Zero) return;
                IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                MONITORINFO mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(mon, ref mi)) return;
                int style = GetWindowLong(hwnd, GWL_STYLE);
                CenterWindowOnMonitor(hwnd, mi, style, clientW, clientH, topMost);
            }
            catch {}
        }

        private static void CenterWindowOnMonitor(IntPtr hwnd, MONITORINFO mi, int style, int clientW, int clientH, bool topMost)
        {
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            RECT r = new RECT();
            r.Left = 0;
            r.Top = 0;
            r.Right = clientW;
            r.Bottom = clientH;
            AdjustWindowRectEx(ref r, style, false, exStyle);

            int winW = r.Right - r.Left;
            int winH = r.Bottom - r.Top;
            int workW = mi.rcWork.Right - mi.rcWork.Left;
            int workH = mi.rcWork.Bottom - mi.rcWork.Top;

            int x = mi.rcWork.Left + (workW - winW) / 2;
            int y = mi.rcWork.Top + (workH - winH) / 2;
            if (y < mi.rcWork.Top) y = mi.rcWork.Top;
            if (x < mi.rcWork.Left) x = mi.rcWork.Left;

            SetWindowPos(hwnd, topMost ? HWND_TOPMOST : HWND_NOTOPMOST,
                x, y, winW, winH, SWP_FRAMECHANGED);
        }

        public static void OpenFolder(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "explorer.exe";
                psi.Arguments = "\"" + path + "\"";
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch {}
        }
    }
}
