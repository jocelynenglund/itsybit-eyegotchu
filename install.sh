#!/usr/bin/env bash
# Linux: put Eye Gotchu in your app menu (building it first when run from the source). No sudo. ./install.sh --remove takes it away.
set -euo pipefail
cd "$(dirname "$0")"
bin="$HOME/.local/bin/eyegotchu"
data="${XDG_DATA_HOME:-$HOME/.local/share}"
menu="$data/applications/eyegotchu.desktop"
icon="$data/icons/hicolor/scalable/apps/eyegotchu.svg"
login="${XDG_CONFIG_HOME:-$HOME/.config}/autostart"
if [ "${1:-}" = "--remove" ]; then
  rm -f "$bin" "$menu" "$icon" "$login/eyegotchu.desktop"
  echo "Removed. Your break history is still in $data/EyeGotchu"
  exit
fi
if [ -f EyeGotchu ]; then built=EyeGotchu; else ./build-linux.sh; built=publish/linux-x64/EyeGotchu; fi
install -D "$built" "$bin.new" && mv "$bin.new" "$bin"
install -Dm644 icon.svg "$icon"
mkdir -p "$(dirname "$menu")"
printf '[Desktop Entry]\nType=Application\nName=Eye Gotchu\nComment=Rest your eyes every 20 minutes\nExec="%s"\nIcon=eyegotchu\nCategories=Utility;\nStartupWMClass=EyeGotchu\n' "$bin" > "$menu"
# It was called Look away before 0.6.0: take the old program away, and keep starting at login if it did.
if [ -f "$login/lookaway.desktop" ]; then
  printf '[Desktop Entry]\nType=Application\nName=Eye Gotchu\nExec="%s"\n' "$bin" > "$login/eyegotchu.desktop"
fi
rm -f "$HOME/.local/bin/lookaway" "$data/applications/lookaway.desktop" "$data/icons/hicolor/scalable/apps/lookaway.svg" "$login/lookaway.desktop"
echo "Installed. Open \"Eye Gotchu\" from your app menu, or run: $bin"
