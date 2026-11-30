# ---- HR//0D v130.39: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# THIS ROUND: THE BLACK GAME VIEW IS AN IMPORT SETTING, NOT MISSING ART.
#   BUG-151  The PNG was there and byte-identical. unity_sprites.json calls the applicant strips Multiple
#            with four 192x216 rects and the game loads them with Resources.LoadAll<Sprite>; every .meta in
#            the repo (28, both copies) said spriteMode: 1 with no slices, so Unity imported each strip as
#            ONE 768x216 sprite and LoadAll returned nothing. HR//0D > Fix Applicant Frames -- the menu the
#            error tells you to run -- FORCED Single back on every strip, so the repair re-broke it.
#            Fixed: the meta writer emits Multiple with the manifest's own rects, all 28 metas rewritten,
#            the editor menu sets the slices, and the stubs gained SpriteMetaData + spritesheet.
#            Proven by a new standing test over both copies: PASS 14 strips; deliberately breaking one
#            gives FAIL 1 of 28.
#   Nothing else changes: same gates, same merge, same clean-up, same log.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.39.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.39'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.39 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.39 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.39.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.39.ps1 -- it is not the v130.39 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.39.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.39.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
