# ---- HR//0D v130.15: THE PASTE. Extract, apply, push, and capture the gate log -------------------
# Paste this whole block into a NEW PowerShell window. It opens its own window that stays open,
# so the log cannot be lost when it finishes. Nothing here needs editing.
$ErrorActionPreference = 'Stop'
$ver = '130.15'
$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] cannot find your home folder' -ForegroundColor Red; return }
$zip  = Join-Path (Join-Path $base 'Downloads') ("HR-ZeroDay-bundle-v$ver.zip")
$repo = Join-Path $base 'HR-ZeroDay'

if (-not (Test-Path -LiteralPath $zip)) {
    Write-Host ''
    Write-Host "  The v$ver bundle is not in Downloads." -ForegroundColor Yellow
    Write-Host "  Download it from the Drive folder HR-ZeroDay, then paste this block again." -ForegroundColor Yellow
    Write-Host "  Expected: $zip" -ForegroundColor Cyan
    return
}
$size = (Get-Item -LiteralPath $zip).Length
Write-Host ("  bundle: {0:N0} bytes" -f $size) -ForegroundColor Cyan
Write-Host ("  sha256: " + (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash) -ForegroundColor Cyan

$stage = Join-Path ([IO.Path]::GetTempPath()) ("hrd-v$ver")
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force

$run = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.15.ps1'
if (-not (Test-Path -LiteralPath $run)) {
    Write-Host '  [FAIL] the zip has no HR-ZeroDay\orders\RUN-v130.15.ps1 -- it is not the v130.15 bundle.' -ForegroundColor Red
    return
}
Write-Host '  handing over to RUN-v130.15.ps1 in a window that stays open ...' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $run + '"'))
Write-Host ''
Write-Host '  A new window is running the round. Read the log there when it stops.' -ForegroundColor Green
Write-Host ("  It will be saved as " + (Join-Path $repo 'gate-v130.15.log')) -ForegroundColor Yellow
