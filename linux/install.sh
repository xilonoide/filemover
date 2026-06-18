#!/usr/bin/env bash
# Builds and installs the FileMover daemon as a systemd --user service.
# No root required — everything goes under ~/.local and ~/.config.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT="$(dirname "$HERE")"

APP_DIR="$HOME/.local/share/filemover"
BIN_DIR="$HOME/.local/bin"
UNIT_DIR="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"

echo ">> Publishing daemon to $APP_DIR"
dotnet publish "$PROJECT/FileMover.csproj" -f net10.0 -c Release -o "$APP_DIR"

echo ">> Installing CLI to $BIN_DIR/filemover"
mkdir -p "$BIN_DIR"
install -m 755 "$HERE/filemover" "$BIN_DIR/filemover"

echo ">> Installing systemd unit to $UNIT_DIR/filemover.service"
mkdir -p "$UNIT_DIR"
sed "s|@APP@|$APP_DIR/FileMover|g" "$HERE/filemover.service" > "$UNIT_DIR/filemover.service"
systemctl --user daemon-reload

CONFIG="${XDG_CONFIG_HOME:-$HOME/.config}/filemover/appsettings.json"
# Touch the config so it exists for review (the daemon would also create it on first run).
"$APP_DIR/FileMover" --print-config >/dev/null 2>&1 || true

cat <<EOF

Done.

  Config:   $CONFIG
  Control:  filemover {start|stop|pause|resume|toggle|status|logs|enable|disable|edit}

Next steps:
  1. Review/edit the config:   filemover edit
  2. Start it now + at login:  filemover enable

(If 'filemover' isn't found, make sure $BIN_DIR is on your PATH.)
EOF
