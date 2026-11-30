# ---- HR//0D v130.44: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
# YOU PASTED THE ERROR TEXT. It ended a two-round guess in ten seconds:
#
#     Assets\Scripts\Editor\Diagnostics.cs(44,19): error CS0103: 'CompilationPipeline' does not exist
#
#   BUG-161  That file was last round's answer to "I cannot see your errors". It never compiled -- your menu
#            screenshot shows all three new items missing -- so it could not report its own failure.
#            (a) CompilationPipeline is in UnityEditor.Compilation, not UnityEditor.
#            (b) The file was wrapped in `#if UNITY_EDITOR`, which THIS GATE NEVER DEFINED: it compiled an
#                empty file and said "0 Error(s)" for a whole round. Your editor compiled the real body.
#            Fixed mechanically: the gate now defines UNITY_EDITOR, a SECOND pass compiles the player target
#            (no UNITY_EDITOR, no Editor/), and no file may hide behind a guard the gate does not define.
#            The player pass had never existed and found code in GameBoot.cs nobody had ever compiled.
#
#   BUG-162  "[HR//0D] art not imported at all" was a check that could never pass: it asked
#            LoadAssetAtPath<TextureImporter>, and an importer is not an asset, so the answer was null over a
#            desk that was visibly drawing. It asks the right question now.
#   BUG-163  SaveScene's bool was never read, so "built the desk scene" printed over a scene that may not exist.
#   BUG-164  Six test files were compiled twice -- your six CS2002 warnings.
#
# WATCH FOR TWO COMPILE SECTIONS IN THE LOG THIS TIME: `CompileCheck` and `CompileCheck PLAYER pass`.
# Both must say 0 Error(s).
#
# THE TWO-VARIANT RULE (BUG-049). This copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the zip is rebuilt. The zip is NOT byte-reproducible either, so the delivery message quotes its SIZE
# and the commit it was built from, and this block PRINTS the sha256 of the bytes you actually have.

$want = ''

$ErrorActionPreference = 'Stop'
$ver  = '130.44'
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
if ($len -lt 19MB) { Die "the zip is only $([int]($len/1MB)) MB -- a full v130.44 bundle is about 20 MB. Delete it and download again."; return }
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.44 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
        return
    }
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.44.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Die 'the zip has no HR-ZeroDay\orders\RUN-v130.44.ps1 -- it is not the v130.44 bundle.'
    return
}
Write-Host '  handing over to RUN-v130.44.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  That is all for this window. Read the log in the window that just opened.' -ForegroundColor Cyan
Write-Host '  Send me <repo>\gate-v130.44.log and two screenshots: the LETTER open, the HELP open.' -ForegroundColor Cyan
