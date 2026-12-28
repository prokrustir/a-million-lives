#!/usr/bin/env bash
# Builds the image if needed, starts the container and opens a shell in it.
# --rebuild: rebuilds the image from scratch with the latest Claude Code
set -euo pipefail
. "$(dirname "${BASH_SOURCE[0]}")/common.sh"

case "${1:-}" in
  "") ;;
  --rebuild)
    docker build --pull --no-cache -t "$NAME" "$ROOT"
    docker rm -f "$NAME" >/dev/null 2>&1 || true ;;
  *) echo "Usage: ./box/start.sh [--rebuild]" >&2; exit 2 ;;
esac

if ! is_running; then
  docker image inspect "$NAME" >/dev/null 2>&1 || docker build -t "$NAME" "$ROOT"
  docker rm -f "$NAME" >/dev/null 2>&1 || true
  # The only mounts: the repository, box/ read-only, and a separate home volume.
  set -- --detach --init --name "$NAME" --hostname claude-box \
    --cap-drop ALL --security-opt no-new-privileges --pids-limit 2048 \
    --mount "type=bind,source=$PROJECT,target=/workspace" \
    --mount "type=bind,source=$ROOT,target=/workspace/box,readonly" \
    --mount "type=volume,source=$VOLUME,target=/home/node"
  for p in $PORTS; do set -- "$@" --publish "127.0.0.1:$p:$p"; done
  docker run "$@" "$NAME" >/dev/null
fi
"$ROOT/check.sh"
exec docker exec -it "$NAME" bash
