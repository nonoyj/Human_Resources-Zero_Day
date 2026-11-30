# ---- HR//0D v130.41: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# YOUR TWO REPORTS THIS ROUND. BOTH WERE MINE.
#
#   "FAIL 361 of 370 sprite metas do not pin textureCompression: 0"
#       `textureCompression: 0` at the top of a .meta is the DEFAULT, not the setting: Unity 6 obeys the
#       per-platform platformSettings list, and a meta without one is block-compressed. The light is an
#       exact-rgb lookup, so compressed dither means unlightable surfaces. All 370 metas now pin it, and my
#       --check no longer skips 87 files and calls that PASS.
#
#   "All compiler errors have to be fixed before you can enter playmode!"  (25 errors)
#       v130.40 put `using UnityEditor.U2D.Sprites;` in the Editor assembly, which is a hard package dependency
#       on YOUR editor. SpriteSlicer now reaches the package by reflection: no using, no asmdef reference, and
#       if the types are absent it logs one line instead of stopping your build.
#
# NEW THIS ROUND, AND THE PART THAT MATTERS TO YOU
#   Two new gate sections: ASMDEFS (no gate had ever read an .asmdef -- the file that decides whether Unity
#   can compile at all) and asset metas (117 source files had no .meta, so a fresh clone invented new GUIDs).
#   And two new files the editor writes for you:
#       Library/HRZeroDay-diagnostics.txt    HR//0D > Write Diagnostics File    (every console error line)
#       Library/HRZeroDay-runtime.txt        HR//0D > Open Runtime Log          (cameras, tags, mouse)
#   If Play is still blocked, send me the FIRST one instead of a screenshot.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.41'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.41 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.41 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.41.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.41.ps1 -- it is not the v130.41 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.41.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.41.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
