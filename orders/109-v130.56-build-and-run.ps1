<#
    HR//0D v130.56 -- BUILD AND RUN ONLY. No download, no apply, no git.

    WHY THIS IS THE RIGHT SCRIPT FOR RIGHT NOW.

    His last three runs all ended the same way: the files arrived correctly, and then Apply-Bundle's
    verification told him "files do NOT match HEAD" and exited 2. That verification asked git whether the
    working tree matched HEAD. It cannot: the bundle stopped shipping git history in BUG-191, so there is no
    commit to adopt, HEAD stays at the commit his machine already had (01c96b4, v130.51), and the tree is
    "dirty" by construction. The apply had already succeeded. The check was the broken part.

    His v130.56 files are therefore ALREADY ON DISK, correct and complete. So this script does the only thing
    that is actually left to do: prove which build is on disk, then build and run the gates.

    It touches nothing. It downloads nothing. If the three checks below do not all pass, it says so and stops --
    which is exactly what a test runner should do, rather than running gates against the wrong code.

    USAGE
        cd $env:USERPROFILE\HR-ZeroDay
        powershell -NoProfile -ExecutionPolicy Bypass -File <this file>

    Options:  -WorkingCopy <path>   if the repo is not at %USERPROFILE%\HR-ZeroDay
#>
[CmdletBinding()]
param([string]$WorkingCopy = "$env:USERPROFILE\HR-ZeroDay")

$ErrorActionPreference = 'Stop'
function Step($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function OK  ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Bad ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
function Warn($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }

if (-not (Test-Path -LiteralPath $WorkingCopy)) { Bad "no repo at $WorkingCopy -- pass -WorkingCopy"; exit 1 }

# ---------------------------------------------------------------- 0. which code is this, before anything else
Step "which code is on disk?"
$problems = 0

$dump = Join-Path $WorkingCopy 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
if (Test-Path -LiteralPath $dump) {
    $m = Select-String -LiteralPath $dump -Pattern 'BuildVersion\s*=\s*"([0-9.]+)"'
    if ($m) {
        $v = $m.Matches[0].Groups[1].Value
        if ($v -eq '130.56') { OK "the game calls itself $v" }
        else { Bad "the game calls itself $v, expected 130.56 -- these files are NOT this round"; $problems++ }
    } else { Bad "cannot read BuildVersion from the state dump"; $problems++ }
} else { Bad "RuntimeStateDump.cs is missing at $dump"; $problems++ }

$plate = Join-Path $WorkingCopy 'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs'
if (Test-Path -LiteralPath $plate) {
    if (Select-String -LiteralPath $plate -Pattern 'InboxRules.ReadingLine' -SimpleMatch -Quiet) {
        OK "the desk plate calls InboxRules.ReadingLine (BUG-197 fix present)"
    } else { Bad "the plate still builds its own count -- BUG-197 fix is NOT on disk"; $problems++ }
} else { Bad "DeskBootstrap.cs is missing"; $problems++ }

$rules = Join-Path $WorkingCopy 'unity\Assets\Scripts\Core\Rules\InboxRules.cs'
if ((Test-Path -LiteralPath $rules) -and (Select-String -LiteralPath $rules -Pattern '~MORE' -SimpleMatch -Quiet)) {
    OK "the mail tells the player when it is cut (~MORE present)"
} else { Warn "no ~MORE in InboxRules.cs -- BUG-199 fix may be missing (not fatal for this run)" }

if ($problems -gt 0) {
    Bad "$problems check(s) failed -- the code on disk is not v130.56."
    Write-Host "`n  Do NOT read the gate results below as a verdict on this round. The gates would be testing"
    Write-Host "  whatever code happens to be there. Apply the bundle first, or send this output to the agent."
    exit 1
}
OK "this is v130.56. Building it now."

# ---------------------------------------------------------------- 1. build
Step "building the gate suite"
Push-Location $WorkingCopy
try {
    & dotnet build -c Release tools\CoreTests\CoreTests.csproj
    if ($LASTEXITCODE -ne 0) {
        Bad "build failed -- paste the FIRST line containing 'error CS', not the whole wall"
        Pop-Location; exit 2
    }
    OK "build succeeded"

    # ------------------------------------------------------------ 2. run
    Step "running the gates"
    # THE RUN CANNOT START UNLESS THE BUILD EXITED ZERO (BUG-203). `dotnet run --no-build` executes
    # whatever is in bin/ -- which, after a failed build, is the PREVIOUS round's binary. On 2026-12-01
    # exactly that happened: "Build failed with 5 error(s)" and then "ALL TESTS PASSED" underneath it.
    # The second line was true and described the wrong code.
    if ($LASTEXITCODE -ne 0) { Bad "build failed -- refusing to run a stale binary"; Pop-Location; exit 2 }
    & dotnet run -c Release --no-build --project tools\CoreTests
    $code = $LASTEXITCODE
} finally { Pop-Location }

# ---------------------------------------------------------------- 3. verdict
Step "verdict"
if ($code -eq 0) {
    OK "ALL TESTS PASSED"
    Write-Host "`n  Three things only you can answer, and they matter more than the suite:" -ForegroundColor Cyan
    Write-Host "   1. Press I -- does the desk plate read INBOX 2/2, not 0/2?"
    Write-Host "   2. On the open email: do FROM / ADDR / SUBJ / body read as FOUR different inks, or one?"
    Write-Host "   3. Is the address still cut short with a ~ on the glass? (it will be -- that is the next round)"
} else {
    Bad "the suite failed (exit $code)"
    Write-Host "  Paste the lines starting with FAIL. Each one names what it measured and what it wanted."
}
exit $code
