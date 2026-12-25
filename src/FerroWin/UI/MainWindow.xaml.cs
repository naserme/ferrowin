using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using FerroWin.Catalog;
using FerroWin.Models;
using FerroWin.Services;
using MessageBox = System.Windows.MessageBox;
using RadioButton = System.Windows.Controls.RadioButton;
using Button = System.Windows.Controls.Button;

namespace FerroWin.UI;

public partial class MainWindow : Window
{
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

    private bool _suppressPresetEvent;
    private bool _isExiting;
    private bool _shownMinimizeBalloon;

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
        AppVersionBadge.Text = ver is not null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v1.1.0";

        ToolsList.ItemsSource = _filteredViewModels;
        var bundledRoot = ConfigService.GetBundledToolsRoot();
        InstallRootText.Text = ConfigService.HasBundledTools(bundledRoot)
            ? $"Bundled Tools: {bundledRoot} (Offline Ready)"
            : $"Install Root: {_config.InstallRoot}";
        LogPathText.Text = _log.LogFilePath;
        StartWithWindowsBox.IsChecked = PathAndStartupService.IsStartWithWindowsEnabled();

        _suppressPresetEvent = true;
        foreach (ComboBoxItem item in PresetCombo.Items)
        {
            if (string.Equals(item.Content?.ToString(), _config.SelectedPreset, StringComparison.OrdinalIgnoreCase))
            {
                PresetCombo.SelectedItem = item;
                break;
            }
        }
        _suppressPresetEvent = false;

        foreach (var def in ToolCatalog.All)
        {
            var enabled = _config.EnabledTools.Contains(def.Id, StringComparer.OrdinalIgnoreCase);
            _allViewModels.Add(new ToolViewModel(def, enabled));
        }

        FilterAll.Content = $"All ({ToolCatalog.All.Count})";
        FilterDaemons.Content = $"Shell & Daemons ({ToolCatalog.All.Count(t => t.Category == ToolCategory.ShellAndDaemon)})";
        FilterGui.Content = $"GUI Apps ({ToolCatalog.All.Count(t => t.Category == ToolCategory.GuiReplacement)})";
        FilterCli.Content = $"CLI Tools ({ToolCatalog.All.Count(t => t.Category == ToolCategory.CliUtility)})";

        ApplyFilter();
        SyncStatesToUi();

        foreach (var entry in _log.GetSnapshot())
            LogListBox.Items.Add(entry.ToString());
        ScrollLogToBottom();

        _log.EntryAdded += OnLogEntryAdded;
        _watchdog.StateChanged += OnWatchdogStateChanged;
        _watchdog.FallbackTriggered += OnFallbackTriggered;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.EnableDarkTitleBar(hwnd);
        };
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
            LogListBox.Items.Add(entry.ToString());
            while (LogListBox.Items.Count > 300)
                LogListBox.Items.RemoveAt(0);
            ScrollLogToBottom();
        });
    }

    private void ScrollLogToBottom()
    {
        if (LogListBox.Items.Count > 0)
            LogListBox.ScrollIntoView(LogListBox.Items[^1]);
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
        foreach (var vm in _allViewModels)
        {
            if (states.TryGetValue(vm.Id, out var state))
            {
                vm.ApplyState(state);
                if (state.Status == ToolStatus.Running)
                    runningCount++;
            }
        }

        RustRamText.Text = $"Rust Suite: {_watchdog.RustSuiteRamMb:0.0} MB";
        WinRamText.Text = $"Windows Shell: {_watchdog.WindowsShellRamMb:0.0} MB";
        ActiveCountText.Text = $"Active: {runningCount} / {ToolCatalog.All.Count}";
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

        foreach (var vm in query)
            _filteredViewModels.Add(vm);
    }

    private void Filter_Checked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
            ApplyFilter();
    }

    private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressPresetEvent || !IsLoaded)
            return;

        if (PresetCombo.SelectedItem is ComboBoxItem item &&
            Enum.TryParse<SuitePreset>(item.Content?.ToString(), out var preset))
        {
            var ids = ToolCatalog.GetPresetToolIds(preset).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var vm in _allViewModels)
                vm.IsEnabled = ids.Contains(vm.Id);

            _config.SelectedPreset = preset.ToString();
            SaveEnabledSelection();
            _log.Info("Preset", $"Applied '{preset}' preset ({ids.Count} tools selected).");
        }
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
