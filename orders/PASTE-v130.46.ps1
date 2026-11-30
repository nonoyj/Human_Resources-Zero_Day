# ---- HR//0D v130.46: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THE APPLICANT FIX IS ONE WORD, AND IT IS THE ROUND.
#
#   BUG-171  "Applicant does not shuffle on every approve and reject unless its a new day."
#            `Current` returned `PersonAt(Day)`. Day is 1-based, CurrentIndex is 0-based, so on day 1 the
#            chair held today[1] -- the second person -- and the first applicant of the day was never seen.
#            Every stamp advanced CurrentIndex and NOTHING read it: all four interviews were one face. On
#            day 5 the roster has five people, so today[4] exists and the day appeared to work, which is
#            why it looked like "only changes with the day" instead of "off by one".
#            Now `PersonAt(CurrentIndex)`, and a gate drives the real reader through a full day x 25 seeds.
#
#   BUG-170  THE WHITE MONITOR IS MINE. v130.46 fixed "monitor off" and made "monitor white". My heal
#            rebuilt the tube's texture, then called Repaint, which bails when _glyphs is null -- and
#            _glyphs is built only by Initialise, which only Build Desk Scene calls. An unwritten Texture2D
#            is WHITE in Unity. That pale rectangle in your screenshot is a texture nobody painted.
#            Fixed in the order the tube needs: sprite -> glyphs -> paint. _bg is serialized now too (it was
#            another plain field, so a loaded scene had a transparent tube).
#
#   BUG-172  My own state dump printed three confident wrong answers. It looked for the glass under the
#            wrong parent, asked the object rules with no run behind them, and "measured" the hotspots in
#            canvas px against a world-unit function. All three corrected -- and the hotspot question is
#            measured from the DRAWN rect now, which is the only thing the player can aim at.
#
# AFTER IT APPLIES, TWO QUESTIONS:
#   1. Is the monitor showing the CRT card again?
#   2. Does the applicant change when you press CONTINUE?
#
# AND FOR THE LETTER / HELP: press LETTER once, then HR//0D > Write Runtime State File (while playing).
# The dump now prints how many times each page was ASKED for, whether it is up, and -- when the letter
# refused -- which of its six guards stopped it. "Never arrived" and "arrived and was refused" look
# identical on screen and are completely different bugs.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.46'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.46 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.46 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.46.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.46.ps1 -- it is not the v130.46 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.46.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.46.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
