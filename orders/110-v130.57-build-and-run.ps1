<#
    HR//0D v130.57 -- BUILD AND RUN. No download, no apply, no git.

    THE FILES ARE ALREADY ON YOUR DISK AND THEY ARE CORRECT. This script does not move anything into place;
    it asks three questions, builds, and runs the gates. That is the whole job this round.

    WHY NO APPLY. Your v130.56 apply succeeded and was reported as a failure ("working tree not clean (40
    entries)", exit 2). That check asked git whether the working tree matched HEAD, and it cannot: the bundle
    stopped shipping git history in BUG-191, so there is no commit to adopt and the tree is dirty by
    construction. The files were right the whole time. Fixed in v130.56 (BUG-202) -- Apply-Bundle now verifies
    against a manifest the bundle carries -- but for THIS round no apply is needed at all.

    WHY THE BUILD NUMBER MATTERS. Your last run printed "Build failed with 5 error(s)" and then
    "ALL TESTS PASSED" underneath it. Both were true: `dotnet run --no-build` executed the PREVIOUS round's
    binary. That is BUG-203, and it is why this script checks the build's exit code before running anything,
    and why the first thing it does is confirm which build is actually on disk.

    USAGE
        powershell -NoProfile -ExecutionPolicy Bypass -File .\110-v130.57-build-and-run.ps1
    or, if the repo is not at %USERPROFILE%\HR-ZeroDay:
        ... -File .\110-v130.57-build-and-run.ps1 -WorkingCopy D:\code\HR-ZeroDay
#>
[CmdletBinding()]
param([string]$WorkingCopy = "$env:USERPROFILE\HR-ZeroDay")

$ErrorActionPreference = 'Stop'
function Step($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function OK  ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Bad ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
function Warn($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }

if (-not (Test-Path -LiteralPath $WorkingCopy)) { Bad "no repo at $WorkingCopy -- pass -WorkingCopy"; exit 1 }

# ================================================================ 0. WHICH CODE IS THIS
Step "which code is on disk?"
$problems = 0

function Read-File($rel) {
    $p = Join-Path $WorkingCopy $rel
    if (Test-Path -LiteralPath $p) { return Get-Content -LiteralPath $p -Raw }
    return $null
}

$dump = Read-File 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
if ($dump) {
    $m = [regex]::Match($dump, 'BuildVersion\s*=\s*"([0-9.]+)"')
    if ($m.Success) {
        $v = $m.Groups[1].Value
        if ($v -eq '130.57') { OK "the game calls itself $v" }
        else { Bad "the game calls itself $v, not 130.57 -- these files are NOT this round"; $problems++ }
    } else { Bad "cannot read BuildVersion"; $problems++ }
} else { Bad "RuntimeStateDump.cs is missing"; $problems++ }

$plate = Read-File 'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs'
if ($plate -and $plate.Contains('InboxRules.ReadingLine')) { OK "the desk plate calls InboxRules.ReadingLine (BUG-197)" }
else { Bad "the plate still builds its own count -- BUG-197 fix missing"; $problems++ }

$wrap = Read-File 'unity\Assets\Scripts\Core\Rules\TextWrap.cs'
if ($wrap -and $wrap.Contains('WrapAddress')) { OK "addresses wrap at @ . - _ instead of being cut (BUG-204)" }
else { Bad "TextWrap.WrapAddress is missing -- addresses will be cut again"; $problems++ }

$rules = Read-File 'unity\Assets\Scripts\Core\Rules\InboxRules.cs'
if ($rules -and $rules.Contains('continuesBeyondCap')) { OK "the ~MORE mark only appears at the sheet cap (BUG-205)" }
else { Warn "no cap-aware ~MORE in InboxRules.cs -- the mark may eat a word (not fatal)" }

if ($problems -gt 0) {
    Bad "$problems check(s) failed. The code on disk is not v130.57."
    Write-Host "`n  Do NOT read anything below as a verdict on this round -- the gates would be testing"
    Write-Host "  whatever code is actually there. Send these lines to the agent."
    exit 1
}

# ================================================================ 1. BUILD
Step "building the gate suite"
Push-Location $WorkingCopy
try {
    & dotnet build -c Release tools\CoreTests\CoreTests.csproj
    $buildCode = $LASTEXITCODE
    if ($buildCode -ne 0) {
        Bad "build failed (exit $buildCode) -- paste only the FIRST line containing 'error CS'"
        Pop-Location; exit 2
    }
    OK "build succeeded"

    # ============================================================ 2. RUN
    # --no-build on purpose: the binary was just proven current above. If you ever see ALL TESTS PASSED
    # under a failed build, the build was skipped and a stale binary ran. That is BUG-203.
    Step "running the gates"
    & dotnet run -c Release --no-build --project tools\CoreTests
    $code = $LASTEXITCODE
} finally { Pop-Location }

# ================================================================ 3. VERDICT
Step "verdict"
if ($code -eq 0) {
    OK "ALL TESTS PASSED -- and they passed on 130.57, which the check above confirmed is what is on disk."
    Write-Host ""
    Write-Host "  Three things only your eyes can answer. They matter more than the suite:" -ForegroundColor Cyan
    Write-Host "   1. Press I. Does the desk plate read INBOX 2/2, not 0/2?"
    Write-Host "   2. Open the lookalike mail. Is the address broken over two rows WITH its ending visible"
    Write-Host "      (hr-it@company-hr- / support.example), instead of cut with a ~?"
    Write-Host "   3. Do FROM / ADDR / SUBJ / body read as FOUR different inks, or one?"
} else {
    Bad "the suite failed (exit $code)"
    Write-Host "  Paste the lines beginning FAIL. Each names what it measured and what it wanted."
}
exit $code
