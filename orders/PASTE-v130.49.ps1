# ---- HR//0D v130.49: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THIS ROUND CHANGED NO GAMEPLAY. It is paper and guard rails, and it is about the four features you
# asked for that had been lost.
#
#   BUG-177  "I have noticed some missing features that I asked for to do but seems to be unrecorded."
#
#            You named four, and all four had been asked for in earlier rounds:
#                the day's emails       judge AI from human, what to click, what to approve
#                the walk with floors   including a DATABASE ROOM; floors show how far the AIs got
#                the fork between       continue interviewing, or step out and investigate
#                attacks as PUZZLES     hinted, solvable, cybersecurity
#
#            None of them was in the handover, because the handover was written from the CODE and the code
#            does not contain those four things. They lived in docs/86, dated 2026-11-27, whose last line
#            sends you to a plan that then went quiet. That is how a request is forgotten with paperwork.
#
#            THE FIX IS docs/95-THE-ASKED-FOR-LIST.md: 31 rows, A01..A31, your words quoted, a state from a
#            fixed six-word set, and an evidence path in every row (a file, a gate, or the word "unproven").
#            tools/check_asks.py fails the build if the file is deleted, a row is removed, a row loses its
#            state, or a row stops naming its evidence. The four you named may not read DONE.
#
#            What the rows actually say, unsoftened: the 15 email templates are written and validated and
#            NOTHING READS THEM; the walk REPORTS traces and does not let you investigate; there is no
#            database room and no floor that reads the AIs' progress; the day has no fork; the six attacks
#            are pick-one-of-three cards, which is a guess, not a puzzle.
#
#            The build order is at the bottom of docs/95 and is NOT the order you listed them in: emails,
#            then the walk and its floors, then the puzzles, then the fork.
#
#   ALSO RECORDED, all still open: the lighting is too dark on the GAME room (A11), the art consistency
#   pass (A12), the animations beyond the intro (A13), the HUD against That's Not My Neighbor (A15), one
#   text scale instead of two unnamed ones (A16).
#
#   AND: "the buttons in the letter and help tabs now works properly" is now the evidence that BUG-175 is
#   closed. Six rounds, one return.
#
# NOTHING IN THIS ROUND NEEDS YOUR HANDS IN THE GAME. What I need back is: which of the four to build
# first, one screenshot of the desk as it looks now, and anything wrong in docs/95.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.49'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.49 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.49 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.49.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.49.ps1 -- it is not the v130.49 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.49.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.49.log, then answer: WHICH OF THE FOUR FIRST, and one screenshot of the desk as it looks now.' -ForegroundColor Cyan
