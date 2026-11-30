# ---- HR//0D v130.31: extract, apply, push, MERGE, capture the gate log ----------------------------
# This round is the HELP PAGE THAT COULD NOT BE TAPPED, and the interface standard the player asked for in
# the same message. Six faults, all fixed and all gated:
#   BUG-120  the help page's CLOSE PAGE / PREV / NEXT were drawn by the rules, asserted by three gates, and
#            PAINTED BY NOBODY -- the painter returned as soon as it had painted the page. Every page is now
#            composed through one function (content first, its controls last), and a pixel gate proves it.
#   BUG-121  ALERTS printed 30 px of type inside a 32 px plaque. Every label is now measured against its plate.
#   BUG-122  both pages printed "X DESK   A PREV  D NEXT" above pads a thumb can press. They name the pads now.
#   BUG-123  the 1-5 tabs never said what they flag, and printed 4 px on top of the prose. The prompt row names
#            the flag under your finger, and the spine is clear of the type.
#   BUG-124  the top-left corner was tried for the way out and the render put it through the letterhead. The
#            exit is the left-most control on the one control row, on every page.
#   BUG-126  a dead control's words were a 2.10 contrast ratio -- the only unreadable pair in the game. 4.48 now.
#            A new gate measures all 95 printed pairs; the worst is 3.13.
# orders/10-interface-standard.md is the rule: one control row, one exit, labels that fit, the contrast floor.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.31.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.31'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.31 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.31 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.31.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.31.ps1 -- it is not the v130.31 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.31.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.31.log')) -ForegroundColor Yellow
