#!/usr/bin/env bash
# Remove the local ScriptGPT Companion installation (settings are kept).
set -euo pipefail

INSTALL_DIR="${SCRIPTGPT_COMPANION_INSTALL_DIR:-$HOME/.local/lib/scriptgpt-companion}"

rm -f \
  "$HOME/.local/bin/scriptgpt-companion" \
  "$HOME/.local/share/applications/scriptgpt-companion.desktop" \
  "$HOME/Desktop/scriptgpt-companion.desktop" \
  "$HOME/.local/share/icons/hicolor/scalable/apps/scriptgpt-companion.svg"
rm -rf "$INSTALL_DIR"

if [ "${1:-}" = "purge" ] || [ "${1:-}" = "--purge" ]; then
  rm -rf "$HOME/.config/scriptgpt"
  echo "Removed ScriptGPT Companion and the shared ScriptGPT settings."
else
  echo "Removed ScriptGPT Companion. Shared settings in ~/.config/scriptgpt were kept."
fi
