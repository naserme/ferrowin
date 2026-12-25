using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using FerroWin.Catalog;
using FerroWin.Models;
using FerroWin.Services;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;
using RadioButton = System.Windows.Controls.RadioButton;

namespace FerroWin.UI;

public partial class MainWindow : Window
{
    private static readonly string[] BackdropCycle = ["Acrylic", "Mica", "MicaAlt"];

    private readonly ConfigService _configService;
    private readonly AppConfig _config;
    private readonly LogService _log;
    private readonly InstallerService _installer;
    private readonly UpdateCheckerService _updateChecker;
    private readonly FallbackService _fallback;
    private readonly WatchdogService _watchdog;
    private readonly TrayService _tray;
    private readonly ObservableCollection<ToolViewModel> _allViewModels = [];
    private readonly ObservableCollection<ToolViewModel> _filteredViewModels = [];
    private readonly ObservableCollection<LogEntryViewModel> _logViewModels = [];

    private bool _isExiting;
    private bool _shownMinimizeBalloon;
    private bool _logCollapsed;

    public MainWindow(
        ConfigService configService,
        AppConfig config,
        LogService log,
        InstallerService installer,
        UpdateCheckerService updateChecker,
        FallbackService fallback,
        WatchdogService watchdog,
        TrayService tray)
    {
        InitializeComponent();

        _configService = configService;
        _config = config;
        _log = log;
        _installer = installer;
        _updateChecker = updateChecker;
        _fallback = fallback;
        _watchdog = watchdog;
        _tray = tray;

        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        AppVersionBadge.Text = ver is not null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v1.2.0";

        ToolsList.ItemsSource = _filteredViewModels;
        LogListBox.ItemsSource = _logViewModels;

        var bundledRoot = ConfigService.GetBundledToolsRoot();
        InstallRootText.Text = ConfigService.HasBundledTools(bundledRoot)
            ? "Offline Bundle Ready"
            : _config.InstallRoot;
        LogPathText.Text = _log.LogFilePath;
        StartWithWindowsBox.IsChecked = PathAndStartupService.IsStartWithWindowsEnabled();
        UpdateBackdropLabel();

        foreach (var def in ToolCatalog.All)
        {
            var enabled = _config.EnabledTools.Contains(def.Id, StringComparer.OrdinalIgnoreCase);
            _allViewModels.Add(new ToolViewModel(def, enabled));
        }

        FilterAll.Content = $"All ({ToolCatalog.All.Count})";
        FilterDaemons.Content = $"Daemons ({ToolCatalog.All.Count(t => t.Category == ToolCategory.ShellAndDaemon)})";
        FilterGui.Content = $"GUI Apps ({ToolCatalog.All.Count(t => t.Category == ToolCategory.GuiReplacement)})";
        FilterCli.Content = $"CLI Tools ({ToolCatalog.All.Count(t => t.Category == ToolCategory.CliUtility)})";

        SyncPresetRadioSelection();
        ApplyFilter();
        SyncStatesToUi();

        foreach (var entry in _log.GetSnapshot())
            _logViewModels.Add(new LogEntryViewModel(entry));
        UpdateLogCount();
        ScrollLogToBottom();

        _log.EntryAdded += OnLogEntryAdded;
        _watchdog.StateChanged += OnWatchdogStateChanged;
        _watchdog.FallbackTriggered += OnFallbackTriggered;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            if (source?.CompositionTarget is not null)
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
            Win32Interop.ApplyGlassBackdrop(hwnd, Win32Interop.ParseBackdrop(_config.GlassBackdrop));
        };
        StateChanged += MainWindow_StateChanged;
        Closing += MainWindow_Closing;
    }

    public void RequestRealExit()
    {
        _isExiting = true;
        Close();
    }

    public async Task ApplyEnabledSuiteAsync()
    {
        ApplySuiteBtn.IsEnabled = false;
        _log.Info("Suite", $"Applying enabled Rust suite ({_config.EnabledTools.Count} tools)...");

        try
        {
            var cliUpdated = false;
            foreach (var vm in _allViewModels.Where(v => v.IsEnabled))
            {
                var def = vm.Definition;
                var existing = ConfigService.DetectInstalledExe(def, _config.InstallRoot);
                if (existing is null)
                {
                    await InstallSingleToolAsync(vm);
                }

                if (def.Mode == ToolMode.CliUtility)
                {
                    cliUpdated = true;
                }
                else if (def.Mode == ToolMode.Daemon)
                {
                    _watchdog.StartTool(def, monitor: true);
                }
            }

            if (cliUpdated && _config.AddCliToUserPath)
            {
                var cliRoot = ConfigService.GetEffectiveInstallRoot(_config.InstallRoot);
                PathAndStartupService.EnsureUserPathContains(Path.Combine(cliRoot, "RustCliBin"), _log);
            }

            _watchdog.RefreshStaticStatus();
            _log.Success("Suite", "Enabled suite applied. Watchdog is actively supervising daemons.");
        }
        finally
        {
            ApplySuiteBtn.IsEnabled = true;
        }
    }

    public async Task RunEmergencyRestoreAsync(bool askConfirmation = true)
    {
        if (askConfirmation)
        {
            var result = MessageBox.Show(
                "This will stop all managed Rust shells/daemons, restore the native Windows taskbar, and return Windows defaults.\n\nProceed?",
                "FerroWin — Emergency Restore",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
                return;
        }

        await _fallback.EmergencyRestoreAllAsync(ToolCatalog.All, _config.InstallRoot, cleanCliPath: false);
        _watchdog.RefreshStaticStatus();
        _tray.ShowBalloon("FerroWin", "Windows defaults restored successfully.");
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            RootContainer.Margin = new Thickness(7);
            MaxIconBorder.Width = 9;
            MaxIconBorder.Height = 9;
        }
        else
        {
            RootContainer.Margin = new Thickness(0);
            MaxIconBorder.Width = 10;
            MaxIconBorder.Height = 10;
        }
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeBtn_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseToTrayBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void BackdropCycleBtn_Click(object sender, RoutedEventArgs e)
    {
        var idx = Array.FindIndex(BackdropCycle, b => string.Equals(b, _config.GlassBackdrop, StringComparison.OrdinalIgnoreCase));
        var next = BackdropCycle[(idx + 1) % BackdropCycle.Length];
        _config.GlassBackdrop = next;
        _configService.Save(_config);
        UpdateBackdropLabel();

        var hwnd = new WindowInteropHelper(this).Handle;
        Win32Interop.ApplyGlassBackdrop(hwnd, Win32Interop.ParseBackdrop(next));
        _log.Info("Theme", $"Switched DWM glass backdrop to {next}.");
    }

    private void UpdateBackdropLabel()
    {
        BackdropLabel.Text = _config.GlassBackdrop switch
        {
            "MicaAlt" => "Glass: Mica Alt",
            "Mica" => "Glass: Mica",
            _ => "Glass: Acrylic"
        };
    }

    private void ToggleLogBtn_Click(object sender, RoutedEventArgs e)
    {
        _logCollapsed = !_logCollapsed;
        LogListBox.Visibility = _logCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ToggleLogBtn.Content = _logCollapsed ? "Expand" : "Collapse";
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_isExiting)
            return;

        e.Cancel = true;
        Hide();
        if (!_shownMinimizeBalloon)
        {
            _shownMinimizeBalloon = true;
            _tray.ShowBalloon("FerroWin is still supervising", "Minimized to System Tray. Crash recovery remains active.");
        }
    }

    private void OnLogEntryAdded(LogEntry entry)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _logViewModels.Add(new LogEntryViewModel(entry));
            while (_logViewModels.Count > 300)
                _logViewModels.RemoveAt(0);
            UpdateLogCount();
            ScrollLogToBottom();
        });
    }

    private void UpdateLogCount() =>
        LogCountText.Text = $"{_logViewModels.Count} events";

    private void ScrollLogToBottom()
    {
        if (_logViewModels.Count > 0)
            LogListBox.ScrollIntoView(_logViewModels[^1]);
    }

    private void OnWatchdogStateChanged()
    {
        Dispatcher.BeginInvoke(SyncStatesToUi);
    }

    private void OnFallbackTriggered(ToolDefinition tool, string summary)
    {
        _tray.ShowBalloon($"{tool.Name} fell back to Windows", summary, isError: true);
    }

    private void SyncStatesToUi()
    {
        var states = _watchdog.GetAllStates();
        var runningCount = 0;
        var bundledCount = 0;
        foreach (var vm in _allViewModels)
        {
            if (states.TryGetValue(vm.Id, out var state))
            {
                vm.ApplyState(state);
                if (state.Status == ToolStatus.Running)
                    runningCount++;
                if (vm.IsBundled)
                    bundledCount++;
            }
        }

        RustRamText.Text = $"{_watchdog.RustSuiteRamMb:0.0} MB";
        WinRamText.Text = $"{_watchdog.WindowsShellRamMb:0.0} MB";
        ActiveCountText.Text = bundledCount > 0
            ? $"{runningCount} Active · {bundledCount}/{ToolCatalog.All.Count} Ready"
            : $"{runningCount} Active · {ToolCatalog.All.Count} Tools";
    }

    private void ApplyFilter()
    {
        _filteredViewModels.Clear();
        IEnumerable<ToolViewModel> query = _allViewModels;

        if (FilterDaemons.IsChecked == true)
            query = query.Where(v => v.Definition.Category == ToolCategory.ShellAndDaemon);
        else if (FilterGui.IsChecked == true)
            query = query.Where(v => v.Definition.Category == ToolCategory.GuiReplacement);
        else if (FilterCli.IsChecked == true)
            query = query.Where(v => v.Definition.Category == ToolCategory.CliUtility);

        var search = SearchBox?.Text;
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(v => v.MatchesSearch(search));

        foreach (var vm in query)
            _filteredViewModels.Add(vm);
    }

    private void Filter_Checked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
            ApplyFilter();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        if (IsLoaded)
            ApplyFilter();
    }

    private void SyncPresetRadioSelection()
    {
        if (string.Equals(_config.SelectedPreset, "Minimal", StringComparison.OrdinalIgnoreCase))
            PresetMinimal.IsChecked = true;
        else if (string.Equals(_config.SelectedPreset, "Full", StringComparison.OrdinalIgnoreCase))
            PresetFull.IsChecked = true;
        else
            PresetRecommended.IsChecked = true;
    }

    private void PresetTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton rb)
            return;

        var preset = rb == PresetMinimal
            ? SuitePreset.Minimal
            : rb == PresetFull
                ? SuitePreset.Full
                : SuitePreset.Recommended;

        var ids = ToolCatalog.GetPresetToolIds(preset).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var vm in _allViewModels)
            vm.IsEnabled = ids.Contains(vm.Id);

        _config.SelectedPreset = preset.ToString();
        SaveEnabledSelection();
        _log.Info("Preset", $"Applied '{preset}' preset ({ids.Count} tools selected).");
    }

    private void ToolCheckBox_Click(object sender, RoutedEventArgs e)
    {
        SaveEnabledSelection();
    }

    private void SaveEnabledSelection()
    {
        _config.EnabledTools = _allViewModels.Where(v => v.IsEnabled).Select(v => v.Id).ToList();
        _configService.Save(_config);
    }

    private void StartWithWindowsBox_Click(object sender, RoutedEventArgs e)
    {
        var enabled = StartWithWindowsBox.IsChecked == true;
        var exePath = Environment.ProcessPath ?? Path.Combine(_config.InstallRoot, "FerroWin", "FerroWin.exe");
        PathAndStartupService.SetStartWithWindows(enabled, exePath, _log);
        _config.StartWithWindows = enabled;
        _configService.Save(_config);
    }

    private async void ApplySuiteBtn_Click(object sender, RoutedEventArgs e)
    {
        await ApplyEnabledSuiteAsync();
    }

    private async void EmergencyBtn_Click(object sender, RoutedEventArgs e)
    {
        await RunEmergencyRestoreAsync(askConfirmation: true);
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        _watchdog.RefreshStaticStatus();
        _log.Info("UI", "Refreshed status and RAM usage.");
    }

    private async void CheckUpdatesBtn_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesBtn.IsEnabled = false;
        CheckUpdatesBtn.Content = "Checking...";
        try
        {
            var progress = new Progress<(int Done, int Total)>(p =>
                CheckUpdatesBtn.Content = $"Checking {p.Done}/{p.Total}...");
            var results = await _updateChecker.CheckAllAsync(_config.InstallRoot, ConfigService.GetBundledToolsRoot(), progress);

            foreach (var info in results)
            {
                var vm = _allViewModels.FirstOrDefault(v => v.Id.Equals(info.ToolId, StringComparison.OrdinalIgnoreCase));
                if (vm is not null)
                {
                    vm.LatestVersion = info.LatestVersion;
                    vm.HasUpdate = info.HasUpdate;
                }
            }

            UpdateAvailableCountBadge();
        }
        finally
        {
            CheckUpdatesBtn.Content = "Check Updates";
            CheckUpdatesBtn.IsEnabled = true;
        }
    }

    private async void UpdateAllBtn_Click(object sender, RoutedEventArgs e)
    {
        UpdateAllBtn.IsEnabled = false;
        try
        {
            var toUpdate = _allViewModels.Where(v => v.HasUpdate).ToList();
            foreach (var vm in toUpdate)
            {
                await InstallSingleToolAsync(vm);
            }
            UpdateAvailableCountBadge();
        }
        finally
        {
            UpdateAllBtn.IsEnabled = true;
        }
    }

    private void UpdateAvailableCountBadge()
    {
        var count = _allViewModels.Count(v => v.HasUpdate);
        if (count > 0)
        {
            UpdateAllBtn.Content = $"Update All ({count})";
            UpdateAllBtn.Visibility = Visibility.Visible;
        }
        else
        {
            UpdateAllBtn.Visibility = Visibility.Collapsed;
        }
    }

    private async void InstallToolBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            var vm = _allViewModels.FirstOrDefault(v => v.Id == id);
            if (vm is not null)
                await InstallSingleToolAsync(vm);
        }
    }

    private async Task InstallSingleToolAsync(ToolViewModel vm)
    {
        if (vm.IsInstalling)
            return;

        var wasRunning = vm.Status == ToolStatus.Running;
        vm.IsInstalling = true;
        vm.InstallProgress = 0;

        if (wasRunning)
        {
            _log.Info(vm.Name, "Stopping running instance before applying update...");
            _watchdog.StopTool(vm.Definition);
            await Task.Delay(400);
        }

        _watchdog.MarkInstalling(vm.Id, true);

        try
        {
            var progress = new Progress<double>(pct => vm.InstallProgress = pct);
            var res = await _installer.InstallOrUpdateAsync(vm.Definition, _config.InstallRoot, progress);
            if (res.Success)
            {
                vm.HasUpdate = false;
                vm.LatestVersion = res.Version;
                if (vm.Definition.Mode == ToolMode.CliUtility && _config.AddCliToUserPath)
                {
                    var cliRoot = ConfigService.GetEffectiveInstallRoot(_config.InstallRoot);
                    PathAndStartupService.EnsureUserPathContains(Path.Combine(cliRoot, "RustCliBin"), _log);
                }
            }
        }
        finally
        {
            vm.IsInstalling = false;
            _watchdog.MarkInstalling(vm.Id, false);
            _watchdog.RefreshStaticStatus();
            UpdateAvailableCountBadge();

            if (wasRunning && vm.Definition.Mode != ToolMode.CliUtility)
            {
                _watchdog.StartTool(vm.Definition, monitor: true);
            }
        }
    }

    private void StartToolBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            var def = ToolCatalog.FindById(id);
            if (def is not null)
            {
                _watchdog.ResetFallbackState(def.Id);
                _watchdog.StartTool(def, monitor: true);
            }
        }
    }

    private void StopToolBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            var def = ToolCatalog.FindById(id);
            if (def is not null)
                _watchdog.StopTool(def);
        }
    }

    private async void RestoreToolBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id })
        {
            var def = ToolCatalog.FindById(id);
            if (def is not null)
            {
                _watchdog.StopTool(def);
                await _fallback.RestoreToolToWindowsDefaultAsync(def, _config.InstallRoot);
                _watchdog.RefreshStaticStatus();
            }
        }
    }
}
