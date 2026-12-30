#!/usr/bin/env bash
# Makes "build/A Million Lives.apk", the Android app for 64-bit phones. Needs tools/setup.sh --android.
#   tools/export-android.sh          the app for players
#   tools/export-android.sh --try    "build/A Million Lives to try.apk": the same for an emulator on a PC. It plays a tour by itself: tools/dev/try-android.sh
# The signing key is read from GODOT_ANDROID_KEYSTORE_RELEASE_PATH, _USER and _PASSWORD. Keep it: a phone takes an update only if it has the same signature.
set -euo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
: "${GODOT_ANDROID_KEYSTORE_RELEASE_PATH:?set this to the key, as written in docs/DEVELOPMENT.md}"
mkdir -p build; out="build/A Million Lives.apk"
if [ "${1:-}" = --try ]; then
  out="build/A Million Lives to try.apk"; kept=$(mktemp); cp export_presets.cfg "$kept"; trap 'cat "$kept" > export_presets.cfg; rm "$kept"' EXIT
  python3 - <<'P'
s = open('export_presets.cfg', encoding='utf-8').read(); at = s.index('platform="Android"'); a, b = s[:at], s[at:]
for was, now in (('arm64-v8a=true', 'arm64-v8a=false'), ('x86_64=false', 'x86_64=true\ncommand_line/extra_args="-- /data/data/world.random.millionlives/files/tour 7 9000 en look"')):
    assert was in b, was
    b = b.replace(was, now, 1)
open('export_presets.cfg', 'w', encoding='utf-8').write(a + b)
P
fi
[ -d .godot/imported ] || godot --headless --path . --import || true
rm -f "$out"; godot --headless --path . --export-release Android "$out"; rm -f "$out.idsig"; ls -l "$out"
