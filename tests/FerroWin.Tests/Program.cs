using System.IO;
using FerroWin.Catalog;
using FerroWin.Models;
using FerroWin.Services;
using FerroWin.UI;

namespace FerroWin.Tests;

internal sealed class FakeProcessController : IProcessController
{
    public bool NextStartSucceeds { get; set; } = true;
    public int StartCalls { get; private set; }
    public int StopCalls { get; private set; }
    public Dictionary<string, ProcessSnapshot> Snapshots { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> NextExitCodes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public ProcessSnapshot GetSnapshot(string processName) =>
        Snapshots.TryGetValue(processName, out var snap) ? snap : new ProcessSnapshot([], 0);

    public bool StartProcess(ToolDefinition tool, string exePath, string arguments, out string? error)
    {
        StartCalls++;
        if (!NextStartSucceeds)
        {
            error = "Simulated launch failure";
            return false;
        }

        error = null;
        Snapshots[tool.ProcessName] = new ProcessSnapshot([1000 + StartCalls], 24.5);
        return true;
    }

    public void StopProcess(string processName)
    {
        StopCalls++;
        Snapshots[processName] = new ProcessSnapshot([], 0);
    }

    public int? ConsumeLastExitCode(string toolId)
    {
        if (NextExitCodes.TryGetValue(toolId, out var code))
        {
            NextExitCodes.Remove(toolId);
            return code;
        }
        return null;
    }

    public double SampleWindowsShellRamMb() => 950.0;
}

internal sealed class FakeFallbackHandler : IFallbackHandler
{
    public List<string> RestoredToolIds { get; } = [];

    public Task RestoreToolToWindowsDefaultAsync(ToolDefinition tool, string installRoot, CancellationToken ct = default)
    {
        RestoredToolIds.Add(tool.Id);
        return Task.CompletedTask;
    }
}

internal static class Program
{
    private static int _passed;
    private static int _failed;

