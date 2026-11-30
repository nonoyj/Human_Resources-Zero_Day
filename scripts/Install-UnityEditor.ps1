<#
.SYNOPSIS
    Install the exact Unity editor this project is pinned to (6000.3.29f1), or prove it is already there.

.DESCRIPTION
    His screenshot was the Hub's "New project" page: he was one click from CREATING a new project with the
    right editor (6000.3.29f1, Universal 2D) -- which is not what he needs, because the project already
    exists in the repo. What his machine is missing is the editor being REGISTERED on the right folder.

    The one thing that genuinely blocks opening a project is a missing editor version. This script answers
    that in one of two ways, both from the repo, with no manual download:

      * already installed  -> it prints the exact Unity.exe path and exits 0
      * not installed      -> it installs that one version through the Hub CLI, with the modules this
                              project needs (Android is NOT needed to press Play)

    It never installs "the latest". A project opened by a different editor version rewrites
    ProjectSettings\ProjectVersion.txt and silently upgrades/downgrades everything in it.

.PARAMETER Version
    Defaults to the version the project asks for, read from unity\ProjectSettings\ProjectVersion.txt.

.PARAMETER Verify
    Report only; install nothing.

.EXAMPLE
    .\scripts\Install-UnityEditor.ps1 -Verify
    .\scripts\Install-UnityEditor.ps1
#>
[CmdletBinding()]
param(
    [string]$Version = '',
    [switch]$Verify,
    [switch]$Android
)

$ErrorActionPreference = 'Continue'
function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Warn ($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }
function Bad  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }

$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Bad 'cannot locate your home folder'; exit 1 }
$repo = Join-Path $base 'HR-ZeroDay'
$verFile = Join-Path $repo 'unity\ProjectSettings\ProjectVersion.txt'

Write-Host ''
Write-Host '  HR//0D -- THE UNITY EDITOR' -ForegroundColor Cyan

if (-not $Version) {
    if (Test-Path -LiteralPath $verFile) {
        $m = Select-String -Path $verFile -Pattern '^\s*m_EditorVersion:\s*(\S+)' | Select-Object -First 1
        if ($m) { $Version = $m.Matches[0].Groups[1].Value }
    }
    if (-not $Version) {
        Bad "no $verFile -- apply the bundle first, or pass -Version 6000.3.29f1"
        exit 1
    }
}
Ok "the project asks for Unity $Version"

Step 'is that editor installed?'
$roots = @()
$second = if ($env:APPDATA) { Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json' } else { $null }
if ($second -and (Test-Path -LiteralPath $second)) {
    try { $roots += (Get-Content -LiteralPath $second -Raw | ConvertFrom-Json) } catch { }
}
if ($env:ProgramFiles) { $roots += (Join-Path $env:ProgramFiles 'Unity\Hub\Editor') }
if ($env:ProgramFiles) { $roots += 'C:\Program Files\Unity\Hub\Editor' }
$roots = $roots | Where-Object { $_ } | Select-Object -Unique

$exe = $null
$have = @()
foreach ($r in $roots) {
    if (-not (Test-Path -LiteralPath $r)) { continue }
    foreach ($d in (Get-ChildItem -LiteralPath $r -Directory -ErrorAction SilentlyContinue)) {
        $have += $d.Name
        if (-not $exe -and $d.Name -eq $Version) {
            $c = Join-Path $d.FullName 'Editor\Unity.exe'
            if (Test-Path -LiteralPath $c) { $exe = $c }
        }
    }
}
if ($have.Count -gt 0) { Warn ("installed versions: " + (($have | Select-Object -Unique) -join ', ')) }
if ($exe) {
    Ok "Unity $Version is installed: $exe"
    Write-Host ''
    Write-Host '  Nothing to install. Now set the project up and open it:' -ForegroundColor Cyan
    Write-Host '    cd $repo' -ForegroundColor White
    Write-Host '    .\scripts\Setup-UnityProject.ps1' -ForegroundColor White
    exit 0
}
Bad "Unity $Version is NOT installed"
if ($Verify) { Write-Host '  (verify only -- nothing installed)' -ForegroundColor Yellow; exit 1 }

Step 'installing it through the Hub CLI'
$hub = @(
    (if ($env:ProgramFiles) { Join-Path $env:ProgramFiles 'Unity Hub\Unity Hub.exe' }),
    (if (${env:ProgramFiles(x86)}) { Join-Path ${env:ProgramFiles(x86)} 'Unity Hub\Unity Hub.exe' }),
    (if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Programs\Unity Hub\Unity Hub.exe' })
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1

if (-not $hub) {
    Bad 'the Unity Hub itself is not installed'
    Write-Host '       Install the Hub first (unity.com/download), sign in, then run this script again.' -ForegroundColor DarkGray
    Write-Host '       Do not create a new project -- the project already exists in the repo.' -ForegroundColor DarkGray
    exit 1
}
Ok "Hub: $hub"

$modules = @()
if ($Android) { $modules = @('-m', 'android') }
# --headless: the Hub finishes the download without taking over the desktop. --childModules pulls the
# sub-items (SDK/NDK/OpenJDK) so the install is not half-done.
$cliArgs = @('--', '--headless', 'install', '--version', $Version) + $modules + @('--childModules')
Write-Host ("       " + $hub + ' ' + ($cliArgs -join ' ')) -ForegroundColor DarkGray
try {
    $p = Start-Process -FilePath $hub -ArgumentList $cliArgs -PassThru -Wait
    if ($p.ExitCode -eq 0) { Ok 'the Hub reports the install finished' }
    else { Warn "the Hub exited with $($p.ExitCode) -- check Hub > Installs for the progress" }
} catch {
    Bad "could not start the Hub CLI: $($_.Exception.Message)"
    Write-Host '       Manual route, same version: Hub > Installs > Install Editor > Archive > 6000.3.29f1' -ForegroundColor DarkGray
    exit 1
}

Step 'checking again'
$exe2 = $null
foreach ($r in $roots) {
    if (-not (Test-Path -LiteralPath $r)) { continue }
    $c = Join-Path $r "$Version\Editor\Unity.exe"
    if (Test-Path -LiteralPath $c) { $exe2 = $c; break }
}
if ($exe2) {
    Ok "installed: $exe2"
    Write-Host ''
    Write-Host '  Next, in one line:' -ForegroundColor Cyan
    Write-Host '    .\scripts\Setup-UnityProject.ps1' -ForegroundColor White
} else {
    Warn 'not found yet -- the Hub may still be downloading (about 3 GB). Run this script again after it finishes.'
    exit 1
}
exit 0
