#!/usr/bin/env bash
# Installs what the project needs into your home directory, without root. Safe to run again.
#   tools/setup.sh            .NET SDK 10: enough to build the game and run the tests
#   tools/setup.sh --godot    also Godot 4.8 (.NET version), to run the game, import files and take pictures
#   tools/setup.sh --export   also Godot's export templates (a 1.2 GB download), to make the apps for the Mac and for Windows
#   tools/setup.sh --web      also Rust with the WebAssembly target, for the browser version in web/
# Afterwards open a new shell, or run: . ~/.million-lives-env
set -euo pipefail
version=4.8; site=https://github.com/godotengine/godot/releases/download/$version-stable
godot=0; export_=0; web=0
for a in "$@"; do case "$a" in --godot) godot=1 ;; --export) godot=1; export_=1 ;; --web) web=1 ;; *) sed -n '2,7p' "$0"; exit 2 ;; esac; done
mkdir -p ~/.local/bin ~/.local/opt; env=~/.million-lives-env
# Without the ICU library .NET refuses to start unless it is told to do without. The game does not need it.
cat > "$env" <<'X'
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [ -x "$HOME/.dotnet/dotnet" ]; then export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"; fi
export PATH="$HOME/.local/bin:$HOME/.cargo/bin:$PATH"
ls /usr/lib/*/libicuuc.so.* >/dev/null 2>&1 || export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
X
grep -qs million-lives-env ~/.bashrc || echo '. ~/.million-lives-env' >> ~/.bashrc
. "$env"

if ! { command -v dotnet >/dev/null && dotnet --list-sdks | grep -q '^10\.'; }; then
  work=$(mktemp -d); curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$work/dotnet-install.sh"
  bash "$work/dotnet-install.sh" --channel 10.0 --install-dir ~/.dotnet; . "$env"
fi
echo ".NET SDK $(dotnet --version)"

get() { # get <file>: downloads it from the Godot release, checks it against the published sums, and prints where it is
  local work; work=$(mktemp -d); curl -fL --progress-bar "$site/$1" -o "$work/$1"; curl -fsSL "$site/SHA512-SUMS.txt" -o "$work/sums"
  (cd "$work" && grep "  $1\$" sums | sha512sum -c - >&2); echo "$work/$1"
}
if [ $godot = 1 ] && [[ "$(godot --version 2>/dev/null)" != $version.stable.mono* ]]; then
  case "$(uname -s)-$(uname -m)" in Linux-aarch64|Linux-arm64) arch=arm64; dot=arm64 ;; Linux-x86_64) arch=x86_64; dot=x86_64 ;; *) echo "On this system take Godot $version (.NET) from https://godotengine.org/download" >&2; exit 1 ;; esac
  file=$(get "Godot_v$version-stable_mono_linux_$arch.zip"); python3 -m zipfile -e "$file" ~/.local/opt; rm -r "$(dirname "$file")"
  bin=~/.local/opt/Godot_v$version-stable_mono_linux_$arch/Godot_v$version-stable_mono_linux.$dot; chmod +x "$bin"; ln -sf "$bin" ~/.local/bin/godot
fi
[ $godot = 0 ] || echo "Godot $(godot --version)"

if [ $export_ = 1 ]; then
  to=~/.local/share/godot/export_templates/$version.stable.mono
  if [ ! -e "$to/macos.zip" ] || [ ! -e "$to/windows_release_x86_64.exe" ]; then
    file=$(get "Godot_v$version-stable_mono_export_templates.tpz"); mkdir -p "$to"
    python3 - "$file" "$to" <<'P'
import sys, zipfile, shutil, os
with zipfile.ZipFile(sys.argv[1]) as z:
    for n in ('macos.zip', 'windows_release_x86_64.exe', 'version.txt'):
        with z.open('templates/' + n) as a, open(os.path.join(sys.argv[2], n), 'wb') as b: shutil.copyfileobj(a, b)
P
    rm -r "$(dirname "$file")"
  fi
  echo "Export templates for macOS and Windows are in $to"
fi

if [ $web = 1 ]; then
  command -v rustup >/dev/null || curl -fsSL https://sh.rustup.rs | sh -s -- -y --profile minimal
  . "$env"; rustup target add wasm32-unknown-unknown; cargo --version
fi
