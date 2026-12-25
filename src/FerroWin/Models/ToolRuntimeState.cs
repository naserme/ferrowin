namespace FerroWin.Models;

public enum ToolStatus
{
    NotInstalled,
    InstalledStopped,
    Running,
    Restarting,
    FallenBackToWindows,
    Installing,
    Error
}

public sealed class ToolRuntimeState
{
    public required string ToolId { get; init; }
    public ToolStatus Status { get; set; } = ToolStatus.NotInstalled;
    public string? InstallPath { get; set; }
    public string? InstalledVersion { get; set; }
    public int[] ProcessIds { get; set; } = [];
    public double WorkingSetMb { get; set; }
    public int RestartCount { get; set; }
    public DateTimeOffset? LastStartedAt { get; set; }
    public List<DateTimeOffset> CrashTimestamps { get; set; } = [];
    public string? LastError { get; set; }
    public bool StoppedByUser { get; set; }
    public bool IsMonitored { get; set; }
}
