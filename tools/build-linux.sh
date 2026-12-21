#!/usr/bin/env bash
# Batchmode Linux x86_64 build via SquishyBump.Editor.BuildScript.BuildLinux -> Builds/Linux/.
# Linux counterpart of tools/build-windows.ps1. Run the game with Builds/Linux/SquishyBump.x86_64 (keep SquishyBump_Data/ beside it).
# Usage: bash tools/build-linux.sh
# Close the Editor first: batchmode cannot open a project that is already open.
set -u
cd "$(dirname "$0")/.."
root=$PWD

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
[ -x "$editor" ] || { echo "BUILD: FAIL, Unity $version not found at $editor (set UNITY_EDITOR)"; exit 1; }
if [ -e Temp/UnityLockfile ]; then echo "Close the Unity Editor first (Temp/UnityLockfile exists)."; exit 1; fi

log="$root/Logs/build-linux.log"
exe="$root/Builds/Linux/SquishyBump.x86_64"
mkdir -p "$root/Logs"
rm -f "$exe"

"$editor" -batchmode -nographics -quit -projectPath "$root" -buildTarget Linux64 \
  -executeMethod SquishyBump.Editor.BuildScript.BuildLinux -logFile "$log"
code=$?

grep '\[BuildScript\]' "$log" 2>/dev/null | sed 's/^/  /'
if [ "$code" -ne 0 ] || [ ! -f "$exe" ]; then
  echo "BUILD: FAIL (exit $code, log: $log)"
  exit 1
fi
echo "BUILD: PASS -> $exe"
