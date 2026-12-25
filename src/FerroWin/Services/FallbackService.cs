using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using FerroWin.Models;
using Microsoft.Win32;

namespace FerroWin.Services;

public interface IFallbackHandler
{
    Task RestoreToolToWindowsDefaultAsync(ToolDefinition tool, string installRoot, CancellationToken ct = default);
}

public sealed class FallbackService : IFallbackHandler
{
    private readonly LogService _log;

    public FallbackService(LogService log)
    {
        _log = log;
    }

    public async Task RestoreToolToWindowsDefaultAsync(ToolDefinition tool, string installRoot, CancellationToken ct = default)
    {
        _log.Warn(tool.Name, $"Restoring Windows default behavior ({tool.Fallback})...");

        switch (tool.Fallback)
        {
            case FallbackStrategy.SmoothTaskbarRestore:
                await RestoreSmoothTaskbarAsync(tool, installRoot, ct);
                break;

            case FallbackStrategy.KomorebiStop:
                await StopKomorebiAsync(tool, installRoot, ct);
                break;

            case FallbackStrategy.StopOnly:
                KillProcessesByName(tool.ProcessName);
                _log.Success(tool.Name, $"Stopped {tool.Name}; native Windows behavior resumed.");
                break;

            case FallbackStrategy.LaunchExplorer:
                StartShellTarget("explorer.exe");
                _log.Success(tool.Name, "Launched native Windows File Explorer (explorer.exe).");
                break;

            case FallbackStrategy.LaunchTaskManager:
                CheckAndWarnTaskmgrIfeo(tool.Name);
                StartShellTarget("taskmgr.exe");
                _log.Success(tool.Name, "Launched native Windows Task Manager (taskmgr.exe).");
                break;

            case FallbackStrategy.LaunchPhotos:
                StartShellTarget("ms-photos:");
                _log.Success(tool.Name, "Opened native Windows Photos app.");
                break;

            case FallbackStrategy.LaunchNotepad:
                StartShellTarget("notepad.exe");
                _log.Success(tool.Name, "Launched native Windows Notepad (notepad.exe).");
                break;

            case FallbackStrategy.LaunchSnippingTool:
                if (!TryStartShellTarget("SnippingTool.exe"))
                    StartShellTarget("ms-screenclip:");
                _log.Success(tool.Name, "Launched native Windows Snipping Tool.");
                break;

            case FallbackStrategy.LaunchTerminal:
                if (!TryStartShellTarget("wt.exe"))
                    StartShellTarget("powershell.exe");
                _log.Success(tool.Name, "Launched native Windows Terminal / PowerShell.");
                break;

            case FallbackStrategy.LaunchRemoteDesktop:
                StartShellTarget("mstsc.exe");
                _log.Success(tool.Name, "Launched native Windows Remote Desktop (mstsc.exe).");
                break;

            case FallbackStrategy.None:
            default:
                _log.Info(tool.Name, "No Windows fallback required for this utility.");
                break;
        }
    }

    public async Task EmergencyRestoreAllAsync(
        IEnumerable<ToolDefinition> tools,
        string installRoot,
        bool cleanCliPath,
        CancellationToken ct = default)
    {
        _log.Warn("Emergency", "Starting Emergency Restore of all Windows defaults...");

        foreach (var tool in tools)
        {
            if (tool.Mode == ToolMode.CliUtility)
                continue;

            try
            {
                if (tool.Fallback == FallbackStrategy.SmoothTaskbarRestore)
                {
                    await RestoreSmoothTaskbarAsync(tool, installRoot, ct);
                }
                else if (tool.Fallback == FallbackStrategy.KomorebiStop)
                {
                    await StopKomorebiAsync(tool, installRoot, ct);
                }
                else
                {
                    KillProcessesByName(tool.ProcessName);
                }
            }
            catch (Exception ex)
            {
                _log.Error(tool.Name, $"Emergency stop error: {ex.Message}");
            }
        }

        // Always guarantee native Explorer and Taskbar visibility last.
        var restoredBars = Win32Interop.EnsureTaskbarVisible();
        _log.Success("Emergency", $"Ensured explorer.exe running and restored {restoredBars} taskbar window(s).");

        if (cleanCliPath)
        {
            var cliBin = Path.Combine(installRoot, "RustCliBin");
            PathAndStartupService.RemoveFromUserPath(cliBin, _log);
        }

        _log.Success("Emergency", "Emergency Restore completed. Windows defaults are active.");
    }

    private async Task RestoreSmoothTaskbarAsync(ToolDefinition tool, string installRoot, CancellationToken ct)
    {
        var exe = ConfigService.DetectInstalledExe(tool, installRoot);
        if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
        {
            await RunHelperWithTimeoutAsync(exe, "--restore", 4000, ct);
        }

        KillProcessesByName(tool.ProcessName);
        await Task.Delay(300, ct);
        var shown = Win32Interop.EnsureTaskbarVisible();
        _log.Success(tool.Name, $"Native Windows taskbar restored (taskbar windows shown: {shown}).");
    }

    private async Task StopKomorebiAsync(ToolDefinition tool, string installRoot, CancellationToken ct)
    {
        var dir = tool.GetInstallDirectory(installRoot);
        var komorebic = Path.Combine(dir, "komorebic.exe");
        if (File.Exists(komorebic))
        {
            await RunHelperWithTimeoutAsync(komorebic, "stop", 3000, ct);
        }

        KillProcessesByName(tool.ProcessName);
        KillProcessesByName("komorebi-bar");
        _log.Success(tool.Name, "Stopped Komorebi; windows returned to standard floating management.");
    }

    private void CheckAndWarnTaskmgrIfeo(string source)
    {
        const string ifeoPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\taskmgr.exe";
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(ifeoPath, writable: false);
            var debugger = key?.GetValue("Debugger") as string;
            if (!string.IsNullOrWhiteSpace(debugger))
            {
                if (IsAdministrator())
                {
                    using var writeKey = Registry.LocalMachine.OpenSubKey(ifeoPath, writable: true);
                    writeKey?.DeleteValue("Debugger", throwOnMissingValue: false);
                    _log.Success(source, "Removed Task Manager IFEO Debugger override.");
                }
                else
                {
                    _log.Warn(source, $"Task Manager has an IFEO Debugger override ('{debugger}'). Disable it inside Argus or run FerroWin as Administrator to clear.");
                }
            }
        }
        catch
        {
            // Ignore registry inspection errors.
        }
    }

    private static async Task RunHelperWithTimeoutAsync(string exePath, string args, int timeoutMs, CancellationToken ct)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? string.Empty
            });

            if (proc is null)
                return;

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            linkedCts.CancelAfter(timeoutMs);
            await proc.WaitForExitAsync(linkedCts.Token);
        }
        catch
        {
            // Best-effort helper invocation.
        }
    }

    private static void KillProcessesByName(string processName)
    {
        foreach (var proc in Process.GetProcessesByName(processName))
        {
            try
            {
                proc.Kill(entireProcessTree: true);
            }
            catch { }
            finally
            {
                proc.Dispose();
            }
        }
    }

    private static void StartShellTarget(string target)
    {
        TryStartShellTarget(target);
    }

    private static bool TryStartShellTarget(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
