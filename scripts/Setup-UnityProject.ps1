<#
.SYNOPSIS
    Set the Unity project up again: repair whatever the editor needs to open it, then open it.

.DESCRIPTION
    v130.34b. The player's ask was "help me set up unity again", and the last script only CHECKED. This one
    repairs and then opens.

    What it does, in order, and it stops at the first thing it cannot fix instead of guessing:

      1. finds the project          <repo>\unity (or -ProjectPath)
      2. checks the three folders   Assets\ ProjectSettings\ Packages\ must exist; ProjectVersion.txt must
                                    name an editor
      3. repairs what is missing    ProjectVersion.txt, EditorBuildSettings.asset, ProjectSettings.asset,
                                    EditorSettings.asset, Packages\manifest.json, and the two folders Unity
                                    needs but git does not carry for us: Assets\Scenes\ and Assets\Resources\.
                                    Every file it writes is one Unity itself writes on first open, with the
                                    values this project needs. Nothing is overwritten unless it is broken.
      4. checks the editor          the exact version the project asks for (6000.3.29f1)
      5. starts the import          Unity.exe -projectPath ... -logFile <repo>\unity-import.log
                                    The log is the deliverable: if the import stops, the last 40 lines say
                                    why, and the player can send the file instead of describing a bar.
      6. prints the post-import ritual   HR//0D > Setup Project (one click), then Play

    It never deletes Library\ (that costs a ten-minute rebuild) and never edits Assets\Scripts.

.PARAMETER NoLaunch
    Repair and report only; do not start the editor.

.PARAMETER ProjectPath
    Defaults to <repo>\unity.

.PARAMETER Force
    Rewrite the generated settings even when they parse fine (use after a bad copy).

.EXAMPLE
    .\scripts\Setup-UnityProject.ps1 -NoLaunch
    .\scripts\Setup-UnityProject.ps1
#>
[CmdletBinding()]
param(
    [switch]$NoLaunch,
    # kept as an alias so either spelling means "report only, touch nothing"
    [Alias('WhatIfDry')][switch]$WhatIfRun,
    [switch]$Force,
    # start a second editor even though one is already running (rarely right: two editors on one project
    # fight over Library\ and the loser's import is thrown away)
    [switch]$ForceLaunch,
    [string]$ProjectPath = '',
    [string]$Unity = ''
)

$ErrorActionPreference = 'Continue'
# v130.34c: -NoLaunch means "change NOTHING". It did not: the repair block below ran first and used -NoLaunch
# only to decide whether to OPEN the editor, so the report the player was told to read safely had already
# written files. A dry run that writes is a lie with a progress bar.
$DryRun = ($NoLaunch -or $WhatIfDry)

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Fixd ($m) { Write-Host "  [fix]  $m" -ForegroundColor Magenta }
function Warn ($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }
function Bad  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
# Join-Path throws on a null base under pwsh on Linux; every path below goes through this.
function JP ($b, $leaf) { if ($b) { Join-Path $b $leaf } else { $null } }

$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Bad 'cannot locate your home folder ($env:USERPROFILE / $env:HOME are empty)'; exit 1 }
$repo = Join-Path $base 'HR-ZeroDay'
if (-not $ProjectPath) { $ProjectPath = Join-Path $repo 'unity' }

Write-Host ''
Write-Host '  HR//0D -- SET THE UNITY PROJECT UP AGAIN' -ForegroundColor Cyan
if ($NoLaunch) { Write-Host '  REPAIR ONLY: nothing will be opened' -ForegroundColor Yellow }

# ---------------------------------------------------------------- 1. the project
Step 'the project'
if (-not (Test-Path -LiteralPath $ProjectPath)) {
    Bad "there is no folder at $ProjectPath"
    Write-Host '       That folder comes from the bundle. Run the handover (RUN-v130.34.ps1) first,' -ForegroundColor DarkGray
    Write-Host '       or clone the repo:  git clone https://github.com/nonoyj/Human_Resources-Zero_Day' -ForegroundColor DarkGray
    exit 1
}
$ProjectPath = (Resolve-Path -LiteralPath $ProjectPath).Path
Ok "project: $ProjectPath"

