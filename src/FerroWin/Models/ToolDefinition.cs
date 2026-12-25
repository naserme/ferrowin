using System.IO;

namespace FerroWin.Models;

public enum ToolCategory
{
    ShellAndDaemon,
    GuiReplacement,
    CliUtility
}

public enum ToolMode
{
    /// <summary>Continuously supervised background shell or daemon process.</summary>
    Daemon,

    /// <summary>On-demand GUI replacement monitored while open; auto-falls back on crash.</summary>
    OnDemandApp,

    /// <summary>Fast CLI utility installed into RustCliBin and added to User PATH.</summary>
    CliUtility
}

public enum FallbackStrategy
{
    SmoothTaskbarRestore,
    KomorebiStop,
    StopOnly,
    LaunchExplorer,
    LaunchTaskManager,
    LaunchPhotos,
    LaunchNotepad,
    LaunchSnippingTool,
    LaunchTerminal,
    LaunchRemoteDesktop,
    None
}

public sealed class ToolDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ReplacesWindowsTool { get; init; }
    public required string Description { get; init; }
    public required ToolCategory Category { get; init; }
    public required ToolMode Mode { get; init; }
    public required string GitHubRepo { get; init; }
    public required string FolderName { get; init; }
    public required string ExeName { get; init; }
    public required string ProcessName { get; init; }
    public required string AssetRegex { get; init; }
    public string[] CompanionExePatterns { get; init; } = [];
    public string DefaultLaunchArgs { get; init; } = string.Empty;
    public FallbackStrategy Fallback { get; init; } = FallbackStrategy.None;
    public required string FallbackSummary { get; init; }
    public double EstimatedRamMb { get; init; }
    public bool IsRecommended { get; init; }
    public bool IsMinimal { get; init; }
    public bool RequiresSingleExeInFolder { get; init; }

    public string GitHubUrl => $"https://github.com/{GitHubRepo}";
    public string ApiLatestReleaseUrl => $"https://api.github.com/repos/{GitHubRepo}/releases/latest";

    public string GetInstallDirectory(string installRoot)
    {
        return Mode == ToolMode.CliUtility
            ? Path.Combine(installRoot, "RustCliBin")
            : Path.Combine(installRoot, FolderName);
    }

    public string GetExpectedExePath(string installRoot)
    {
        return Path.Combine(GetInstallDirectory(installRoot), ExeName);
    }
}
