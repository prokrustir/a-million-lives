#!/usr/bin/env bash
# Makes "build/A Million Lives.apk", the Android app for 64-bit ARM phones. See "The Android app" in docs/DEVELOPMENT.md for what must be installed.
# The signing key is read from GODOT_ANDROID_KEYSTORE_RELEASE_PATH, _USER and _PASSWORD. Keep it: a phone takes an update only if it has the same signature.
set -euo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
: "${GODOT_ANDROID_KEYSTORE_RELEASE_PATH:?set this to the key, as written in docs/DEVELOPMENT.md}"
mkdir -p build; out="build/A Million Lives.apk"
[ -d .godot/imported ] || godot --headless --path . --import || true
godot --headless --path . --export-release Android "$out"; rm -f "$out.idsig"; ls -l "$out"
