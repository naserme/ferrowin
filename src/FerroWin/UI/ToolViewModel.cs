using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using FerroWin.Models;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace FerroWin.UI;

public sealed class ToolViewModel : INotifyPropertyChanged
{
    private bool _isEnabled;
    private ToolStatus _status = ToolStatus.NotInstalled;
    private string _versionText = "—";
    private string _ramText = "—";
    private string _statusDetail = "";
    private double _installProgress;
    private bool _isInstalling;
    private int _restartCount;
    private string? _latestVersion;
    private bool _hasUpdate;
    private bool _isBundled;

    public ToolDefinition Definition { get; }

    public string Id => Definition.Id;
    public string Name => Definition.Name;
    public string ReplacesText => $"Replaces: {Definition.ReplacesWindowsTool}";
    public string Description => Definition.Description;
    public string FallbackSummary => $"Fallback: {Definition.FallbackSummary}";
    public string CategoryBadge => Definition.Category switch
    {
        ToolCategory.ShellAndDaemon => "DAEMON",
        ToolCategory.GuiReplacement => "GUI APP",
        ToolCategory.CliUtility => "CLI TOOL",
        _ => "TOOL"
    };
    public bool IsCli => Definition.Mode == ToolMode.CliUtility;
    public bool CanStart => !IsCli && _status is ToolStatus.InstalledStopped or ToolStatus.FallenBackToWindows or ToolStatus.Error;
    public bool CanStop => !IsCli && _status is ToolStatus.Running or ToolStatus.Restarting;
    public bool CanRestore => !IsCli && Definition.Fallback != FallbackStrategy.None;

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled != value)
            {
                _isEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    public ToolStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusBadgeText));
                OnPropertyChanged(nameof(StatusBadgeBrush));
                OnPropertyChanged(nameof(CanStart));
                OnPropertyChanged(nameof(CanStop));
                OnPropertyChanged(nameof(InstallButtonText));
                OnPropertyChanged(nameof(StartButtonText));
            }
        }
    }

    public string StatusBadgeText => _status switch
    {
        ToolStatus.NotInstalled => "NOT INSTALLED",
        ToolStatus.InstalledStopped => IsCli ? "INSTALLED (PATH)" : "READY",
        ToolStatus.Running => "RUNNING",
        ToolStatus.Restarting => $"RESTARTING ({_restartCount})",
        ToolStatus.FallenBackToWindows => "WINDOWS FALLBACK",
        ToolStatus.Installing => $"INSTALLING {_installProgress:0}%",
        ToolStatus.Error => "ERROR",
        _ => _status.ToString().ToUpperInvariant()
    };

    public Brush StatusBadgeBrush => _status switch
    {
        ToolStatus.Running => MakeBrush(0x22, 0xC5, 0x5E),
        ToolStatus.InstalledStopped => MakeBrush(0x3B, 0x82, 0xF6),
        ToolStatus.Restarting => MakeBrush(0xF5, 0x9E, 0x0B),
        ToolStatus.FallenBackToWindows => MakeBrush(0xEF, 0x44, 0x44),
        ToolStatus.Installing => MakeBrush(0x8B, 0x5C, 0xF6),
        ToolStatus.Error => MakeBrush(0xEF, 0x44, 0x44),
        _ => MakeBrush(0x4B, 0x55, 0x63)
    };

    public string InstallButtonText =>
        _hasUpdate && !string.IsNullOrWhiteSpace(_latestVersion)
            ? $"Update to {_latestVersion}"
            : _status == ToolStatus.NotInstalled
                ? "Install"
                : "Reinstall";

    public string StartButtonText => Definition.Mode == ToolMode.Daemon ? "Start" : "Launch";

    public string? LatestVersion
    {
        get => _latestVersion;
        set
        {
            if (_latestVersion != value)
            {
                _latestVersion = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(UpdateBadgeText));
                OnPropertyChanged(nameof(InstallButtonText));
            }
        }
    }

    public bool HasUpdate
    {
        get => _hasUpdate;
        set
        {
            if (_hasUpdate != value)
            {
                _hasUpdate = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(UpdateBadgeText));
                OnPropertyChanged(nameof(InstallButtonText));
            }
        }
    }

    public string UpdateBadgeText =>
        _hasUpdate && !string.IsNullOrWhiteSpace(_latestVersion)
            ? $"UPDATE: {_versionText} -> {_latestVersion}"
            : string.Empty;

    public bool IsBundled
    {
        get => _isBundled;
        set
        {
            if (_isBundled != value)
            {
                _isBundled = value;
                OnPropertyChanged();
            }
        }
    }

    public string VersionText
    {
        get => _versionText;
        set { if (_versionText != value) { _versionText = value; OnPropertyChanged(); } }
    }

    public string RamText
    {
        get => _ramText;
        set { if (_ramText != value) { _ramText = value; OnPropertyChanged(); } }
    }

    public string StatusDetail
    {
        get => _statusDetail;
        set { if (_statusDetail != value) { _statusDetail = value; OnPropertyChanged(); } }
    }

    public double InstallProgress
    {
        get => _installProgress;
        set
        {
            _installProgress = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusBadgeText));
        }
    }

    public bool IsInstalling
    {
        get => _isInstalling;
        set { if (_isInstalling != value) { _isInstalling = value; OnPropertyChanged(); } }
    }

    public int RestartCount
    {
        get => _restartCount;
        set
        {
            if (_restartCount != value)
            {
                _restartCount = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusBadgeText));
            }
        }
    }

    public ToolViewModel(ToolDefinition definition, bool isEnabled)
    {
        Definition = definition;
        _isEnabled = isEnabled;
    }

    public void ApplyState(ToolRuntimeState state)
    {
        RestartCount = state.RestartCount;
        Status = state.Status;
        VersionText = state.InstalledVersion ?? "—";
        IsBundled = FerroWin.Services.ConfigService.IsBundledTool(Definition);
        OnPropertyChanged(nameof(UpdateBadgeText));
        RamText = state.WorkingSetMb > 0 ? $"{state.WorkingSetMb:0.0} MB" : (IsCli ? "0 MB idle" : "—");
        StatusDetail = state.Status switch
        {
            ToolStatus.Running when state.ProcessIds.Length > 0 => $"PID: {string.Join(", ", state.ProcessIds)}",
            ToolStatus.FallenBackToWindows => "Crash limit reached — restored Windows default",
            ToolStatus.Error when !string.IsNullOrEmpty(state.LastError) => state.LastError,
            _ => state.InstallPath ?? ""
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static SolidColorBrush MakeBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
