#!/usr/bin/env bash
# Makes "build/A Million Lives.zip", the Mac app. Needs tools/setup.sh --export.
# On Linux, set RCODESIGN to rcodesign (https://github.com/indygreg/apple-platform-rs/releases) so that new versions of macOS accept the app.
set -euo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
mkdir -p build; out="build/A Million Lives.zip"
[ -d .godot/imported ] || godot --headless --path . --import || true
godot --headless --path . --export-release macOS "$out"
if [ -n "${RCODESIGN:-}" ] || command -v rcodesign >/dev/null; then tools/sign-mac.sh "$out" "$out"; echo "signed: $out"; else echo "Not signed again: rcodesign was not found. See tools/sign-mac.sh."; fi
