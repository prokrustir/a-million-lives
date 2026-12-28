#!/usr/bin/env bash
# Stops the container. Sign-ins and files are kept.
# --purge: also deletes the container's sign-ins and history (project files are kept)
set -euo pipefail
. "$(dirname "${BASH_SOURCE[0]}")/common.sh"
case "${1:-}" in ""|--purge) ;; *) echo "Usage: ./box/stop.sh [--purge]" >&2; exit 2 ;; esac
docker rm -f "$NAME" >/dev/null 2>&1 || true
if [ "${1:-}" = --purge ]; then docker volume rm -f "$VOLUME" >/dev/null; echo "Deleted sign-ins and history."; fi
echo "Stopped."
