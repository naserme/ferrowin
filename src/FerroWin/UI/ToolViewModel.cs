using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using FerroWin.Models;
using FerroWin.Services;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace FerroWin.UI;

public sealed class LogEntryViewModel
{
    public string TimeText { get; }
    public string LevelText { get; }
    public string SourceText { get; }
    public string MessageText { get; }
    public Brush LevelBrush { get; }

    public LogEntryViewModel(LogEntry entry)
    {
        TimeText = entry.Timestamp.ToString("HH:mm:ss");
        LevelText = entry.Level switch
        {
            LogLevel.Success => "OK",
            LogLevel.Warn => "WARN",
            LogLevel.Error => "ERR",
            _ => "INFO"
        };
        SourceText = entry.Source;
        MessageText = entry.Message;
        LevelBrush = entry.Level switch
        {
            LogLevel.Success => MakeFrozenBrush(255, 0x4A, 0xDE, 0x80),
            LogLevel.Warn => MakeFrozenBrush(255, 0xFB, 0xBF, 0x24),
            LogLevel.Error => MakeFrozenBrush(255, 0xFB, 0x71, 0x85),
            _ => MakeFrozenBrush(255, 0x93, 0xC5, 0xFD)
        };
    }

    private static SolidColorBrush MakeFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}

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
    public string Monogram { get; }
    public string ReplacesText => $"Replaces {Definition.ReplacesWindowsTool}";
    public string Description => Definition.Description;
    public string FallbackSummary => Definition.FallbackSummary;
    public string CategoryBadge => Definition.Category switch
    {
        ToolCategory.ShellAndDaemon => "DAEMON",
        ToolCategory.GuiReplacement => "GUI APP",
        ToolCategory.CliUtility => "CLI",
        _ => "TOOL"
    };

    public Brush IconBackgroundBrush { get; }
    public Brush IconBorderBrush { get; }
    public Brush IconForegroundBrush { get; }
    public Brush CategoryPillBackground { get; }
    public Brush CategoryPillForeground { get; }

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
                OnPropertyChanged(nameof(StatusDotBrush));
                OnPropertyChanged(nameof(StatusPillBackground));
                OnPropertyChanged(nameof(StatusPillBorder));
                OnPropertyChanged(nameof(StatusPillForeground));
                OnPropertyChanged(nameof(CanStart));
                OnPropertyChanged(nameof(CanStop));
                OnPropertyChanged(nameof(InstallButtonText));
                OnPropertyChanged(nameof(StartButtonText));
            }
        }
    }

    public string StatusBadgeText => _status switch
    {
        ToolStatus.NotInstalled => "Not installed",
        ToolStatus.InstalledStopped => IsCli ? "Ready in PATH" : "Standby",
        ToolStatus.Running => "Running",
        ToolStatus.Restarting => $"Restarting ({_restartCount})",
        ToolStatus.FallenBackToWindows => "Windows fallback",
        ToolStatus.Installing => $"Updating {_installProgress:0}%",
        ToolStatus.Error => "Error",
        _ => _status.ToString()
    };

    public Brush StatusDotBrush => _status switch
    {
        ToolStatus.Running => MakeBrush(255, 0x4A, 0xDE, 0x80),
        ToolStatus.InstalledStopped => MakeBrush(255, 0x60, 0xA5, 0xFA),
        ToolStatus.Restarting => MakeBrush(255, 0xFB, 0xBF, 0x24),
        ToolStatus.FallenBackToWindows => MakeBrush(255, 0xFB, 0x71, 0x85),
        ToolStatus.Installing => MakeBrush(255, 0xA7, 0x8B, 0xFA),
        ToolStatus.Error => MakeBrush(255, 0xFB, 0x71, 0x85),
        _ => MakeBrush(255, 0x94, 0xA3, 0xB8)
    };

    public Brush StatusPillBackground => _status switch
    {
        ToolStatus.Running => MakeBrush(0x2E, 0x22, 0xC5, 0x5E),
        ToolStatus.InstalledStopped => MakeBrush(0x28, 0x3B, 0x82, 0xF6),
        ToolStatus.Restarting => MakeBrush(0x32, 0xF5, 0x9E, 0x0B),
        ToolStatus.FallenBackToWindows => MakeBrush(0x34, 0xEF, 0x44, 0x44),
        ToolStatus.Installing => MakeBrush(0x32, 0x8B, 0x5C, 0xF6),
        ToolStatus.Error => MakeBrush(0x34, 0xEF, 0x44, 0x44),
        _ => MakeBrush(0x22, 0x94, 0xA3, 0xB8)
    };

    public Brush StatusPillBorder => _status switch
    {
        ToolStatus.Running => MakeBrush(0x66, 0x4A, 0xDE, 0x80),
        ToolStatus.InstalledStopped => MakeBrush(0x55, 0x60, 0xA5, 0xFA),
        ToolStatus.Restarting => MakeBrush(0x66, 0xFB, 0xBF, 0x24),
        ToolStatus.FallenBackToWindows => MakeBrush(0x66, 0xFB, 0x71, 0x85),
        ToolStatus.Installing => MakeBrush(0x66, 0xA7, 0x8B, 0xFA),
        ToolStatus.Error => MakeBrush(0x66, 0xFB, 0x71, 0x85),
        _ => MakeBrush(0x38, 0x94, 0xA3, 0xB8)
    };

    public Brush StatusPillForeground => _status switch
    {
        ToolStatus.Running => MakeBrush(255, 0x86, 0xEF, 0xAC),
        ToolStatus.InstalledStopped => MakeBrush(255, 0xBF, 0xDB, 0xFE),
        ToolStatus.Restarting => MakeBrush(255, 0xFD, 0xE6, 0x8A),
        ToolStatus.FallenBackToWindows => MakeBrush(255, 0xFE, 0xCA, 0xCA),
        ToolStatus.Installing => MakeBrush(255, 0xDD, 0xD6, 0xFE),
        ToolStatus.Error => MakeBrush(255, 0xFE, 0xCA, 0xCA),
        _ => MakeBrush(255, 0xCB, 0xD5, 0xE1)
    };

    public string InstallButtonText =>
        _hasUpdate && !string.IsNullOrWhiteSpace(_latestVersion)
            ? $"Update {_latestVersion}"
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
            ? $"{_versionText} → {_latestVersion}"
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
        Monogram = BuildMonogram(definition.Name);

        switch (definition.Category)
        {
            case ToolCategory.ShellAndDaemon:
                IconBackgroundBrush = MakeGradientBrush(Color.FromArgb(0x4A, 0x38, 0xBD, 0xF8), Color.FromArgb(0x4A, 0x63, 0x66, 0xF1));
                IconBorderBrush = MakeBrush(0x66, 0x7D, 0xD3, 0xFC);
                IconForegroundBrush = MakeBrush(255, 0xE0, 0xF2, 0xFE);
                CategoryPillBackground = MakeBrush(0x28, 0x38, 0xBD, 0xF8);
                CategoryPillForeground = MakeBrush(255, 0x7D, 0xD3, 0xFC);
                break;

            case ToolCategory.GuiReplacement:
                IconBackgroundBrush = MakeGradientBrush(Color.FromArgb(0x4A, 0x60, 0xA5, 0xFA), Color.FromArgb(0x4A, 0xA8, 0x55, 0xF7));
                IconBorderBrush = MakeBrush(0x66, 0xC4, 0xB5, 0xFD);
                IconForegroundBrush = MakeBrush(255, 0xF3, 0xE8, 0xFF);
                CategoryPillBackground = MakeBrush(0x28, 0xA8, 0x55, 0xF7);
                CategoryPillForeground = MakeBrush(255, 0xD8, 0xB4, 0xFE);
                break;

            default:
                IconBackgroundBrush = MakeGradientBrush(Color.FromArgb(0x4A, 0x34, 0xD3, 0x99), Color.FromArgb(0x4A, 0x06, 0xB6, 0xD4));
                IconBorderBrush = MakeBrush(0x66, 0x6E, 0xE7, 0xB7);
                IconForegroundBrush = MakeBrush(255, 0xD1, 0xFA, 0xE5);
                CategoryPillBackground = MakeBrush(0x28, 0x34, 0xD3, 0x99);
                CategoryPillForeground = MakeBrush(255, 0x6E, 0xE7, 0xB7);
                break;
        }
    }

    public bool MatchesSearch(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        var q = query.Trim();
        return Name.Contains(q, StringComparison.OrdinalIgnoreCase)
               || Definition.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
               || Definition.ReplacesWindowsTool.Contains(q, StringComparison.OrdinalIgnoreCase)
               || Definition.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
               || CategoryBadge.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    public void ApplyState(ToolRuntimeState state)
    {
        RestartCount = state.RestartCount;
        Status = state.Status;
        VersionText = state.InstalledVersion ?? "—";
        IsBundled = ConfigService.IsBundledTool(Definition);
        OnPropertyChanged(nameof(UpdateBadgeText));
        RamText = state.WorkingSetMb > 0 ? $"{state.WorkingSetMb:0.0} MB" : (IsCli ? "0 MB idle" : "—");
        StatusDetail = state.Status switch
        {
            ToolStatus.Running when state.ProcessIds.Length > 0 => $"PID {string.Join(", ", state.ProcessIds)}",
            ToolStatus.FallenBackToWindows => "Crash limit hit — Windows default active",
            ToolStatus.Error when !string.IsNullOrEmpty(state.LastError) => state.LastError,
            _ => ""
        };
    }

    private static string BuildMonogram(string name)
    {
        var parts = name.Split([' ', ':', '-', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";

        var clean = new string(name.Where(char.IsLetterOrDigit).ToArray());
        if (clean.Length >= 2)
            return clean[..2].ToUpperInvariant();

        return clean.ToUpperInvariant();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static SolidColorBrush MakeBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush MakeGradientBrush(Color start, Color end)
    {
        var brush = new LinearGradientBrush(start, end, 45);
        brush.Freeze();
        return brush;
    }
}
