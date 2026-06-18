using FileMover.Configuration;
using FileMover.Watchers;
using Microsoft.Extensions.Configuration;

namespace FileMover;

/// <summary>
/// Platform-agnostic core: loads configuration, creates and starts the file
/// watchers, and reloads them automatically when the config file changes.
/// Used by both the Windows tray app and the Linux daemon.
/// </summary>
public sealed class WatcherHost : IDisposable
{
    private readonly string _configPath;
    private readonly Action<string>? _log;
    private readonly Lock _lock = new();

    private List<IFileWatcher> _watchers = [];
    private FileSystemWatcher? _configWatcher;
    private System.Threading.Timer? _debounce;

    /// <param name="configPath">Absolute path to the appsettings.json to read.</param>
    /// <param name="log">Optional logging sink (e.g. Console.WriteLine on Linux). Null = silent.</param>
    public WatcherHost(string configPath, Action<string>? log = null)
    {
        _configPath = configPath;
        _log = log;
    }

    /// <summary>Path of the config file this host reads — handy for the "edit config" action.</summary>
    public string ConfigPath => _configPath;

    /// <summary>Starts the watchers and begins watching the config file for live changes.</summary>
    public void Start()
    {
        LoadAndStart();
        WatchConfigFile();
    }

    /// <summary>Stops and disposes all watchers, then reloads them from the (possibly edited) config.</summary>
    public void Reload()
    {
        lock (_lock)
        {
            foreach (var w in _watchers) { w.Stop(); w.Dispose(); }
            _watchers.Clear();
            try
            {
                LoadAndStart();
            }
            catch (Exception ex)
            {
                _log?.Invoke($"Reload failed: {ex.Message}");
            }
        }
    }

    /// <summary>Stops raising events on all watchers without disposing the host.</summary>
    public void Stop()
    {
        lock (_lock)
            foreach (var w in _watchers) w.Stop();
    }

    private void LoadAndStart()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Path.GetDirectoryName(_configPath)!)
            .AddJsonFile(Path.GetFileName(_configPath), optional: false)
            .Build();

        var watchers = new List<IFileWatcher>();

        var torrent = config.Get<TorrentWatcherSettings>();
        if (!string.IsNullOrWhiteSpace(torrent?.WatchFolder))
        {
            if (Directory.Exists(torrent.WatchFolder))
            {
                watchers.Add(new TorrentWatcher(torrent));
                _log?.Invoke($"Torrent watcher: {torrent.WatchFolder} -> {torrent.TargetFolder}");
            }
            else
            {
                _log?.Invoke($"Skipping torrent watcher — folder not found: {torrent.WatchFolder}");
            }
        }

        var movie = config.Get<MovieWatcherSettings>();
        if (!string.IsNullOrWhiteSpace(movie?.MoviesFolder))
        {
            if (Directory.Exists(movie.MoviesFolder))
            {
                watchers.Add(new MovieWatcher(movie));
                _log?.Invoke($"Movie watcher: {movie.MoviesFolder}");
            }
            else
            {
                _log?.Invoke($"Skipping movie watcher — folder not found: {movie.MoviesFolder}");
            }
        }

        foreach (var w in watchers) w.Start();
        _watchers = watchers;
        _log?.Invoke($"Started {watchers.Count} watcher(s).");
    }

    /// <summary>
    /// Watches the config file itself so edits take effect without a restart
    /// (replaces the Windows tray "reload after save" wiring).
    /// </summary>
    private void WatchConfigFile()
    {
        var dir = Path.GetDirectoryName(_configPath)!;
        var file = Path.GetFileName(_configPath);

        _configWatcher = new FileSystemWatcher(dir, file)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
        };
        _configWatcher.Changed += (_, _) => DebouncedReload();
        _configWatcher.Created += (_, _) => DebouncedReload();
        _configWatcher.Renamed += (_, _) => DebouncedReload();
        _configWatcher.EnableRaisingEvents = true;
    }

    /// <summary>Coalesces the burst of events an editor emits on save into a single reload.</summary>
    private void DebouncedReload()
    {
        _debounce ??= new System.Threading.Timer(_ =>
        {
            _log?.Invoke("Config changed — reloading.");
            Reload();
        });
        _debounce.Change(TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        _configWatcher?.Dispose();
        _debounce?.Dispose();
        lock (_lock)
        {
            foreach (var w in _watchers) w.Dispose();
            _watchers.Clear();
        }
    }
}
