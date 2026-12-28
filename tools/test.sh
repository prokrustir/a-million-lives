#!/usr/bin/env bash
# Builds the game and plays it without a screen: the programs under tests/, about three minutes in all. Any fault ends in a failure.
#   tools/test.sh             all of them
#   tools/test.sh lives table only these
# tests/world is not among them: it prints a table of how the world fares over the years, for you to judge.
set -uo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
failed=0
args() { case "$1" in lives) echo 5 15 60000 60 ;; folk) echo 5 20000 ;; court) echo 4 30000 ;; estate) echo 4 20000 ;; table) echo 4 9000 25 ;; *) echo "There is no test named $1" >&2 ;; esac; }
dotnet build MillionLives.csproj -v q || exit 1
for t in ${*:-lives folk court estate table}; do
  log=$(mktemp); if dotnet run --project "tests/$t" -c Release -- $(args "$t") >"$log" 2>&1 && grep -q "^0 kinds of faults" "$log"; then echo "ok    $t"; rm "$log"; else echo "FAIL  $t: see $log"; tail -5 "$log"; failed=1; fi
done
exit $failed
