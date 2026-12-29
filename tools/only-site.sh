#!/usr/bin/env bash
# For GitHub's checks: prints true when nothing but the website (site/) differs from BASE, so that the game need not be tried again.
#   tools/only-site.sh [BASE]     without BASE: where this branch left main. Whenever in doubt it prints false.
# The whole branch is compared, not the last push: otherwise a push of the website would cover up a change of the game before it.
set -euo pipefail
cd "$(dirname "$0")/.."
base=${1:-$(git merge-base origin/main HEAD)} || { echo false; exit; }
changed=$(git -c core.quotePath=false diff --name-only --no-renames "$base" HEAD 2>/dev/null) || { echo false; exit; }
if [ -n "$changed" ] && ! grep -qv '^site/' <<< "$changed"; then echo true; else echo false; fi
