namespace FileMover;

/// <summary>
/// Resolves where the appsettings.json lives for the current platform.
///   Windows -> next to the executable (as the original tray app expected).
///   Linux   -> $XDG_CONFIG_HOME/filemover/appsettings.json (~/.config/filemover),
///              created from a sensible default template on first run so the
///              config survives rebuilds/republishes.
/// </summary>
public static class ConfigLocator
{
    public static string Resolve()
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "filemover");
        Directory.CreateDirectory(dir);

        var path = Path.Combine(dir, "appsettings.json");
        if (!File.Exists(path))
            File.WriteAllText(path, DefaultLinuxConfig());

        return path;
    }

    private static string DefaultLinuxConfig()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return $$"""
        {
          "watchFolder": "{{home}}/Downloads",
          "targetFolder": "{{home}}/pi-pendrive/qbittorrent/watch",
          "extensions": [ ".torrent" ],

          "moviesFolder": "{{home}}/pi-pendrive/media/movies",
          "moviesExtensions": [ ".mkv", ".mp4", ".avi" ]
        }

        """;
    }
}
