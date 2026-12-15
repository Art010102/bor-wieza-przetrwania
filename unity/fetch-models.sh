#!/usr/bin/env bash
# Downloads the 9 CC BY model archives from the GitHub Release models-v1
# and installs them into Assets/Models/<slot>/ plus the StreamingAssets
# copies Android builds need. Run from the unity/ project folder.
set -euo pipefail
cd "$(dirname "$0")"
BASE="https://github.com/Art010102/bor-wieza-przetrwania/releases/download/models-v1"
SLOTS=(tree-scene-nicholas trees-djmaesen stone-pack hero-viking palisade viking-house watchtower catapult fire-pit)
for slot in "${SLOTS[@]}"; do
  if [ -f "Assets/Models/$slot/scene.gltf" ] && [ -f "Assets/StreamingAssets/Models/$slot/scene.gltf" ]; then
    echo "$slot already installed, skipping"
    continue
  fi
  echo "Downloading $slot.zip"
  tmp="$(mktemp -d)"
  curl -fL "$BASE/$slot.zip" -o "$tmp/$slot.zip"
  mkdir -p "Assets/Models/$slot" "Assets/StreamingAssets/Models/$slot"
  unzip -o -q "$tmp/$slot.zip" -d "Assets/Models/$slot"
  cp -R "Assets/Models/$slot/." "Assets/StreamingAssets/Models/$slot/"
  rm -rf "$tmp"
  echo "$slot installed"
done
echo "All 9 models are in Assets/Models and Assets/StreamingAssets/Models."
