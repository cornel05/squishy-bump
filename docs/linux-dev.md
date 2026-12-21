# Linux dev setup

Status: partial. The Windows setup (`tools/setup-dev.ps1`, `tools/verify.ps1`, `tools/build-windows.ps1`) stays the reference.
Tracked in issue SB-102. Tested on Ubuntu 26.04 only.

## What works on Linux

| Task | Linux status | Note |
|---|---|---|
| Git, Git LFS, hooks | Works | `bash tools/setup-dev.sh` |
| Repo rules `python3 tools/check_repo.py` | Works | Stdlib only |
| Python tools (`tools/gdd`, `tools/ui`, `tools/audio`) | Works | Needs the venv (step 4) |
| Unity Editor 6000.3.28f1: opens the project, batch mode | Works on Ubuntu 26.04 | Unity lists Ubuntu 24.04 as the highest supported version; 26.04 has no `libxml2.so.2` problem on this machine. Install via Unity Hub (AppImage needs `libfuse2t64` and `libxkbcommon-x11-0`) |
| Unity Editor: compile + EditMode tests | Not verified | `tools/verify.ps1` is Windows-only; no Linux equivalent yet |
| Linux player build (standalone, no Editor needed) | Works | `bash tools/build-linux.sh` → `Builds/Linux/SquishyBump.x86_64` (+ `SquishyBump_Data/`, ~4 GB). Run it from that folder. Close the Editor first |
| Windows player build | Windows only | Not confirmed that the Linux Editor has Windows Build Support |
| `tools/verify.ps1`, `play-level.ps1`, `build-windows.ps1` | Windows only | PowerShell scripts that call `Unity.exe` |

## Steps

1. Install Git LFS, no root needed: download the static binary from
   https://github.com/git-lfs/git-lfs/releases into `~/.local/bin/git-lfs`. Or `sudo apt install git-lfs`.
2. Optional, only for `tools/audio`: install ffmpeg (`sudo apt install ffmpeg`).
3. In the repo root: `bash tools/setup-dev.sh`. Safe to run again.
4. Optional, Python libraries for the tools:
   ```
   uv venv ~/.venvs/squishy-bump --python 3.12
   uv pip install --python ~/.venvs/squishy-bump/bin/python pillow numpy scipy pymupdf pypdf
   ```
5. Unity: install Unity Hub and Editor 6000.3.28f1 at `~/Unity/Hub/Editor/6000.3.28f1/`, or set `UNITY_EDITOR` to the `Unity` binary. Do this only on a Ubuntu version Unity supports (see issue SB-102).

## Known limits

- `.git/config` is shared by every OS that opens the same clone. The `unityyamlmerge` merge driver there points to a Windows path (`D:/Unity/.../UnityYAMLMerge.exe`) and fails on Linux. Do not resolve Unity YAML merge conflicts on Linux until this is fixed.
- If the clone sits on an NTFS drive, file modes and symlinks are not reliable. Run the scripts with `bash`, not as executables.
- Keep the venv and Linux binaries on the Linux filesystem. NTFS cannot hold them reliably.
- The Linux Editor rewrites about 44 `Assets/.../*.meta` files (`maxTextureSize` 2048 → 4096) and `Packages/manifest.json` / `packages-lock.json` whenever it opens the project or builds. Cause not confirmed. Before every commit, check `git status` and restore the unrelated ones with `git checkout -- <file>`. Do not commit them.
