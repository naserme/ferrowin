using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using FerroWin.Catalog;
using FerroWin.Models;

namespace FerroWin.Services;

public sealed record ProcessSnapshot(int[] ProcessIds, double WorkingSetMb);

public interface IProcessController
{
    ProcessSnapshot GetSnapshot(string processName);
    bool StartProcess(ToolDefinition tool, string exePath, string arguments, out string? error);
    void StopProcess(string processName);
    int? ConsumeLastExitCode(string toolId);
    double SampleWindowsShellRamMb();
}

public sealed class RealProcessController : IProcessController
{
    private readonly ConcurrentDictionary<string, Process> _trackedProcesses = new(StringComparer.OrdinalIgnoreCase);

    private static readonly string[] WindowsShellProcesses =
    [
        "explorer",
        "StartMenuExperienceHost",
        "ShellHost",
        "SearchHost",
        "TextInputHost",
        "ShellExperienceHost",
        "SearchIndexer",
        "WidgetService"
    ];

    public ProcessSnapshot GetSnapshot(string processName)
    {
        var procs = Process.GetProcessesByName(processName);
        try
        {
            var ids = new List<int>(procs.Length);
            double totalBytes = 0;
            foreach (var p in procs)
            {
                try
                {
                    ids.Add(p.Id);
                    totalBytes += p.WorkingSet64;
                }
                catch { }
            }

            return new ProcessSnapshot(ids.ToArray(), Math.Round(totalBytes / (1024.0 * 1024.0), 1));
        }
        finally
        {
            foreach (var p in procs)
                p.Dispose();
        }
    }

    public bool StartProcess(ToolDefinition tool, string exePath, string arguments, out string? error)
    {
        error = null;
        try
        {
            var workDir = Path.GetDirectoryName(exePath) ?? string.Empty;
            var args = arguments;

            if (tool.Id.Equals("kanata", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(args))
            {
                InstallerService.EnsureKanataSafeConfig(workDir);
                args = $"-c \"{Path.Combine(workDir, "kanata.kbd")}\"";
            }

            var proc = Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = args,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                CreateNoWindow = tool.Mode == ToolMode.Daemon && tool.Id is "komorebi" or "whkd" or "kanata"
            });

            if (proc is null)
            {
                error = $"OS returned null process handle for {exePath}.";
                return false;
            }

            if (_trackedProcesses.TryRemove(tool.Id, out var previous))
            {
                try { previous.Dispose(); } catch { }
            }
            _trackedProcesses[tool.Id] = proc;

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public void StopProcess(string processName)
    {
        foreach (var p in Process.GetProcessesByName(processName))
        {
            try
            {
                p.Kill(entireProcessTree: true);
            }
            catch { }
            finally
            {
                p.Dispose();
            }
        }
    }

    public int? ConsumeLastExitCode(string toolId)
    {
        if (!_trackedProcesses.TryGetValue(toolId, out var tracked))
            return null;

        try
        {
            if (!tracked.HasExited)
                return null;

            var code = tracked.ExitCode;
            if (_trackedProcesses.TryRemove(toolId, out var removed))
            {
                removed.Dispose();
            }
            return code;
        }
        catch
        {
            if (_trackedProcesses.TryRemove(toolId, out var removed))
            {
                try { removed.Dispose(); } catch { }
            }
            return null;
        }
    }

    public double SampleWindowsShellRamMb()
    {
        double totalBytes = 0;
        foreach (var name in WindowsShellProcesses)
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    totalBytes += p.WorkingSet64;
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }
        }

        return Math.Round(totalBytes / (1024.0 * 1024.0), 1);
    }
}

public sealed class WatchdogService : IDisposable
{
    private readonly ConcurrentDictionary<string, ToolRuntimeState> _states = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, bool> _restartInFlight = new(StringComparer.OrdinalIgnoreCase);
    private readonly IProcessController _proc;
    private readonly IFallbackHandler _fallback;
    private readonly LogService _log;
    private readonly Func<DateTimeOffset> _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;

    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private AppConfig _config;

    public double WindowsShellRamMb { get; private set; }
    public double RustSuiteRamMb { get; private set; }

