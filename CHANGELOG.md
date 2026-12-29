# Changelog

All notable changes to **FerroWin** are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres strictly to [Semantic Versioning (SemVer 2.0.0)](https://semver.org/spec/v2.0.0.html):

- **MAJOR (`X.0.0`)** — Breaking changes to configuration schema, CLI flags, or recovery contracts.
- **MINOR (`1.X.0`)** — New backwards-compatible features (e.g., new bundled tools, update checker, improved crash recovery).
- **PATCH (`1.1.X`)** — Backwards-compatible bug fixes, regex fixes, or asset-filter adjustments.

---

## [1.4.0] - 2026-12-29

### Changed
- **Public GPL-3.0 Smooth Custom Fork (`naserme/smooth-custom`):** Converted `naserme/smooth-custom` into a true public GPL-3.0 fork of `fursonek/smooth` (`v0.5.0`) with full source history, license notice, and direct-source GitHub Actions CI. Public unauthenticated release downloads now work for every user out of the box.
- **Smooth Custom `v0.5.0-custom.9` Bundled & Tracked:** Updated to `v0.5.0-custom.9` including:
  - Live clickable keyboard input language indicator & switcher (`ENG` / `PER` / ISO 639-2) with chord detection (`Alt+Shift`, `Ctrl+Shift`, `Win+Space`) and right-click language menu.
  - Browser multi-profile taskbar shortcut fix (preserves `--profile-directory=Default` `.lnk` pins for Chrome/Edge and groups Default profile windows properly).
  - Two-way Windows 11 `start2.bin` Start Menu sync, Explorer right-click `"Add to Smooth Start"`, and native Windows taskbar Jump Lists.

---

## [1.3.0] - 2026-12-26

### Added
- **Smooth Custom (`naserme/smooth-custom`) Integration:** Switched the `smooth` catalog entry to our custom Smooth `v0.5.0+` build featuring Start Menu folders (2×2 preview grid), **Start Menu icon & folder drag-and-drop / menu reordering**, and a customizable **24-option Windows Action Center (`Win + A`)**.
- **Automatic GitHub CLI Auth & Private Release Asset Downloads (`GitHubAuthHelper`):** Falls back to `gh auth token` (cached once per process, 2s timeout) when `GITHUB_TOKEN` is unset, and downloads assets via the GitHub Release Asset API (`Accept: application/octet-stream`) when authenticated so both **private** (`naserme/smooth-custom`) and **public** repositories install and update seamlessly.

---

## [1.2.1] - 2026-12-26

### Fixed
- **RustNotepad single-exe ZIP extraction:** Upstream `RustNotepad-*-windows-x64.zip` contains `notepad.exe` rather than `RustNotepad.exe`. Added a safe single-executable ZIP fallback in both `InstallerService.FindPrimaryExecutable` and `scripts/build-bundle.ps1` (saving the extracted binary to `tool.GetExpectedExePath`), fixing the automated GitHub Actions 27/27 release bundle build.

---

## [1.2.0] - 2026-12-26

### Added
- **Windows 11 Liquid Glass / Frosted Acrylic & Mica UI:** Redesigned the entire dashboard with native DWM system backdrops (`DWMWA_SYSTEMBACKDROP_TYPE`), rounded window corners, subtle specular glass borders, soft ambient aurora glows, and frameless `WindowChrome` preserving native Snap Layouts and GPU blur (zero `AllowsTransparency` penalty).
- **Live Glass Backdrop Switcher:** Cycle seamlessly between **Acrylic**, **Mica**, and **Mica Alt** from the title bar; choice persists in `config.json` (`glassBackdrop`).
- **Custom Control Library:** Bespoke iOS/Fluent glass toggle switches, segmented pill bars for categories and presets (replacing the standard ComboBox), custom vector Minimize/Maximize/Close caption buttons, and slim translucent scrollbars.
- **Instant Live Search Bar:** Filter all 27 Rust tools by name, ID, category, description, or the Windows tool they replace (e.g., `"taskbar"`, `"explorer"`, `"snipping"`).
- **2-Column Responsive Glass Card Grid:** Each card displays a category-tinted monogram icon badge, `OFFLINE` pill, version tag, translucent glowing status pill, live RAM readout, update banner, and compact glass actions.
- **Collapsible Color-Coded Watchdog Activity Drawer:** Expand/collapse log drawer with color-coded `OK`, `WARN`, `ERR`, and `INFO` entries.
- **Expanded Unit Tests (9 → 10 tests):** Added `GlassBackdrop` config persistence check and `TestToolSearchMatching`.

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
