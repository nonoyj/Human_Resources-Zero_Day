# ---- HR//0D v130.25: extract, apply, push, capture the gate log -----------------------------------
# This round fixes the top-left column (two readings, nothing cutting the LETTER plate), makes hover and hold
# visible on every control, and puts the ALERTS panel on the screen for the first time.
# (v130.25: BUG-104 the column had three lines in two rows and still drew a retired chip behind them;
#  BUG-105 every pad fired on button DOWN, so a press made to LOOK at a pad already stamped the applicant --
#  hover/long-press/tap are three gestures now and only the tap commits;
#  BUG-106 the ALERTS panel's model had no painter and no caller at all, so pressing ALERTS greyed the desk to
#  one button -- the "it greys out all the choices" report.)
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.25.ps1 in a window that
# stays open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The OTHER copy, the one inside the zip, is the same file.
# The zip is NOT byte-reproducible (the build stamps times into it), so the delivery message quotes its SIZE and
# the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have. Same size, same
# commit, same game. A different size is a different build -- download again.
$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.25'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.25 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.25 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.25.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.25.ps1 -- it is not the v130.25 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.25.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.25.log')) -ForegroundColor Yellow
