namespace FerroWin.Models;

public sealed class AppConfig
{
    public string InstallRoot { get; set; } = @"D:\software\Installed";
    public List<string> EnabledTools { get; set; } = [];
    public WatchdogPolicy WatchdogPolicy { get; set; } = new();
    public bool StartWithWindows { get; set; }
    public bool AddCliToUserPath { get; set; } = true;
    public bool AutoStartDaemonsOnLaunch { get; set; } = true;
    public string SelectedPreset { get; set; } = "Recommended";
    public string GlassBackdrop { get; set; } = "Acrylic";
}
