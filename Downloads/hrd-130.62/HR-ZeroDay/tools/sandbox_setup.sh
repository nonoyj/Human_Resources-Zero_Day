#!/usr/bin/env bash
# sandbox_setup.sh -- install dotnet 8 + PowerShell 7 into a CACHE (never into content), then get out of the way.
#
# WHY THIS FILE CHANGED (v130.25, the player's "we're over budget" report)
#   The toolchain had been installed into ~/devsdk. That folder was git-ignored, and it was still snapshotted --
#   .gitignore keeps a folder out of GIT, it does not keep it out of the workspace. 753 MB of dotnet + pwsh plus
#   ~/.nuget ended up in a workspace the player pays for, which is most of the 860 MB it reported.
#
# THE RULE, NOW ENFORCED BY THE DEFAULT BELOW:
#     * the toolchain goes in $HOME/.cache/hr0d-tools. `.cache` is one of the directory names the workspace
#       snapshot EXCLUDES, so nothing installed here can ever be charged to the player again;
#     * .gitignore still lists devsdk/ .nuget/ .local/ .dotnet/ as a second belt, for anyone who overrides ROOT;
#     * everything that must survive a round (source, art, docs, the bundle, the gate log) lives in the repo or on
#       the Drive folder 1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw, never in a cache. The bundle is rebuildable with
#       `pwsh -File scripts/Build-Bundle.ps1 -Version <v>`.
#
#   Run it from the repo root when `dotnet: command not found` appears:
#       bash tools/sandbox_setup.sh
#
# Nothing here is part of a bundle and nothing here is measured by `git status`.
set -euo pipefail
ARCH=x64
ROOT="${HR0D_TOOLS:-$HOME/.cache/hr0d-tools}"   # a snapshot-excluded directory. Do not point this at ~/ or the repo.
case "$ROOT" in
  "$HOME"/.cache/*) : ;;
  *) echo "WARNING: ROOT=$ROOT is NOT under \$HOME/.cache -- it will be captured in the workspace snapshot." >&2 ;;
esac
mkdir -p "$ROOT"
if [ ! -x "$ROOT/dotnet/dotnet" ]; then
  curl -sSL https://dot.net/v1/dotnet-install.sh -o "$ROOT/di.sh"
  bash "$ROOT/di.sh" --version 8.0.428 --install-dir "$ROOT/dotnet" >/dev/null
  rm -f "$ROOT/di.sh"
fi
if [ ! -x "$ROOT/pwsh/pwsh" ]; then
  V=7.4.6
  curl -sSL "https://github.com/PowerShell/PowerShell/releases/download/v$V/powershell-$V-linux-$ARCH.tar.gz" -o "$ROOT/pwsh.tgz"
  mkdir -p "$ROOT/pwsh" && tar -xzf "$ROOT/pwsh.tgz" -C "$ROOT/pwsh" && rm -f "$ROOT/pwsh.tgz" && chmod +x "$ROOT/pwsh/pwsh"
fi
export DOTNET_ROOT="$ROOT/dotnet"
export PATH="$ROOT/dotnet:$ROOT/pwsh:$PATH"
export NUGET_PACKAGES="$ROOT/.nuget"            # keep restore out of the workspace too
echo "dotnet $(dotnet --version 2>/dev/null) - pwsh $(pwsh -NoLogo -Command '$PSVersionTable.PSVersion.ToString()' 2>/dev/null)"
echo "tools live in $ROOT (snapshot-excluded cache), NOT in the workspace. Safe to leave or delete."
