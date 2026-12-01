<#
    HR//0D v130.56 -- the round's handover, as a FILE you run.

    WHY THIS IS A FILE AND NOT A PASTE (his words, 2026-12-01: "You have stopped writing powershell
    commands and providing files directly on the response"). Four rounds have been lost to paste-shaped
    handovers: a stale function left in a console, a block half-copied, a hash compared by eye and
    skipped. A file either runs whole or reports where it stopped.

    IT VERIFIES BEFORE IT TRUSTS. The previous round's download was TRUNCATED -- Get-FileHash returned
    558E6596... against the artifact's ed927a84..., Expand-Archive reported "End of Central Directory
    record could not be found", and the test run that followed reported ALL TESTS PASSED about the OLD
    code because nothing had been applied. So this script checks the hash itself and STOPS on a mismatch.

    Usage, from anywhere:

        powershell -NoProfile -ExecutionPolicy Bypass -File .\108-v130.56-run-me.ps1

    Options:
        -Download   fetch the bundle first (otherwise it expects it in Downloads)
        -SkipTests  apply only, no build/run
#>
[CmdletBinding()]
param(
    [string]$WorkingCopy = "$env:USERPROFILE\HR-ZeroDay",
    [string]$DriveId     = '1hcuY6wkYqVi1eLPt5_1BDDcTjvlbbgXe',
    [string]$ExpectedSha = 'b61a206a0a7f1d1d4b0e7ac07d347ef6a15a2766aec559a12fb6167c37abab99',
    [switch]$Download,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
function Step($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function OK  ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Bad ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
function Warn($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }

$zipName = 'HR-ZeroDay-bundle-v130.56.zip'
$zip     = Join-Path "$env:USERPROFILE\Downloads" $zipName

# ---------------------------------------------------------------- 1. the file
Step "the bundle"
if ($Download -or -not (Test-Path -LiteralPath $zip)) {
    $url = "https://drive.usercontent.google.com/download?id=$DriveId&export=download&confirm=t"
    Write-Host "  fetching $zipName"
    # A single Invoke-WebRequest on a Drive link is one unverified transfer, which is how last round's
    # download arrived truncated. Retry, and let the size settle before anything reads it.
    $okDownload = $false
    for ($attempt = 1; $attempt -le 3 -and -not $okDownload; $attempt++) {
        try {
            if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
            Invoke-WebRequest -Uri $url -OutFile $zip -MaximumRedirection 10 -UseBasicParsing
            # a retry that "succeeds" with a 2 KB sign-in page is not a success
            if ((Get-Item -LiteralPath $zip).Length -lt 1MB) {
                Warn "attempt $attempt returned only $((Get-Item $zip).Length) bytes -- retrying"
                Start-Sleep -Seconds 3
                continue
            }
            $okDownload = $true
        } catch {
            Warn "attempt $attempt failed: $($_.Exception.Message)"
            Start-Sleep -Seconds 3
        }
    }
    if (-not $okDownload) { Bad "could not download the bundle after 3 attempts"; exit 1 }
}

if (-not (Test-Path -LiteralPath $zip)) { Bad "no bundle at $zip -- pass -Download"; exit 1 }
$sizeMb = [math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 2)
Write-Host "  $zip ($sizeMb MB)"

# ---------------------------------------------------------------- 2. is this even a zip?
#
# v130.56 CAME BACK AT 22.4 MB. That is not a truncation -- it is the wrong KIND of file. The Drive file had
# never been shared, so the download URL served an HTML sign-in page, and the archive never had a chance. The
# script's own message ("truncated or stale") described the symptom wrongly, so this block now identifies the
# file by its first bytes and by its SIZE before anything is hashed or extracted.
Step "is this a zip at all?"
$expectBytes = 22473963
$sizeBytes   = (Get-Item -LiteralPath $zip).Length

# a zip always begins "PK" (0x50 0x4B). An HTML error page begins "<" or "{" or the word "Google".
$head = New-Object byte[] 2
$fs = [System.IO.File]::OpenRead($zip)
try { [void]$fs.Read($head, 0, 2) } finally { $fs.Dispose() }
$isZip = ($head[0] -eq 0x50 -and $head[1] -eq 0x4B)

if (-not $isZip) {
    Bad "this file is not a zip -- it is a web page, saved under a .zip name."
    Write-Host "      first bytes: 0x$('{0:X2}' -f $head[0]) 0x$('{0:X2}' -f $head[1])  (a zip starts 0x50 0x4B)"
    Write-Host "      size: $sizeBytes bytes, expected about $expectBytes"
    Write-Host "`n  WHAT THIS MEANS: Drive answered with HTML instead of the file. The cause is almost always that"
    Write-Host "  the file is not shared -- a private Drive file returns a sign-in or error page, and PowerShell"
    Write-Host "  saves it faithfully under whatever name you gave. No amount of re-downloading fixes that."
    Write-Host "`n  Open the link in a browser first: it should DOWNLOAD a 6.6 MB zip. If you see a Google page,"
    Write-Host "  the sharing is wrong on the agent's side, not yours. Tell the agent, do not retry."
    exit 2
}
OK "it is a zip (first bytes 0x50 0x4B)"

if ([math]::Abs($sizeBytes - $expectBytes) -gt 1024) {
    Warn "size $sizeBytes differs from the expected $expectBytes by $($sizeBytes - $expectBytes) bytes"
}

# ---------------------------------------------------------------- 3. the hash, checked not trusted
Step "the hash -- checked HERE, not by eye"
$actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
if ($actual -ne $ExpectedSha) {
    Bad "the file is not the bundle this round built."
    Write-Host "      expected $ExpectedSha"
    Write-Host "      actual   $actual"
    Write-Host "      size     $sizeMb MB"
    Write-Host "`n  The download is truncated or stale. This is exactly what happened on 2026-12-01: the hash"
    Write-Host "  was printed for comparison, was skipped, and a test run reported ALL TESTS PASSED about"
    Write-Host "  code that had never been applied. Re-run with -Download, or delete the file and re-run."
    exit 2
}
OK "sha256 matches ($($ExpectedSha.Substring(0,12))...)"

# ---------------------------------------------------------------- 4. extract, and prove the archive reads
Step "extracting"
$tmp = Join-Path "$env:USERPROFILE\Downloads" 'hr56'
if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
try {
    Expand-Archive -LiteralPath $zip -DestinationPath $tmp -Force
} catch {
    Bad "the archive could not be read: $($_.Exception.Message)"
    Write-Host "  'End of Central Directory record could not be found' means the file is SHORT -- the"
    Write-Host "  directory lives at the end of a zip, so a cut download loses it first. Re-download."
    exit 3
}
$apply = Join-Path $tmp 'HR-ZeroDay\Apply-Bundle.ps1'
if (-not (Test-Path -LiteralPath $apply)) {
    $apply = Join-Path $tmp 'Apply-Bundle.ps1'      # the bundle ships it at the root too
}
if (-not (Test-Path -LiteralPath $apply)) {
    Bad "the archive read cleanly but carries no Apply-Bundle.ps1 -- that is a BUILD fault, tell the agent"
    exit 4
}
OK "extracted; bootstrap found at $apply"

# ---------------------------------------------------------------- 5. apply
Step "applying to $WorkingCopy"
& $apply -BundlePath $zip -WorkingCopy $WorkingCopy -Reinstall -NoGit
if ($LASTEXITCODE -ne 0) {
    Bad "Apply-Bundle returned $LASTEXITCODE -- it applied but the tree does not match HEAD"
    Write-Host "  The block above says which files differ. Send it; do not re-run blindly."
    exit $LASTEXITCODE
}
OK "applied"

# ---------------------------------------------------------------- 6. prove WHICH code is on disk
Step "which build is on disk (this is the check that would have caught last round)"
$dump = Join-Path $WorkingCopy 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
if (Test-Path -LiteralPath $dump) {
    $m = Select-String -LiteralPath $dump -Pattern 'BuildVersion\s*=\s*"([0-9.]+)"'
    if ($m) { OK "the code on disk calls itself $($m.Matches[0].Groups[1].Value)" }
    else    { Warn "could not read BuildVersion -- the dump may have moved" }
}
$plate = Select-String -LiteralPath (Join-Path $WorkingCopy 'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs') `
                       -Pattern 'InboxRules.ReadingLine' -SimpleMatch
if ($plate) { OK "the desk plate now calls InboxRules.ReadingLine (BUG-197 fix is on disk)" }
else        { Warn "the plate fix is NOT on disk -- the copy did not land; tell the agent" }

if ($SkipTests) { Step "done (tests skipped)"; exit 0 }

# ---------------------------------------------------------------- 7. build and run
Step "building the gate suite"
Push-Location $WorkingCopy
try {
    & dotnet build -c Release tools\CoreTests\CoreTests.csproj
    if ($LASTEXITCODE -ne 0) { Bad "build failed -- paste the first error CS line"; Pop-Location; exit 5 }

    Step "running the gate suite"
    & dotnet run -c Release --project tools\CoreTests
    $code = $LASTEXITCODE
} finally { Pop-Location }

Step "verdict"
if ($code -eq 0) {
    OK "ALL TESTS PASSED"
    Write-Host "`n  Now the two things only you can answer:" -ForegroundColor Cyan
    Write-Host "   1. press I -- does the desk plate read INBOX 2/2 (not 0/2)?"
    Write-Host "   2. on the open email, do FROM / ADDR / SUBJ / the body look like FOUR different inks,"
    Write-Host "      or one? One word is enough."
} else {
    Bad "the suite failed (exit $code) -- paste the FAIL lines, they name what they measured"
}
exit $code
