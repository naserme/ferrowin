using System.IO;
using System.Text.Json;

namespace FerroWin.Models;

public sealed class BundleToolEntry
{
    public string Version { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public DateTimeOffset InstalledAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class BundleManifest
{
    public string BundleVersion { get; set; } = "1.1.0";
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
    public Dictionary<string, BundleToolEntry> Tools { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class BundleManifestStore
{
    public const string ManifestFileName = "manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string GetManifestPath(string toolsRoot) =>
        Path.Combine(toolsRoot, ManifestFileName);

    public static BundleManifest? Load(string? toolsRoot)
    {
        if (string.IsNullOrWhiteSpace(toolsRoot))
            return null;

        try
        {
            var path = GetManifestPath(toolsRoot);
            if (!File.Exists(path))
                return null;

            var json = File.ReadAllText(path);
            var manifest = JsonSerializer.Deserialize<BundleManifest>(json, JsonOptions);
            if (manifest is null)
                return null;

            manifest.Tools = new Dictionary<string, BundleToolEntry>(
                manifest.Tools ?? new Dictionary<string, BundleToolEntry>(),
                StringComparer.OrdinalIgnoreCase);
            return manifest;
        }
        catch
        {
            return null;
        }
    }

    public static void Save(string toolsRoot, BundleManifest manifest)
    {
        Directory.CreateDirectory(toolsRoot);
        var path = GetManifestPath(toolsRoot);
        var tempPath = path + ".tmp";
        var json = JsonSerializer.Serialize(manifest, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, path, overwrite: true);
    }

    public static void UpsertEntry(
        string toolsRoot,
        string toolId,
        string version,
        string assetName,
        string relativePath,
        string bundleVersion = "1.1.0")
    {
        var manifest = Load(toolsRoot) ?? new BundleManifest { BundleVersion = bundleVersion };
        manifest.GeneratedAt = DateTimeOffset.UtcNow;
        manifest.Tools[toolId] = new BundleToolEntry
        {
            Version = version,
            AssetName = assetName,
            RelativePath = relativePath,
            InstalledAt = DateTimeOffset.UtcNow
        };
        Save(toolsRoot, manifest);
    }
}
