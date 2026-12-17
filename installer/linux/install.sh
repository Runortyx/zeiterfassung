#!/bin/sh
# Installiert Zeiterfassung für den aktuellen Benutzer (ohne root): Programm, Icon, Startmenü-Eintrag.
# Daten liegen getrennt in ~/.local/share/Zeiterfassung und bleiben bei Neuinstallation/Deinstallation erhalten.
set -e
cd "$(dirname "$0")"
APP="$HOME/.local/opt/zeiterfassung"
mkdir -p "$APP" "$HOME/.local/share/applications" "$HOME/.local/share/icons/hicolor/256x256/apps"
install -m 755 Zeiterfassung "$APP/Zeiterfassung"
install -m 644 zeiterfassung.png "$HOME/.local/share/icons/hicolor/256x256/apps/zeiterfassung.png"
sed "s#@APP@#$APP#g" zeiterfassung.desktop > "$HOME/.local/share/applications/zeiterfassung.desktop"
update-desktop-database "$HOME/.local/share/applications" 2>/dev/null || true
echo "Installiert. Start über das Anwendungsmenü (Zeiterfassung) oder: $APP/Zeiterfassung"
echo "Deinstallieren: rm -r \"$APP\" ~/.local/share/applications/zeiterfassung.desktop ~/.local/share/icons/hicolor/256x256/apps/zeiterfassung.png"
