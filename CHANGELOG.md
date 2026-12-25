# Changelog

All notable changes to **FerroWin** are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres strictly to [Semantic Versioning (SemVer 2.0.0)](https://semver.org/spec/v2.0.0.html):

- **MAJOR (`X.0.0`)** — Breaking changes to configuration schema, CLI flags, or recovery contracts.
- **MINOR (`1.X.0`)** — New backwards-compatible features (e.g., new bundled tools, update checker, improved crash recovery).
- **PATCH (`1.1.X`)** — Backwards-compatible bug fixes, regex fixes, or asset-filter adjustments.

---

## [1.1.0] - 2026-12-25

### Added
- **Offline All-in-One Bundle (`tools/` + `manifest.json`):** Bundled-first tool resolution so users download one portable ZIP and immediately have all **27 verified Rust utilities** ready offline without any initial downloads.
- **Per-Tool GitHub Update Checker (`UpdateCheckerService`):** Checks every tool's exact bundled/installed version against official upstream GitHub Releases concurrently (rate-limit aware), shows `UPDATE: vOld -> vNew` badges, and supports **selective single-tool updates** (automatically stopping/restarting running tools and syncing `tools\manifest.json`) as well as **Update All (N)**.
- **SemVer & Calendar Tag Comparer (`VersionComparer`):** Clean comparison supporting standard SemVer, pre-release suffixes, and calendar/hash tags (e.g., WezTerm).
- **Reproducible Bundle Builder (`scripts/build-bundle.ps1`):** Publishes `FerroWin.exe`, bundles all 27 verified Windows `x64` portable binaries into `tools\`, writes `tools\manifest.json`, and creates the release ZIP archive.
- **10 Additional Verified Rust Windows Utilities (17 → 27 tools):**
  - *Shell & Daemon:* `AppSwitcher` (`vyom027/AppSwitcher`).
  - *GUI Replacements:* `Jiffshot` (`Devolutions/jiffshot`), `Rust Image Viewer` (`Cosmokud/rust-image-viewer`), `RE:Notepad` (`nikkoxgonzales/RENotepad`), `FerrisPad` (`fedro86/ferrispad`), `WezTerm` (`wezterm/wezterm`), `Spacedrive` (`spacedriveapp/spacedrive`), `Zed` (`zed-industries/zed`), `Lapce` (`lapce/lapce`).
  - *CLI Utilities:* `Nushell` (`nushell/nushell`).
- **GUI Crash Exit-Code Detection:** Tracks launched on-demand GUI process handles and inspects exit codes — clean user exits (`ExitCode == 0`) stop monitoring quietly, while abnormal crashes trigger retry and native Windows fallback.
- **Snipping Tool Fallback (`LaunchSnippingTool`):** Restores native `SnippingTool.exe` / `ms-screenclip:` when Jiffshot crashes repeatedly.
- **Dynamic Header Version & Filter Counts:** Displays assembly version badge (`v1.1.0`), `OFFLINE READY` per-tool badges, and dynamic category counts (`All (27)`, `Shell & Daemons (6)`, `GUI Apps (14)`, `CLI Tools (7)`).
- **Expanded Unit Tests (6 → 9 tests):** Added coverage for all 10 new tool asset regexes, GUI clean-close vs abnormal-crash exit handling, `VersionComparer`, and `BundleManifestStore` bundled-first resolution.

### Changed
- Stricter release asset filtering excludes `-symbols` zips and `.sig` signature files.
- `--status` JSON output now reports `appVersion`, `bundledToolsRoot`, `bundledCount`, and per-tool `bundled` flags.
- Updated English (`README.md`) and Persian (`README.fa.md`) documentation with offline bundle instructions, selective updater details, and SemVer policy.

---

## [1.0.0] - 2026-12-25

### Added
- Initial release of **FerroWin** (`.NET 8 WPF` + WinForms System Tray, zero external NuGet packages, zero WebView2/Electron).
- Curated catalog of **17 verified open-source Rust alternatives** for Windows 11 across 3 categories (Shell & Daemons, GUI Replacements, CLI Utilities) with 3 preset profiles (`Recommended`, `Minimal`, `Full`).
- `InstallerService` for official GitHub Releases portable `x64` downloads, zip flattening, companion exe/dll preservation, and safe pass-through `kanata.kbd` generation.
- `WatchdogService` with process adoption, sliding-window crash counting (max 3 restarts / 5 min, backoff `2s -> 5s -> 10s`), healthy uptime reset (60s), and live RAM comparison against Windows' native shell.
- `FallbackService` and `Win32Interop` with per-tool Windows defaults recovery and one-click / headless `--restore-all` emergency taskbar restoration (`smooth.exe --restore` + `Shell_TrayWnd`/`Shell_SecondaryTrayWnd`).
- System Tray integration, dark dashboard UI, CLI flags (`--minimized`, `--restore-all`, `--status`), and User `PATH` / `HKCU Run` management.
- Unit test suite (6 passing tests) and bilingual `README.md` / `README.fa.md` documentation.
