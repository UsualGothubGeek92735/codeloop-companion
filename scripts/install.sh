#!/usr/bin/env bash
# Build and install ScriptGPT Companion locally with a launcher and desktop entry.
set -euo pipefail
cd "$(dirname "$0")/.."

INSTALL_DIR="${SCRIPTGPT_COMPANION_INSTALL_DIR:-$HOME/.local/lib/scriptgpt-companion}"
BIN_DIR="$HOME/.local/bin"
APPS_DIR="$HOME/.local/share/applications"
DESKTOP_DIR="$HOME/Desktop"
ICON_DIR="$HOME/.local/share/icons/hicolor/scalable/apps"
ICON_PATH="$ICON_DIR/scriptgpt-companion.svg"

DOTNET="${DOTNET:-}"
if [ -z "$DOTNET" ]; then
  if command -v dotnet >/dev/null 2>&1; then
    DOTNET="$(command -v dotnet)"
  elif [ -x "$HOME/.dotnet/dotnet" ]; then
    DOTNET="$HOME/.dotnet/dotnet"
  else
    echo "dotnet was not found. Download a prebuilt release instead:" >&2
    echo "  https://github.com/UsualGothubGeek92735/scriptgpt-companion/releases" >&2
    exit 1
  fi
fi

mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$APPS_DIR" "$DESKTOP_DIR" "$ICON_DIR"
cp assets/scriptgpt-companion.svg "$ICON_PATH"
echo "Publishing ScriptGPT Companion to $INSTALL_DIR ..."
"$DOTNET" publish src/ScriptGPT.Companion/ScriptGPT.Companion.csproj -c Release -o "$INSTALL_DIR" \
  -p:DebugType=None -p:DebugSymbols=false -v quiet

cat > "$BIN_DIR/scriptgpt-companion" <<EOF
#!/bin/sh
# ScriptGPT Companion launcher
export DOTNET_ROOT="\${DOTNET_ROOT:-$HOME/.dotnet}"
exec "$INSTALL_DIR/scriptgpt-companion" "\$@"
EOF
chmod +x "$BIN_DIR/scriptgpt-companion"

entry="[Desktop Entry]
Type=Application
Version=1.0
Name=ScriptGPT Companion
GenericName=ScriptGPT Permission Manager
Comment=Manage ScriptGPT permissions, capabilities and audit log
Exec=$BIN_DIR/scriptgpt-companion
Path=$HOME
Icon=scriptgpt-companion
Terminal=true
Categories=Development;
Keywords=AI;ScriptGPT;permissions;agent;
"
printf '%s' "$entry" > "$APPS_DIR/scriptgpt-companion.desktop"
printf '%s' "$entry" > "$DESKTOP_DIR/scriptgpt-companion.desktop"
chmod +x "$DESKTOP_DIR/scriptgpt-companion.desktop"

gio set "$DESKTOP_DIR/scriptgpt-companion.desktop" metadata::trusted true 2>/dev/null || true
update-desktop-database "$APPS_DIR" 2>/dev/null || true
gtk-update-icon-cache -f -t "$HOME/.local/share/icons/hicolor" 2>/dev/null || true

echo "Installed. Run: scriptgpt-companion"
