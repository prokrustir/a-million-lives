#!/usr/bin/env bash
# Tries the branch you are on at your own Mac or Windows machine and tells its pull request how it went. `main` takes nothing without a yes from both.
#   tools/approve.sh          tests, then the real game in a window, in English and Polish; asks you about the pictures; posts the answer
#   tools/approve.sh --dry    the same, but posts nothing and needs no pull request
#   tools/approve.sh --fork   also for a pull request from a stranger's fork. This runs their code on your machine: read all of it first
# Needs git, gh (signed in), the .NET SDK and Godot (.NET). On the Mac also Godot's export templates; on Windows run it in Git Bash.
# If Godot is not called `godot` and not in /Applications, say where: GODOT=/path/to/godot tools/approve.sh
# The yes belongs to one commit: after another push, run it again.
set -euo pipefail
cd "$(dirname "$0")/.."; [ -f ~/.million-lives-env ] && . ~/.million-lives-env
dry=0; fork=0; for a in "$@"; do case "$a" in --dry) dry=1 ;; --fork) fork=1 ;; *) sed -n '2,8p' "$0"; exit 2 ;; esac; done
stop() { echo "$*" >&2; exit 1; }
case "$(uname -s)" in Darwin) system=macOS ;; MINGW*|MSYS*|CYGWIN*) system=Windows ;; *) stop "This is for a Mac or for Windows. Linux is tried on GitHub." ;; esac

# what is tried must be exactly what would be merged
clean() { [ -z "$(git status --porcelain)" ]; }
sha=$(git rev-parse HEAD)
if [ $dry = 0 ]; then
  clean || stop "There are changes that are not committed. Commit them or put them away first."
  pr=$(gh pr view --json number,state,headRefOid,isCrossRepository --jq '"\(.number) \(.state) \(.headRefOid) \(.isCrossRepository)"') || stop "This branch has no pull request."
  read -r number state head foreign <<<"$pr"
  [ "$state" = OPEN ] || stop "Pull request $number is not open."
  [ "$head" = "$sha" ] || stop "Pull request $number is at another commit. Push or pull first."
  [ "$foreign" = false ] || [ $fork = 1 ] || stop "Pull request $number comes from a fork. Read its code, then use --fork."
  git fetch -q origin main; git merge-base --is-ancestor FETCH_HEAD HEAD || stop "main has moved on. Merge it into this branch and push first."
fi

# find Godot, and let the other scripts find it as `godot`
work=$(mktemp -d); mkdir "$work/bin"
if [ -z "${GODOT:-}" ]; then GODOT=$(command -v godot || true); fi
if [ -z "$GODOT" ]; then for f in /Applications/Godot_mono.app /Applications/Godot.app; do [ ! -x "$f/Contents/MacOS/Godot" ] || { GODOT=$f/Contents/MacOS/Godot; break; }; done; fi
[ -n "$GODOT" ] || stop "Godot was not found. Say where it is: GODOT=/path/to/godot tools/approve.sh"
printf '#!/usr/bin/env bash\nexec %q "$@"\n' "$GODOT" > "$work/bin/godot"; chmod +x "$work/bin/godot"; export PATH="$work/bin:$PATH"
want=$(sed -n 's/^version=\([0-9.]*\);.*/\1/p' tools/setup.sh); have=$(godot --version 2>/dev/null | tr -d '\r' | tail -1 || true)
case "$have" in "$want".stable.mono*) ;; *) stop "This needs Godot $want, the .NET version. Found: ${have:-nothing}" ;; esac

post() { [ $dry = 1 ] && { echo "(not posted) $1: $2"; return; }; gh api "repos/{owner}/{repo}/statuses/$sha" -f state="$1" -f context="by hand: $system" -f description="$2" >/dev/null; echo "Posted to pull request $number, $system: $1. $2"; }
step="Stopped before the end"; done_=0
finish() { code=$?; kill $(jobs -p) 2>/dev/null || true; [ $done_ = 1 ] || post failure "$step" || true; exit $code; }
trap finish EXIT; trap 'exit 130' INT TERM
post pending "Being tried"

limited() { # limited SECONDS command...: a Mac has no `timeout`
  local s=$1 p i; shift; "$@" & p=$!
  for ((i = 0; i < s; i++)); do kill -0 $p 2>/dev/null || { wait $p; return; }; sleep 1; done
  kill $p 2>/dev/null || true; echo "Still running after $s seconds" >&2; return 1
}

step="The tests failed"; tools/test.sh
step="The game could not be built"
if [ $system = macOS ]; then # the app itself, as players get it
  tools/export-mac.sh; ditto -xk "build/A Million Lives.zip" "$work/app"; app="$work/app/A Million Lives.app"
  [ -n "${RCODESIGN:-}" ] || command -v rcodesign >/dev/null || codesign --force --deep --sign - "$app"
  codesign --verify --deep "$app"; game=("$app/Contents/MacOS/A Million Lives")
else
  godot --headless --path . --import >/dev/null 2>&1 || true; game=("$GODOT" --path .)
fi
for l in en pl; do
  step="The game failed in a window ($l)"; echo "Playing in a window ($l). Leave it alone, it closes by itself."
  limited 600 "${game[@]}" -- "$work/shots/$l" 7 9000 $l look >"$work/$l.txt" 2>&1 || { tail -20 "$work/$l.txt"; exit 1; }
  if grep -E "SCRIPT ERROR|Exception|USER ERROR" "$work/$l.txt"; then exit 1; fi
  for s in 01-choose l2-life l3-office; do [ -s "$work/shots/$l/$s.png" ] || stop "There is no picture $s. See $work/$l.txt"; done
done

step="Nobody said that the pictures look right"
case $system in macOS) open "$work/shots" ;; *) explorer "$(cygpath -w "$work/shots")" || true ;; esac
read -r -p "The pictures are in $work/shots. Is the map there, and does every page look right in both languages? [y/N] " answer
case "$answer" in y|Y|yes|t|T|tak) ;; *) step="The pictures do not look right"; exit 1 ;; esac
if [ $dry = 0 ]; then step="The files changed while it ran"; [ "$(git rev-parse HEAD)" = "$sha" ] && clean || { git status --short; exit 1; }; fi
post success "Tests passed, played in both languages, pictures looked at"; done_=1
