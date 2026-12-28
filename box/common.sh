# Shared settings, sourced by the other scripts.
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)"
PROJECT="$(dirname "$ROOT")"
. "$ROOT/config.sh"
# The whole project directory is mounted, so make sure it is not a home directory.
case "$HOME/" in
  "${PROJECT%/}/"*) echo "$PROJECT contains your home directory. Put box/ inside a project directory." >&2; exit 1 ;;
esac
for d in .ssh .aws; do
  if [ -e "$PROJECT/$d" ]; then echo "Found $d in $PROJECT. Aborting." >&2; exit 1; fi
done
ID="$(printf '%s' "$ROOT" | cksum | cut -d' ' -f1)"
NAME="claude-box-$ID"
VOLUME="$NAME-home"
command -v docker >/dev/null || { echo "The docker command was not found." >&2; exit 1; }
docker info >/dev/null 2>&1 || { echo "Docker is not running. Start it and try again." >&2; exit 1; }
is_running() { [ -n "$(docker ps -q --filter "name=^/${NAME}$")" ]; }
