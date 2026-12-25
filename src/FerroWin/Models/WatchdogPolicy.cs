namespace FerroWin.Models;

public sealed class WatchdogPolicy
{
    /// <summary>Maximum automatic restarts inside CrashWindowSeconds before falling back to Windows defaults.</summary>
    public int MaxRestarts { get; set; } = 3;

    /// <summary>Sliding time window in seconds for counting repeated crashes.</summary>
    public int CrashWindowSeconds { get; set; } = 300;

    /// <summary>Backoff delays in seconds between consecutive restart attempts.</summary>
    public int[] BackoffSeconds { get; set; } = [2, 5, 10];

    /// <summary>If a process stays healthy longer than this many seconds, crash history is cleared.</summary>
    public int HealthyUptimeSeconds { get; set; } = 60;

    /// <summary>Polling interval in milliseconds for process monitoring and RAM sampling.</summary>
    public int PollIntervalMs { get; set; } = 2000;

    public int GetBackoffSeconds(int attemptNumber)
    {
        if (BackoffSeconds.Length == 0)
            return 2;

        var idx = Math.Clamp(attemptNumber - 1, 0, BackoffSeconds.Length - 1);
        return Math.Max(0, BackoffSeconds[idx]);
    }
}
