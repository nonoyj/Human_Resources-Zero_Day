#!/usr/bin/env bash
# sandbox_setup.sh -- install dotnet 8 + PowerShell 7 for THIS TURN only, then get out of the way.
#
# WHY THIS FILE CHANGED (v130.25, the player's "we're over budget" report)
#   The toolchain used to be installed into ~/.cache/hr0d-tools, which the snapshot excluded -- but the last
#   round it was reinstalled into ~/devsdk instead, and ~/devsdk IS inside the workspace. That put 753 MB of
#   SDK into a workspace the player pays for, which is most of the 860 MB it reported. The rule is now:
#
#     * the toolchain goes in devsdk/ (the working directory of the agent, NOT the workspace snapshot area
#       concerns us only in that it MUST be excluded) and devsdk/ is git-ignored;
#     * it is deleted at the END of a round that does not need it, because the snapshot cap is what the player
#       is charged for and a 753 MB SDK is not this game's content;
#     * everything that must survive a round (source, art, docs, the bundle, the gate log) lives in the repo or
#       on the Drive folder 1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw, never in a cache.
#
#   Run it from the repo root when `dotnet: command not found` appears:
#       bash tools/sandbox_setup.sh
#
# Nothing here is part of a bundle.
set -euo pipefail
ARCH=x64
ROOT="${HR0D_TOOLS:-$HOME/devsdk}"          # $HOME/devsdk, and devsdk/ is in .gitignore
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
echo "dotnet $(dotnet --version 2>/dev/null) - pwsh $(pwsh -NoLogo -Command '$PSVersionTable.PSVersion.ToString()' 2>/dev/null)"
echo "tools live in $ROOT (git-ignored). Delete that folder when the round is handed over."
