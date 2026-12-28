#!/usr/bin/env bash
# Checks what the container can actually see. Exits with an error if anything leaks.
set -euo pipefail
. "$(dirname "${BASH_SOURCE[0]}")/common.sh"
is_running || { echo "The container is not running. Run ./box/start.sh" >&2; exit 1; }
bad=0
ok() { echo "OK    $1"; }
fail() { echo "FAIL  $1"; bad=1; }

mounts="$(docker inspect -f '{{range .Mounts}}{{.Destination}}:{{if .RW}}rw{{else}}ro{{end}}{{"\n"}}{{end}}' "$NAME" | sed '/^$/d' | LC_ALL=C sort | tr '\n' ' ')"
if [ "$mounts" = "/home/node:rw /workspace/box:ro /workspace:rw " ]; then ok "only expected mounts: $mounts"; else fail "unexpected mounts: $mounts"; fi

vars="$(docker exec "$NAME" env | cut -d= -f1 | grep -E '^(AWS_|GH_|GITHUB_|SSH_)' || true)"
if [ -z "$vars" ]; then ok "no AWS, GitHub or SSH variables"; else fail "variables found in the container: $vars"; fi

rc=0; docker exec "$NAME" ssh-add -l >/dev/null 2>&1 || rc=$?
case "$rc" in
  1|2) ok "no SSH agent keys" ;;
  0) fail "SSH agent keys are visible" ;;
  *) fail "could not check the SSH agent (exit code $rc)" ;;
esac
if docker exec "$NAME" test -e /home/node/.aws; then fail "~/.aws exists"; else ok "no ~/.aws"; fi

echo "GitHub account in the container (should be none, or the one you chose for this project):"
docker exec "$NAME" gh auth status 2>&1 | sed 's/^/      /' || true
[ "$bad" = 0 ] || { echo "Do not run claude until these problems are fixed." >&2; exit 1; }
