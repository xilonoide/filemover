namespace FileMover.Watchers;

/// <summary>
/// Common interface for all file watchers.
/// </summary>
public interface IFileWatcher : IDisposable
{
    void Start();
    void Stop();
}
