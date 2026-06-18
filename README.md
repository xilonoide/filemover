# 📁 FileMover

> A lightweight app that watches folders and automatically moves files based on configurable rules.
> Runs as a **Windows tray app** or a **Linux systemd daemon** — same watcher core, two front-ends.

## ✨ Features

- 🔄 **Torrent Watcher** — Monitors a folder for `.torrent` files and moves them to your torrent client's watch directory
- 🎬 **Movie Watcher** — Watches a folder (including subfolders) for fully downloaded video files (`.mkv`, `.mp4`, `.avi`...), moves them to the root of the watch folder, and deletes the source subfolder
- ⚙️ **Live Configuration** — Edit the config and the watchers reload automatically, no restart needed
- 🖥️ **Windows** — Runs quietly in the system tray
- 🐧 **Linux** — Runs as a `systemd --user` daemon with a simple `filemover` control command

## 🏗️ How it's built

A single multi-targeted project:

| Target | Output | Front-end |
|---|---|---|
| `net10.0-windows` | `WinExe` (WinForms) | System-tray icon + JSON editor window |
| `net10.0` | console daemon | systemd service + `filemover` CLI |

The watcher logic (`watchers/`, `configuration/`) and the orchestration core (`host/WatcherHost.cs`,
`host/ConfigLocator.cs`) are shared. Only the thin host layer is platform-specific
(`windows/` vs `linux/`). On Linux, only the daemon target is built (no Windows targeting packs required).

---

## 🪟 Windows

Requires Windows 10/11.

```bash
dotnet run --project FileMover.csproj
```

Configuration lives in `appsettings.json` next to the executable. Edit it from the tray
icon → **Config**, or directly — the watchers reload on save. Default paths:

```json
{
  "watchFolder": "D:\\Downloads",
  "targetFolder": "X:\\qbittorrent\\watch",
  "extensions": [".torrent"],

  "moviesFolder": "X:\\media\\movies",
  "moviesExtensions": [".mkv", ".mp4", ".avi"]
}
```

---

## 🐧 Linux

Requires the .NET 10 SDK/runtime. Install as a user service (no root):

```bash
./linux/install.sh
```

This publishes the daemon to `~/.local/share/filemover`, installs the `filemover` CLI to
`~/.local/bin`, and a `filemover.service` unit to `~/.config/systemd/user`. Then:

```bash
filemover edit      # review the config (see warning below)
filemover enable    # start now and on every login
```

Configuration lives at `~/.config/filemover/appsettings.json` (created from a default
template on first run, with Linux-style paths). The daemon reloads automatically when you save it.

### `filemover` commands

| Command | Action |
|---|---|
| `start` / `resume` | Start the daemon |
| `stop` / `pause` | Stop the daemon (safe anytime — pause while you reorganize files, etc.) |
| `toggle` | Pause if running, resume if paused (handy to bind to a hotkey) |
| `restart` | Restart the daemon |
| `status` | Show service status |
| `logs` | Follow the logs (`journalctl`) |
| `enable` / `disable` | Add to / remove from login autostart |
| `edit` | Open the config in `$EDITOR` |

> ⚠️ **Heads up:** the Movie Watcher *deletes the source subfolder* after moving a completed
> video to the root of `moviesFolder`. Point `moviesFolder` at a folder whose subfolders are
> safe to delete (e.g. a downloads staging area), **not** at a curated library. Review the
> config before running `filemover enable`.

## ⚙️ Configuration reference

| Key | Description |
|---|---|
| `watchFolder` | Folder to watch for torrent files |
| `targetFolder` | Destination folder for matched torrent files |
| `extensions` | File extensions for the torrent watcher |
| `moviesFolder` | Folder to watch (including subfolders) for video files. Completed videos are moved to this root and the source subfolder is deleted |
| `moviesExtensions` | Video file extensions to match |

A watcher is skipped (with a log line) if its folder doesn't exist, so a partial config is fine.

## 🗂️ Project Structure

```
FileMover/
├── configuration/
│   └── WatcherSettings.cs        # Strongly-typed settings classes   (shared)
├── watchers/
│   ├── IFileWatcher.cs           # Watcher interface                 (shared)
│   ├── TorrentWatcher.cs         # Torrent file watcher              (shared)
│   └── MovieWatcher.cs           # Movie file watcher                (shared)
├── host/
│   ├── WatcherHost.cs            # Load config, run watchers, live-reload (shared)
│   └── ConfigLocator.cs          # Per-platform config path          (shared)
├── windows/
│   ├── Program.cs                # Tray app entry point
│   ├── TrayApplicationContext.cs # Tray icon & menu
│   └── ConfigForm.cs             # JSON configuration editor window
├── linux/
│   ├── Program.cs                # Daemon entry point (SIGTERM-aware)
│   ├── filemover                 # systemctl --user control wrapper
│   ├── filemover.service         # systemd user unit template
│   └── install.sh                # Build + install the daemon
└── appsettings.json              # Windows configuration
```

## 📄 License

[MIT](LICENSE)