    public static async Task<int> Main()
    {
        Console.WriteLine("Running FerroWin Test Suite...\n");

        Run("Catalog has 27 unique verified tools", TestCatalogIntegrity);
        Run("Asset regex matches real x64 assets and rejects unsafe ones", TestAssetRegexMatching);
        await RunAsync("Watchdog restarts 3 times then falls back on crash #4", TestWatchdogCrashEscalationAsync);
        await RunAsync("Watchdog resets crash counter after healthy uptime", TestWatchdogHealthyResetAsync);
        await RunAsync("On-demand GUI app clean close vs abnormal crash fallback", TestOnDemandAppCleanCloseVsCrashAsync);
        Run("ConfigService roundtrip save and load", TestConfigRoundtrip);
        Run("PATH helper add/remove is idempotent and case-insensitive", TestPathHelpers);
        Run("VersionComparer handles SemVer, pre-release, and calendar tags", TestVersionComparer);
        Run("BundleManifestStore roundtrip and bundled-first path resolution", TestBundleManifestAndResolution);
        Run("ToolViewModel search matches names and replaced Windows tools", TestToolSearchMatching);

        Console.WriteLine($"\nResult: {_passed} passed, {_failed} failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine($"  [PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {name}: {ex.Message}");
        }
    }

    private static async Task RunAsync(string name, Func<Task> test)
    {
        try
        {
            await test();
            _passed++;
            Console.WriteLine($"  [PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {name}: {ex.Message}");
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static void TestCatalogIntegrity()
    {
        Assert(ToolCatalog.All.Count == 27, $"Expected 27 tools, got {ToolCatalog.All.Count}");
        var ids = ToolCatalog.All.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert(ids.Count == 27, "Duplicate tool IDs found");

        foreach (var tool in ToolCatalog.All)
        {
            Assert(tool.GitHubRepo.Contains('/'), $"Invalid repo: {tool.GitHubRepo}");
            Assert(!string.IsNullOrWhiteSpace(tool.ExeName), $"Empty ExeName for {tool.Id}");
            Assert(!string.IsNullOrWhiteSpace(tool.AssetRegex), $"Empty AssetRegex for {tool.Id}");
        }

        Assert(ToolCatalog.GetPresetToolIds(SuitePreset.Full).Count == 27, "Full preset should include all 27 tools");
        Assert(ToolCatalog.GetPresetToolIds(SuitePreset.Recommended).Count >= 5, "Recommended preset should include core tools");
        Assert(ToolCatalog.GetPresetToolIds(SuitePreset.Minimal).Count >= 3, "Minimal preset should include minimal tools");
        Assert(ToolCatalog.FindById("smooth")?.GitHubRepo == "naserme/smooth-custom", "Smooth should track naserme/smooth-custom");
    }

    private static void TestAssetRegexMatching()
    {
        var samples = new Dictionary<string, (string Good, string[] Bad)>
        {
            ["smooth"] = ("smooth.exe", ["smooth.exe.sha256", "smooth-linux.tar.gz"]),
            ["komorebi"] = ("komorebi-0.1.41-x86_64-pc-windows-msvc.zip", ["komorebi-0.1.41-aarch64-pc-windows-msvc.zip", "komorebi-0.1.41-x86_64.msi"]),
            ["whkd"] = ("whkd-0.2.10-x86_64-pc-windows-msvc.zip", ["whkd-0.2.10-aarch64-pc-windows-msvc.zip", "whkd-0.2.10-x86_64.msi"]),
            ["ropy"] = ("ropy-x86_64-pc-windows-msvc.zip", ["ropy-x86_64-pc-windows-msvc.zip.sha256", "ropy-x86_64-apple-darwin.dmg"]),
            ["kanata"] = ("windows-binaries-x64.zip", ["windows-binaries-arm64.zip", "linux-binaries-x64.zip"]),
            ["arke"] = ("arke.exe", ["arke-setup.exe", "arke-arm64.exe", "arke.exe.minisig", "arke.pdb"]),
            ["argus"] = ("Argus_0.9.2_x64.exe", ["Argus_0.9.2_x64-setup.exe", "Argus_0.9.2_arm64.exe"]),
            ["oculante"] = ("oculante.exe", ["oculante_linux.zip", "oculante_mac.zip"]),
            ["rustnotepad"] = ("RustNotepad-0.1.20260928.1-windows-x64.zip", ["RustNotepad-0.1.20260928.1-windows-arm64.zip", "RustNotepad-0.1.20260928.1-windows-x86.zip"]),
            ["alacritty"] = ("Alacritty-v0.17.0-portable.exe", ["Alacritty-v0.17.0-installer.msi", "Alacritty-v0.17.0.dmg"]),
            ["rustdesk"] = ("rustdesk-1.5.5-x86_64.exe", ["rustdesk-1.5.5-aarch64.exe", "rustdesk-1.5.5-x86_64.msi"]),
            ["ripgrep"] = ("ripgrep-16.0.0-x86_64-pc-windows-msvc.zip", ["ripgrep-16.0.0-aarch64-pc-windows-msvc.zip", "ripgrep-16.0.0-x86_64-pc-windows-msvc.zip.sha256"]),
            ["fd"] = ("fd-v10.5.2-x86_64-pc-windows-msvc.zip", ["fd-v10.5.2-aarch64-pc-windows-msvc.zip", "fd-v10.5.2-x86_64-pc-windows-gnu.zip"]),
            ["bottom"] = ("bottom_x86_64-pc-windows-msvc.zip", ["bottom_x86_64-pc-windows-gnu.zip", "bottom_aarch64-pc-windows-msvc.zip", "bottom_x86_64_installer.msi"]),
            ["dust"] = ("dust-v1.2.8-x86_64-pc-windows-msvc.zip", ["dust-v1.2.8-aarch64-pc-windows-msvc.zip", "dust-v1.2.8-i686-pc-windows-msvc.zip"]),
            ["dua"] = ("dua-v3.2.0-x86_64-pc-windows-msvc.zip", ["dua-v3.2.0-aarch64-pc-windows-msvc.zip", "dua-v3.2.0-i686-pc-windows-msvc.zip"]),
            ["ouch"] = ("ouch-x86_64-pc-windows-msvc.zip", ["ouch-aarch64-pc-windows-msvc.zip", "ouch-x86_64-pc-windows-msvc.zip.sigstore.json"]),
            ["appswitcher"] = ("AppSwitcher-Rust-v2.0.0-win-x64.exe", ["AppSwitcher-Rust-v2.0.0-win-arm64.exe", "AppSwitcher-Rust-v2.0.0-win-x64-setup.exe"]),
            ["jiffshot"] = ("Devolutions.Jiffshot-windows-x64-0.13.0.zip", ["Devolutions.Jiffshot-windows-x64-0.13.0-symbols.zip", "Devolutions.Jiffshot-linux-x64-0.13.0.tar.gz"]),
            ["rust-image-viewer"] = ("rust-image-viewer.exe", ["rust-image-viewer_0.5.8_x64-setup.exe", "rust-image-viewer-legacy.exe"]),
            ["renotepad"] = ("RENotepad-0.30.0-portable.zip", ["RENotepad-0.30.0-setup.exe", "RENotepad-0.30.0-arm64.zip"]),
            ["ferrispad"] = ("FerrisPad-v0.9.11-windows-x64.exe", ["FerrisPad-v0.9.11-windows-x64.zip", "FerrisPad-v0.9.11-windows-arm64.exe"]),
            ["wezterm"] = ("WezTerm-windows-20240203-110809-5046fc22.zip", ["WezTerm-20240203-110809-5046fc22-setup.exe", "WezTerm-macos-20240203.zip"]),
            ["spacedrive"] = ("Spacedrive-Updater-windows-x86_64.zip", ["Spacedrive-Updater-windows-x86_64.zip.sig", "Spacedrive-Updater-windows-arm64.zip"]),
            ["zed"] = ("Zed-x86_64.exe", ["Zed-aarch64.exe", "zed-remote-server-windows-x86_64.zip"]),
            ["lapce"] = ("Lapce-windows-portable.zip", ["lapce-proxy-windows-x86_64.gz", "Lapce-macos.dmg"]),
            ["nushell"] = ("nu-0.118.0-x86_64-pc-windows-msvc.zip", ["nu-0.118.0-aarch64-pc-windows-msvc.zip", "nu-0.118.0-x86_64-pc-windows-gnu.zip"])
        };

        foreach (var tool in ToolCatalog.All)
        {
            Assert(samples.TryGetValue(tool.Id, out var tc), $"Missing sample test for {tool.Id}");
            var picked = ToolCatalog.SelectBestAssetName(tool, tc.Bad.Append(tc.Good));
            Assert(picked == tc.Good, $"For {tool.Id}, expected '{tc.Good}' but picked '{picked}'");
            foreach (var bad in tc.Bad)
            {
                Assert(!ToolCatalog.IsSafeWindowsX64Asset(tool, bad), $"For {tool.Id}, unsafe asset '{bad}' should be rejected");
            }
        }
    }

    private static async Task TestWatchdogCrashEscalationAsync()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"ferrowin_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var smoothDir = Path.Combine(tempRoot, "Smooth");
        Directory.CreateDirectory(smoothDir);
        File.WriteAllText(Path.Combine(smoothDir, "smooth.exe"), "stub");

        try
        {
            var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
            var cfg = new AppConfig
            {
                InstallRoot = tempRoot,
                WatchdogPolicy = new WatchdogPolicy
                {
                    MaxRestarts = 3,
                    CrashWindowSeconds = 300,
                    BackoffSeconds = [1, 2, 3],
                    HealthyUptimeSeconds = 60
                }
            };

            var log = new LogService(tempRoot);
            var fakeProc = new FakeProcessController();
            var fakeFallback = new FakeFallbackHandler();
            using var watchdog = new WatchdogService(
                cfg,
                log,
                fakeFallback,
                fakeProc,
                clock: () => now,
                delayAsync: (_, _) => Task.CompletedTask);

            var smooth = ToolCatalog.FindById("smooth")!;
            Assert(watchdog.StartTool(smooth, monitor: true), "Initial StartTool failed");

            // Simulate crashes 1, 2, 3 -> should restart without fallback.
            for (var i = 1; i <= 3; i++)
            {
                now = now.AddSeconds(5);
                fakeProc.Snapshots["smooth"] = new ProcessSnapshot([], 0);
                await watchdog.TickAsync();

                var state = watchdog.GetState("smooth");
                Assert(state.Status == ToolStatus.Running, $"Expected Running after restart {i}, got {state.Status}");
                Assert(state.RestartCount == i, $"Expected RestartCount={i}, got {state.RestartCount}");
                Assert(fakeFallback.RestoredToolIds.Count == 0, $"Fallback fired too early on crash {i}");
            }

            // Simulate crash 4 inside 5-minute window -> must escalate to Windows fallback.
            now = now.AddSeconds(5);
            fakeProc.Snapshots["smooth"] = new ProcessSnapshot([], 0);
            await watchdog.TickAsync();

            var finalState = watchdog.GetState("smooth");
            Assert(finalState.Status == ToolStatus.FallenBackToWindows, $"Expected FallenBackToWindows, got {finalState.Status}");
            Assert(fakeFallback.RestoredToolIds.Contains("smooth"), "Fallback handler was not invoked for smooth");
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static async Task TestWatchdogHealthyResetAsync()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"ferrowin_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var arkeDir = Path.Combine(tempRoot, "Arke");
        Directory.CreateDirectory(arkeDir);
        File.WriteAllText(Path.Combine(arkeDir, "arke.exe"), "stub");

        try
        {
            var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
            var cfg = new AppConfig
            {
                InstallRoot = tempRoot,
                WatchdogPolicy = new WatchdogPolicy
                {
                    MaxRestarts = 2,
                    CrashWindowSeconds = 300,
                    BackoffSeconds = [0, 0],
                    HealthyUptimeSeconds = 60
                }
            };

            var log = new LogService(tempRoot);
            var fakeProc = new FakeProcessController();
            var fakeFallback = new FakeFallbackHandler();
            using var watchdog = new WatchdogService(
                cfg,
                log,
                fakeFallback,
                fakeProc,
                clock: () => now,
                delayAsync: (_, _) => Task.CompletedTask);

            var arke = ToolCatalog.FindById("arke")!;
            Assert(watchdog.StartTool(arke, monitor: true), "Initial start failed");

            // Crash 1 & 2 (at max).
            now = now.AddSeconds(5);
            fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
            await watchdog.TickAsync();
            now = now.AddSeconds(5);
            fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
            await watchdog.TickAsync();

            Assert(watchdog.GetState("arke").RestartCount == 2, "Expected 2 restarts");

            // Run healthy for 90s -> crash history resets.
            now = now.AddSeconds(90);
            await watchdog.TickAsync();
            Assert(watchdog.GetState("arke").RestartCount == 0, "Expected RestartCount reset after healthy uptime");

            // Next crash should restart cleanly instead of triggering fallback.
            fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
            await watchdog.TickAsync();
            Assert(watchdog.GetState("arke").Status == ToolStatus.Running, "Expected clean restart after reset");
            Assert(fakeFallback.RestoredToolIds.Count == 0, "Fallback should not have fired after healthy reset");
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static async Task TestOnDemandAppCleanCloseVsCrashAsync()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"ferrowin_gui_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var arkeDir = Path.Combine(tempRoot, "Arke");
        Directory.CreateDirectory(arkeDir);
        File.WriteAllText(Path.Combine(arkeDir, "arke.exe"), "stub");

        try
        {
            var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
            var cfg = new AppConfig
            {
                InstallRoot = tempRoot,
                WatchdogPolicy = new WatchdogPolicy
                {
                    MaxRestarts = 2,
                    CrashWindowSeconds = 300,
                    BackoffSeconds = [0, 0],
                    HealthyUptimeSeconds = 60
                }
            };

            var log = new LogService(tempRoot);
            var fakeProc = new FakeProcessController();
            var fakeFallback = new FakeFallbackHandler();
            using var watchdog = new WatchdogService(
                cfg,
                log,
                fakeFallback,
                fakeProc,
                clock: () => now,
                delayAsync: (_, _) => Task.CompletedTask);

            var arke = ToolCatalog.FindById("arke")!;
            Assert(watchdog.StartTool(arke, monitor: true), "Initial start failed");

            // Simulate clean user exit (ExitCode = 0) -> no restart, no fallback.
            now = now.AddSeconds(10);
            fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
            fakeProc.NextExitCodes["arke"] = 0;
            await watchdog.TickAsync();

            var cleanState = watchdog.GetState("arke");
            Assert(cleanState.Status == ToolStatus.InstalledStopped, $"Expected InstalledStopped after clean exit, got {cleanState.Status}");
            Assert(cleanState.RestartCount == 0, "Clean exit must not increment RestartCount");
            Assert(fakeFallback.RestoredToolIds.Count == 0, "Clean exit must not trigger fallback");

            // Re-launch and simulate abnormal crashes (ExitCode = -1073741819 / access violation).
            Assert(watchdog.StartTool(arke, monitor: true), "Re-start failed");
            for (var i = 1; i <= 2; i++)
            {
                now = now.AddSeconds(5);
                fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
                fakeProc.NextExitCodes["arke"] = -1073741819;
                await watchdog.TickAsync();
                Assert(watchdog.GetState("arke").Status == ToolStatus.Running, $"Expected restart {i} to succeed");
            }

            // Crash #3 exceeds MaxRestarts=2 -> must fall back to Explorer.
            now = now.AddSeconds(5);
            fakeProc.Snapshots["arke"] = new ProcessSnapshot([], 0);
            fakeProc.NextExitCodes["arke"] = -1073741819;
            await watchdog.TickAsync();

            Assert(watchdog.GetState("arke").Status == ToolStatus.FallenBackToWindows, "Expected FallenBackToWindows after repeated GUI crashes");
            Assert(fakeFallback.RestoredToolIds.Contains("arke"), "Expected Windows Explorer fallback to fire for Arke");
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static void TestConfigRoundtrip()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"ferrowin_cfg_{Guid.NewGuid():N}");
        try
        {
            var svc = new ConfigService(tempDir);
            var cfg = svc.Load();
            Assert(cfg.InstallRoot == @"D:\software\Installed", "Unexpected default InstallRoot");
            Assert(cfg.GlassBackdrop == "Acrylic", "Unexpected default GlassBackdrop");

            cfg.InstallRoot = @"E:\CustomTools";
            cfg.EnabledTools = ["smooth", "argus"];
            cfg.WatchdogPolicy.MaxRestarts = 5;
            cfg.SelectedPreset = "Minimal";
            cfg.GlassBackdrop = "Mica";
            svc.Save(cfg);

            var loaded = svc.Load();
            Assert(loaded.InstallRoot == @"E:\CustomTools", "InstallRoot did not persist");
            Assert(loaded.EnabledTools.SequenceEqual(["smooth", "argus"]), "EnabledTools did not persist");
            Assert(loaded.WatchdogPolicy.MaxRestarts == 5, "MaxRestarts did not persist");
            Assert(loaded.SelectedPreset == "Minimal", "SelectedPreset did not persist");
            Assert(loaded.GlassBackdrop == "Mica", "GlassBackdrop did not persist");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void TestPathHelpers()
    {
        var initial = @"C:\Windows\System32;D:\Tools";
        var added = PathAndStartupService.AddDirectoryToPathString(initial, @"D:\software\Installed\RustCliBin\");
        Assert(added.EndsWith(@"D:\software\Installed\RustCliBin", StringComparison.OrdinalIgnoreCase), "Directory not added");

        var addedAgain = PathAndStartupService.AddDirectoryToPathString(added, @"d:\software\installed\rustclibin");
        Assert(addedAgain == added, "AddDirectoryToPathString must be idempotent and case-insensitive");

        var removed = PathAndStartupService.RemoveDirectoryFromPathString(addedAgain, @"D:\SOFTWARE\INSTALLED\RustCliBin");
        Assert(removed == initial, $"Expected '{initial}' after remove, got '{removed}'");
    }

    private static void TestVersionComparer()
    {
        Assert(VersionComparer.IsNewerVersion("v0.4.1", "v0.4.2"), "v0.4.2 should be newer than v0.4.1");
        Assert(!VersionComparer.IsNewerVersion("v0.15.0", "0.15.0"), "v0.15.0 and 0.15.0 are equal");
        Assert(!VersionComparer.IsNewerVersion("v1.2.0", "v1.1.9"), "v1.1.9 is older than v1.2.0");
        Assert(VersionComparer.IsNewerVersion("detected", "v0.4.1"), "detected should be upgraded");
        Assert(VersionComparer.IsNewerVersion(null, "v1.0.0"), "null current should treat latest as newer");
        Assert(!VersionComparer.IsNewerVersion("v1.0.0", null), "null latest should not be newer");
        Assert(VersionComparer.IsNewerVersion("v1.0.0-beta.1", "v1.0.0"), "stable should be newer than pre-release");
        Assert(VersionComparer.IsNewerVersion("20240203-110809-5046fc22", "20250101-000000-abcdef01"), "newer calendar tag should be detected");
        Assert(!VersionComparer.IsNewerVersion("20240203-110809-5046fc22", "20240203-110809-5046fc22"), "identical calendar tag should not be newer");
    }

    private static void TestBundleManifestAndResolution()
    {
        var tempBase = Path.Combine(Path.GetTempPath(), $"ferrowin_bundle_{Guid.NewGuid():N}");
        var bundledRoot = Path.Combine(tempBase, "tools");
        var externalRoot = Path.Combine(tempBase, "external");

        try
        {
            var smooth = ToolCatalog.FindById("smooth")!;
            var bundledExe = Path.Combine(bundledRoot, "Smooth", "smooth.exe");
            var externalExe = Path.Combine(externalRoot, "Smooth", "smooth.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(bundledExe)!);
            Directory.CreateDirectory(Path.GetDirectoryName(externalExe)!);
            File.WriteAllText(bundledExe, "bundled");
            File.WriteAllText(externalExe, "external");

            BundleManifestStore.UpsertEntry(bundledRoot, "smooth", "v0.4.1", "smooth.exe", "Smooth/smooth.exe", "1.1.0");
            var loaded = BundleManifestStore.Load(bundledRoot);
            Assert(loaded is not null, "Manifest should load");
            Assert(loaded!.BundleVersion == "1.1.0", "Unexpected BundleVersion");
            Assert(loaded.Tools["smooth"].Version == "v0.4.1", "Manifest entry version mismatch");

            var detected = ConfigService.DetectInstalledExe(smooth, externalRoot, bundledRoot);
            Assert(string.Equals(detected, bundledExe, StringComparison.OrdinalIgnoreCase), "Bundled exe must take priority over external root");

            var ver = InstallerService.ReadInstalledVersion(smooth, externalRoot, bundledRoot);
            Assert(ver == "v0.4.1", $"Expected manifest version v0.4.1, got '{ver}'");

            Assert(ConfigService.HasBundledTools(bundledRoot), "HasBundledTools should return true");
            Assert(ConfigService.GetEffectiveInstallRoot(externalRoot, bundledRoot) == bundledRoot, "Effective root should be bundledRoot");
        }
        finally
        {
            if (Directory.Exists(tempBase))
                Directory.Delete(tempBase, recursive: true);
        }
    }

    private static void TestToolSearchMatching()
    {
        var smooth = new ToolViewModel(ToolCatalog.FindById("smooth")!, true);
        var jiffshot = new ToolViewModel(ToolCatalog.FindById("jiffshot")!, true);
        var arke = new ToolViewModel(ToolCatalog.FindById("arke")!, true);

        Assert(smooth.MatchesSearch("taskbar"), "Smooth should match 'taskbar'");
        Assert(smooth.MatchesSearch("SM"), "Smooth should match 'SM'");
        Assert(smooth.MatchesSearch(""), "Empty query should match everything");
        Assert(!smooth.MatchesSearch("snipping"), "Smooth should not match 'snipping'");
        Assert(jiffshot.MatchesSearch("snipping"), "Jiffshot should match 'snipping'");
        Assert(arke.MatchesSearch("explorer"), "Arke should match 'explorer'");
        Assert(smooth.Monogram == "SC", $"Expected SC monogram for Smooth (Custom), got {smooth.Monogram}");
    }
}
