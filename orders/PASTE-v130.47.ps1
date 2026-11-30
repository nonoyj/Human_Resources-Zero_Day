# ---- HR//0D v130.47: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THE CORNER PLATES WERE NEVER MIS-AIMED. IT WAS THE CLOCK.
#
#   BUG-173  "Letter and Help tab buttons still does not work." -- fifth report.
#            Five rounds looked for a geometry bug and the geometry was always correct. This round I measured
#            it first: the LETTER rect (canvas 6,26 74x16) is drawn exactly where the rules put it (screen
#            y 83; your screenshot measures 83), every desk object converts to your window and back to
#            itself, and the rules answer at the plate's centre.
#
#            The fault was that a press released between 0.30 s and 0.45 s did NOTHING AT ALL:
#                released < 0.30 s   a tap   -> commits
#                held    >= 0.45 s   a hold  -> the plate arms, commits nothing
#                released 0.30..0.45 NOTHING -> 150 ms in which the game ignores you
#            and the plates you reported are the two SHORTEST on the screen (LETTER 74x16, HELP 46x12)
#            while the pads that always worked are 74x24 and 74x20. A short plate is one you steady your
#            hand before clicking, and steadying your hand is how you land in the gap.
#
#            And the gate DEMANDED the gap: HoldNeverCommits opened with
#            `True(TapSeconds < LongPressSeconds)`. It could never find what it was asserting.
#
#            Fixed: the tap window now equals the hold threshold; a press may slide 6 canvas px and still be
#            the same press (a drag is still a drag); and three returns that were eating the release -- one
#            of them the press on the page's own CLOSE FILE -- no longer do.
#
#   BUG-174  Your rule change is in: THREE HIRES PER DAY, not per run. The tube prints today's budget and
#            resets it when the day closes, and "NEXT HIRE ENDS IT" is now "3 HIRES MAX PER DAY".
#            One thing worth knowing, measured not assumed: no day contains three synthetics (plans are
#            1,1,2,2,2), so the budget cannot be spent as things stand. Content decision, section 9 of the
#            ledger, four options, D recommended.
#
# AFTER IT APPLIES, THREE QUESTIONS:
#   1. Press L -- does the letter open? Press X, then H -- does the help page open?
#   2. Click the LETTER and HELP plates with the mouse -- do they respond?
#   3. If still dead: press each a few times, then HR//0D > Write Runtime State File (while playing).
#      The dump prints "asked for letter xN" / "asked for help xN". A number that MOVED is a different bug.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.47'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.47 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.47 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.47.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.47.ps1 -- it is not the v130.47 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.47.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.47.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
