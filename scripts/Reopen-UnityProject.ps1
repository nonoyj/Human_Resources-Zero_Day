<#
.SYNOPSIS
    Put the Unity project back in the Hub, then open it -- without touching the project itself.

.DESCRIPTION
    v130.34: "I deleted the project in the Unity Hub project list because I can't open it anymore, help me set
    it up again."

    Nothing was lost by removing it from that list. The Hub's project list is a SHORTCUT LIST (one JSON file,
    %APPDATA%\UnityHub\projects-v1.json); the game lives in <repo>\unity and never depended on it. So this
    script does not rebuild anything. It:

      1. checks the project on disk and prints the editor version it wants;
      2. checks that THAT editor version is installed (and tells you the one command if it is not);
      3. backs up the Hub's list before it is touched, and shows whether your project is in it;
      4. reports whether unity\Library exists -- because that decides whether your next open is seconds or
         ten minutes of importing;
      5. opens the project with the right editor, and hands it to the Hub so it re-registers itself there.

    It never edits ProjectSettings, never deletes Library, and makes no claim about what the editor will do
    unless the file it read says so.

.PARAMETER NoLaunch
    Do every check and change nothing. Good for "what state am I in".

.PARAMETER ProjectPath
    Defaults to <repo>\unity.

.EXAMPLE
    .\scripts\Reopen-UnityProject.ps1 -NoLaunch
    .\scripts\Reopen-UnityProject.ps1
#>
[CmdletBinding()]
param(
    [switch]$NoLaunch,
    [string]$ProjectPath = ''
)

$ErrorActionPreference = 'Continue'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Warn ($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }
function Bad  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
# Join-Path THROWS on a null base. %ProgramFiles(x86)% and %APPDATA% are null under pwsh on Linux, and a
# throw here would kill the whole check on a machine where the rest of it would have worked.
function JP ($base2, $leaf) { if ($base2) { Join-Path $base2 $leaf } else { $null } }

$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Bad 'cannot locate your home folder ($env:USERPROFILE / $env:HOME are empty)'; exit 1 }
$repo = Join-Path $base 'HR-ZeroDay'
if (-not $ProjectPath) { $ProjectPath = Join-Path $repo 'unity' }

Write-Host ''
Write-Host '  UNITY PROJECT -- back in the Hub' -ForegroundColor Cyan
if ($NoLaunch) { Write-Host '  CHECK ONLY: nothing will be opened or changed' -ForegroundColor Yellow }

# ---------------------------------------------------------------- 1. the project on disk
Step 'the project on disk'
if (-not (Test-Path -LiteralPath (Join-Path $ProjectPath 'ProjectSettings'))) {
    Bad "no Unity project at $ProjectPath"
    Write-Host '       Expected the repo clone here. Apply the latest bundle first (the handover script),' -ForegroundColor DarkGray
    Write-Host '       then run this again.' -ForegroundColor DarkGray
    exit 1
}
$verFile = Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt'
$wanted = $null
if (Test-Path -LiteralPath $verFile) {
    $line = Select-String -Path $verFile -Pattern '^\s*m_EditorVersion:\s*(\S+)' | Select-Object -First 1
    if ($line) { $wanted = $line.Matches[0].Groups[1].Value }
}
if (-not $wanted) { $wanted = '6000.3.29f1'; Warn 'ProjectVersion.txt has no editor line -- assuming 6000.3.29f1' }
Ok "project: $ProjectPath"
Ok "editor version the project asks for: $wanted"

$libDir = Join-Path $ProjectPath 'Library'
if (Test-Path -LiteralPath $libDir) {
    $mb = [math]::Round(((Get-ChildItem -LiteralPath $libDir -Recurse -Force -File -ErrorAction SilentlyContinue |
        Measure-Object -Property Length -Sum).Sum) / 1MB, 0)
    Ok "Library\ is present ($mb MB) -- the import is already done; opening is quick"
} else {
    Warn 'Library\ is missing -- the next open reimports every sprite and takes several minutes'
    Write-Host '       That is normal and it is NOT a failure. Let the import bar finish. Do not close Unity.' -ForegroundColor DarkGray
}

# ---------------------------------------------------------------- 2. the editor for that version
Step "the Unity editor ($wanted)"
$editorExe = $null
$hubSecond = JP $env:APPDATA 'UnityHub\secondaryInstallPath.json'
$roots = @()
if ($hubSecond -and (Test-Path -LiteralPath $hubSecond)) {
    try { $roots += (Get-Content -LiteralPath $hubSecond -Raw | ConvertFrom-Json) } catch { }
}
$pf = JP $env:ProgramFiles 'Unity\Hub\Editor'; if ($pf) { $roots += $pf }
# the literal C: path is a Windows fallback; on any other host Test-Path throws "Cannot find drive", so it is
# only added where it can exist.
if ($env:ProgramFiles) { $roots += 'C:\Program Files\Unity\Hub\Editor' }
foreach ($r in ($roots | Where-Object { $_ })) {
    $cand = if ($r) { Join-Path $r "$wanted\Editor\Unity.exe" } else { $null }
    if ($cand -and (Test-Path -LiteralPath $cand)) { $editorExe = $cand; break }
}
if ($editorExe) {
    Ok "editor found: $editorExe"
    $installed = @()
    foreach ($r in ($roots | Where-Object { $_ })) {
        if ($r -and (Test-Path -LiteralPath $r)) {
            Get-ChildItem -LiteralPath $r -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match '^\d+\.\d+' } | ForEach-Object { $installed += $_.Name }
        }
    }
    if ($installed.Count -gt 0) { Write-Host ("       also installed: " + (($installed | Select-Object -Unique) -join ', ')) -ForegroundColor DarkGray }
} else {
    Bad "$wanted is not installed (looked in: $(($roots | Where-Object { $_ }) -join '; '))"
    Write-Host '       Fix it with the installer that ships in the repo, then run this again:' -ForegroundColor DarkGray
    Write-Host '         cd $repo' -ForegroundColor White
    Write-Host '         .\scripts\Setup-DevEnvironment.ps1' -ForegroundColor White
    Write-Host '       (add -Verify to only report, and -Android is not needed for Play mode)' -ForegroundColor DarkGray
}

