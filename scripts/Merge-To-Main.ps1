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
$fe = (git rev-parse front-end).Trim()
$mn = (git rev-parse main).Trim()
$behind = [int](git rev-list --count "main..front-end").Trim()
$ahead  = [int](git rev-list --count "front-end..main").Trim()
Write-Host "  front-end $fe"
Write-Host "  main      $mn"
Write-Host "  main is $behind commit(s) behind front-end, and $ahead commit(s) ahead of it"
if ($behind -eq 0) { Ok "main already contains front-end -- nothing to merge"; exit 0 }
if ($ahead -ne 0) { Die "main has $ahead commit(s) front-end does not have: that is a real merge, not a fast-forward. Stop and look at 'git log front-end..main' first." }

Step "the gates, on front-end, before main moves"
& dotnet run --project tools/CoreTests -c Release
if ($LASTEXITCODE -ne 0) { Die "CoreTests failed -- main does not move" }
& dotnet build tools/UnityStubs/CompileCheck.csproj -c Release
if ($LASTEXITCODE -ne 0) { Die "CompileCheck failed -- main does not move" }
& (Join-Path $PSScriptRoot 'Test-ArtPipeline.ps1')
if ($LASTEXITCODE -ne 0) { Die "ArtPipeline failed -- main does not move" }
Ok "every gate passed on front-end"

Step "fast-forward main and push it"
git checkout main
git merge --ff-only front-end
if ($LASTEXITCODE -ne 0) { Die "the fast-forward merge failed; main is untouched" }
git push origin main
if ($LASTEXITCODE -ne 0) { Die "the push failed; main is still local-only at $((git rev-parse main).Trim())" }
Ok "main is now $((git rev-parse main).Trim())"
git checkout front-end

Write-Host ""
Write-Host "  main == front-end. Teammates get it with:  git checkout main; git pull --no-rebase" -ForegroundColor Cyan
Write-Host "  To undo this (main goes back to $mn):" -ForegroundColor Yellow
Write-Host "      git push origin $mn`:main" -ForegroundColor Yellow
