using System.Text.RegularExpressions;
using FerroWin.Models;

namespace FerroWin.Catalog;

public enum SuitePreset
{
    Recommended,
    Full,
    Minimal
}

public static class ToolCatalog
{
    private static readonly string[] ExcludedAssetTokens =
    [
        "arm64", "aarch64", "i686", "armv7", "loongarch", "powerpc", "riscv",
        "setup", ".msi", ".deb", ".rpm", ".dmg", ".tar.gz", ".tar.xz",
        ".sha256", ".minisig", ".sigstore", ".pdb", ".sum", "checksum",
        "linux", "darwin", "macos", "apple", "android", "freebsd", "netbsd", "gnu"
    ];

    public static IReadOnlyList<ToolDefinition> All { get; } =
    [
        // === Category 1: Shell & Daemon Utilities ===
        new()
        {
            Id = "smooth",
            Name = "Smooth",
            ReplacesWindowsTool = "Taskbar, Start Menu, Alt+Tab, Quick Settings & Clipboard",
            Description = "Ultra-light native Rust shell for Windows 11 with a floating glass bar, dynamic pill, and built-in taskbar guard.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "fursonek/smooth",
            FolderName = "Smooth",
            ExeName = "smooth.exe",
            ProcessName = "smooth",
            AssetRegex = @"^smooth\.exe$",
            Fallback = FallbackStrategy.SmoothTaskbarRestore,
            FallbackSummary = "Runs smooth.exe --restore, ensures explorer.exe is running, and restores native taskbar visibility.",
            EstimatedRamMb = 25,
            IsRecommended = true,
            IsMinimal = true,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "komorebi",
            Name = "Komorebi",
            ReplacesWindowsTool = "Snap Layouts / Window Manager",
            Description = "Tiling window manager for Windows written in Rust for automatic multi-monitor layouts and workspaces.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "LGUG2Z/komorebi",
            FolderName = "Komorebi",
            ExeName = "komorebi.exe",
            ProcessName = "komorebi",
            AssetRegex = @"^komorebi-.*-x86_64-pc-windows-msvc\.zip$",
            CompanionExePatterns = ["komorebic*.exe", "komorebi-bar.exe"],
            Fallback = FallbackStrategy.KomorebiStop,
            FallbackSummary = "Stops komorebic/komorebi cleanly so windows revert to native floating Windows management.",
            EstimatedRamMb = 18,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "whkd",
            Name = "whkd",
            ReplacesWindowsTool = "Global Hotkeys / PowerToys Shortcuts",
            Description = "Minimal Windows hotkey daemon in Rust inspired by sxhkd, commonly paired with Komorebi.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "LGUG2Z/whkd",
            FolderName = "whkd",
            ExeName = "whkd.exe",
            ProcessName = "whkd",
            AssetRegex = @"^whkd-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.StopOnly,
            FallbackSummary = "Stops whkd cleanly so native Windows shortcuts remain unaffected.",
            EstimatedRamMb = 6,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "ropy",
            Name = "Ropy",
            ReplacesWindowsTool = "Clipboard History (Win+V)",
            Description = "Native Rust clipboard history manager powered by Zed's GPUI framework without WebView2 overhead.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "weihyo/ropy",
            FolderName = "Ropy",
            ExeName = "ropy.exe",
            ProcessName = "ropy",
            AssetRegex = @"^ropy-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.StopOnly,
            FallbackSummary = "Stops Ropy cleanly so native Windows Win+V clipboard history resumes.",
            EstimatedRamMb = 20,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "kanata",
            Name = "Kanata",
            ReplacesWindowsTool = "PowerToys Keyboard Manager / Key Remapper",
            Description = "Cross-platform Rust keyboard remapper supporting layers, tap-hold, and safe pass-through defaults.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "jtroo/kanata",
            FolderName = "Kanata",
            ExeName = "kanata.exe",
            ProcessName = "kanata",
            AssetRegex = @"^windows-binaries-x64\.zip$",
            Fallback = FallbackStrategy.StopOnly,
            FallbackSummary = "Stops Kanata cleanly so Windows immediately restores the default keyboard layout.",
            EstimatedRamMb = 8,
            IsRecommended = false,
            IsMinimal = false
        },

        // === Category 2: Core GUI App Replacements ===
        new()
        {
            Id = "arke",
            Name = "Arke",
            ReplacesWindowsTool = "File Explorer",
            Description = "GPU-accelerated native Rust file manager (GPUI) with instant startup and smooth large-directory browsing.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "Koimsurai/Arke",
            FolderName = "Arke",
            ExeName = "arke.exe",
            ProcessName = "arke",
            AssetRegex = @"^arke\.exe$",
            Fallback = FallbackStrategy.LaunchExplorer,
            FallbackSummary = "Launches native Windows File Explorer (explorer.exe).",
            EstimatedRamMb = 20,
            IsRecommended = true,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "argus",
            Name = "Argus",
            ReplacesWindowsTool = "Task Manager & Resource Monitor",
            Description = "Modern GPU-rendered Rust task manager with 30-day resource history, file lock detection, and SMART metrics.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "Ray-lea/Argus",
            FolderName = "Argus",
            ExeName = "Argus.exe",
            ProcessName = "Argus",
            AssetRegex = @"^Argus_.*_x64\.exe$",
            Fallback = FallbackStrategy.LaunchTaskManager,
            FallbackSummary = "Launches native Task Manager (taskmgr.exe) and checks IFEO interception keys.",
            EstimatedRamMb = 45,
            IsRecommended = true,
            IsMinimal = true,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "oculante",
            Name = "Oculante",
            ReplacesWindowsTool = "Windows Photos",
            Description = "Minimal, hardware-accelerated Rust image viewer with cropping, color analysis, and RAW/WebP support.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "woelper/oculante",
            FolderName = "Oculante",
            ExeName = "oculante.exe",
            ProcessName = "oculante",
            AssetRegex = @"^oculante\.exe$",
            Fallback = FallbackStrategy.LaunchPhotos,
            FallbackSummary = "Opens native Windows Photos (ms-photos:).",
            EstimatedRamMb = 35,
            IsRecommended = true,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "rustnotepad",
            Name = "RustNotepad",
            ReplacesWindowsTool = "Windows Notepad",
            Description = "Lightweight native Rust Notepad replacement with tabs, dark mode, session recovery, and zero telemetry.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "natebru/RustNotepad",
            FolderName = "RustNotepad",
            ExeName = "RustNotepad.exe",
            ProcessName = "RustNotepad",
            AssetRegex = @"^RustNotepad-.*-windows-x64\.zip$",
            Fallback = FallbackStrategy.LaunchNotepad,
            FallbackSummary = "Launches native Windows Notepad (notepad.exe).",
            EstimatedRamMb = 12,
            IsRecommended = true,
            IsMinimal = true
        },
        new()
        {
            Id = "alacritty",
            Name = "Alacritty",
            ReplacesWindowsTool = "Windows Terminal / Console",
            Description = "Minimalist, cross-platform, GPU-accelerated terminal emulator written in Rust.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "alacritty/alacritty",
            FolderName = "Alacritty",
            ExeName = "alacritty.exe",
            ProcessName = "alacritty",
            AssetRegex = @"^Alacritty-.*-portable\.exe$",
            Fallback = FallbackStrategy.LaunchTerminal,
            FallbackSummary = "Launches Windows Terminal (wt.exe) or PowerShell.",
            EstimatedRamMb = 55,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "rustdesk",
            Name = "RustDesk",
            ReplacesWindowsTool = "Remote Desktop (mstsc)",
            Description = "Open-source, end-to-end encrypted remote desktop client written in Rust.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "rustdesk/rustdesk",
            FolderName = "RustDesk",
            ExeName = "rustdesk.exe",
            ProcessName = "rustdesk",
            AssetRegex = @"^rustdesk-.*-x86_64\.exe$",
            Fallback = FallbackStrategy.LaunchRemoteDesktop,
            FallbackSummary = "Launches native Windows Remote Desktop Connection (mstsc.exe).",
            EstimatedRamMb = 50,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },

        // === Category 3: Fast Rust CLI Replacements ===
        new()
        {
            Id = "ripgrep",
            Name = "ripgrep (rg)",
            ReplacesWindowsTool = "findstr / Slow Text Search",
            Description = "Blazing-fast recursive regex text search tool written in Rust.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "BurntSushi/ripgrep",
            FolderName = "RustCliBin",
            ExeName = "rg.exe",
            ProcessName = "rg",
            AssetRegex = @"^ripgrep-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; Windows findstr remains untouched.",
            EstimatedRamMb = 0,
            IsRecommended = true,
            IsMinimal = false
        },
        new()
        {
            Id = "fd",
            Name = "fd",
            ReplacesWindowsTool = "dir /s / Slow File Search",
            Description = "Simple, fast, and user-friendly alternative to traditional file finding tools.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "sharkdp/fd",
            FolderName = "RustCliBin",
            ExeName = "fd.exe",
            ProcessName = "fd",
            AssetRegex = @"^fd-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; Windows Search / dir remains untouched.",
            EstimatedRamMb = 0,
            IsRecommended = true,
            IsMinimal = false
        },
        new()
        {
            Id = "bottom",
            Name = "bottom (btm)",
            ReplacesWindowsTool = "CLI System Monitor",
            Description = "Customizable cross-platform graphical system and process monitor for the terminal.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "ClementTsang/bottom",
            FolderName = "RustCliBin",
            ExeName = "btm.exe",
            ProcessName = "btm",
            AssetRegex = @"^bottom_x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; native Windows monitors remain untouched.",
            EstimatedRamMb = 0,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "dust",
            Name = "dust",
            ReplacesWindowsTool = "Disk Usage / TreeSize CLI",
            Description = "Intuitive graphical disk usage tree analyzer written in Rust.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "bootandy/dust",
            FolderName = "RustCliBin",
            ExeName = "dust.exe",
            ProcessName = "dust",
            AssetRegex = @"^dust-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; Windows Storage Sense remains untouched.",
            EstimatedRamMb = 0,
            IsRecommended = true,
            IsMinimal = false
        },
        new()
        {
            Id = "dua",
            Name = "dua",
            ReplacesWindowsTool = "Storage Sense / Disk Analyzer TUI",
            Description = "Parallelized terminal disk usage analyzer for inspecting and removing large files fast.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "Byron/dua-cli",
            FolderName = "RustCliBin",
            ExeName = "dua.exe",
            ProcessName = "dua",
            AssetRegex = @"^dua-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; Windows Storage Sense remains untouched.",
            EstimatedRamMb = 0,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "ouch",
            Name = "ouch",
            ReplacesWindowsTool = "Windows Extract All / Archive CLI",
            Description = "Unified compression and decompression tool supporting zip, tar, 7z, zstd, and more.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "ouch-org/ouch",
            FolderName = "RustCliBin",
            ExeName = "ouch.exe",
            ProcessName = "ouch",
            AssetRegex = @"^ouch-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI utility; Windows built-in zip extraction remains untouched.",
            EstimatedRamMb = 0,
            IsRecommended = false,
            IsMinimal = false
        }
    ];

    public static ToolDefinition? FindById(string id) =>
        All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<string> GetPresetToolIds(SuitePreset preset) => preset switch
    {
        SuitePreset.Minimal => All.Where(t => t.IsMinimal).Select(t => t.Id).ToList(),
        SuitePreset.Recommended => All.Where(t => t.IsRecommended).Select(t => t.Id).ToList(),
        SuitePreset.Full => All.Select(t => t.Id).ToList(),
        _ => All.Where(t => t.IsRecommended).Select(t => t.Id).ToList()
    };

    public static bool IsSafeWindowsX64Asset(ToolDefinition tool, string assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
            return false;

        var lower = assetName.ToLowerInvariant();
        foreach (var token in ExcludedAssetTokens)
        {
            // Keep "gnullvm" excluded via "gnu" check; msvc builds do not contain "gnu".
            if (lower.Contains(token, StringComparison.Ordinal))
                return false;
        }

        return Regex.IsMatch(assetName, tool.AssetRegex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public static string? SelectBestAssetName(ToolDefinition tool, IEnumerable<string> assetNames)
    {
        return assetNames.FirstOrDefault(name => IsSafeWindowsX64Asset(tool, name));
    }
}
