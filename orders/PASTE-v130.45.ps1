# ---- HR//0D v130.45: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# TWO FIXES THIS ROUND. The first one is small and you can check it with your eyes. The second one is a
# MEASURED root cause, and it is the same null behind FOUR of the six things you reported.
#
#   BUG-168  "the lamp in the menu can be clicked anywhere near it, not exactly in it."
#            Your report was literally a measurement. The hit box was the sprite's 56x132 BOX plus 2 px, but
#            lamp.png's ink stops at row 119 and the fixture is a shade, a TWO-PIXEL pole and a base. So the
#            target reached 10 px of empty desk either side and 12 px below its base. It is now the fixture's
#            own three parts, and a gate re-measures them from the PNG every round.
#
#   BUG-169  "the lamp is switching, but no renderer is bound to it ... Run HR//0D > Build Desk Scene"
#            You ran that. It did not help, because the scene was fine. Build Desk Scene binds each view and
#            saves the scene -- and Unity only saves fields that are SERIALIZED. The lamp's renderer, the
#            monitor's glass and texture, and the overlay's panel were all plain private fields, so the scene
#            was saved with null in all four and nothing ever rebound them on Play.
#              -> the lamp fixture did not switch
#              -> the monitor drew as a bezel with no picture (you saw "monitor off")
#              -> APPROVE / REJECT printed nothing (Repaint returns early with no panel)
#              -> an inspected body part printed nothing (the click was never the problem)
#            Fixed with [SerializeField] + a look-up on load, so the scene you already have on disk heals.
#
#   NOT FIXED, AND NOT GUESSED: the pads inside LETTER and HELP. They do not share that cause. This bundle
#   turns that into a fact-collecting job instead of another theory:
#       1. Play, wait 4 s  -> Library/HRZeroDay-state.txt appears by itself
#       2. Press L, then HR//0D > Write Runtime State File (while playing)
#       3. Send both files. They list every pad on the open page with its rect, and every applicant hotspot
#          with whether the pointer's own round trip reaches it.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.45'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.45 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.45 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.45.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.45.ps1 -- it is not the v130.45 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.45.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.45.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
