using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using FerroWin.Catalog;
using FerroWin.Services;
using FerroWin.UI;
using Application = System.Windows.Application;

namespace FerroWin;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;
    private TrayService? _tray;
    private WatchdogService? _watchdog;
    private MainWindow? _mainWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args.Select(a => a.Trim().ToLowerInvariant()).ToHashSet();
        var configService = new ConfigService();
        var config = configService.Load();
        var log = new LogService(configService.ConfigDirectory);
        var fallback = new FallbackService(log);

        // Headless CLI: Emergency restore all Windows defaults.
        if (args.Contains("--restore-all"))
        {
            await fallback.EmergencyRestoreAllAsync(ToolCatalog.All, config.InstallRoot, cleanCliPath: false);
            Shutdown(0);
            return;
        }

        // Headless CLI: Write JSON status snapshot of all 17 tools.
        if (args.Contains("--status"))
        {
            using var probeWatchdog = new WatchdogService(config, log, fallback);
            probeWatchdog.RefreshStaticStatus();

            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            var appVersion = ver is not null ? $"{ver.Major}.{ver.Minor}.{ver.Build}" : "1.1.0";
            var bundledRoot = ConfigService.GetBundledToolsRoot();
            var bundledCount = ToolCatalog.All.Count(t => ConfigService.IsBundledTool(t, bundledRoot));

            var snapshot = new
            {
                timestamp = DateTimeOffset.Now,
                appVersion,
                installRoot = config.InstallRoot,
                bundledToolsRoot = bundledRoot,
                bundledCount,
                rustSuiteRamMb = probeWatchdog.RustSuiteRamMb,
                windowsShellRamMb = probeWatchdog.WindowsShellRamMb,
                tools = ToolCatalog.All.Select(t =>
                {
                    var s = probeWatchdog.GetState(t.Id);
                    return new
                    {
                        id = t.Id,
                        name = t.Name,
                        category = t.Category.ToString(),
                        mode = t.Mode.ToString(),
                        installed = s.InstallPath is not null,
                        bundled = ConfigService.IsBundledTool(t, bundledRoot),
                        installPath = s.InstallPath,
                        version = s.InstalledVersion,
                        status = s.Status.ToString(),
                        processIds = s.ProcessIds,
                        workingSetMb = s.WorkingSetMb
                    };
                }).ToList()
            };

            var statusFile = Path.Combine(configService.ConfigDirectory, "status.json");
            Directory.CreateDirectory(configService.ConfigDirectory);
            File.WriteAllText(statusFile, JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));
            Shutdown(0);
            return;
        }

        // Enforce single interactive instance.
        _singleInstanceMutex = new Mutex(true, @"Local\FerroWin_SingleInstance_Mutex", out var isNewInstance);
        if (!isNewInstance)
        {
            Shutdown(0);
            return;
        }

        var installer = new InstallerService(log);
        var updateChecker = new UpdateCheckerService(log);
        _watchdog = new WatchdogService(config, log, fallback);
        _tray = new TrayService();

        _mainWindow = new MainWindow(configService, config, log, installer, updateChecker, fallback, _watchdog, _tray);

        _tray.OpenRequested += () => ShowDashboard();
        _tray.ApplySuiteRequested += async () =>
        {
            ShowDashboard();
            await _mainWindow.ApplyEnabledSuiteAsync();
        };
        _tray.EmergencyRestoreRequested += async () => await _mainWindow.RunEmergencyRestoreAsync(askConfirmation: false);
        _tray.ExitRestoreRequested += async () =>
        {
            await _watchdog.StopLoopAsync();
            await fallback.EmergencyRestoreAllAsync(ToolCatalog.All, config.InstallRoot, cleanCliPath: false);
            _mainWindow.RequestRealExit();
            Shutdown(0);
        };
        _tray.ExitKeepRunningRequested += async () =>
        {
            await _watchdog.StopLoopAsync();
            _mainWindow.RequestRealExit();
            Shutdown(0);
        };

        log.Info("FerroWin", $"Started with install root: {config.InstallRoot}");
        _watchdog.StartLoop();

        var startMinimized = args.Contains("--minimized") || args.Contains("--tray");
        if (startMinimized)
        {
            _tray.ShowBalloon("FerroWin Active", "Running in System Tray and supervising enabled Rust tools.");
            if (config.AutoStartDaemonsOnLaunch)
            {
                foreach (var tool in ToolCatalog.All.Where(t =>
                    t.Mode == Models.ToolMode.Daemon &&
                    config.EnabledTools.Contains(t.Id, StringComparer.OrdinalIgnoreCase) &&
                    ConfigService.DetectInstalledExe(t, config.InstallRoot) is not null))
                {
                    _watchdog.StartTool(tool, monitor: true);
                }
            }
        }
        else
        {
            ShowDashboard();
        }
    }

    private void ShowDashboard()
    {
        if (_mainWindow is null)
            return;

        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _watchdog?.Dispose();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
