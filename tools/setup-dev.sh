#!/usr/bin/env bash
# Per-clone setup for Linux. Idempotent: safe to run again.
# Linux counterpart of tools/setup-dev.ps1. The UnityYAMLMerge driver is Windows-only, so it is not set here (see docs/linux-dev.md).
# Usage: bash tools/setup-dev.sh
set -eu
cd "$(dirname "$0")/.."

fail() { echo "setup-dev: $*" >&2; exit 1; }

command -v git >/dev/null || fail "git not found"
command -v git-lfs >/dev/null || fail "git-lfs not found (docs/linux-dev.md, step 1)"
git lfs install --local >/dev/null
git lfs pull
echo "Git LFS: installed + pulled"

git config --local core.hooksPath tools/githooks
echo "Git hooks: core.hooksPath = tools/githooks"

py=$(command -v python3 || true)
[ -n "$py" ] || fail "python3 not found (3.10+ needed)"
"$py" -c 'import sys; sys.exit(sys.version_info < (3, 10))' || fail "python3 is older than 3.10"
echo "Python: $("$py" --version)"

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
if [ -x "$editor" ]; then
  echo "Unity Editor: $editor"
else
  echo "Unity Editor $version: NOT FOUND at $editor (set UNITY_EDITOR or install via Unity Hub)"
fi

echo "Next: read docs/linux-dev.md (what works on Linux and what does not)"
