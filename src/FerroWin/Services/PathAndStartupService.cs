using System.IO;
using Microsoft.Win32;

namespace FerroWin.Services;

public static class PathAndStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "FerroWin";

    public static string AddDirectoryToPathString(string currentPath, string directory)
    {
        var normalizedDir = NormalizeDir(directory);
        if (string.IsNullOrEmpty(normalizedDir))
            return currentPath ?? string.Empty;

        var parts = SplitPathEntries(currentPath);
        if (parts.Any(p => string.Equals(NormalizeDir(p), normalizedDir, StringComparison.OrdinalIgnoreCase)))
            return string.Join(';', parts);

        parts.Add(normalizedDir);
        return string.Join(';', parts);
    }

    public static string RemoveDirectoryFromPathString(string currentPath, string directory)
    {
        var normalizedDir = NormalizeDir(directory);
        if (string.IsNullOrEmpty(normalizedDir))
            return currentPath ?? string.Empty;

        var parts = SplitPathEntries(currentPath)
            .Where(p => !string.Equals(NormalizeDir(p), normalizedDir, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return string.Join(';', parts);
    }

    public static bool EnsureUserPathContains(string directory, LogService? log = null)
    {
        try
        {
            var current = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? string.Empty;
            var updated = AddDirectoryToPathString(current, directory);
            if (!string.Equals(current, updated, StringComparison.Ordinal))
            {
                Environment.SetEnvironmentVariable("PATH", updated, EnvironmentVariableTarget.User);
                log?.Success("PATH", $"Added {directory} to User PATH.");
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            log?.Error("PATH", $"Failed to update User PATH: {ex.Message}");
            return false;
        }
    }

    public static bool RemoveFromUserPath(string directory, LogService? log = null)
    {
        try
        {
            var current = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? string.Empty;
            var updated = RemoveDirectoryFromPathString(current, directory);
            if (!string.Equals(current, updated, StringComparison.Ordinal))
            {
                Environment.SetEnvironmentVariable("PATH", updated, EnvironmentVariableTarget.User);
                log?.Info("PATH", $"Removed {directory} from User PATH.");
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            log?.Error("PATH", $"Failed to remove {directory} from User PATH: {ex.Message}");
            return false;
        }
    }

    public static bool IsStartWithWindowsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var val = key?.GetValue(RunValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static void SetStartWithWindows(bool enabled, string exePath, LogService? log = null)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            if (enabled)
            {
                key.SetValue(RunValueName, $"\"{exePath}\" --minimized", RegistryValueKind.String);
                log?.Success("Startup", "Enabled FerroWin auto-start with Windows.");
            }
            else
            {
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
                log?.Info("Startup", "Disabled FerroWin auto-start with Windows.");
            }
        }
        catch (Exception ex)
        {
            log?.Error("Startup", $"Failed to update startup entry: {ex.Message}");
        }
    }

    private static List<string> SplitPathEntries(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return [];

        return path
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static string NormalizeDir(string? dir)
    {
        if (string.IsNullOrWhiteSpace(dir))
            return string.Empty;

        return dir.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
