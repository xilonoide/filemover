using FileMover.Configuration;

namespace FileMover.Watchers;

/// <summary>
/// Watches a folder (including subfolders) for video files. Once a file is fully
/// downloaded, it is moved to the root of the watch folder and the source subfolder
/// is deleted.
/// Uses both FileSystemWatcher and periodic polling as fallback, since
/// FileSystemWatcher is unreliable on network/mapped drives.
/// </summary>
public class MovieWatcher : IFileWatcher
{
    private readonly FileSystemWatcher _watcher;
    private readonly System.Threading.Timer _pollTimer;
    private readonly MovieWatcherSettings _settings;
    private readonly HashSet<string> _processing = [];
    private readonly Lock _lock = new();

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    public MovieWatcher(MovieWatcherSettings settings)
    {
        _settings = settings;

        _watcher = new FileSystemWatcher(settings.MoviesFolder)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size
        };
        _watcher.Created += (_, e) => OnFileDetected(e.FullPath);
        _watcher.Renamed += (_, e) => OnFileDetected(e.FullPath);
        _watcher.Changed += (_, e) => OnFileDetected(e.FullPath);

        // Periodic polling as fallback for network/mapped drives
        _pollTimer = new System.Threading.Timer(_ => ScanFolder(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public void Start()
    {
        ScanFolder();
        _watcher.EnableRaisingEvents = true;
        _pollTimer.Change(PollInterval, PollInterval);
    }

    public void Stop()
    {
        _watcher.EnableRaisingEvents = false;
        _pollTimer.Change(Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// Scans all subfolders for matching video files. Called on startup and periodically.
    /// </summary>
    private void ScanFolder()
    {
        try
        {
            foreach (var ext in _settings.MoviesExtensions)
                foreach (var file in Directory.GetFiles(_settings.MoviesFolder, $"*{ext}", SearchOption.AllDirectories))
                    OnFileDetected(file);
        }
        catch
        {
            // Silently ignore scan errors (e.g. network drive temporarily unavailable)
        }
    }

    /// <summary>
    /// Filters by extension and enqueues the file for processing.
    /// Duplicates are ignored via the _processing set.
    /// </summary>
    private void OnFileDetected(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        if (!_settings.MoviesExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
            return;

        // Skip files already in the root folder — nothing to do
        if (string.Equals(Path.GetDirectoryName(filePath), Path.GetFullPath(_settings.MoviesFolder), StringComparison.OrdinalIgnoreCase))
            return;

        lock (_lock)
        {
            if (!_processing.Add(filePath))
                return;
        }

        Task.Run(() => WaitAndMoveFile(filePath));
    }

    /// <summary>
    /// Waits for the file to be fully downloaded, then moves it to the root watch folder
    /// and deletes the source subfolder.
    /// </summary>
    private async Task WaitAndMoveFile(string filePath)
    {
        try
        {
            if (!await WaitUntilFileIsReady(filePath))
                return;

            // Extra safety delay before moving/deleting
            await Task.Delay(TimeSpan.FromSeconds(10));

            var dest = Path.Combine(_settings.MoviesFolder, Path.GetFileName(filePath));
            File.Move(filePath, dest, overwrite: true);
            DeleteSourceFolderIfSubfolder(filePath);
        }
        catch
        {
            // Silently ignore errors
        }
        finally
        {
            lock (_lock)
            {
                _processing.Remove(filePath);
            }
        }
    }

    /// <summary>
    /// Polls the file until its size is stable for several consecutive checks
    /// and no other process holds a lock on it. Times out after 2 hours.
    /// </summary>
    private static async Task<bool> WaitUntilFileIsReady(string filePath, int timeoutMinutes = 120)
    {
        var timeout = TimeSpan.FromMinutes(timeoutMinutes);
        var started = DateTime.UtcNow;
        long lastSize = -1;
        int stableChecks = 0;
        const int requiredStableChecks = 3;

        while (DateTime.UtcNow - started < timeout)
        {
            await Task.Delay(TimeSpan.FromSeconds(5));

            if (!File.Exists(filePath))
                return false;

            try
            {
                var currentSize = new FileInfo(filePath).Length;

                if (currentSize == lastSize && currentSize > 0)
                    stableChecks++;
                else
                    stableChecks = 0;

                lastSize = currentSize;

                if (stableChecks >= requiredStableChecks && IsFileUnlocked(filePath))
                    return true;
            }
            catch (IOException)
            {
                stableChecks = 0;
            }
        }

        return false;
    }

    /// <summary>
    /// Tries to open the file with an exclusive lock to check if it's still in use.
    /// </summary>
    private static bool IsFileUnlocked(string filePath)
    {
        try
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes the top-level subfolder that contained the file.
    /// Never deletes the root watch folder itself.
    /// </summary>
    private void DeleteSourceFolderIfSubfolder(string filePath)
    {
        var fileDir = Path.GetDirectoryName(filePath);
        if (fileDir == null)
            return;

        var watchRoot = Path.GetFullPath(_settings.MoviesFolder);
        var fullFileDir = Path.GetFullPath(fileDir);

        if (string.Equals(fullFileDir, watchRoot, StringComparison.OrdinalIgnoreCase))
            return;

        // Resolve the top-level subfolder inside the watch root
        var relative = Path.GetRelativePath(watchRoot, fullFileDir);
        var topFolder = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
        var folderToDelete = Path.Combine(watchRoot, topFolder);

        try
        {
            if (Directory.Exists(folderToDelete))
                Directory.Delete(folderToDelete, recursive: true);
        }
        catch
        {
            // Silently ignore deletion errors
        }
    }

    public void Dispose()
    {
        _pollTimer.Dispose();
        _watcher.Dispose();
        GC.SuppressFinalize(this);
    }
}