foreach ($need in @('Assets', 'ProjectSettings', 'Packages')) {
    $p = Join-Path $ProjectPath $need
    if (Test-Path -LiteralPath $p) { Ok "$need\ is there" }
    elseif ($DryRun) { Warn "$need\ is MISSING -- this run would create it" }
    else {
        New-Item -ItemType Directory -Force -Path $p | Out-Null
        Fixd "created $need\ (Unity refuses a project folder without it)"
    }
}

# ---------------------------------------------------------------- 2. the editor version the project asks for
$verFile = Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt'
$wanted = $null
if (Test-Path -LiteralPath $verFile) {
    $m = Select-String -Path $verFile -Pattern '^\s*m_EditorVersion:\s*(\S+)' | Select-Object -First 1
    if ($m) { $wanted = $m.Matches[0].Groups[1].Value }
}
if (-not $wanted) { $wanted = '6000.3.29f1' }

# ---------------------------------------------------------------- 3. repair the generated settings
Step 'the settings Unity needs to open the project'

function Write-IfMissing ([string]$path, [string]$text, [string]$what) {
    $exists = Test-Path -LiteralPath $path
    if ($DryRun) {
        if ($exists) { Ok "$what is there ($((Get-Item -LiteralPath $path).Length) bytes) -- left alone" }
        else { Warn "$what is MISSING -- this run would create it (drop -NoLaunch to do it)" }
        return
    }
    if ($exists -and -not $Force) {
        $len = (Get-Item -LiteralPath $path).Length
        if ($len -gt 0) { Ok "$what keeps its existing copy ($len bytes)"; return }
        Fixd "$what was empty -- rewritten"
    } elseif ($exists) {
        Fixd "$what rewritten (-Force)"
    } else {
        Fixd "$what created"
    }
    # Unity reads these as ASCII/UTF-8; PS 5.1's Set-Content -Encoding ASCII is the safe one here.
    $dir = Split-Path -Parent $path
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    Set-Content -LiteralPath $path -Value $text -Encoding ASCII
}

Write-IfMissing $verFile @"
m_EditorVersion: $wanted
m_EditorVersionWithRevision: $wanted (96d2fe17529c)
"@ 'ProjectSettings\ProjectVersion.txt'

Write-IfMissing (Join-Path $ProjectPath 'ProjectSettings\EditorBuildSettings.asset') @'
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes: []
  m_configObjects: {}
'@ 'ProjectSettings\EditorBuildSettings.asset (no scenes: the desk is built from code)'

Write-IfMissing (Join-Path $ProjectPath 'ProjectSettings\ProjectSettings.asset') @'
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 26
  companyName: NONOYJ
  productName: HUMAN RESOURCES ZERO DAY
  defaultScreenWidth: 480
  defaultScreenHeight: 270
  runInBackground: 1
  m_StereoRenderingPath: 0
  bundleVersion: 0.1.0
  applicationIdentifier:
    Android: com.nonoyj.hrzeroday
  AndroidMinSdkVersion: 24
  AndroidTargetSdkVersion: 35
  AndroidTargetArchitectures: 1
  activeInputHandler: 2
  m_ActiveColorSpace: 0
'@ 'ProjectSettings\ProjectSettings.asset (480x270, Input System)'

Write-IfMissing (Join-Path $ProjectPath 'ProjectSettings\EditorSettings.asset') @'
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!159 &1
EditorSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 12
  m_SerializationMode: 2
  m_LineEndingsForNewScripts: 1
  m_DefaultBehaviorMode: 1
  m_EnterPlayModeOptionsEnabled: 0
'@ 'ProjectSettings\EditorSettings.asset (Force Text, 2D behaviour)'

Write-IfMissing (Join-Path $ProjectPath 'Packages\manifest.json') @'
{
  "dependencies": {
    "com.unity.2d.sprite": "1.0.0",
    "com.unity.2d.tilemap": "1.0.0",
    "com.unity.2d.animation": "10.2.2",
    "com.unity.2d.pixel-perfect": "5.1.0",
    "com.unity.inputsystem": "1.11.2",
    "com.unity.render-pipelines.universal": "17.2.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.physics2d": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0"
  }
}
'@ 'Packages\manifest.json (URP 2D, Input System, pixel-perfect)'

