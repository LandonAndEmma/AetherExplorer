#!/usr/bin/env bash
set -euo pipefail

CONFIGURATION="${1:-Release}"

dotnet restore
dotnet test --configuration "$CONFIGURATION"

# Build plugin
dotnet build "AetherExplorer.Plugins/AetherExplorer.Plugins.csproj" -c "$CONFIGURATION"

# Publish main application
dotnet publish "AetherExplorer.Desktop/AetherExplorer.Desktop.csproj" \
  -c "$CONFIGURATION" \
  -r linux-x64 \
  --self-contained true \
  /p:PublishSingleFile=true \
  -o "artifacts/linux-x64"

# Copy plugin to Plugins folder (each plugin needs its own subdirectory)
mkdir -p "artifacts/linux-x64/Plugins/AetherExplorer.Plugins"
cp "AetherExplorer.Plugins/bin/$CONFIGURATION/net10.0/AetherExplorer.Plugins.dll" "artifacts/linux-x64/Plugins/AetherExplorer.Plugins/"

echo "Published to artifacts/linux-x64"
echo "Plugin location: artifacts/linux-x64/Plugins/AetherExplorer.Plugins/AetherExplorer.Plugins.dll"
