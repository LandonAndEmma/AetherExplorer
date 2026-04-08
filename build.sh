#!/usr/bin/env bash
set -euo pipefail

CONFIGURATION="${1:-Release}"

dotnet restore
dotnet test --configuration "$CONFIGURATION"

dotnet publish "AetherExplorer.Desktop/AetherExplorer.Desktop.csproj" \
  -c "$CONFIGURATION" \
  -r linux-x64 \
  --self-contained true \
  /p:PublishSingleFile=true \
  -o "artifacts/linux-x64"

echo "Published to artifacts/linux-x64"
