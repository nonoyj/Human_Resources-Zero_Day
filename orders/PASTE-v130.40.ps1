# ---- HR//0D v130.40: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# THIS ROUND: THE GAME BECOMES CLICKABLE.
#   BUG-152  "I can't hover or tap anything in the screen." The pointer's screen->canvas conversion began
#            `var cam = Camera.main; if (cam == null) { x = y = -1; return; }`. Camera.main means "the enabled
#            camera TAGGED MainCamera", and this project built its camera and never set the tag -- so every
#            pointer position became -1 and every hover and click was dropped, while the room still drew
#            perfectly because the camera COMPONENT was real. Fixed: the camera is tagged and carries an
#            AudioListener, and the conversion no longer touches a camera at all (it is a proportion, and
#            HotspotHitTest already computes it).
#   BUG-153  The CS0618 warnings you pasted were a real bug. Unity 6 REMOVED TextureImporter.spritesheet and
#            keeps it only so old code compiles -- writing it does nothing. Slices now go through
#            ISpriteEditorDataProvider (new Editor/SpriteSlicer.cs) and report how many really landed.
#   BUG-154  The console spam. A LogError inside a 12 fps paint. New HrLog: loud once, silent after.
#   Nothing else changes: same gates, same merge, same clean-up, same log.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.40'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.40 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.40 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.40.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.40.ps1 -- it is not the v130.40 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.40.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.40.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
