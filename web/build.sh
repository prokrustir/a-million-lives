#!/bin/sh
# Builds the engine to WebAssembly and packs the page into one file: dist/index.html
set -e
cd "$(dirname "$0")"
RUSTFLAGS="-C strip=symbols -C target-feature=+bulk-memory,+nontrapping-fptoint,+sign-ext,+mutable-globals" cargo build --release --lib --target wasm32-unknown-unknown
python3 pack.py
