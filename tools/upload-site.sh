#!/usr/bin/env bash
# Copies site/ to the web server, over FTP with encryption, and looks whether the website then shows it. Nothing on the server is deleted.
# Needs FTP_HOST, FTP_USER, FTP_PASSWORD and FTP_FOLDER (the folder of the website, such as www). On GitHub .github/workflows/website.yml runs it.
set -euo pipefail
cd "$(dirname "$0")/../site"
for v in FTP_HOST FTP_USER FTP_PASSWORD FTP_FOLDER; do [ -n "${!v:-}" ] || { echo "::error::$v is missing. See docs/DEVELOPMENT.md, The website"; exit 1; }; done
quoted() { printf '%s' "$1" | sed 's/[\\"]/\\&/g'; }
folder=${FTP_FOLDER#/}; folder=${folder%/}; to="ftp://$FTP_HOST/${folder:+$folder/}"
# the pages go last, so that they never ask for a picture that is not there yet
mapfile -t files < <(find . -type f ! -name '.*' ! -name '*.html' | sed 's/^\.\///' | sort; find . -type f -name '*.html' | sed 's/^\.\///' | sort)
# the password goes in by a file nobody else can read, not in the command, where other programs would see it
list=$(mktemp); trap 'rm -f "$list"' EXIT
for f in "${files[@]}"; do printf 'upload-file = "%s"\nurl = "%s"\n' "$(quoted "$f")" "$(quoted "$to$f")"; done > "$list"
printf 'user = "%s:%s"\n' "$(quoted "$FTP_USER")" "$(quoted "$FTP_PASSWORD")" >> "$list"
curl --config "$list" --ssl-reqd --ftp-create-dirs --fail-early --silent --show-error --connect-timeout 30 --max-time 600 --retry 3 ${FTP_CA:+--cacert "$FTP_CA"}
echo "${#files[@]} files copied"
[ -n "${SITE:=https://million-lives.eu}" ]; for f in index.html pl/index.html page.js style.css; do
  for try in 1 2 3 4 5 6; do if curl -fsSL --max-time 20 "$SITE/$f?$RANDOM$RANDOM" | cmp -s - "$f"; then echo "$SITE/$f is the new one"; continue 2; fi; sleep "${WAIT:-10}"; done
  echo "::error::$SITE/$f is not what was copied. Is FTP_FOLDER the folder of the website?"; exit 1
done
