using System.IO;
using System.Text.Json;
using FerroWin.Catalog;
using FerroWin.Models;

namespace FerroWin.Services;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string ConfigDirectory { get; }
    public string ConfigFilePath { get; }

    public ConfigService(string? configDirectoryOverride = null)
    {
        ConfigDirectory = string.IsNullOrWhiteSpace(configDirectoryOverride)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FerroWin")
            : configDirectoryOverride;
        ConfigFilePath = Path.Combine(ConfigDirectory, "config.json");
    }

    public AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                var json = File.ReadAllText(ConfigFilePath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                if (cfg is not null)
                {
                    NormalizeConfig(cfg);
                    return cfg;
                }
            }
        }
        catch
        {
            // Fall through to default configuration if file is unreadable or corrupt.
        }

        var defaults = CreateDefault();
        Save(defaults);
        return defaults;
    }

    public void Save(AppConfig config)
    {
        NormalizeConfig(config);
        Directory.CreateDirectory(ConfigDirectory);
        var tempPath = ConfigFilePath + ".tmp";
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, ConfigFilePath, overwrite: true);
    }

    public static AppConfig CreateDefault()
    {
        return new AppConfig
        {
            InstallRoot = @"D:\software\Installed",
            EnabledTools = ToolCatalog.GetPresetToolIds(SuitePreset.Recommended).ToList(),
            WatchdogPolicy = new WatchdogPolicy(),
            StartWithWindows = false,
            AddCliToUserPath = true,
            AutoStartDaemonsOnLaunch = true,
            SelectedPreset = SuitePreset.Recommended.ToString()
        };
    }

    public static string GetBundledToolsRoot() =>
        Path.Combine(AppContext.BaseDirectory, "tools");

    public static bool HasBundledTools(string? bundledToolsRoot = null)
    {
        var root = bundledToolsRoot ?? GetBundledToolsRoot();
        return Directory.Exists(root) && File.Exists(BundleManifestStore.GetManifestPath(root));
    }

    public static string GetEffectiveInstallRoot(string configuredInstallRoot, string? bundledToolsRoot = null)
    {
        var root = bundledToolsRoot ?? GetBundledToolsRoot();
        if (HasBundledTools(root) || Directory.Exists(root))
            return root;

        return configuredInstallRoot;
    }

    public static string? DetectInstalledExe(ToolDefinition tool, string installRoot, string? bundledToolsRoot = null)
    {
        var bundled = bundledToolsRoot ?? GetBundledToolsRoot();
        if (!string.IsNullOrWhiteSpace(bundled) && Directory.Exists(bundled))
        {
            var bundledMatch = DetectExeInRoot(tool, bundled);
            if (bundledMatch is not null)
                return bundledMatch;
        }

        return DetectExeInRoot(tool, installRoot);
    }

    public static bool IsBundledTool(ToolDefinition tool, string? bundledToolsRoot = null)
    {
        var bundled = bundledToolsRoot ?? GetBundledToolsRoot();
        return !string.IsNullOrWhiteSpace(bundled) &&
               Directory.Exists(bundled) &&
               DetectExeInRoot(tool, bundled) is not null;
    }

    private static string? DetectExeInRoot(ToolDefinition tool, string root)
    {
        var expected = tool.GetExpectedExePath(root);
        if (File.Exists(expected))
            return expected;

        // Handle tools such as Kanata whose extracted exe name includes suffixes.
        var dir = tool.GetInstallDirectory(root);
        if (!Directory.Exists(dir))
            return null;

        if (tool.Id.Equals("kanata", StringComparison.OrdinalIgnoreCase))
        {
            var match = Directory.EnumerateFiles(dir, "kanata*.exe", SearchOption.TopDirectoryOnly)
                .OrderBy(p => p.Length)
                .FirstOrDefault();
            if (match is not null)
                return match;
        }

        return null;
    }

    private static void NormalizeConfig(AppConfig cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.InstallRoot))
            cfg.InstallRoot = @"D:\software\Installed";

        cfg.EnabledTools ??= [];
        cfg.WatchdogPolicy ??= new WatchdogPolicy();

        if (cfg.WatchdogPolicy.MaxRestarts < 0)
            cfg.WatchdogPolicy.MaxRestarts = 0;
        if (cfg.WatchdogPolicy.CrashWindowSeconds < 10)
            cfg.WatchdogPolicy.CrashWindowSeconds = 10;
        if (cfg.WatchdogPolicy.PollIntervalMs < 250)
            cfg.WatchdogPolicy.PollIntervalMs = 250;
        if (cfg.WatchdogPolicy.BackoffSeconds is null || cfg.WatchdogPolicy.BackoffSeconds.Length == 0)
            cfg.WatchdogPolicy.BackoffSeconds = [2, 5, 10];
        if (string.IsNullOrWhiteSpace(cfg.GlassBackdrop) ||
            cfg.GlassBackdrop is not ("Acrylic" or "Mica" or "MicaAlt"))
        {
            cfg.GlassBackdrop = "Acrylic";
        }
    }
}
