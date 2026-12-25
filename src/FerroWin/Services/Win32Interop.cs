using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace FerroWin.Services;

public static class Win32Interop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int SW_SHOW = 5;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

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
