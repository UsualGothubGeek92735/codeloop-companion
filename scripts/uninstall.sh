#!/usr/bin/env bash
# Remove the local CodeLoop Companion installation (settings are kept).
set -euo pipefail

INSTALL_DIR="${CODELOOP_COMPANION_INSTALL_DIR:-$HOME/.local/lib/codeloop-companion}"

rm -f \
  "$HOME/.local/bin/codeloop-companion" \
  "$HOME/.local/share/applications/codeloop-companion.desktop" \
  "$HOME/Desktop/codeloop-companion.desktop" \
  "$HOME/.local/share/icons/hicolor/scalable/apps/codeloop-companion.svg"
rm -rf "$INSTALL_DIR"

if [ "${1:-}" = "purge" ] || [ "${1:-}" = "--purge" ]; then
  rm -rf "$HOME/.config/codeloop"
  echo "Removed CodeLoop Companion and the shared CodeLoop settings."
else
  echo "Removed CodeLoop Companion. Shared settings in ~/.config/codeloop were kept."
fi
