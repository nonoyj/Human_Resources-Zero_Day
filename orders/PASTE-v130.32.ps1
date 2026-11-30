# ---- HR//0D v130.32: extract, apply, push, MERGE, capture the gate log ----------------------------
# THIS ROUND: THE PAGE OWNS THE SCREEN, AND IT IS A SHEET. Six faults from your three screenshots, one batch:
#   BUG-127  APPROVE / REJECT / CONTAIN were still painted on the letter (your words: "still visible in the
#            Letter tab"), and the page printed its own buttons as 2x text one row above the real pads
#            ("unclickable text prev and next while also having an actual button"). A page now owns the screen:
#            its objects are its own controls, and it prints no copy of them.
#   BUG-128  the 1 2 3 4 5 tabs stood on the prose ("EAR [NAME].") and never said what they flag. They are a
#            gutter of 24x20 named tabs now: MON PRE TEM REF SIG.
#   BUG-129  the letter's words were painted in the MONITOR's ink -- pale blue on cream. Dark ink now.
#   BUG-130  A was APPROVE as well as PREV on the letter, so turning back a sheet stamped the applicant. The
#            page answers its own keys and swallows its own presses now.
#   BUG-131  the sheet was painted full-frame, so the desk around it was gone. It is a 456 x 246 sheet again.
# orders/10-interface-standard.md is revised to match: the band is 26 px, no target under 20 px, a page prints
# no copy of its controls, and a page is painted at its own sheet's size.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.32.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.32'
$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] cannot find your home folder' -ForegroundColor Red; return }
$zip  = Join-Path (Join-Path $base 'Downloads') ("HR-ZeroDay-bundle-v$ver.zip")
$repo = Join-Path $base 'HR-ZeroDay'

function Die ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; return }

if (-not (Test-Path -LiteralPath $zip)) {
    Die ("the v$ver bundle is not in Downloads.`n         expected: $zip`n         Download it from the Drive folder HR-ZeroDay, then paste this block again.")
    return
}
$len = (Get-Item -LiteralPath $zip).Length
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
Write-Host ("  bundle: {0:N0} bytes" -f $len) -ForegroundColor Cyan
Write-Host ("  sha256: " + $got) -ForegroundColor Cyan
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.32 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.32 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.32.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.32.ps1 -- it is not the v130.32 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.32.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.32.log')) -ForegroundColor Yellow
