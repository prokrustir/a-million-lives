#!/usr/bin/env bash
# Copies site/ to the web server, over SFTP, and looks whether the website then shows it. Nothing on the server is deleted.
# Needs FTP_HOST (with :port if it is not 22), FTP_USER, FTP_PASSWORD, FTP_FOLDER (the folder of the website, such as www) and FTP_HOSTKEY (what ssh-keyscan says of the server). On GitHub .github/workflows/website.yml runs it.
set -euo pipefail
cd "$(dirname "$0")/../site"
for v in FTP_HOST FTP_USER FTP_PASSWORD FTP_FOLDER FTP_HOSTKEY; do [ -n "${!v:-}" ] || { echo "::error::$v is missing. See docs/DEVELOPMENT.md, The website"; exit 1; }; done
quoted() { printf '%s' "$1" | sed 's/[\\"]/\\&/g'; }
folder=${FTP_FOLDER#/}; folder=${folder%/}; to="sftp://$FTP_HOST/~/${folder:+$folder/}" # ~ is where the user lands
# the pages go last, so that they never ask for a picture that is not there yet
mapfile -t files < <(find . -type f ! -name '.*' ! -name '*.html' | sed 's/^\.\///' | sort; find . -type f -name '*.html' | sed 's/^\.\///' | sort)
# the password goes in by a file nobody else can read, not in the command, where other programs would see it
own=$(mktemp -d); list=$own/list; trap 'rm -rf "$own"' EXIT
# curl knows servers by ~/.ssh/known_hosts and turns away one with another key, before it sends the password
mkdir "$own/.ssh"; printf '%s\n' "$FTP_HOSTKEY" > "$own/.ssh/known_hosts"
for f in "${files[@]}"; do printf 'upload-file = "%s"\nurl = "%s"\n' "$(quoted "$f")" "$(quoted "$to$f")"; done > "$list"
printf 'user = "%s:%s"\n' "$(quoted "$FTP_USER")" "$(quoted "$FTP_PASSWORD")" >> "$list"
HOME=$own curl --config "$list" --ftp-create-dirs --fail-early --silent --show-error --connect-timeout 30 --max-time 600 --retry 3
echo "${#files[@]} files copied"
[ -n "${SITE:=https://million-lives.eu}" ]; for f in index.html pl/index.html page.js style.css; do
  for try in 1 2 3 4 5 6; do if curl -fsSL --max-time 20 "$SITE/$f?$RANDOM$RANDOM" | cmp -s - "$f"; then echo "$SITE/$f is the new one"; continue 2; fi; sleep "${WAIT:-10}"; done
  echo "::error::$SITE/$f is not what was copied. Is FTP_FOLDER the folder of the website?"; exit 1
done
