namespace FileMover.Configuration;

/// <summary>
/// Settings for the torrent file watcher.
/// </summary>
public class TorrentWatcherSettings
{
    public string WatchFolder { get; set; } = "";
    public string TargetFolder { get; set; } = "";
    public string[] Extensions { get; set; } = [".torrent"];
}

/// <summary>
/// Settings for the movie file watcher.
/// </summary>
public class MovieWatcherSettings
{
    public string MoviesFolder { get; set; } = "";
    public string[] MoviesExtensions { get; set; } = [".mkv", ".mp4"];
}
