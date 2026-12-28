#!/bin/bash
# Signs an exported Mac app again and packs it. Godot's own signer, used when exporting on Linux, writes an old kind of
# signature (SHA-1 only, permissions not in strict DER) that new versions of macOS may refuse to start.
# Needs rcodesign: https://github.com/indygreg/apple-platform-rs. On a Mac, `codesign --force --deep --sign -` does the same.
# Usage: tools/sign-mac.sh exported.zip result.zip
set -euo pipefail
from=$(realpath "$1"); to=$(realpath -m "$2"); sign=${RCODESIGN:-rcodesign}; work=$(mktemp -d); cd "$work"
unzip -q "$from"; app=$(ls -d *.app)
find "$app/Contents/Resources" -name '*.dylib' -print0 | while IFS= read -r -d '' lib; do "$sign" sign "$lib" >/dev/null 2>&1; done
"$sign" sign "$app"
zip -qry "$work/signed.zip" "$app"; cp "$work/signed.zip" "$to"
