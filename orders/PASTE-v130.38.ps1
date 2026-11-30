# ---- HR//0D v130.38: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# THIS ROUND: TWO THINGS IN YOUR LAST LOG WERE MINE, NOT UNITY'S.
#   BUG-148  The launcher passes -logFile unity-import.log, so Unity writes THAT file and Editor.log stops
#            changing. The watcher read Editor.log anyway: "the log is 545,044 KB" six times, unchanged, then
#            it found the PREVIOUS session's Content root path and printed it as this run's answer. Both
#            halves now read the file the launch actually writes.
#   BUG-149  It launched an editor you already had open. It now checks for a Content root path naming THIS
#            project first and prints "ALREADY OPEN -- this run opened nothing" instead of starting another.
#            Proven both ways against a fake log: this project -> ALREADY OPEN, another project -> no claim.
#   BUG-150  The Hub project list is in the WINDOWS REGISTRY, not in %APPDATA%\UnityHub. v130.37 listed
#            fourteen JSON files there and none was a list. The script now reads the registry, prints every
#            project path it sees, and says whether this project is among them. It never writes the registry.
# Nothing else changes: same gates, same merge, same clean-up, same log.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.38.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.38'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.38 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.38 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.38.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.38.ps1 -- it is not the v130.38 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.38.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.38.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
