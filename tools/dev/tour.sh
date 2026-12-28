#!/usr/bin/env bash
# Runs the real game in a window nobody sees and saves pictures of its screens. Needs Godot, xvfb and Mesa (see docs/DEVELOPMENT.md).
#   tools/dev/tour.sh KIND [seed] [people] [en|pl]     pictures go to /tmp/shots, what the game says to /tmp/run.txt
# KIND: all (tutorial, a life, a crown, an heir), new, map, look, lands: these end by themselves.
#       music: everyday life, a battle, a death; says what was heard and records it to /tmp/shots/music.wav. Ends by itself.
#       door:  opens the game to programs at 127.0.0.1:7707 and waits. Then try bot.py, life.py, king.py, war.py or mcp-client.py.
#       gods:  the same, with a god's powers and saves allowed.
#       table: a human at the screen, one seat for a program (/1/) and one for a model at 127.0.0.1:7799 (start fake-model.py first).
# While door, gods or table waits, `touch /tmp/shots/NAME` gives an order: stop ends it; for table also month, hurry, shot, life, list, save.
set -euo pipefail
cd "$(dirname "$0")/../.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
kind=${1:?which tour? see the top of this file}; [ "$kind" != all ] || kind=
dotnet build MillionLives.csproj -v q; [ -d .godot/imported ] || godot --headless --path . --import >/dev/null 2>&1 || true
rm -rf /tmp/shots; mkdir -p /tmp/shots
timeout "${LIMIT:-600}" xvfb-run -a -s "-screen 0 1400x900x24" godot --audio-driver Dummy --path . -- /tmp/shots "${2:-7}" "${3:-9000}" "${4:-en}" $kind >/tmp/run.txt 2>&1 || echo "ended with $?"
# messages about leaked RIDs and textures on the way out are harmless
grep -E "SCRIPT ERROR|Exception|USER ERROR" /tmp/run.txt || echo "no errors"; ls /tmp/shots
