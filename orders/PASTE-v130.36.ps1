# ---- HR//0D v130.36: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# THIS ROUND: THE GATE THAT DIED, YOUR DISK, AND YOUR UNITY PROJECT.
#   BUG-136  the art gate printed a Python TRACEBACK and then STOPPED -- no font, audio or intro gate after it.
#            Two faults: the gate read a tool's crash as the tool's answer, and make_menu_composite.py built its
#            lamp mask at IMPORT time, so it died before its own Pillow guard could print the SKIP v130.32 added.
#            Every python call in the gate now goes through one helper that prints the tool's lines and turns a
#            traceback into a counted SKIP; the mask is lazy; the intro check no longer needs Pillow at all.
#   CLEAN-UP you asked for: scripts\Clean-OldFiles.ps1, whitelisted, -WhatIf first, prints bytes freed.
#   UNITY    you deleted it from the Hub list: scripts\Reopen-UnityProject.ps1 puts it back and opens it.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.36.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.36'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.36 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.36 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.36.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.36.ps1 -- it is not the v130.36 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.36.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.36.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
