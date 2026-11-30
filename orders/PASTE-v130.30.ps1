# ---- HR//0D v130.30: extract, apply, push, MERGE, capture the gate log ----------------------------
# This round is the FULL CODE CHECK the player asked for -- problems, contradictions, and misalignment with
# what the game is supposed to be. Four faults, all fixed and all gated:
#   BUG-116  the help page printed "A PREV  D NEXT" and only the A/D KEYS reached its second page. It now
#            carries PREV / NEXT pads in the letter's own rects, dead at each end, answered by the HUD.
#   BUG-117  MonitorScreenView.monitorLayer was built and never read. Deleted.
#   BUG-118  eleven painted HudModel fields were missing from the repaint signature, LetterPageIndex among
#            them (v130.30's own NEXT pad would have turned a page nothing repainted). Eight added, two
#            deleted (no reader), and a reflection gate now fails on any painted field the signature lacks.
#   BUG-119  two docs said the letter was "not yet wired to input". It has been since v130.5. Corrected.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.30.ps1 in a window that
# stays open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.30'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.30 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.30 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.30.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.30.ps1 -- it is not the v130.30 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.30.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.30.log')) -ForegroundColor Yellow
