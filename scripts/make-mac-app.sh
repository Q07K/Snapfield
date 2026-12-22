#!/bin/bash
# Builds "Snapfield Receiver.app": the macOS receiver as a double-clickable
# menu bar app. Run on a Mac with the .NET 8 SDK.
#
#   scripts/make-mac-app.sh [rid] [version] [output-dir]
#   scripts/make-mac-app.sh osx-arm64 0.18.0 publish
set -euo pipefail

rid="${1:-osx-$( [ "$(uname -m)" = arm64 ] && echo arm64 || echo x64 )}"
version="${2:-0.0.0}"
out="${3:-publish}"

root="$(cd "$(dirname "$0")/.." && pwd)"
project="$root/src/Snapfield.MacReceiver"
build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT

dotnet publish "$project/Snapfield.MacReceiver.csproj" \
  --configuration Release \
  --runtime "$rid" \
  --self-contained true \
  -p:PublishSingleFile=true \
  --output "$build"

app="$out/Snapfield Receiver.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS"
cp "$build/snapfield-receiver" "$app/Contents/MacOS/snapfield-receiver"
sed "s/__VERSION__/$version/g" "$project/app/Info.plist" > "$app/Contents/Info.plist"

# Ad-hoc signature (no Apple account). macOS ties the Accessibility grant to
# this signature, so every new build has to be allowed again.
codesign --force --sign - "$app"
codesign --verify --strict "$app"
echo "$app"
