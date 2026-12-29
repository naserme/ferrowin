**English** | [فارسی](README.fa.md)

# FerroWin

![Version](https://img.shields.io/badge/Version-v1.2.1-7AA2F7?style=flat-square)
![Platform](https://img.shields.io/badge/Platform-Windows%2011%20x64-0078D6?style=flat-square&logo=windows)
![Runtime](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=flat-square&logo=dotnet)
![Ecosystem](https://img.shields.io/badge/Suite-27%20Rust%20Projects-DEA584?style=flat-square&logo=rust)
![No WebView2](https://img.shields.io/badge/UI-Zero%20WebView2%20%2F%20Electron-22C55E?style=flat-square)
![Dependencies](https://img.shields.io/badge/NuGet%20Deps-0-3B82F6?style=flat-square)

**FerroWin** is a single, lightweight Windows 11 desktop orchestrator and **crash-resilient watchdog** that installs, launches, monitors, and safely manages **27 open-source Rust alternatives** to built-in Windows utilities from one dark-mode dashboard and System Tray icon.

Instead of manually hunting down 27 separate GitHub releases and risking a broken desktop if one crashes, **FerroWin** applies your chosen suite with one click, tracks live RAM usage against Windows' native shell, automatically restarts crashed tools with exponential backoff, and **falls back cleanly to the native Windows tool** whenever a tool keeps crashing.

> **Why is FerroWin built with native .NET 8 WPF instead of Electron/WebView2?**  
> FerroWin itself uses zero browser engines and zero third-party NuGet packages — it stays tiny, compiles cleanly on any machine with the .NET 8 SDK, and focuses purely on orchestrating and supervising the native **Rust** desktop tools.

---

## Key Features

- **Windows 11 Liquid Glass UI (Acrylic / Mica / Mica Alt):** Frameless native DWM glass dashboard with rounded corners, live backdrop switcher, bespoke toggle switches, instant search bar, 2-column translucent card grid, and collapsible color-coded activity log.
- **Offline All-in-One Bundle (`tools/` + `manifest.json`):** Download one portable bundle ZIP from [GitHub Releases](https://github.com/naserme/ferrowin/releases), extract it, and run `FerroWin.exe` — all **27 verified Rust utilities** are already bundled inside `tools\` and ready to enable/disable **instantly with zero initial downloads**.
- **Per-Tool Update Checker & Selective Live Updates:** Click **Check Updates** to compare every bundled/installed tool's exact version against its official upstream GitHub Release. Tools with newer versions display `UPDATE: vOld -> vNew`, letting you update **one tool individually** (stopping/restarting it automatically if running and keeping `tools\manifest.json` synced) or click **Update All (N)**.
- **One-Click Suite Deployment:** Enable or disable any tool freely without redownloading. For source installs without a bundle, FerroWin can still download portable Windows `x64` builds straight into `D:\software\Installed\<ToolName>` (and CLI utilities into `RustCliBin` with automatic User `PATH` integration).
- **Crash-Resilient Watchdog Supervisor:**
  - Monitors running daemons (`Smooth`, `Komorebi`, `whkd`, `Ropy`, `Kanata`, `AppSwitcher`) and launched GUI apps (`Arke`, `Argus`, `Oculante`, `RustNotepad`, `Alacritty`, `RustDesk`, `Jiffshot`, `Rust Image Viewer`, `RE:Notepad`, `FerrisPad`, `WezTerm`, `Spacedrive`, `Zed`, `Lapce`).
  - **Exit-code crash detection for GUI apps:** Clean user exits (`ExitCode == 0`) stop monitoring quietly; abnormal crashes (`ExitCode != 0` or unknown exit) trigger automatic restart and fallback recovery.
  - **Auto-adopts** already-running tools (such as an existing `smooth.exe` process) instead of spawning duplicates.
  - Restarts unexpected exits with sliding-window backoff (**max 3 restarts within 5 minutes**, backoff `2s -> 5s -> 10s`).
  - Resets crash history automatically after **60 seconds** of healthy uptime.
  - Escalates immediately to the **native Windows default fallback** if the crash limit is exceeded or restart fails.
- **Emergency Restore All (One Click or Headless CLI):** Immediately stops all managed Rust shells/daemons, executes `smooth.exe --restore` if present, guarantees `explorer.exe` is running, and calls Win32 `ShowWindow` on `Shell_TrayWnd` and `Shell_SecondaryTrayWnd`.
- **Live RAM Telemetry:** Real-time header readout comparing active RAM consumed by the managed Rust suite vs. Windows' native shell processes (`explorer`, `StartMenuExperienceHost`, `ShellHost`, `SearchHost`, `TextInputHost`, `ShellExperienceHost`, `SearchIndexer`, `WidgetService`).
- **Preset Profiles:** Switch cleanly between `Recommended`, `Minimal`, and `Full` toolsets.
- **Safe Asset Filtering:** Strict regex + token exclusion guarantees only portable Windows `x64` binaries are downloaded (never `arm64`, `i686`, `.msi`, `-setup.exe`, `-symbols.zip`, `.sig`, `.sha256`, `.minisig`, or `.pdb`).
- **System Tray Integration:** Closing the dashboard minimizes FerroWin to the System Tray so crash supervision remains active 24/7.
- **Safe Kanata Defaults:** Automatically generates a non-destructive pass-through `kanata.kbd` config on install so launching Kanata never breaks normal typing.

---

## Architecture & Crash-Recovery Flow

```mermaid
flowchart TD
    A["FerroWin Orchestrator (.NET 8 WPF + System Tray)"] --> B["InstallerService (GitHub Releases API)"]
    A --> C["WatchdogService (Supervisor Loop)"]
    A --> D["FallbackService (Windows Recovery)"]

    B -->|"Downloads portable x64 assets"| E["D:\\software\\Installed\\<Tool> & RustCliBin"]
    C -->|"Monitors PIDs & RAM"| F{"Process exited unexpectedly?"}
    F -->|"No"| G["Update live RAM & clear crash streak after 60s uptime"]
    F -->|"Yes"| H{"Crashes <= 3 in 5 min window?"}
    H -->|"Yes"| I["Wait backoff (2s / 5s / 10s) & restart"]
    I -->|"Start succeeded"| C
    I -->|"Start failed"| D
    H -->|"No (Crash loop)"| D
    D -->|"Restore native Windows default"| J["Taskbar / Explorer / Taskmgr / Notepad / Photos / Terminal"]
```

---

## Included Rust Projects (27 Verified Tools)

All binaries are fetched straight from their **official upstream GitHub Releases**. Full credit belongs to each project's authors and contributors.

### 1. Shell & Daemon Utilities (`Daemon` — continuously supervised)

| # | Project | Upstream Repo | Replaces in Windows | Est. Idle RAM | Crash Fallback Behavior |
| :-: | :--- | :--- | :--- | :---: | :--- |
| 1 | **Smooth (Custom)** | [naserme/smooth-custom](https://github.com/naserme/smooth-custom) *(public GPL-3.0 fork of [fursonek/smooth](https://github.com/fursonek/smooth))* | Taskbar, Start Menu, Alt+Tab, Quick Settings & Clipboard | ~25 MB | Runs `smooth.exe --restore`, ensures `explorer.exe` is running, and restores native taskbar visibility. Includes Start folders & drag-reordering, two-way Windows 11 Start sync, Jump Lists, Explorer right-click pin, 24-option `Win+A` Action Center, Chrome multi-profile fix & live `ENG`/`PER` keyboard layout switcher. |
| 2 | **Komorebi** | [LGUG2Z/komorebi](https://github.com/LGUG2Z/komorebi) | Snap Layouts / Window Manager | ~18 MB | Stops `komorebic` / `komorebi` cleanly so windows revert to floating management. |
| 3 | **whkd** | [LGUG2Z/whkd](https://github.com/LGUG2Z/whkd) | Global Hotkeys / PowerToys Shortcuts | ~6 MB | Stops cleanly; native Windows shortcuts resume. |
| 4 | **Ropy** | [weihyo/ropy](https://github.com/weihyo/ropy) | Clipboard History (`Win+V`) | ~20 MB | Stops cleanly; native Windows `Win+V` resumes. |
| 5 | **Kanata** | [jtroo/kanata](https://github.com/jtroo/kanata) | PowerToys Keyboard Manager / Key Remapper | ~8 MB | Stops cleanly; Windows immediately restores the default keyboard layout. |
| 6 | **AppSwitcher** | [vyom027/AppSwitcher](https://github.com/vyom027/AppSwitcher) | Touchpad Alt+Tab Switcher | ~12 MB | Stops cleanly; native Windows Alt+Tab switcher resumes. |

### 2. Core GUI App Replacements (`OnDemandApp` — monitored while open)

| # | Project | Upstream Repo | Replaces in Windows | Est. Active RAM | Crash Fallback Behavior |
| :-: | :--- | :--- | :--- | :---: | :--- |
| 7 | **Arke** | [Koimsurai/Arke](https://github.com/Koimsurai/Arke) | File Explorer | ~20 MB | Launches native `explorer.exe`. *(Official downloads only via GitHub Releases / Scoop).* |
| 8 | **Argus** | [Ray-lea/Argus](https://github.com/Ray-lea/Argus) | Task Manager & Resource Monitor | ~45 MB | Launches native `taskmgr.exe` and checks/clears IFEO interception if elevated. |
| 9 | **Oculante** | [woelper/oculante](https://github.com/woelper/oculante) | Windows Photos | ~35 MB | Opens native Windows Photos (`ms-photos:`). |
| 10 | **RustNotepad** | [natebru/RustNotepad](https://github.com/natebru/RustNotepad) | Windows Notepad | ~12 MB | Launches native `notepad.exe`. |
| 11 | **Alacritty** | [alacritty/alacritty](https://github.com/alacritty/alacritty) | Windows Terminal / Console | ~55 MB | Launches `wt.exe` (or `powershell.exe` fallback). |
| 12 | **RustDesk** | [rustdesk/rustdesk](https://github.com/rustdesk/rustdesk) | Remote Desktop (`mstsc.exe`) | ~50 MB | Launches native `mstsc.exe`. |
| 13 | **Jiffshot** | [Devolutions/jiffshot](https://github.com/Devolutions/jiffshot) | Snipping Tool (Capture & Recording) | ~30 MB | Launches native `SnippingTool.exe` / `ms-screenclip:`. |
| 14 | **Rust Image Viewer** | [Cosmokud/rust-image-viewer](https://github.com/Cosmokud/rust-image-viewer) | Windows Photos (Image & Video) | ~35 MB | Opens native Windows Photos (`ms-photos:`). |
| 15 | **RE:Notepad** | [nikkoxgonzales/RENotepad](https://github.com/nikkoxgonzales/RENotepad) | Windows 11 Notepad (No Copilot) | ~15 MB | Launches native `notepad.exe`. |
| 16 | **FerrisPad** | [fedro86/ferrispad](https://github.com/fedro86/ferrispad) | Windows Notepad (<3 MB egui Editor) | ~3 MB | Launches native `notepad.exe`. |
| 17 | **WezTerm** | [wezterm/wezterm](https://github.com/wezterm/wezterm) | Windows Terminal / Multiplexer | ~65 MB | Launches `wt.exe` (or `powershell.exe` fallback). |
| 18 | **Spacedrive** | [spacedriveapp/spacedrive](https://github.com/spacedriveapp/spacedrive) | File Explorer (Distributed FS) | ~85 MB | Launches native `explorer.exe`. |
| 19 | **Zed** | [zed-industries/zed](https://github.com/zed-industries/zed) | Notepad / GPU Code Editor | ~90 MB | Launches native `notepad.exe`. |
| 20 | **Lapce** | [lapce/lapce](https://github.com/lapce/lapce) | Notepad / Code Editor | ~70 MB | Launches native `notepad.exe`. |

### 3. Fast Rust CLI Replacements (`CliUtility` — installed to `RustCliBin` & added to User `PATH`)

| # | Project | Upstream Repo | Replaces in Windows | Idle RAM | Notes |
| :-: | :--- | :--- | :--- | :---: | :--- |
| 21 | **ripgrep (`rg`)** | [BurntSushi/ripgrep](https://github.com/BurntSushi/ripgrep) | `findstr` / Slow text search | 0 MB | Blazing-fast recursive regex search. |
| 22 | **fd** | [sharkdp/fd](https://github.com/sharkdp/fd) | `dir /s` / Slow file search | 0 MB | Fast, user-friendly file finder. |
| 23 | **bottom (`btm`)** | [ClementTsang/bottom](https://github.com/ClementTsang/bottom) | CLI System Monitor | 0 MB | Interactive terminal resource monitor. |
| 24 | **dust** | [bootandy/dust](https://github.com/bootandy/dust) | Disk Usage / TreeSize CLI | 0 MB | Intuitive disk usage tree viewer. |
| 25 | **dua** | [Byron/dua-cli](https://github.com/Byron/dua-cli) | Storage Sense / Disk Analyzer TUI | 0 MB | Parallelized disk analyzer & safe cleanup. |
| 26 | **ouch** | [ouch-org/ouch](https://github.com/ouch-org/ouch) | Windows Extract All / Zip CLI | 0 MB | Unified compress/decompress for zip, tar, 7z, zstd. |
| 27 | **Nushell (`nu`)** | [nushell/nushell](https://github.com/nushell/nushell) | CMD / PowerShell Shell | 0 MB | Structured data shell with typed pipelines. |

---

## Preset Profiles

| Preset | Included Tools | Best For |
| :--- | :--- | :--- |
| **Recommended** *(default)* | Smooth, Arke, Argus, Oculante, RustNotepad, Jiffshot, ripgrep, fd, dust, Nushell | Best balance of speed, low RAM, and everyday Windows stability. |
| **Minimal** | Smooth, Argus, RustNotepad | Ultra-lightweight core replacement with minimal footprint. |
| **Full** | All 27 tools | Power users who want tiling WM, key remapping, remote desktop, code editors, and full CLI suite. |

---

## Command-Line Flags

```powershell
# Start normally with the dark dashboard UI
D:\software\Installed\FerroWin\FerroWin.exe

# Start straight to the System Tray and supervise enabled daemons
D:\software\Installed\FerroWin\FerroWin.exe --minimized

# Emergency headless recovery: stop all Rust daemons and restore native Windows taskbar/explorer
D:\software\Installed\FerroWin\FerroWin.exe --restore-all

# Export JSON status snapshot of all 27 tools to %LOCALAPPDATA%\FerroWin\status.json
D:\software\Installed\FerroWin\FerroWin.exe --status
```

---

## Configuration & Logs

All runtime configuration and logs live inside `%LOCALAPPDATA%\FerroWin\`:

- `config.json` — Install root (default `D:\software\Installed`), enabled tools, selected preset, and `watchdogPolicy` (`maxRestarts`, `crashWindowSeconds`, `backoffSeconds`, `healthyUptimeSeconds`, `pollIntervalMs`).
- `ferrowin.log` — Timestamped watchdog, installer, and recovery event log.
- `status.json` — Written when invoking `--status`.

---

## Build, Test & Publish

Requirements: **Windows 10/11 x64** and **.NET 8 SDK**.

```powershell
# Build solution
dotnet build FerroWin.sln -c Release

# Run automated unit tests (catalog matchers, watchdog crash escalation, config, PATH)
dotnet run --project tests\FerroWin.Tests\FerroWin.Tests.csproj -c Release

# Build complete offline all-in-one bundle (FerroWin.exe + all 27 tools + manifest.json + release ZIP)
.\scripts\build-bundle.ps1 -Version 1.2.1
```

---

## Versioning Policy (SemVer 2.0.0)

FerroWin strictly follows [Semantic Versioning 2.0.0](https://semver.org/) and tracks every release in [CHANGELOG.md](CHANGELOG.md):

- **MAJOR (`X.0.0`)** — Breaking changes to config schema, CLI flags, or recovery contracts.
- **MINOR (`1.X.0`)** — Backwards-compatible new features (e.g., `v1.1.0`: 27-tool offline bundle, GUI crash exit detection, per-tool update checker).
- **PATCH (`1.1.X`)** — Backwards-compatible bug fixes or asset-filter adjustments.

---

## Safety Notes

1. **Create a Windows System Restore Point** before experimenting with alternative shells:
   ```powershell
   # Run in Administrator PowerShell
   Enable-ComputerRestore -Drive "C:\"; Checkpoint-Computer -Description "Before FerroWin" -RestorePointType "MODIFY_SETTINGS"
   ```
2. **Smooth + Windows Clipboard (`Win+V`):** Smooth intercepts `Win+V` by default (`clips_key = true` in `%LOCALAPPDATA%\Smooth\config.toml`). Set `clips_key = false` if you prefer Windows' native clipboard popup while keeping Smooth's taskbar.
3. **No Core System File Patching:** FerroWin and the curated portable binaries do not patch Windows DLLs or system files.
4. **Upstream Security:** Always install **Arke** from its official GitHub repository ([Koimsurai/Arke](https://github.com/Koimsurai/Arke)) — FerroWin downloads strictly from official GitHub Releases API endpoints.

---

## Credits

FerroWin is an orchestrator and safety watchdog. All desktop replacements and CLI utilities are built and maintained by their respective open-source authors listed in the table above.
