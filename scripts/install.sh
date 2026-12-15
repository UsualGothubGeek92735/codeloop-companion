#!/usr/bin/env bash
# Build and install CodeLoop Companion locally with a launcher and desktop entry.
set -euo pipefail
cd "$(dirname "$0")/.."

INSTALL_DIR="${CODELOOP_COMPANION_INSTALL_DIR:-$HOME/.local/lib/codeloop-companion}"
BIN_DIR="$HOME/.local/bin"
APPS_DIR="$HOME/.local/share/applications"
DESKTOP_DIR="$HOME/Desktop"
ICON_DIR="$HOME/.local/share/icons/hicolor/scalable/apps"
ICON_PATH="$ICON_DIR/codeloop-companion.svg"

DOTNET="${DOTNET:-}"
if [ -z "$DOTNET" ]; then
  if command -v dotnet >/dev/null 2>&1; then
    DOTNET="$(command -v dotnet)"
  elif [ -x "$HOME/.dotnet/dotnet" ]; then
    DOTNET="$HOME/.dotnet/dotnet"
  else
    echo "dotnet was not found. Download a prebuilt release instead:" >&2
    echo "  https://github.com/UsualGothubGeek92735/codeloop-companion/releases" >&2
    exit 1
  fi
fi

mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$APPS_DIR" "$DESKTOP_DIR" "$ICON_DIR"
cp assets/codeloop-companion.svg "$ICON_PATH"
echo "Publishing CodeLoop Companion to $INSTALL_DIR ..."
"$DOTNET" publish src/CodeLoop.Companion/CodeLoop.Companion.csproj -c Release -o "$INSTALL_DIR" \
  -p:DebugType=None -p:DebugSymbols=false -v quiet

cat > "$BIN_DIR/codeloop-companion" <<EOF
#!/bin/sh
# CodeLoop Companion launcher
export DOTNET_ROOT="\${DOTNET_ROOT:-$HOME/.dotnet}"
exec "$INSTALL_DIR/codeloop-companion" "\$@"
EOF
chmod +x "$BIN_DIR/codeloop-companion"

entry="[Desktop Entry]
Type=Application
Version=1.0
Name=CodeLoop Companion
GenericName=CodeLoop Permission Manager
Comment=Manage CodeLoop permissions, capabilities and audit log
Exec=$BIN_DIR/codeloop-companion
Path=$HOME
Icon=codeloop-companion
Terminal=true
Categories=Development;
Keywords=AI;CodeLoop;permissions;agent;
"
printf '%s' "$entry" > "$APPS_DIR/codeloop-companion.desktop"
printf '%s' "$entry" > "$DESKTOP_DIR/codeloop-companion.desktop"
chmod +x "$DESKTOP_DIR/codeloop-companion.desktop"

gio set "$DESKTOP_DIR/codeloop-companion.desktop" metadata::trusted true 2>/dev/null || true
update-desktop-database "$APPS_DIR" 2>/dev/null || true
gtk-update-icon-cache -f -t "$HOME/.local/share/icons/hicolor" 2>/dev/null || true

echo "Installed. Run: codeloop-companion"
