<#
    v130.34 -- ONE PASTE. Download the bundle first, then paste this whole block into PowerShell.

    It downloads nothing and guesses nothing: it finds the bundle in Downloads, checks it is really the v130.34
    one (by looking inside it, not at its name), extracts the handover script, and runs it. The handover does the
    apply, the push, the merge and every gate, then the clean-up and the Unity re-setup, all into one log.

    If the bundle is not in Downloads, the first line tells you the exact path it looked at.
#>

$ErrorActionPreference = 'Stop'

$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] cannot find your home folder ($env:USERPROFILE / $env:HOME empty)' -ForegroundColor Red; return }

$zip = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.34.zip'
if (-not (Test-Path -LiteralPath $zip)) {
    Write-Host ''
    Write-Host "  [FAIL] I looked for: $zip" -ForegroundColor Red
    Write-Host '         and it is not there. Download the v130.34 bundle into Downloads first,' -ForegroundColor Yellow
    Write-Host '         then paste this block again. (If it saved as HR-ZeroDay-bundle-v130.34 (1).zip,' -ForegroundColor Yellow
    Write-Host '         rename it to exactly HR-ZeroDay-bundle-v130.34.zip.)' -ForegroundColor Yellow
    return
}

$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) {
    Write-Host ''
    Write-Host "  [FAIL] that zip is only $([math]::Round($size/1MB,1)) MB -- a full bundle is about 20 MB." -ForegroundColor Red
    Write-Host '         It is a partial download. Delete it, download again, paste this block again.' -ForegroundColor Yellow
    return
}
$sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host ''
Write-Host "  found  $zip" -ForegroundColor Green
Write-Host "  size   $size bytes" -ForegroundColor Green
Write-Host "  sha256 $sha" -ForegroundColor Green
Write-Host '  (the delivery message quotes the same sha256 -- if they differ, the download is corrupt)' -ForegroundColor DarkGray

# the handover script rides inside the bundle; take it out to a temp folder and run it there.
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.34'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entry = $z.Entries | Where-Object { $_.FullName -eq 'HR-ZeroDay/orders/RUN-v130.34.ps1' } | Select-Object -First 1
    if (-not $entry) {
        Write-Host '  [FAIL] this zip has no HR-ZeroDay/orders/RUN-v130.34.ps1 inside it.' -ForegroundColor Red
        Write-Host '         It is an older bundle with the new name. Delete it and download v130.34 again.' -ForegroundColor Yellow
        return
    }
    $out = Join-Path $stage 'RUN-v130.34.ps1'
    [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $out, $true)
} finally { $z.Dispose() }

Write-Host '  handing over to RUN-v130.34.ps1 (it opens its own window and keeps it open)' -ForegroundColor Cyan
Write-Host ''
& $out
