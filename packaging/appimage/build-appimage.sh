#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/../.." && pwd)"
OUT_DIR="$ROOT_DIR/artifacts/appimage"
APP_DIR="$OUT_DIR/AppDir"

mkdir -p "$APP_DIR/usr/bin" "$APP_DIR/usr/share/applications" "$APP_DIR/usr/share/icons/hicolor/256x256/apps"

"$ROOT_DIR/build.sh" Release
cp "$ROOT_DIR/artifacts/linux-x64/AetherExplorer.Desktop" "$APP_DIR/usr/bin/aether-explorer"

cat > "$APP_DIR/usr/share/applications/aether-explorer.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=AetherExplorer
Exec=aether-explorer
Icon=aether-explorer
Categories=Utility;FileManager;
EOF

echo "AppDir prepared at $APP_DIR"
echo "Use appimagetool to finalize the AppImage artifact."
