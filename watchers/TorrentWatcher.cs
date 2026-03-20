using FileMover.Configuration;

namespace FileMover.Watchers;

/// <summary>
/// Watches a folder for torrent files and moves them to the target folder.
/// </summary>
public class TorrentWatcher : IFileWatcher
{
    private readonly FileSystemWatcher _watcher;
    private readonly TorrentWatcherSettings _settings;

    public TorrentWatcher(TorrentWatcherSettings settings)
    {
        _settings = settings;

        _watcher = new FileSystemWatcher(settings.WatchFolder)
        {
            NotifyFilter = NotifyFilters.FileName
        };
        _watcher.Created += (_, e) => TryMoveFile(e.FullPath);
        _watcher.Renamed += (_, e) => TryMoveFile(e.FullPath);
    }

    public void Start()
    {
        ProcessExistingFiles();
        _watcher.EnableRaisingEvents = true;
    }

    public void Stop() => _watcher.EnableRaisingEvents = false;

    /// <summary>
    /// Moves any matching files already present in the watch folder on startup.
    /// </summary>
    private void ProcessExistingFiles()
    {
        foreach (var ext in _settings.Extensions)
            foreach (var file in Directory.GetFiles(_settings.WatchFolder, $"*{ext}"))
                TryMoveFile(file);
    }

    /// <summary>
    /// Waits 10 seconds, then moves the file to the target folder.
    /// Retries up to 10 times (500ms apart) in case the file is still being written.
    /// </summary>
    private void TryMoveFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (!_settings.Extensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
            return;

        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10));

                Directory.CreateDirectory(_settings.TargetFolder);
                var dest = Path.Combine(_settings.TargetFolder, Path.GetFileName(filePath));

                for (int i = 0; i < 10; i++)
                {
                    try
                    {
                        File.Move(filePath, dest, overwrite: true);
                        return;
                    }
                    catch (IOException) when (i < 9)
                    {
                        await Task.Delay(500);
                    }
                }
            }
            catch
            {
                // Silently ignore errors
            }
        });
    }

    public void Dispose()
    {
        _watcher.Dispose();
        GC.SuppressFinalize(this);
    }
}