    public event Action? StateChanged;
    public event Action<ToolDefinition, string>? FallbackTriggered;
    public event Action<ToolDefinition, int, int>? RestartAttempted;

    public WatchdogService(
        AppConfig config,
        LogService log,
        IFallbackHandler fallback,
        IProcessController? processController = null,
        Func<DateTimeOffset>? clock = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        _config = config;
        _log = log;
        _fallback = fallback;
        _proc = processController ?? new RealProcessController();
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _delayAsync = delayAsync ?? Task.Delay;

        foreach (var tool in ToolCatalog.All)
        {
            _states[tool.Id] = new ToolRuntimeState { ToolId = tool.Id };
        }

        RefreshStaticStatus();
    }

    public void UpdateConfig(AppConfig config)
    {
        _config = config;
        RefreshStaticStatus();
    }

    public ToolRuntimeState GetState(string toolId) => _states[toolId];

    public IReadOnlyDictionary<string, ToolRuntimeState> GetAllStates() =>
        new Dictionary<string, ToolRuntimeState>(_states, StringComparer.OrdinalIgnoreCase);

    public void RefreshStaticStatus()
    {
        foreach (var tool in ToolCatalog.All)
        {
            var state = _states[tool.Id];
            var exe = ConfigService.DetectInstalledExe(tool, _config.InstallRoot);
            state.InstallPath = exe;
            state.InstalledVersion = exe is not null
                ? InstallerService.ReadInstalledVersion(tool, _config.InstallRoot) ?? "detected"
                : null;

            if (exe is null)
            {
                state.Status = ToolStatus.NotInstalled;
                state.ProcessIds = [];
                state.WorkingSetMb = 0;
                continue;
            }

            if (tool.Mode == ToolMode.CliUtility)
            {
                state.Status = ToolStatus.InstalledStopped;
                state.WorkingSetMb = 0;
                continue;
            }

            var snap = _proc.GetSnapshot(tool.ProcessName);
            state.ProcessIds = snap.ProcessIds;
            state.WorkingSetMb = snap.WorkingSetMb;

            if (snap.ProcessIds.Length > 0)
            {
                state.Status = ToolStatus.Running;
                state.LastStartedAt ??= _clock();
                state.StoppedByUser = false;
                if (tool.Mode == ToolMode.Daemon)
                {
                    state.IsMonitored = true;
                }
            }
            else if (state.Status is not (ToolStatus.Restarting or ToolStatus.FallenBackToWindows or ToolStatus.Installing))
            {
                state.Status = ToolStatus.InstalledStopped;
            }
        }

        RecomputeRamTotals();
        StateChanged?.Invoke();
    }

    public void StartLoop()
    {
        if (_loopTask is not null && !_loopTask.IsCompleted)
            return;

        _loopCts = new CancellationTokenSource();
        var ct = _loopCts.Token;
        _loopTask = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await TickAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _log.Error("Watchdog", $"Monitor loop error: {ex.Message}");
                }

