#!/usr/bin/env bash
# Installs the app made by tools/export-android.sh --try in a running emulator, lets it play its tour and brings back the pictures. Fails when anything is wrong.
#   tools/dev/try-android.sh APK FOLDER     what the game says goes to FOLDER/run.txt
# The emulator must be one whose adb may be root, such as the images "default" and "aosp_atd".
set -euo pipefail
apk=$1 to=$2; app=world.random.millionlives; mkdir -p "$to"; adb=$(command -v adb || echo "$ANDROID_HOME/platform-tools/adb")
running() { "$adb" shell pidof $app | tr -d '\r'; }
stop() { echo "::error::$*"; exit 1; }
"$adb" root >/dev/null; sleep 3; "$adb" wait-for-device; "$adb" install -r "$apk"; "$adb" shell rm -rf /data/data/$app/files/tour; "$adb" logcat -c; "$adb" shell am start -n $app/com.godot.game.GodotAppLauncher
for ((i = 0; i < 30; i++)); do [ -z "$(running)" ] || break; sleep 1; done
for ((i = 0; i < ${LIMIT:-600}; i += 5)); do [ -n "$(running)" ] || break; sleep 5; done
"$adb" logcat -d -v brief > "$to/all.txt"; grep -E '^./(godot|Godot|DEBUG|AndroidRuntime|mono-rt|DOTNET)' "$to/all.txt" > "$to/run.txt" || true; cat "$to/run.txt"
"$adb" pull /data/data/$app/files/tour/. "$to" || true
[ -z "$(running)" ] || stop "Still running after ${LIMIT:-600} seconds"
! grep -qE "SCRIPT ERROR|Exception|USER ERROR|Fatal signal|FATAL EXCEPTION" "$to/run.txt" || stop "The game reported a fault"
for s in 01-choose l2-life l3-office; do test -s "$to/$s.png" || stop "There is no picture $s"; done
echo "It started, played and ended well."
