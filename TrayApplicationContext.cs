using FileMover.Configuration;
using FileMover.Forms;
using FileMover.Watchers;
using Microsoft.Extensions.Configuration;

namespace FileMover;

/// <summary>
/// System tray application context. Creates the tray icon, context menu,
/// and manages the lifecycle of all file watchers.
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private List<IFileWatcher> _watchers = [];

    public TrayApplicationContext()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = CreateIcon(),
            Text = "FileMover",
            Visible = true,
            ContextMenuStrip = CreateContextMenu()
        };

        LoadAndStartWatchers();
    }

    /// <summary>
    /// Reads appsettings.json and creates/starts all configured watchers.
    /// </summary>
    private void LoadAndStartWatchers()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var watchers = new List<IFileWatcher>();

        var torrentSettings = config.Get<TorrentWatcherSettings>();
        if (!string.IsNullOrEmpty(torrentSettings?.WatchFolder))
            watchers.Add(new TorrentWatcher(torrentSettings));

        var movieSettings = config.Get<MovieWatcherSettings>();
        if (!string.IsNullOrEmpty(movieSettings?.MoviesFolder))
            watchers.Add(new MovieWatcher(movieSettings));

        watchers.ForEach(w => w.Start());
        _watchers = watchers;
    }

    /// <summary>
    /// Stops and disposes all current watchers, then reloads from configuration.
    /// </summary>
    private void ReloadWatchers()
    {
        _watchers.ForEach(w => { w.Stop(); w.Dispose(); });
        _watchers.Clear();

        try
        {
            LoadAndStartWatchers();
        }
        catch
        {
            // Silently ignore reload errors
        }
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

        menu.Items.Add("Config", null, (_, _) =>
        {
            var form = new ConfigForm();
            form.ConfigSaved += (_, _) => ReloadWatchers();
            form.Show();
        });

        menu.Items.Add(new ToolStripSeparator());

        menu.Items.Add("Exit", null, (_, _) =>
        {
            _watchers.ForEach(w => w.Stop());
            _notifyIcon.Visible = false;
            Application.Exit();
        });

        return menu;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _watchers.ForEach(w => w.Dispose());
            _notifyIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
