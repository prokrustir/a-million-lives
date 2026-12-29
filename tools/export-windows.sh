#!/usr/bin/env bash
# Makes "build/A Million Lives for Windows.zip". Needs tools/setup.sh --export.
set -euo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
to="build/windows/A Million Lives"; rm -rf build/windows; mkdir -p "$to"
[ -d .godot/imported ] || godot --headless --path . --import || true
godot --headless --path . --export-release Windows "$to/A Million Lives.exe"
python3 -c 'import shutil; shutil.make_archive("build/A Million Lives for Windows", "zip", "build/windows")'; echo "build/A Million Lives for Windows.zip"