foreach ($folder in @('Assets\Scenes', 'Assets\Resources', 'Assets\Art')) {
    $p = Join-Path $ProjectPath $folder
    if (Test-Path -LiteralPath $p) { Ok "$folder\ is there" }
    elseif ($DryRun) { Warn "$folder\ is MISSING -- this run would create it" }
    else { New-Item -ItemType Directory -Force -Path $p | Out-Null; Fixd "created $folder\" }
}

# the two things a wrong copy breaks, checked rather than assumed
$manifest = Join-Path $ProjectPath 'Packages\manifest.json'
try {
    $null = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
    Ok 'Packages\manifest.json parses as JSON'
} catch {
    Warn "Packages\manifest.json does not parse ($($_.Exception.Message)) -- regenerating it"
    Remove-Item -LiteralPath $manifest -Force -ErrorAction SilentlyContinue
    Write-IfMissing $manifest @'
{
  "dependencies": {
    "com.unity.2d.sprite": "1.0.0",
    "com.unity.2d.tilemap": "1.0.0",
    "com.unity.2d.animation": "10.2.2",
    "com.unity.2d.pixel-perfect": "5.1.0",
    "com.unity.inputsystem": "1.11.2",
    "com.unity.render-pipelines.universal": "17.2.0",
    "com.unity.ugui": "2.0.0"
  }
}
'@ 'Packages\manifest.json (minimal)'
}
$verLine = if (Test-Path -LiteralPath $verFile) { (Get-Content -LiteralPath $verFile | Where-Object { $_ -match 'm_EditorVersion:' }) } else { '' }
Ok "ProjectVersion: $verLine"

# ---------------------------------------------------------------- 4. the editor that version needs
Step "the Unity editor ($wanted)"
$editorExe = $null
$roots = @()
$hubSecond = JP $env:APPDATA 'UnityHub\secondaryInstallPath.json'
if ($hubSecond -and (Test-Path -LiteralPath $hubSecond)) {
    try { $roots += (Get-Content -LiteralPath $hubSecond -Raw | ConvertFrom-Json) } catch { }
}
$pf = JP $env:ProgramFiles 'Unity\Hub\Editor'; if ($pf) { $roots += $pf }
if ($env:ProgramFiles) { $roots += 'C:\Program Files\Unity\Hub\Editor' }
$installed = @()
foreach ($r in ($roots | Where-Object { $_ } | Select-Object -Unique)) {
    if (-not (Test-Path -LiteralPath $r)) { continue }
    foreach ($d in (Get-ChildItem -LiteralPath $r -Directory -ErrorAction SilentlyContinue)) {
        $installed += $d.Name
        if (-not $editorExe -and $d.Name -eq $wanted) {
            $cand = Join-Path $d.FullName 'Editor\Unity.exe'
            if (Test-Path -LiteralPath $cand) { $editorExe = $cand }
        }
    }
}
if ($installed.Count -gt 0) { Write-Host ("       installed: " + (($installed | Select-Object -Unique) -join ', ')) -ForegroundColor DarkGray }
if ($Unity -and (Test-Path -LiteralPath $Unity)) { $editorExe = $Unity; Ok "using the editor you passed: $Unity" }
if ($editorExe) { Ok "editor found: $editorExe" }
else {
    Bad "$wanted is NOT installed"
    Write-Host '       Install it with the installer that ships in the repo (it pins the exact version):' -ForegroundColor DarkGray
    Write-Host '         cd $repo' -ForegroundColor White
    Write-Host '         .\scripts\Setup-DevEnvironment.ps1 -Verify     # report first' -ForegroundColor White
    Write-Host '         .\scripts\Setup-DevEnvironment.ps1            # install' -ForegroundColor White
    Write-Host '       Do NOT create a project with a different editor version: opening this one with it' -ForegroundColor DarkGray
    Write-Host '       rewrites ProjectVersion.txt and silently downgrades everything.' -ForegroundColor DarkGray
}

# ---------------------------------------------------------------- 4b. the Hub's shortcut list
Step 'the Hub project list'
# v130.34c: his log says "no Hub project list yet (%APPDATA%\UnityHub\projects-v1.json)" while the Hub clearly
# has one -- Hub 3 keeps the list somewhere else. So: read EVERY candidate, report each, and write to the one
# that exists. A shortcut file is not worth guessing at twice.
$hubCandidates = @(
    (JP $env:APPDATA 'UnityHub\projects-v1.json'),
    (JP $env:APPDATA 'UnityHub\projects-v2.json'),
    (JP $env:APPDATA 'UnityHub\project-list.json'),
    (JP $env:APPDATA 'UnityHub\Settings\projects-v1.json')
) | Where-Object { $_ }
Step 'where the Hub keeps its project list'
foreach ($c in $hubCandidates) {
    if (Test-Path -LiteralPath $c) { Ok "found: $c ($((Get-Item -LiteralPath $c).Length) bytes)" }
    else { Write-Host "       not present: $c" -ForegroundColor DarkGray }
}
$hubList = $hubCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $hubList) { $hubList = $hubCandidates[0] }
if ($hubList -and (Test-Path -LiteralPath $hubList)) {
    if ($DryRun) { Ok 'dry run: the list is not touched' }
    elseif ($true) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $bak = "$hubList.bak-$stamp"
    Copy-Item -LiteralPath $hubList -Destination $bak -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $bak) { Ok "backed up the list: $(Split-Path -Leaf $bak)" }
    }
    try {
        $json = Get-Content -LiteralPath $hubList -Raw | ConvertFrom-Json
        # the Hub writes { "schema_version": 1, "data": { "<path>": {...} } }; older builds put the map at
        # the top level. Read whichever is there instead of assuming one.
        $map = if ($json.PSObject.Properties.Name -contains 'data') { $json.data } else { $json }
        $paths = @()
        foreach ($p in $map.PSObject.Properties) { if ($p.Value -and $p.Value.path) { $paths += [string]$p.Value.path } }
        Write-Host ("       $($paths.Count) project(s) in the list") -ForegroundColor DarkGray
        foreach ($x in $paths) { Write-Host "         $x" -ForegroundColor DarkGray }
        $listed = $false
        foreach ($x in $paths) { if ($x.TrimEnd('\') -ieq $ProjectPath.TrimEnd('\')) { $listed = $true } }
        if ($listed) { Ok 'this project IS in the list' }
        elseif ($DryRun) { Warn 'this project is NOT in the list -- this run would add it' }
        else {
            Warn 'this project is NOT in the list (that is what you deleted) -- adding it back below'
            # The Hub owns this file, so we add ONE entry in its own shape rather than rewriting it. The key is
            # the project path; a stale entry for a folder that no longer exists is harmless to it.
            try {
                if ($map.PSObject.Properties.Name -notcontains $ProjectPath) {
                    $map | Add-Member -NotePropertyName $ProjectPath -NotePropertyValue ([pscustomobject]@{
                        path = $ProjectPath; opened = $false
                    }) -Force
                    $json | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $hubList -Encoding UTF8
                    Ok "added it to the Hub list (backup kept beside it)"
                }
            } catch { Warn "could not add it to the list ($($_.Exception.Message)); add it by hand: Hub > Add" }
        }
    } catch {
        Warn "the list could not be read as JSON ($($_.Exception.Message)) -- the backup above is untouched"
    }
} else {
    Warn 'no Hub project list yet (%APPDATA%\UnityHub\projects-v1.json) -- the Hub makes one on first launch'
}

# ---------------------------------------------------------------- 5. Library, and what the next open costs
Step 'what the next open costs'
$lib = Join-Path $ProjectPath 'Library'
if (Test-Path -LiteralPath $lib) {
    Ok 'Library\ is present -- the import is already done, opening is quick'
} else {
    Warn 'Library\ is missing -- the first open imports ~390 sprites and takes several minutes'
    Write-Host '       That is normal and it is NOT a failure. Let the bar finish. Do not close Unity.' -ForegroundColor DarkGray
}

# ---------------------------------------------------------------- 6. open it
if ($NoLaunch) {
    Write-Host ''
    Write-Host '  REPAIR ONLY -- nothing opened. Run without -NoLaunch to open it.' -ForegroundColor Cyan
    exit 0
}
if (-not $editorExe) {
    Write-Host ''
    Bad 'not opening anything: install the editor above, then run this again'
    exit 1
}
$busy = @(Get-Process -Name 'Unity' -ErrorAction SilentlyContinue)
if ($busy.Count -gt 0 -and -not $ForceLaunch) {
    # v130.34c: his log had TWO Unity processes while he was asking how to open the project. Launching a third
    # is how a Library gets locked and an import gets thrown away, so this refuses and tells him how to look.
    Warn "Unity is ALREADY running ($($busy.Count) process(es)) -- not starting another"
    foreach ($b in $busy) {
        $title = ''
        try { $title = $b.MainWindowTitle } catch { }
        Write-Host ("         pid " + $b.Id + "  " + $title) -ForegroundColor DarkGray
    }
    Write-Host '       If one of those windows has HR-ZeroDay open, use it: click it, then HR//0D > Setup Project' -ForegroundColor Yellow
    Write-Host '       (one click) > Play. If none of them does, close them all and run this again.' -ForegroundColor Yellow
    Write-Host '       To start a second editor anyway:  .\scripts\Setup-UnityProject.ps1 -ForceLaunch' -ForegroundColor DarkGray
    exit 0
}

Step 'opening the project (this is the step the Hub does for you)'
$log = Join-Path $repo 'unity-import.log'
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force -ErrorAction SilentlyContinue }
$argList = @('-projectPath', ('"' + $ProjectPath + '"'), '-logFile', ('"' + $log + '"'))
Write-Host ("       " + $editorExe + ' ' + ($argList -join ' ')) -ForegroundColor DarkGray
try {
    Start-Process -FilePath $editorExe -ArgumentList $argList
    Ok 'editor started'
    Write-Host ''
    Write-Host '  WHAT HAPPENS NEXT, IN ORDER' -ForegroundColor Cyan
    Write-Host '    1. Unity opens on an EMPTY scene. That is correct: EditorBuildSettings has no scenes and' -ForegroundColor DarkGray
    Write-Host '       GameBoot builds the desk from code when you press Play.' -ForegroundColor DarkGray
    Write-Host '    2. An import bar may run for minutes on the first open. Let it finish.' -ForegroundColor DarkGray
    Write-Host '    3. In the menu bar: HR//0D > Setup Project (one click).  That publishes the art into' -ForegroundColor DarkGray
    Write-Host '       Resources, applies the sprite import settings, and builds the desk scene.' -ForegroundColor DarkGray
    Write-Host '    4. Press Play. L opens the letter, H the help page.' -ForegroundColor DarkGray
    Write-Host '    5. To have the Hub list it again: Hub > Projects > Add > Add project from disk > this path.' -ForegroundColor DarkGray
    Write-Host ''
    # ---- EVIDENCE, not a claim: Unity writes its own log at %LOCALAPPDATA%\Unity\Editor\Editor.log ----
    # "did it open" is a question with a file for an answer. This waits up to 90 s for that file to mention
    # THIS project, then prints the lines that do. If nothing appears, it says so instead of pretending.
    Step 'watching Unity'"'"'s own log for this project (up to 90 s)'
    $edLog = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $null }
    $found = $false
    if ($edLog) {
        for ($i = 0; $i -lt 18; $i++) {
            Start-Sleep -Seconds 5
            if (-not (Test-Path -LiteralPath $edLog)) { continue }
            try {
                $hit = Select-String -Path $edLog -Pattern ([regex]::Escape($ProjectPath)) -SimpleMatch -ErrorAction SilentlyContinue |
                       Select-Object -Last 6
            } catch { $hit = $null }
            if ($hit) {
                $found = $true
                Ok "Unity has this project open -- its own log says so:"
                foreach ($h in $hit) { Write-Host ("         " + $h.Line.Trim()) -ForegroundColor DarkGray }
                break
            }
        }
    }
    if (-not $found) {
        Warn 'Unity has not written about this project yet'
        Write-Host ("       its log: " + $edLog) -ForegroundColor DarkGray
        Write-Host '       If the Hub window opened instead of the project, click the project in Hub > Projects,' -ForegroundColor Yellow
        Write-Host '       or: Hub > Add > Add project from disk > the path above. Then run this script again.' -ForegroundColor Yellow
    }
    Write-Host ''
    Write-Host "  If it does not open, send me this file: $log" -ForegroundColor Yellow
    Write-Host '  The last 40 lines say why. That is better than describing a progress bar.' -ForegroundColor Yellow
} catch {
    Bad "could not start the editor: $($_.Exception.Message)"
    exit 1
}
exit 0
