using FileMover.Forms;

namespace FileMover;

/// <summary>
/// System tray application context (Windows). Creates the tray icon and context
/// menu, and delegates watcher lifecycle to the shared <see cref="WatcherHost"/>.
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly WatcherHost _host;

    public TrayApplicationContext()
    {
        _host = new WatcherHost(ConfigLocator.Resolve());

        _notifyIcon = new NotifyIcon
        {
            Icon = CreateIcon(),
            Text = "FileMover",
            Visible = true,
            ContextMenuStrip = CreateContextMenu()
        };

        _host.Start();
    }

    /// <summary>
    /// Generates a 32x32 icon with "FM" text for the system tray.
    /// </summary>
    private static Icon CreateIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.RoyalBlue);
        using var font = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.White);
        var size = g.MeasureString("FM", font);
        g.DrawString("FM", font, brush, (32 - size.Width) / 2, (32 - size.Height) / 2);
        return Icon.FromHandle(bmp.GetHicon());
    }

    private ContextMenuStrip CreateContextMenu()
    {
        var menu = new ContextMenuStrip();

        // Editing & saving the config triggers WatcherHost's file watcher,
        // which reloads the watchers automatically.
        menu.Items.Add("Config", null, (_, _) => new ConfigForm(_host.ConfigPath).Show());

        menu.Items.Add(new ToolStripSeparator());

        menu.Items.Add("Exit", null, (_, _) =>
        {
            _host.Stop();
            _notifyIcon.Visible = false;
            Application.Exit();
        });

        return menu;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _host.Dispose();
            _notifyIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
