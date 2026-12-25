using System.IO;

namespace FerroWin.Services;

public enum LogLevel
{
    Info,
    Warn,
    Error,
    Success
}

public sealed record LogEntry(DateTimeOffset Timestamp, LogLevel Level, string Source, string Message)
{
    public override string ToString() =>
        $"[{Timestamp:HH:mm:ss}] [{Level.ToString().ToUpperInvariant()}] [{Source}] {Message}";
}

public sealed class LogService
{
    private readonly object _gate = new();
    private readonly LinkedList<LogEntry> _entries = new();
    private readonly int _maxEntries;
    private readonly string _logFilePath;

    public event Action<LogEntry>? EntryAdded;

    public LogService(string? logDirectoryOverride = null, int maxEntries = 500)
    {
        _maxEntries = Math.Max(50, maxEntries);
        var dir = string.IsNullOrWhiteSpace(logDirectoryOverride)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FerroWin")
            : logDirectoryOverride;
        Directory.CreateDirectory(dir);
        _logFilePath = Path.Combine(dir, "ferrowin.log");
    }

    public string LogFilePath => _logFilePath;

    public void Info(string source, string message) => Write(LogLevel.Info, source, message);
    public void Warn(string source, string message) => Write(LogLevel.Warn, source, message);
    public void Error(string source, string message) => Write(LogLevel.Error, source, message);
    public void Success(string source, string message) => Write(LogLevel.Success, source, message);

    public void Write(LogLevel level, string source, string message)
    {
        var entry = new LogEntry(DateTimeOffset.Now, level, source, message);
        lock (_gate)
        {
            _entries.AddLast(entry);
            while (_entries.Count > _maxEntries)
                _entries.RemoveFirst();

            try
            {
                File.AppendAllText(_logFilePath, entry.ToString() + Environment.NewLine);
            }
            catch
            {
                // Logging must never crash the supervisor.
            }
        }

        EntryAdded?.Invoke(entry);
    }

    public IReadOnlyList<LogEntry> GetSnapshot()
    {
        lock (_gate)
        {
            return _entries.ToList();
        }
    }
}
