using System.Diagnostics;

namespace FerroWin.Services;

public static class GitHubAuthHelper
{
    private static readonly Lazy<string?> CachedToken = new(LoadToken, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Resolves a GitHub token from GITHUB_TOKEN or falls back to `gh auth token` (cached once per process).
    /// </summary>
    public static string? ResolveToken() => CachedToken.Value;

    private static string? LoadToken()
    {
        var env = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
        if (!string.IsNullOrWhiteSpace(env))
            return env.Trim();

        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "gh",
                Arguments = "auth token",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (proc is null)
                return null;

            if (!proc.WaitForExit(2000))
            {
                try { proc.Kill(entireProcessTree: true); } catch { }
                return null;
            }

            if (proc.ExitCode != 0)
                return null;

            var token = proc.StandardOutput.ReadToEnd().Trim();
            return string.IsNullOrWhiteSpace(token) ? null : token;
        }
        catch
        {
            return null;
        }
    }
}