# ---------------------------------------------------------------- 3. the Hub's list
Step 'the Hub project list'
$hubList = JP $env:APPDATA 'UnityHub\projects-v1.json'
$listed = $false
if ($hubList -and (Test-Path -LiteralPath $hubList)) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $bak = "$hubList.bak-$stamp"
    if (-not $NoLaunch) {
        Copy-Item -LiteralPath $hubList -Destination $bak -Force
        Ok "backed up: $($bak | Split-Path -Leaf)"
    }
    try {
        $json = Get-Content -LiteralPath $hubList -Raw | ConvertFrom-Json
        # the Hub's file is { "schema_version": 1, "data": { "<path>": { "path": ..., "opened": ... } } };
        # older builds wrote the map at the top level. Read whichever is there instead of assuming one.
        $map = if ($json.PSObject.Properties.Name -contains 'data') { $json.data } else { $json }
        $paths = @()
        foreach ($p in $map.PSObject.Properties) {
            $v = $p.Value
            if ($v -and $v.path) { $paths += [string]$v.path }
        }
        Write-Host ("       $($paths.Count) project(s) in the list:") -ForegroundColor DarkGray
        foreach ($x in $paths) { Write-Host "         $x" -ForegroundColor DarkGray }
        foreach ($x in $paths) {
            if ($x.TrimEnd('\') -ieq $ProjectPath.TrimEnd('\')) { $listed = $true }
        }
        if ($listed) { Ok 'your project IS in the list' }
        else { Warn 'your project is NOT in the list -- that is what you deleted; the next launch re-adds it' }
    } catch {
        Warn "the list could not be read as JSON ($($_.Exception.Message)) -- the backup above is untouched"
    }
} else {
    Warn 'no Hub project list yet (%APPDATA%\UnityHub\projects-v1.json) -- the Hub makes one on first launch'
}

# ---------------------------------------------------------------- 4. is Unity already open on it?
Step 'is it already open?'
$busy = @()
try {
    $busy = @(Get-Process -Name 'Unity' -ErrorAction SilentlyContinue)
} catch { }
if ($busy.Count -gt 0) {
    Warn "$($busy.Count) Unity process(es) are running"
    Write-Host '       If one of them has this project, use it -- do not open a second copy, and do not delete' -ForegroundColor DarkGray
    Write-Host '       Library while it is open.' -ForegroundColor DarkGray
}

# ---------------------------------------------------------------- 5. open it
if ($NoLaunch) {
    Write-Host ''
    Write-Host '  CHECK ONLY -- nothing opened. Run without -NoLaunch to open it.' -ForegroundColor Cyan
    exit 0
}
if (-not $editorExe) {
    Write-Host ''
    Bad 'not opening it: the editor above is the missing piece'
    exit 1
}

Step 'opening the project'
$hubExe = $null
$hubCands = @(
    (JP $env:ProgramFiles 'Unity Hub\Unity Hub.exe'),
    (JP ${env:ProgramFiles(x86)} 'Unity Hub\Unity Hub.exe'),
    (JP $env:LOCALAPPDATA 'Programs\Unity Hub\Unity Hub.exe')
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }
if ($hubCands) { $hubExe = @($hubCands)[0] }

if ($hubExe) {
    Ok "Hub: $hubExe"
    # Hub 3.x takes this form; it opens the project AND writes it back into the list, which is what we want.
    try {
        Start-Process -FilePath $hubExe -ArgumentList @('--', '--projectPath', ('"' + $ProjectPath + '"'))
        Ok 'asked the Hub to open the project -- it will appear in My Projects again'
    } catch {
        Warn "the Hub did not start ($($_.Exception.Message)); opening the editor directly instead"
        try {
            Start-Process -FilePath $editorExe -ArgumentList @('-projectPath', ('"' + $ProjectPath + '"'))
            Ok 'editor started directly (the Hub list may still be empty until you add it by hand)'
        } catch { Bad "could not start the editor: $($_.Exception.Message)" }
    }
} else {
    Warn 'Unity Hub is not installed (or not in a standard folder) -- opening the editor directly'
    try {
        Start-Process -FilePath $editorExe -ArgumentList @('-projectPath', ('"' + $ProjectPath + '"'))
        Ok "started: $editorExe -projectPath $ProjectPath"
    } catch { Bad "could not start the editor: $($_.Exception.Message)"; exit 1 }
}

Write-Host ''
Write-Host '  WHAT TO EXPECT' -ForegroundColor Cyan
Write-Host '    * The editor opens on an EMPTY SCENE -- that is correct. This game builds its desk from code,' -ForegroundColor DarkGray
Write-Host '      so there is no scene file to open. Press Play.' -ForegroundColor DarkGray
Write-Host '    * If Library\ was missing, a progress bar imports about 390 sprites. Let it finish.' -ForegroundColor DarkGray
Write-Host '    * If the project never appears in the Hub list, add it by hand: Hub > Projects > Add >' -ForegroundColor DarkGray
Write-Host "      Add project from disk > $ProjectPath" -ForegroundColor DarkGray
exit 0
