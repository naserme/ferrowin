using System.Text.RegularExpressions;

namespace FerroWin.Services;

public static class VersionComparer
{
    private static readonly Regex LeadingNumericRegex = new(@"^(\d+(?:\.\d+)*)", RegexOptions.Compiled);

    public static string Normalize(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return string.Empty;

        var trimmed = version.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
            trimmed = trimmed[1..];
        return trimmed.Trim();
    }

    public static bool IsNewerVersion(string? currentVersion, string? latestVersion)
    {
        var latest = Normalize(latestVersion);
        if (string.IsNullOrEmpty(latest))
            return false;

        var current = Normalize(currentVersion);
        if (string.IsNullOrEmpty(current) || string.Equals(current, "detected", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(current, latest, StringComparison.OrdinalIgnoreCase))
            return false;

        // Compare numeric dot-separated version segments (e.g. 0.4.1 vs 0.15.0 or 1.2.0-beta).
        var curMatch = LeadingNumericRegex.Match(current);
        var latMatch = LeadingNumericRegex.Match(latest);

        if (curMatch.Success && latMatch.Success)
        {
            var curParts = curMatch.Groups[1].Value.Split('.').Select(s => int.TryParse(s, out var n) ? n : 0).ToArray();
            var latParts = latMatch.Groups[1].Value.Split('.').Select(s => int.TryParse(s, out var n) ? n : 0).ToArray();
            var maxLen = Math.Max(curParts.Length, latParts.Length);

            for (var i = 0; i < maxLen; i++)
            {
                var c = i < curParts.Length ? curParts[i] : 0;
                var l = i < latParts.Length ? latParts[i] : 0;
                if (l > c) return true;
                if (l < c) return false;
            }

            // Same numeric core: if current was pre-release and latest is stable, latest is newer.
            var curHasPre = current.Length > curMatch.Length && current[curMatch.Length] == '-';
            var latHasPre = latest.Length > latMatch.Length && latest[latMatch.Length] == '-';
            if (curHasPre && !latHasPre)
                return true;
            if (!curHasPre && latHasPre)
                return false;

            // Calendar/hash tags with identical leading number (e.g. WezTerm 20240203-110809-5046fc22).
            return string.Compare(latest, current, StringComparison.OrdinalIgnoreCase) > 0;
        }

        return !string.Equals(current, latest, StringComparison.OrdinalIgnoreCase);
    }
}
