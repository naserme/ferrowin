using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace FerroWin.Services;

public enum GlassBackdropKind
{
    Mica = 2,
    Acrylic = 3,
    MicaAlt = 4
}

public static class Win32Interop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int SW_SHOW = 5;

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;

        public MARGINS(int left, int right, int top, int bottom)
        {
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string? lclassName, string? windowTitle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    public static void EnableDarkTitleBar(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return;

        try
        {
            int useImmersiveDarkMode = 1;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useImmersiveDarkMode, sizeof(int));
        }
        catch
        {
            // Non-critical visual enhancement.
        }
    }

    public static GlassBackdropKind ParseBackdrop(string? name) => name switch
    {
        "Mica" => GlassBackdropKind.Mica,
        "MicaAlt" => GlassBackdropKind.MicaAlt,
        _ => GlassBackdropKind.Acrylic
    };

    public static void ApplyGlassBackdrop(IntPtr hwnd, GlassBackdropKind kind)
    {
        if (hwnd == IntPtr.Zero)
            return;

        try
        {
            int dark = 1;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));

            int corner = DWMWCP_ROUND;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            // Subtle slate/indigo glass rim (COLORREF BGR: #2E384A -> 0x004A382E)
            int borderColor = 0x004A382E;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

            var margins = new MARGINS(-1, -1, -1, -1);
            _ = DwmExtendFrameIntoClientArea(hwnd, ref margins);

            int backdrop = (int)kind;
            _ = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        }
        catch
        {
            // Gracefully degrade on older Windows 10/11 builds without DWM backdrop support.
        }
    }

    public static bool EnsureExplorerRunning()
    {
        try
        {
            if (Process.GetProcessesByName("explorer").Length > 0)
                return true;

            var explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            Process.Start(new ProcessStartInfo
            {
                FileName = explorerPath,
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static int EnsureTaskbarVisible()
    {
        EnsureExplorerRunning();
        var shown = 0;

        try
        {
            var primary = FindWindow("Shell_TrayWnd", null);
            if (primary != IntPtr.Zero)
            {
                ShowWindow(primary, SW_SHOW);
                shown++;
            }

            IntPtr secondary = IntPtr.Zero;
            while (true)
            {
                secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
                if (secondary == IntPtr.Zero)
                    break;

                ShowWindow(secondary, SW_SHOW);
                shown++;
            }
        }
        catch
        {
            // Best-effort taskbar restoration.
        }

        return shown;
    }
}
