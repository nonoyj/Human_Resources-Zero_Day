# ---- HR//0D v130.23: extract, apply, push, capture the gate log -----------------------------------
# This round fixes the alarm card: readable text, all three rows answer the mouse, NEW RUN only at the
# end of a run, and your name stays inside its box.
# (v130.23 fixes BUG-102: the night's card printed every answer row twice -- one small white copy under one
#  large black copy, centred 45/47/42 px apart -- and answering the night also opened the day summary, so the
#  next press advanced the day. One painter now draws the whole card; an answered night is a receipt the player
#  reads before the day moves.)
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.23.ps1 in a window that
# stays open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This loose copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt, and a hash in the repo goes stale on the next commit. The OTHER copy, the one
# inside the zip (HR-ZeroDay\orders\PASTE-v130.23.ps1), is stamped by the build; it is never re-hashed after.
# The delivery message quotes the sha256, and this block PRINTS the one it measured so the two can be compared.
$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.23'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.23 bundle is about 19.1 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.23 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.23.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.23.ps1 -- it is not the v130.23 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.23.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.23.log')) -ForegroundColor Yellow
