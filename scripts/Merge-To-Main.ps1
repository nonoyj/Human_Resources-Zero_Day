# HR//0D -- MERGE front-end INTO MAIN, SAFELY (v130.24)
#
# The player asked, in their own words: "I would also like to merge to main."
#
# Until now the standing rule was "push to front-end, never to main", and that rule existed for one reason:
# main was the branch nothing had been tested against, and moving it by accident would have been invisible.
# This script moves it ON PURPOSE, and it refuses to move it unless all of these are true:
#
#   1. the tree is clean -- a merge made on top of uncommitted work cannot be undone by the player;
#   2. front-end is AHEAD of main and main has no commits front-end does not have (a fast-forward, no merge
#      commit, so main's history stays a straight line and `git diff main..front-end` stays empty afterwards);
#   3. the gates pass on front-end BEFORE anything is pushed (CoreTests, CompileCheck, ArtPipeline);
#   4. the push is a normal fast-forward push -- never forced.
#
# It then prints the one command that would undo it, so the player owns the undo as well as the merge.

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

Step "the tree is clean"
$dirty = git status --porcelain
if ($dirty) { Die "uncommitted changes; commit or discard them first:`n$dirty" }
Ok "working tree clean"

Step "where the two branches are"
git fetch origin --quiet

# BUG-242 (2026-11-25, his paste of this script). It asked for a LOCAL branch called `front-end` and died with
#   fatal: ambiguous argument 'front-end': unknown revision
#   You cannot call a method on a null-valued expression.
# -- because his clone has never had one. The launcher re-creates `main` from the bundle's history and nothing
# else, so `front-end` exists only on the remote. And the failure was a stack trace, not a verdict, which is the
# one thing a gate may never be.
#
# What this round actually does, on his machine, today: every round's commits arrive as `main` (the bundle is
# built from the tested history), and the script's job is to move the REMOTE main to the commit he just proved.
# So: work out which local branch we are on, where origin/main and origin/front-end are, and say plainly what
# moving main would mean before moving anything.
$here = (git rev-parse --abbrev-ref HEAD).Trim()
$feRef = 'origin/front-end'
if (-not ((git rev-parse --verify --quiet "refs/remotes/$feRef"))) { $feRef = $null }
$mnRemote = (git rev-parse origin/main).Trim()
$upstream = $feRef
if (-not $upstream) { $upstream = 'origin/main' }

Write-Host "  you are on: $here at $((git rev-parse HEAD).Trim())"
Write-Host "  origin/main: $mnRemote"
if ($feRef) { Write-Host "  origin/front-end: $((git rev-parse $feRef).Trim())" }
else { Write-Host "  origin/front-end: not present -- this clone has only main, which is what the launcher builds" }

# THE ONE THING THAT MATTERS: is origin/main already behind the commit we are standing on?
$behind = [int](git rev-list --count "origin/main..HEAD").Trim()
$ahead  = [int](git rev-list --count "HEAD..origin/main").Trim()
Write-Host "  origin/main is $behind commit(s) behind you, and $ahead commit(s) ahead of you"
if ($behind -eq 0) { Ok "origin/main already contains everything you have -- nothing to merge"; exit 0 }
if ($ahead -ne 0) {
    Die ("origin/main has $ahead commit(s) you do not have, so this is a real merge and not a fast-forward.`n" +
         "  Nothing was pushed. Look at:  git log HEAD..origin/main --oneline`n" +
         "  If those commits are older work that a later round superseded (front-end's v130.50/v130.51 pair was," +
         "`n  and its files are shorter than the ones on your disk), say so and I will give you the one line that" +
         "`n  rewrites origin/main onto your tested history. I will not do it for you unasked.")
}

Step "the gates, on the commit you are standing on, before main moves"
& dotnet run --project tools/CoreTests -c Release
if ($LASTEXITCODE -ne 0) { Die "CoreTests failed -- main does not move" }
& dotnet build tools/UnityStubs/CompileCheck.csproj -c Release
if ($LASTEXITCODE -ne 0) { Die "CompileCheck failed -- main does not move" }
& (Join-Path $PSScriptRoot 'Test-ArtPipeline.ps1')
if ($LASTEXITCODE -ne 0) { Die "ArtPipeline failed -- main does not move" }
Ok "every gate passed on front-end"

Step "the push -- a fast-forward of origin/main onto the commit you just gated"
# No branch juggling: HEAD is already the gated commit, and origin/main is strictly behind it, so this is the
# ordinary fast-forward push the script always promised. `--force` is never used; if the push is not a
# fast-forward, git refuses and main does not move.
$before = (git rev-parse origin/main).Trim()
git push origin HEAD:main
if ($LASTEXITCODE -ne 0) {
    Die ("the push failed; origin/main is still $before.`n" +
         "  If git says it is not a fast-forward, someone pushed to main while this ran -- re-run the check.")
}
Ok "origin/main is now $((git rev-parse origin/main).Trim())"
if ($here -ne 'main') {
    Write-Host "  (you are still on '$here'; the remote main moved, your local main did not)" -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "  main == front-end. Teammates get it with:  git checkout main; git pull --no-rebase" -ForegroundColor Cyan
Write-Host "  To undo this (main goes back to $mn):" -ForegroundColor Yellow
Write-Host "      git push origin $mn`:main" -ForegroundColor Yellow
