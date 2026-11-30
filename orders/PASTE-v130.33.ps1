# ---- HR//0D v130.33: extract, apply, push, MERGE, capture the gate log ----------------------------
# THIS ROUND: THE WORD THAT WAS TWO LETTERS WELDED TOGETHER. Your v130.33 log was clean -- every gate passed --
# and the screenshot underneath it still said CLQSE FILE, because every gate asked ABOUT the font and none asked
# what two adjacent letters LOOK like.
#   BUG-135  five painters stepped the pen by the glyph's width (5 px) instead of its step (5 + the 2 px gutter
#            the atlas is drawn with). At 2x the letters touched: CLOSE printed CLQSE, FINDING printed FINDLNG.
#            A font has a cell and a pitch; they are two numbers, and both are named constants now.
#   BUG-134  the letterhead's M was one row from an A -- "MIRA VOSS" read "AIRA VOSS". Fixed, and a gate now
#            refuses any two capitals that differ in under two rows and under three pixels of ink.
#   BUG-132  your log's "(could not run: Traceback ...)" under a green tick: the art gate now has three
#            outcomes -- PASS, FAIL, or a counted SKIP ending in ART PIPELINE OK, PARTIAL. The warning function
#            that line called did not exist, so on a machine without Pillow the art gate would have died.
#   BUG-133  the palette check ran twice. Once now.
# YOUR UNITY QUESTION: do not close it. The import bar is Unity packing sprites, not a failure. If the same text
# sits there for ten minutes, close Unity, delete unity\Library, open again -- that is the rebuild.
# Paste this whole block into a PowerShell window. It hands over to RUN-v130.33.ps1 in a window that stays
# open, so the log cannot be lost. Nothing here needs editing.
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.33'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.33 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.33 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.33.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.33.ps1 -- it is not the v130.33 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.33.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It is saved as " + (Join-Path $repo 'gate-v130.33.log')) -ForegroundColor Yellow
