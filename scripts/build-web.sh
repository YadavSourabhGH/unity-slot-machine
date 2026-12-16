#!/bin/bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.0.40f1/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$UNITY" ]]; then
  echo "Unity Editor not found. Install Unity 6 LTS with Web Build Support."
  echo "Then set UNITY_EDITOR to the Unity executable and rerun this script."
  exit 1
fi
mkdir -p "$ROOT/Builds"
cd "$ROOT"
"$UNITY" -batchmode -quit -projectPath "$ROOT" -buildTarget WebGL \
  -executeMethod PocketArcade.Editor.ProjectSetup.BuildWeb \
  -logFile "$ROOT/Builds/web-build.log"
echo "Build ready: $ROOT/Builds/Web"
