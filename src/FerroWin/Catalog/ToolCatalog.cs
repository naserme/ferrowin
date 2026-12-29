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
        ".sha256", ".minisig", ".sigstore", ".pdb", ".sum", ".sig", "-symbols", "checksum",
        "linux", "darwin", "macos", "apple", "android", "freebsd", "netbsd", "gnu"
    ];

    public static IReadOnlyList<ToolDefinition> All { get; } =
    [
        // === Category 1: Shell & Daemon Utilities ===
        new()
        {
            Id = "smooth",
            Name = "Smooth (Custom)",
            ReplacesWindowsTool = "Taskbar, Start Menu, Alt+Tab, Quick Settings & Clipboard",
            Description = "Public GPL-3.0 fork of Smooth v0.5.0 with Start folders & drag-reordering, two-way Windows 11 Start sync, Jump Lists, 24-option Win+A Action Center, Chrome multi-profile fix, and live ENG/PER keyboard layout switcher.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "naserme/smooth-custom",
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
        new()
        {
            Id = "appswitcher",
            Name = "AppSwitcher",
            ReplacesWindowsTool = "Touchpad Alt+Tab Switcher",
            Description = "Native Rust Direct2D app switcher tuned for Windows 11 three-finger precision touchpad gestures.",
            Category = ToolCategory.ShellAndDaemon,
            Mode = ToolMode.Daemon,
            GitHubRepo = "vyom027/AppSwitcher",
            FolderName = "AppSwitcher",
            ExeName = "AppSwitcher.exe",
            ProcessName = "AppSwitcher",
            AssetRegex = @"^AppSwitcher-Rust-.*-win-x64\.exe$",
            Fallback = FallbackStrategy.StopOnly,
            FallbackSummary = "Stops AppSwitcher cleanly so native Windows Alt+Tab switcher resumes.",
            EstimatedRamMb = 12,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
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
        new()
        {
            Id = "jiffshot",
            Name = "Jiffshot",
            ReplacesWindowsTool = "Snipping Tool (Screenshot & Screen Recording)",
            Description = "Native pure-Rust screen capture, screen recording, and non-destructive annotation utility.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "Devolutions/jiffshot",
            FolderName = "Jiffshot",
            ExeName = "jiffshot.exe",
            ProcessName = "jiffshot",
            AssetRegex = @"^Devolutions\.Jiffshot-windows-x64-[0-9.]+\.zip$",
            Fallback = FallbackStrategy.LaunchSnippingTool,
            FallbackSummary = "Launches native Windows Snipping Tool (SnippingTool.exe / ms-screenclip:).",
            EstimatedRamMb = 30,
            IsRecommended = true,
            IsMinimal = false
        },
        new()
        {
            Id = "rust-image-viewer",
            Name = "Rust Image Viewer",
            ReplacesWindowsTool = "Windows Photos (Image & Video Viewer)",
            Description = "Fast, borderless Windows image and hardware-accelerated video viewer built in Rust.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "Cosmokud/rust-image-viewer",
            FolderName = "RustImageViewer",
            ExeName = "rust-image-viewer.exe",
            ProcessName = "rust-image-viewer",
            AssetRegex = @"^rust-image-viewer\.exe$",
            Fallback = FallbackStrategy.LaunchPhotos,
            FallbackSummary = "Opens native Windows Photos (ms-photos:).",
            EstimatedRamMb = 35,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "renotepad",
            Name = "RE:Notepad",
            ReplacesWindowsTool = "Windows 11 Notepad (No Copilot/Telemetry)",
            Description = "Classic Windows Notepad rebuilt in Rust with dark mode, tabs, split views, and zero telemetry.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "nikkoxgonzales/RENotepad",
            FolderName = "RENotepad",
            ExeName = "RENotepad.exe",
            ProcessName = "RENotepad",
            AssetRegex = @"^RENotepad-.*-portable\.zip$",
            Fallback = FallbackStrategy.LaunchNotepad,
            FallbackSummary = "Launches native Windows Notepad (notepad.exe).",
            EstimatedRamMb = 15,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "ferrispad",
            Name = "FerrisPad",
            ReplacesWindowsTool = "Windows Notepad (<3 MB RAM egui Editor)",
            Description = "Ultra-light egui text editor in Rust with under 3 MB idle RAM, syntax highlighting, and log streaming.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "fedro86/ferrispad",
            FolderName = "FerrisPad",
            ExeName = "FerrisPad.exe",
            ProcessName = "FerrisPad",
            AssetRegex = @"^FerrisPad-.*-windows-x64\.exe$",
            Fallback = FallbackStrategy.LaunchNotepad,
            FallbackSummary = "Launches native Windows Notepad (notepad.exe).",
            EstimatedRamMb = 3,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "wezterm",
            Name = "WezTerm",
            ReplacesWindowsTool = "Windows Terminal / Multiplexer",
            Description = "GPU-accelerated Rust terminal emulator and built-in multiplexer with Lua configuration.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "wezterm/wezterm",
            FolderName = "WezTerm",
            ExeName = "wezterm-gui.exe",
            ProcessName = "wezterm-gui",
            AssetRegex = @"^WezTerm-windows-.*\.zip$",
            CompanionExePatterns = ["wezterm.exe", "wezterm-mux-server.exe"],
            Fallback = FallbackStrategy.LaunchTerminal,
            FallbackSummary = "Launches Windows Terminal (wt.exe) or PowerShell.",
            EstimatedRamMb = 65,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "spacedrive",
            Name = "Spacedrive",
            ReplacesWindowsTool = "File Explorer (Distributed Filesystem)",
            Description = "Cross-platform file manager powered by a virtual distributed filesystem written in Rust.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "spacedriveapp/spacedrive",
            FolderName = "Spacedrive",
            ExeName = "sd-desktop.exe",
            ProcessName = "sd-desktop",
            AssetRegex = @"^Spacedrive-.*-windows-x86_64\.zip$",
            Fallback = FallbackStrategy.LaunchExplorer,
            FallbackSummary = "Launches native Windows File Explorer (explorer.exe).",
            EstimatedRamMb = 85,
            IsRecommended = false,
            IsMinimal = false
        },
        new()
        {
            Id = "zed",
            Name = "Zed",
            ReplacesWindowsTool = "Notepad / Code Editor (GPU-Accelerated)",
            Description = "High-performance GPU-accelerated code and text editor written in Rust (GPUI).",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "zed-industries/zed",
            FolderName = "Zed",
            ExeName = "Zed.exe",
            ProcessName = "Zed",
            AssetRegex = @"^Zed-x86_64\.exe$",
            Fallback = FallbackStrategy.LaunchNotepad,
            FallbackSummary = "Launches native Windows Notepad (notepad.exe).",
            EstimatedRamMb = 90,
            IsRecommended = false,
            IsMinimal = false,
            RequiresSingleExeInFolder = true
        },
        new()
        {
            Id = "lapce",
            Name = "Lapce",
            ReplacesWindowsTool = "Notepad / Code Editor",
            Description = "Lightning-fast native Rust code editor with modal editing and built-in terminal.",
            Category = ToolCategory.GuiReplacement,
            Mode = ToolMode.OnDemandApp,
            GitHubRepo = "lapce/lapce",
            FolderName = "Lapce",
            ExeName = "lapce.exe",
            ProcessName = "lapce",
            AssetRegex = @"^Lapce-windows-portable\.zip$",
            Fallback = FallbackStrategy.LaunchNotepad,
            FallbackSummary = "Launches native Windows Notepad (notepad.exe).",
            EstimatedRamMb = 70,
            IsRecommended = false,
            IsMinimal = false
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
        },
        new()
        {
            Id = "nushell",
            Name = "Nushell (nu)",
            ReplacesWindowsTool = "CMD / PowerShell Shell",
            Description = "Modern structured data shell written in Rust with typed pipelines and fast startup.",
            Category = ToolCategory.CliUtility,
            Mode = ToolMode.CliUtility,
            GitHubRepo = "nushell/nushell",
            FolderName = "RustCliBin",
            ExeName = "nu.exe",
            ProcessName = "nu",
            AssetRegex = @"^nu-.*-x86_64-pc-windows-msvc\.zip$",
            Fallback = FallbackStrategy.None,
            FallbackSummary = "CLI shell; Windows PowerShell and CMD remain untouched.",
            EstimatedRamMb = 0,
            IsRecommended = true,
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