                try
                {
                    await _delayAsync(TimeSpan.FromMilliseconds(_config.WatchdogPolicy.PollIntervalMs), ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }, ct);
    }

    public async Task StopLoopAsync()
    {
        if (_loopCts is null)
            return;

        await _loopCts.CancelAsync();
        if (_loopTask is not null)
        {
            try { await _loopTask; } catch (OperationCanceledException) { }
        }
        _loopCts.Dispose();
        _loopCts = null;
        _loopTask = null;
    }

    public bool StartTool(ToolDefinition tool, bool monitor = true)
    {
        var state = _states[tool.Id];
        var exe = ConfigService.DetectInstalledExe(tool, _config.InstallRoot);
        if (exe is null)
        {
            state.Status = ToolStatus.NotInstalled;
            state.LastError = "Executable not found.";
            _log.Warn(tool.Name, "Cannot start: tool is not installed.");
            StateChanged?.Invoke();
            return false;
        }

        state.InstallPath = exe;
        var existing = _proc.GetSnapshot(tool.ProcessName);
        if (existing.ProcessIds.Length > 0)
        {
            state.Status = ToolStatus.Running;
            state.ProcessIds = existing.ProcessIds;
            state.WorkingSetMb = existing.WorkingSetMb;
            state.StoppedByUser = false;
            state.IsMonitored = monitor && tool.Mode != ToolMode.CliUtility;
            state.LastStartedAt ??= _clock();
            _log.Info(tool.Name, $"Adopted running process (PID {string.Join(", ", existing.ProcessIds)}).");
            StateChanged?.Invoke();
            return true;
        }

        var ok = _proc.StartProcess(tool, exe, tool.DefaultLaunchArgs, out var err);
        if (!ok)
        {
            state.Status = ToolStatus.Error;
            state.LastError = err;
            _log.Error(tool.Name, $"Failed to start: {err}");
            StateChanged?.Invoke();
            return false;
        }

        state.Status = ToolStatus.Running;
        state.LastStartedAt = _clock();
        state.LastError = null;
        state.StoppedByUser = false;
        state.IsMonitored = monitor && tool.Mode != ToolMode.CliUtility;
        _log.Success(tool.Name, $"Started {tool.ExeName} (monitoring: {state.IsMonitored}).");
        StateChanged?.Invoke();
        return true;
    }

    public void StopTool(ToolDefinition tool)
    {
        var state = _states[tool.Id];
        state.StoppedByUser = true;
        state.IsMonitored = false;
        state.CrashTimestamps.Clear();
        state.RestartCount = 0;

        _proc.StopProcess(tool.ProcessName);

        state.ProcessIds = [];
        state.WorkingSetMb = 0;
        state.Status = ConfigService.DetectInstalledExe(tool, _config.InstallRoot) is not null
            ? ToolStatus.InstalledStopped
            : ToolStatus.NotInstalled;

        _log.Info(tool.Name, $"Stopped by user.");
        RecomputeRamTotals();
        StateChanged?.Invoke();
    }

    public void MarkInstalling(string toolId, bool installing)
    {
        var state = _states[toolId];
        state.Status = installing ? ToolStatus.Installing : ToolStatus.InstalledStopped;
        StateChanged?.Invoke();
    }

    public void ResetFallbackState(string toolId)
    {
        var state = _states[toolId];
        state.CrashTimestamps.Clear();
        state.RestartCount = 0;
        state.LastError = null;
        state.StoppedByUser = false;
        state.Status = ConfigService.DetectInstalledExe(ToolCatalog.FindById(toolId)!, _config.InstallRoot) is not null
            ? ToolStatus.InstalledStopped
            : ToolStatus.NotInstalled;
        StateChanged?.Invoke();
    }

    /// <summary>
    /// Runs a single monitoring pass: samples RAM, adopts running daemons, and handles unexpected exits.
    /// </summary>
    public async Task TickAsync(CancellationToken ct = default)
    {
        var now = _clock();
        var policy = _config.WatchdogPolicy;

        foreach (var tool in ToolCatalog.All)
        {
            if (tool.Mode == ToolMode.CliUtility)
                continue;

            var state = _states[tool.Id];
            if (state.Status == ToolStatus.Installing)
                continue;

            var snap = _proc.GetSnapshot(tool.ProcessName);
            state.ProcessIds = snap.ProcessIds;
            state.WorkingSetMb = snap.WorkingSetMb;

            if (snap.ProcessIds.Length > 0)
            {
                if (state.Status != ToolStatus.Running)
                {
                    state.Status = ToolStatus.Running;
                    state.LastStartedAt ??= now;
                    state.StoppedByUser = false;
                }

                // Clear crash streak once healthy uptime threshold is reached.
                if (state.LastStartedAt.HasValue &&
                    (now - state.LastStartedAt.Value).TotalSeconds >= policy.HealthyUptimeSeconds &&
                    (state.CrashTimestamps.Count > 0 || state.RestartCount > 0))
                {
                    state.CrashTimestamps.Clear();
                    state.RestartCount = 0;
                    _log.Info(tool.Name, $"Process healthy for >= {policy.HealthyUptimeSeconds}s; crash counter reset.");
                }

                if (tool.Mode == ToolMode.Daemon && !state.StoppedByUser)
                {
                    state.IsMonitored = true;
                }
            }
            else
            {
                var wasRunningMonitored = state.Status == ToolStatus.Running && state.IsMonitored && !state.StoppedByUser;
                if (wasRunningMonitored)
                {
                    var exitCode = _proc.ConsumeLastExitCode(tool.Id);
                    if (tool.Mode == ToolMode.OnDemandApp && exitCode == 0)
                    {
                        state.IsMonitored = false;
                        state.Status = ConfigService.DetectInstalledExe(tool, _config.InstallRoot) is not null
                            ? ToolStatus.InstalledStopped
                            : ToolStatus.NotInstalled;
                        state.LastError = null;
                        state.CrashTimestamps.Clear();
                        state.RestartCount = 0;
                        _log.Info(tool.Name, "Closed cleanly by user.");
                    }
                    else
                    {
                        await HandleUnexpectedExitAsync(tool, ct);
                    }
                }
            }
        }

        RecomputeRamTotals();
        StateChanged?.Invoke();
    }

    public async Task HandleUnexpectedExitAsync(ToolDefinition tool, CancellationToken ct = default)
    {
        if (!_restartInFlight.TryAdd(tool.Id, true))
            return;

        try
        {
            var state = _states[tool.Id];
            var policy = _config.WatchdogPolicy;
            var now = _clock();

            // Reset crash history if process stayed healthy long enough before exiting.
            if (state.LastStartedAt.HasValue &&
                (now - state.LastStartedAt.Value).TotalSeconds >= policy.HealthyUptimeSeconds)
            {
                state.CrashTimestamps.Clear();
                state.RestartCount = 0;
            }

            // Prune crashes outside the configured sliding window.
            var cutoff = now.AddSeconds(-policy.CrashWindowSeconds);
            state.CrashTimestamps.RemoveAll(ts => ts < cutoff);
            state.CrashTimestamps.Add(now);

            var crashCount = state.CrashTimestamps.Count;
            if (crashCount <= policy.MaxRestarts)
            {
                var attempt = crashCount;
                var backoff = policy.GetBackoffSeconds(attempt);
                state.Status = ToolStatus.Restarting;
                state.RestartCount = attempt;
                _log.Warn(tool.Name, $"Unexpected exit detected (crash {crashCount}/{policy.MaxRestarts} in {policy.CrashWindowSeconds}s). Restarting in {backoff}s...");
                RestartAttempted?.Invoke(tool, attempt, policy.MaxRestarts);
                StateChanged?.Invoke();

                if (backoff > 0)
                    await _delayAsync(TimeSpan.FromSeconds(backoff), ct);

                if (state.StoppedByUser)
                    return;

                var exe = ConfigService.DetectInstalledExe(tool, _config.InstallRoot);
                if (exe is not null && _proc.StartProcess(tool, exe, tool.DefaultLaunchArgs, out var err))
                {
                    state.Status = ToolStatus.Running;
                    state.LastStartedAt = _clock();
                    state.LastError = null;
                    _log.Success(tool.Name, $"Restart attempt {attempt}/{policy.MaxRestarts} succeeded.");
                    StateChanged?.Invoke();
                    return;
                }

                // Restart launch failed — escalate straight to Windows default fallback.
                state.LastError = exe is null ? "Executable missing." : "Restart failed.";
                _log.Error(tool.Name, $"Restart attempt {attempt} failed: {state.LastError}. Escalating to Windows fallback.");
            }
            else
            {
                _log.Error(tool.Name, $"Crash limit exceeded ({crashCount} crashes in {policy.CrashWindowSeconds}s). Falling back to Windows default.");
            }

            state.IsMonitored = false;
            state.Status = ToolStatus.FallenBackToWindows;
            state.ProcessIds = [];
            state.WorkingSetMb = 0;

            await _fallback.RestoreToolToWindowsDefaultAsync(tool, _config.InstallRoot, ct);
            FallbackTriggered?.Invoke(tool, tool.FallbackSummary);
            StateChanged?.Invoke();
        }
        finally
        {
            _restartInFlight.TryRemove(tool.Id, out _);
        }
    }

    private void RecomputeRamTotals()
    {
        RustSuiteRamMb = Math.Round(_states.Values.Sum(s => s.WorkingSetMb), 1);
        WindowsShellRamMb = _proc.SampleWindowsShellRamMb();
    }

    public void Dispose()
    {
        _loopCts?.Cancel();
        _loopCts?.Dispose();
    }
}
