# ---- HR//0D v130.48: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THE PAGES OPEN. THE BUTTONS INSIDE THEM DID NOT. YOU DIAGNOSED IT AND YOU WERE RIGHT.
#
#   BUG-175  Your own state dump proved it in two adjacent lines:
#                asked for       letter x2   help x2
#                HelpVisible     False   page 0
#            Both pages opened TWICE and were shut by the same press. Not refused -- flinched.
#
#            THE CAUSE WAS ONE `return`. In GameInputRouter.Update() every keyboard branch ends with a bare
#            `return;`, and the whole mouse-press block sat BELOW them, under `if (kb != null)`. So these
#            guards --
#                if (game.HelpVisible) { ... return; }
#                if (game.LetterOpen)  { ... return; }
#            -- returned on EVERY FRAME while a page was up, BEFORE the mouse was ever read. The pad that
#            OPENS a page lives above those guards, so it worked. Nothing INSIDE the page ever got a press.
#            The only input that still arrived was the keyboard, which is why the page looked like it
#            opened and instantly closed.
#
#            THE FIX IS A MOVE, NOT A FEATURE: the pointer block now sits ABOVE the key guards, so a
#            full-screen surface owns the pointer and the keys on the same frame. Third time in this
#            project that ordering was the bug (BUG-096, BUG-100, now 175).
#
#            A new gate (PagePadTests) reads Update() with the comments stripped and REFUSES to pass if the
#            pointer sits below the guard. Negative control: moving the block back prints
#            "BUG-175 IS BACK ... the pointer is read AFTER the page's key guard".
#
#   BUG-176  The state dump printed "version 130.45" on a v130.48 build -- a hardcoded string in the
#            diagnostic that three rounds of evidence were read through. One BuildVersion constant now,
#            and a gate refuses a second literal.
#
# ALSO: docs/94-pacing-plan.md (your twelve pacing ideas integrated into one mechanic, plus three new ones)
#       docs/21-agent-handover.md (rewritten so any other AI can pick the work up)
#       the workspace is cleaned of build output, scratch probes and the previous bundle.
#
# AFTER IT APPLIES, THE FOUR PRESSES THAT CLOSE SIX ROUNDS:
#   1. L, then CLOSE FILE          2. L, then NEXT, then CLOSE FILE
#   3. H, then NEXT, then CLOSE    4. L, then any flag tab (MON PRE TEM REF SIG)
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.48'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.48 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.48 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.48.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.48.ps1 -- it is not the v130.48 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.48.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.48.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
