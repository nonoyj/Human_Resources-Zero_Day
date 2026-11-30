# ---- HR//0D v130.37: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# THIS ROUND: YOUR QUESTION WAS "IT STILL IS LOADING IN THIS PART IS IT STUCK?" -- YES, MY SCRIPT WAS.
#   BUG-143  -TailLog loaded your WHOLE 530 MB Editor.log into memory to show its last 20 lines, and on a
#            file that size it never came back. It now reads the last 512 KB only: 41 ms for 2000 lines out
#            of a 503 MB log, and the whole -TailLog run takes 0.57 s. It answers first, too, before the
#            setup report, and exits without touching the project.
#   BUG-144  Four Hub file names I had guessed at all said "not present" while your Hub listed two projects.
#            It now scans %APPDATA%\UnityHub and %APPDATA%\Unity, prints every .json with its size, and only
#            treats a file as a project list if it really is one.
#   BUG-145  Three false greens found while proving the above: a missing manifest "parsed as JSON", a
#            Content root path for a DIFFERENT folder counted as this project, and a line left over from the
#            PREVIOUS session counted as a load. All three now tell the truth.
#   BUG-146  No dotnet on a box printed a red error and STOPPED the art gate. It is a counted SKIP now.
#   BUG-147  Assets\Scenes\ was "created" on every run although the Build Desk Scene menu makes it itself.
# Nothing else changes: same gates, same merge, same clean-up, same log.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.37.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.37'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.37 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.37 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.37.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.37.ps1 -- it is not the v130.37 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.37.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.37.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
