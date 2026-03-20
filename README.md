# 📁 FileMover

> A lightweight Windows tray application that watches folders and automatically moves files based on configurable rules.

## ✨ Features

- 🔄 **Torrent Watcher** — Monitors a folder for `.torrent` files and moves them to your torrent client's watch directory
- 🎬 **Movie Watcher** — Watches a folder (including subfolders) for fully downloaded video files (`.mkv`, `.mp4`, `.avi`...), moves them to the root of the watch folder, and deletes the source subfolder
- ⚙️ **Live Configuration** — Edit `appsettings.json` from the tray menu and reload watchers without restarting
- 🖥️ **System Tray** — Runs quietly in the background with balloon notifications

## 📦 Requirements

- Windows 10/11 (the published executable is self-contained — no .NET runtime needed)

## 🚀 Getting Started

1. Clone the repository
2. Edit `appsettings.json` with your paths and extensions
3. Build and run:

```bash
dotnet run --project FileMover.csproj
```

Or publish a self-contained single-file executable:

```bash
dotnet publish FileMover.csproj -p:PublishProfile="properties/PublishProfiles/FileMover.PublishProfile.pubxml"
```

## ⚙️ Configuration

All settings are in `appsettings.json`:

```json
{
  "watchFolder": "D:\\Downloads",
  "targetFolder": "X:\\qbittorrent\\watch",
  "extensions": [".torrent"],

  "moviesFolder": "X:\\media\\movies",
  "moviesExtensions": [".mkv", ".mp4", ".avi"]
}
```

| Key | Description |
|---|---|
| `watchFolder` | Folder to watch for torrent files |
| `targetFolder` | Destination folder for matched torrent files |
| `extensions` | File extensions for the torrent watcher |
| `moviesFolder` | Folder to watch (including subfolders) for video files. Completed videos are moved to this root and the source subfolder is deleted |
| `moviesExtensions` | Video file extensions to match |

> 💡 You can also edit the configuration from the tray icon right-click menu → **Config**

## 🏗️ Project Structure

```
FileMover/
├── configuration/
│   └── WatcherSettings.cs    # Strongly-typed settings classes
├── forms/
│   └── ConfigForm.cs         # JSON configuration editor form
├── watchers/
│   ├── IFileWatcher.cs       # Watcher interface
│   ├── TorrentWatcher.cs     # Torrent file watcher
│   └── MovieWatcher.cs       # Movie file watcher
├── Program.cs                # Entry point
├── TrayApplicationContext.cs # Tray icon & watcher orchestration
└── appsettings.json          # Configuration
```

## 📄 License

[MIT](LICENSE)
