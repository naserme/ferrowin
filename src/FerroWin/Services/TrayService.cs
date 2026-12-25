using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace FerroWin.Services;

public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly Drawing.Icon _icon;

    public event Action? OpenRequested;
    public event Action? ApplySuiteRequested;
    public event Action? EmergencyRestoreRequested;
    public event Action? ExitRestoreRequested;
    public event Action? ExitKeepRunningRequested;

    public TrayService()
    {
        _icon = CreateAppIcon();

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Open FerroWin Dashboard", null, (_, _) => OpenRequested?.Invoke());
        menu.Items.Add("Apply Enabled Suite", null, (_, _) => ApplySuiteRequested?.Invoke());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Emergency Restore Windows Defaults", null, (_, _) => EmergencyRestoreRequested?.Invoke());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Exit (Restore Taskbar)", null, (_, _) => ExitRestoreRequested?.Invoke());
        menu.Items.Add("Exit (Keep Tools Running)", null, (_, _) => ExitKeepRunningRequested?.Invoke());

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = _icon,
            Text = "FerroWin — Rust Windows Suite Supervisor",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
    }

    public void ShowBalloon(string title, string message, bool isError = false)
    {
        try
        {
            _notifyIcon.ShowBalloonTip(
                4500,
                title,
                message,
                isError ? WinForms.ToolTipIcon.Warning : WinForms.ToolTipIcon.Info);
        }
        catch
        {
            // Ignore balloon failures on locked desktops.
        }
    }

    private static Drawing.Icon CreateAppIcon()
    {
        using var bmp = new Drawing.Bitmap(32, 32);
        using var g = Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Drawing.Color.Transparent);

        using var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(255, 23, 26, 35));
        using var borderPen = new Drawing.Pen(Drawing.Color.FromArgb(255, 122, 162, 247), 2.5f);
        g.FillEllipse(bgBrush, 2, 2, 28, 28);
        g.DrawEllipse(borderPen, 2, 2, 28, 28);

        using var accentBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(255, 122, 162, 247));
        using var font = new Drawing.Font("Segoe UI", 14, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
        var sf = new Drawing.StringFormat
        {
            Alignment = Drawing.StringAlignment.Center,
            LineAlignment = Drawing.StringAlignment.Center
        };
        g.DrawString("F", font, accentBrush, new Drawing.RectangleF(0, 1, 32, 32), sf);

        var hIcon = bmp.GetHicon();
        return Drawing.Icon.FromHandle(hIcon);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
    }
}
