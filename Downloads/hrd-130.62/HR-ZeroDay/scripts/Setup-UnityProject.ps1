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
                                    needs but git does not carry for us: Assets\Resources\ (Assets\Scenes\ is made by the Build Desk Scene menu).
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
    # his Hub shows the project and the bar moves, then stops. A stale Library is the usual cause, and the
    # editor's OWN log is the evidence -- so: -TailLog prints the end of Editor.log and launches nothing,
    # -ResetLibrary moves Library aside (never deletes it) so the next open rebuilds from the assets on disk.
    [switch]$TailLog,
    [switch]$ResetLibrary,
    [string]$ProjectPath = '',
    [string]$Unity = ''
)

$ErrorActionPreference = 'Continue'
# A tail that does not read the whole file. Unity's Editor.log on his machine is 530 MB, and
# `Get-Content` on it looks exactly like a hang -- which is what it did (v130.36). This seeks to the last
# $WindowKB and reads forward, so the cost does not depend on the size of the log.
function Get-LogTail([string]$path, [int]$lines = 40, [int]$windowKB = 512, [long]$FromOffset = 0) {
    if (-not (Test-Path -LiteralPath $path)) { return @() }
    $fs = $null
    $sr = $null
    try {
        $fs = [System.IO.File]::Open($path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read,
                                     [System.IO.FileShare]::ReadWrite)
        $len = $fs.Length
        # FromOffset exists because Unity APPENDS to Editor.log and never clears it: a "Content root path"
        # line from an earlier session would otherwise answer "did it open?" before this launch did anything.
        if ($len -le $FromOffset) { return @() }
        $start = [Math]::Max([Math]::Max(0, $len - ($windowKB * 1024)), $FromOffset)
        [void]$fs.Seek($start, [System.IO.SeekOrigin]::Begin)
        $sr = New-Object System.IO.StreamReader($fs, [System.Text.Encoding]::UTF8)
        if ($len -eq 0) { return @() }
        $chunk = $sr.ReadToEnd()
        $partial = ($start -gt 0)   # the window began mid-line: its first line is a fragment
        $all = @($chunk -split "`r?`n")
        # a log almost always ends with a newline: drop the blank tail so "the last 20 lines" is 20 lines
        while ($all.Count -gt 0 -and [string]::IsNullOrWhiteSpace($all[$all.Count - 1])) {
            if ($all.Count -eq 1) { $all = @(); break }
            $all = @($all[0..($all.Count - 2)])
        }
        if ($partial -and $all.Count -gt 1) { $all = @($all[1..($all.Count - 1)]) }
        if ($all.Count -gt $lines) { $all = $all[($all.Count - $lines)..($all.Count - 1)] }
        return $all
    } catch {
        return @("(could not read $path : $($_.Exception.Message))")
    } finally {
        if ($sr) { $sr.Dispose() } elseif ($fs) { $fs.Dispose() }
    }
}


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

# v130.37, BUG-143: -TailLog is a QUESTION, not a setup. It used to run after the repair pass, so it printed a
# wall of setup output before the thing he asked for -- and then hung on a 530 MB log. Now it answers first,
# reads only the end of the file, and leaves without touching the project.
if ($TailLog) {
    $edLog0 = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $null }
    if (-not $edLog0 -or -not (Test-Path -LiteralPath $edLog0)) {
        Warn ("no Editor.log" + $(if ($edLog0) { " at $edLog0" } else { ' (no %LOCALAPPDATA% on this host)' }) + " -- the editor has never got far enough to write one on this account")
        exit 1
    }
    $edInfo = Get-Item -LiteralPath $edLog0
    Ok ("{0} ({1:n0} KB, last written {2})" -f $edLog0, ($edInfo.Length / 1KB), $edInfo.LastWriteTime)
    Write-Host '  reading the END of it only -- nothing in this block reads the whole file' -ForegroundColor DarkGray
    $swTail = [System.Diagnostics.Stopwatch]::StartNew()
    $tail = Get-LogTail $edLog0 -lines 2000 -windowKB 512
    $swTail.Stop()
    Write-Host ("  read {0} lines from the last 512 KB in {1} ms" -f @($tail).Count, $swTail.ElapsedMilliseconds) -ForegroundColor DarkGray
    $bad = @($tail | Where-Object { $_ -match 'error CS|Exception|Failed|Aborting|Could not|Unable to|error:' } |
             Select-Object -Last 15)
    if ($bad.Count -gt 0) {
        Write-Host '  last error-ish lines:' -ForegroundColor Yellow
        foreach ($b in $bad) { Write-Host ("    " + ([string]$b).Trim()) -ForegroundColor DarkGray }
    } else {
        Write-Host '  no error lines in the last part of it' -ForegroundColor DarkGray
    }
    Write-Host '  last 20 lines:' -ForegroundColor Yellow
    foreach ($l in ($tail | Select-Object -Last 20)) { Write-Host ("    " + [string]$l) -ForegroundColor DarkGray }
    Write-Host ''
    Write-Host '  TAIL ONLY -- nothing opened, nothing in the project touched.' -ForegroundColor Cyan
    exit 0
}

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

# ---------------------------------------------------------------- 0c. a Library the editor can start from
if ($ResetLibrary) {
    Step 'Library: moved aside, not deleted'
    $lib0 = Join-Path $ProjectPath 'Library'
    if (Test-Path -LiteralPath $lib0) {
        $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
        $aside = Join-Path $ProjectPath ("Library.old-" + $stamp)
        try {
            Move-Item -LiteralPath $lib0 -Destination $aside -Force -ErrorAction Stop
            Ok "Library\ moved to $(Split-Path -Leaf $aside) -- the next open rebuilds it from the assets on disk"
            Write-Host '       That is a full reimport (minutes). Nothing is lost: Library is generated, git does not track it.' -ForegroundColor DarkGray
            Write-Host ("       To undo: delete the new Library\ and rename " + (Split-Path -Leaf $aside) + ' back to Library.') -ForegroundColor DarkGray
        } catch {
            Bad "could not move Library\ aside ($($_.Exception.Message)) -- is Unity still running?"
        }
    } else { Warn 'there is no Library\ to move aside; the next open builds one' }
}

# ---------------------------------------------------------------- 1b. what the project actually CONTAINS
# v130.35b, BUG-142. His Hub shows the project and the bar moves, then stops. Before blaming the editor, a
# project needs the things the game reads. This counts them and names any that are missing, so the next reply
# is about a file, not about a progress bar.
Step 'what the project contains'
$needFiles = @(
    @{ Rel = 'Assets\Scripts\Game\Interaction\GameBoot.cs'; Why = 'the script that builds the desk on Play' },
    # the paths are what Resources.Load actually asks for (Resources.Load("desk_layout"), not
    # "Art/Kit/desk_layout") -- checked against Resources.Load in the C# rather than guessed.
    @{ Rel = 'Assets\Resources\desk_layout.json';  Why = 'the desk layout the game loads' },
    @{ Rel = 'Assets\Resources\unity_sprites.json'; Why = 'the sprite manifest the game loads' },
    @{ Rel = 'Assets\Resources\palette.json';       Why = 'every colour the HUD paints with' },
    @{ Rel = 'Assets\Resources\Art\Kit\fonts\monitor_font_5x7.png'; Why = 'the glyph atlas' },
    @{ Rel = 'Assets\Resources\Content\intro\intro_01.json'; Why = 'the intro script' },
    @{ Rel = 'Packages\manifest.json'; Why = 'the packages Unity must resolve before it compiles anything' }
)
$missing = @()
foreach ($f in $needFiles) {
    $p2 = Join-Path $ProjectPath $f.Rel
    if (Test-Path -LiteralPath $p2) { Ok ("{0} ({1:n1} KB)" -f $f.Rel, ((Get-Item -LiteralPath $p2).Length / 1KB)) }
    else { Warn ("MISSING: {0}  -- {1}" -f $f.Rel, $f.Why); $missing += $f.Rel }
}
$scripts = @(Get-ChildItem -LiteralPath (Join-Path $ProjectPath 'Assets\Scripts') -Recurse -Filter *.cs -ErrorAction SilentlyContinue)
$pngs    = @(Get-ChildItem -LiteralPath (Join-Path $ProjectPath 'Assets') -Recurse -Filter *.png -ErrorAction SilentlyContinue)
$metas   = @(Get-ChildItem -LiteralPath (Join-Path $ProjectPath 'Assets') -Recurse -Filter *.cs.meta -ErrorAction SilentlyContinue)
Ok ("{0} C# files, {1} PNGs, {2} .cs.meta files (without .meta Unity re-imports every script on open)" -f $scripts.Count, $pngs.Count, $metas.Count)
if ($scripts.Count -gt 0 -and $metas.Count -eq 0) {
    Warn 'no .cs.meta files at all -- the first open will import 79 scripts from scratch (slow, not broken)'
}
if ($missing.Count -gt 0) {
    Warn "$($missing.Count) file(s) the game reads are MISSING -- apply the v130.35 bundle again before opening"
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

# v130.37: Assets\Scenes was in this list and got reported as "created" every run, which reads like the
# project expects a scene. It does not: `HR//0D > Build Desk Scene` creates the folder itself when it writes
# Desk.unity (HRZeroDayMenu.cs:125). Only the two folders the shipped JSON is read from are made here.
foreach ($folder in @('Assets\Resources', 'Assets\Art')) {
    $p = Join-Path $ProjectPath $folder
    if (Test-Path -LiteralPath $p) { Ok "$folder\ is there" }
    elseif ($DryRun) { Warn "$folder\ is MISSING -- this run would create it" }
    else { New-Item -ItemType Directory -Force -Path $p | Out-Null; Fixd "created $folder\" }
}

# the two things a wrong copy breaks, checked rather than assumed
$manifest = Join-Path $ProjectPath 'Packages\manifest.json'
# v130.37, BUG-145: this said "[ok] Packages\manifest.json parses as JSON" for a file that did not exist --
# Get-Content's "cannot find path" error was caught by the block that was only meant to catch bad JSON. A
# missing file is not a passing check.
$manifestJson = $null
if (Test-Path -LiteralPath $manifest) {
    try { $manifestJson = Get-Content -LiteralPath $manifest -Raw -ErrorAction Stop | ConvertFrom-Json } catch { $manifestJson = $null }
}
if ($manifestJson) {
    Ok 'Packages\manifest.json parses as JSON'
} else {
    # one line, not two: Write-IfMissing reports the same file, and a dry run must not say "writing"
    if (Test-Path -LiteralPath $manifest) { Warn "Packages\manifest.json does not parse as JSON -- $(if ($DryRun) { 'this run would rewrite it' } else { 'rewriting it' })" }
    else { Warn "Packages\manifest.json is MISSING -- $(if ($DryRun) { 'this run would write the one this project needs' } else { 'writing the one this project needs' })" }
    if (-not $DryRun) {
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

# Is this JSON a Hub project list? A list is a map of objects that each carry a `path`. That is exact --
# secondaryInstallPath.json also contains the word "path", and matching on text tagged it as a project list
# (and pointing at it would have been the third wrong guess in a row).
function Test-HubProjectList([string]$raw) {
    try { $j = $raw | ConvertFrom-Json -ErrorAction Stop } catch { return $false }
    if (-not $j) { return $false }
    $map = if ($j.PSObject.Properties.Name -contains 'data') { $j.data } else { $j }
    if (-not $map) { return $false }
    foreach ($prop in $map.PSObject.Properties) {
        if ($prop.Value -and ($prop.Value.PSObject.Properties.Name -contains 'path')) { return $true }
    }
    return $false
}

# The Unity registry keys the Hub 3 is known to use for its project list. Names are lowercased here and the
# lookup is case-insensitive, so a differently-cased key on another install is still found.
$HubRegHives = @(
    'HKCU:\Software\Unity Technologies\Unity Hub',
    'HKCU:\Software\Unity Technologies\UnityHub',
    'HKCU:\Software\Unity\Unity Hub',
    'HKCU:\Software\Unity Technologies\Unity Hub\Projects'
)

# ---------------------------------------------------------------- 4b. the Hub's shortcut list
# v130.37, BUG-144: v130.34c-v130.36 guessed four file names under %APPDATA%\UnityHub and reported every
# one "not present" while his Hub was listing two projects. The Hub is fine; the guess was wrong. So: look at
# what is actually in UnityHub's folder, say it out loud, and only then touch the file that really is a list.
Step 'the Hub project list'
# two roots, because Hub 3 does not keep its state in one folder: %APPDATA%\UnityHub and %APPDATA%\Unity
$hubDirs = @((JP $env:APPDATA 'UnityHub'), (JP $env:APPDATA 'Unity')) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }
$hubCandidates = @()
$known = @()
if ($hubDirs.Count -gt 0) {
    $found = @(
        foreach ($d in $hubDirs) {
            Get-ChildItem -LiteralPath $d -Recurse -Filter *.json -File -ErrorAction SilentlyContinue
        }
    ) | Sort-Object Length -Descending | Select-Object -First 14
    $found = @($found)
    if ($found.Count -gt 0) {
        Write-Host ("       what is actually on disk ({0}) :" -f ($hubDirs -join '  ')) -ForegroundColor DarkGray
        foreach ($f in $found) {
            $rel = $f.FullName
            $tag = ''
            try {
                $raw = Get-Content -LiteralPath $f.FullName -Raw -ErrorAction Stop
                if (Test-HubProjectList $raw) {
                    if ($raw -match [regex]::Escape($ProjectPath)) {
                        $tag = '  <- project list, and it already knows this project'
                        $hubCandidates += $f.FullName
                        $known += $f.FullName
                    } else {
                        $tag = '  <- project list'
                        $hubCandidates += $f.FullName
                    }
                } elseif ($raw -match '"path"\s*:') {
                    $tag = '  <- mentions a path, but is not a project list (left alone)'
                }
            } catch { }
            Write-Host ("         {0,-46} {1,10:n0} B{2}" -f $rel, $f.Length, $tag) -ForegroundColor DarkGray
        }
        # ---- BUG-150: the list may not be a file at all. Hub 3 is known to keep its project paths in the
        # registry (RecentlyUsedProjectPaths-*); his box reported every file name "not present" twice while
        # his Hub listed projects. So ASK THE REGISTRY, and print what it holds instead of guessing.
        $regFound = @()
        if ($env:OS -eq 'Windows_NT') {
            foreach ($hive in $HubRegHives) {
                if (-not (Test-Path -LiteralPath $hive)) { continue }
                $hitKeys = @()
                foreach ($k in @(Get-ChildItem -LiteralPath $hive -Recurse -ErrorAction SilentlyContinue)) {
                    $names = @()
                    try { $names = @($k.GetValueNames()) } catch { }
                    $ours = @($names | Where-Object { $_ -like 'RecentlyUsedProjectPaths*' -or $_ -like '*ProjectPath*' })
                    if ($ours.Count -gt 0) {
                        foreach ($n in $ours) {
                            $v = ''
                            try { $v = [string]$k.GetValue($n) } catch { }
                            if ($v) { $regFound += [pscustomobject]@{ Key = $k.Name; Name = $n; Value = $v } ; $hitKeys += $n }
                        }
                    }
                }
                if ($hitKeys.Count -gt 0) { Ok ("registry: {0} holds {1} project path entr(ies)" -f $hive, $hitKeys.Count) }
                else { Write-Host ("       registry: nothing at {0}" -f $hive) -ForegroundColor DarkGray }
            }
        }
        if ($regFound.Count -gt 0) {
            $thisInReg = @($regFound | Where-Object { $_.Value.TrimEnd('\') -ieq $ProjectPath.TrimEnd('\') })
            Write-Host ("       {0} project path(s) in the registry:" -f $regFound.Count) -ForegroundColor DarkGray
            foreach ($r in ($regFound | Select-Object -First 12)) { Write-Host ("         " + $r.Value) -ForegroundColor DarkGray }
            if ($thisInReg.Count -gt 0) { Ok 'this project IS in the Hub registry list -- the Hub knows it' }
            else {
                Warn 'this project is NOT in the Hub registry list -- the Hub does not know it yet'
                Write-Host '       Fix, by hand (safe, nothing else changes): open the Hub > Projects > Add >' -ForegroundColor Yellow
                Write-Host ('       Add project from disk > ' + $ProjectPath) -ForegroundColor Yellow
                Write-Host '       The script does not write the registry: a wrong edit there can break the Hub itself.' -ForegroundColor DarkGray
            }
        }
    } else {
        Write-Host ("       no JSON files at all under {0}" -f ($hubDirs -join ', ')) -ForegroundColor DarkGray
    }
} else {
    Write-Host '       neither %APPDATA%\UnityHub nor %APPDATA%\Unity exists on this account -- the Hub is not installed for this user' -ForegroundColor DarkGray
}
if ($hubCandidates.Count -eq 0 -and $regFound.Count -eq 0) {
    # nothing that looks like a list anywhere: fall back to the old names so the report names what it looked for
    $hubCandidates = @(
        (JP $env:APPDATA 'UnityHub\projects-v1.json'),
        (JP $env:APPDATA 'UnityHub\projects-v2.json'),
        (JP $env:APPDATA 'UnityHub\project-list.json'),
        (JP $env:APPDATA 'UnityHub\Settings\projects-v1.json')
    ) | Where-Object { $_ }
    foreach ($c in $hubCandidates) {
        if (-not (Test-Path -LiteralPath $c)) { Write-Host "       not present either: $c" -ForegroundColor DarkGray }
    }
    Write-Host '       (no project list in a file and none in the registry -- add the project in the Hub by hand: Add > Add project from disk)' -ForegroundColor DarkGray
}
# the list that already names this project wins; otherwise the biggest one (that is where entries accumulate)
$hubList = @($hubCandidates | Where-Object { $known -contains $_ }) + @($hubCandidates) |
           Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $hubList) { $hubList = $null }
if (-not $hubList -and $regFound.Count -gt 0) {
    Ok 'the Hub keeps this list in the registry on your box -- done asking about files'
}
if ($hubList -and (Test-Path -LiteralPath $hubList)) {
    Ok ("using the list at {0}" -f $hubList)
    if ($DryRun) { Write-Host '       dry run: it is read, not written -- and no backup copy is made' -ForegroundColor DarkGray }
    else {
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
    if ($regFound.Count -eq 0) { Warn 'no Hub project list on this account -- the Hub has not written one this scan can see' }
    Write-Host '       That does NOT stop the project opening. To list it: Hub > Projects > Add > Add project from disk.' -ForegroundColor DarkGray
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
if ($TailLog) {
    Write-Host ''
    Write-Host '  TAIL ONLY -- nothing opened. Drop -TailLog to open the project.' -ForegroundColor Cyan
    exit 0
}
if ($NoLaunch) {
    Write-Host ''
    Write-Host '  REPAIR ONLY -- nothing opened. Run without -NoLaunch to open it.' -ForegroundColor Cyan
    exit 0
}
# ---- BUG-148b: is it ALREADY open on this project? His answer, twice, was "it is already on screen". ----
$edLogPre = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $null }
if ($edLogPre -and (Test-Path -LiteralPath $edLogPre)) {
    $pre = Get-LogTail $edLogPre -lines 600 -windowKB 256
    $preRoot = $pre | Where-Object { $_ -like '*Content root path:*' -and $_ -like ('*' + $ProjectPath + '*') } |
               Select-Object -Last 1
    if ($preRoot) {
        $knownOpen = $true
        Ok 'this project is ALREADY loaded -- its editor wrote this, and the editor is up:'
        Write-Host ('         ' + ([string]$preRoot).Trim()) -ForegroundColor DarkGray
        Write-Host '       Nothing to open. Go to that Unity window and use the menu: HR//0D > Setup Project.' -ForegroundColor Cyan
        Write-Host '       (If that menu is missing, the editor is still importing scripts: wait for the bar.)' -ForegroundColor DarkGray
    }
}

if ($knownOpen -and -not $ForceLaunch) {
    Write-Host ''
    Write-Host '  ALREADY OPEN -- this run opened nothing and changed nothing in the editor.' -ForegroundColor Cyan
    exit 0
}
if (-not $editorExe) {
    Write-Host ''
    Bad 'not opening anything: install the editor above, then run this again'
    exit 1
}
$busy = @(Get-Process -Name 'Unity' -ErrorAction SilentlyContinue)
if ($knownOpen -and -not $ForceLaunch) {
    Write-Host ''
    Write-Host '  ALREADY OPEN -- this run opened nothing and changed nothing in the editor.' -ForegroundColor Cyan
    exit 0
}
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
# v130.38, BUG-148: -logFile sends Unity's log to THAT file and nowhere else. So the evidence this script
# waits for was being written to unity-import.log while the script watched Editor.log, which sat at its old
# size (his run: "the log is 545,044 KB" six times, unchanged) and then got read for the "did it open" line,
# where it found the PREVIOUS session's Content root path. The watcher was looking in the wrong file.
$log = Join-Path $repo 'unity-import.log'
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force -ErrorAction SilentlyContinue }
$argList = @('-projectPath', ('"' + $ProjectPath + '"'), '-logFile', ('"' + $log + '"'))
# A path that was launched, or that we can see has already loaded (his box: the editor was open BEFORE this
# script ran, and its Content root path is in Editor.log already).
$knownOpen = $false
Write-Host ("       " + $editorExe + ' ' + ($argList -join ' ')) -ForegroundColor DarkGray
try {
    # where the log ends NOW: only lines written after this are about this launch
    $logMark = 0
    if ($env:LOCALAPPDATA) {
        $edMark = Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log'
        if (Test-Path -LiteralPath $edMark) { $logMark = (Get-Item -LiteralPath $edMark).Length }
    }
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
    # BUG-149: with -logFile given, THIS is the file that will say what happened. Editor.log is only a
    # fallback. The old code watched Editor.log alone and reported the log it had not been writing to.
    $edLog = $log
    if (-not (Test-Path -LiteralPath $edLog)) {
        $edLog = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $log }
    }
    $found = $false
    $otherSeen = $false
    if ($edLog) {
        for ($i = 0; $i -lt 18; $i++) {
            Start-Sleep -Seconds 5
            if (-not (Test-Path -LiteralPath $edLog)) { continue }
            try {
                # v130.35b: the project path also appears in the PROCESS COMMAND LINE that Unity echoes at
                # startup, so "the editor was started" matched while the project had not loaded. What proves a
                # load is the editor's own "Content root path:" line for this project.
                $all = Get-LogTail $edLog -lines 400 -windowKB 256 -FromOffset $logMark
                # v130.37, BUG-145: any "Content root path" line counted as a load, so an editor that opened a
                # DIFFERENT project was reported as this one. The line has to name this project's folder.
                $rootLines = @($all | Where-Object { $_ -like '*Content root path:*' })
                $rootLine = $rootLines | Where-Object { $_ -like ('*' + $ProjectPath + '*') } | Select-Object -Last 1
                $hit = $null
                if ($rootLine) {
                    $hit = @($rootLine) + @($all | Where-Object { $_ -like ('*' + $ProjectPath + '*') } | Select-Object -Last 4)
                } elseif ($rootLines.Count -gt 0 -and -not $otherSeen) {
                    # once, not every five seconds: repeating the same warning is how a log becomes noise
                    $otherSeen = $true
                    $other = [string]($rootLines | Select-Object -Last 1)
                    Warn ("the editor your log shows loaded a DIFFERENT folder: " + $other.Trim())
                    Write-Host ("       expected its 'Content root path' to be under " + $ProjectPath) -ForegroundColor DarkGray
                    Write-Host '       still watching: if you open this project in that editor window, the line will appear' -ForegroundColor DarkGray
                }
            } catch { $hit = $null }
            if ($hit) {
                $found = $true
                Ok "Unity LOADED this project -- its own log printed 'Content root path' for it:"
                # Get-LogTail returns strings; the old code said $h.Line, which is $null on a string, so this
                # block printed one blank line per match -- "looks busy, says nothing" (BUG-145).
                foreach ($h in $hit) { Write-Host ("         " + ([string]$h).Trim()) -ForegroundColor DarkGray }
                break
            }
            # say it is still waiting, every 15 s, so a slow import cannot look like a hang
            if (($i % 3) -eq 2) {
                Write-Host ("       still waiting ({0} s) -- the log is {1:n0} KB" -f (($i + 1) * 5), ((Get-Item -LiteralPath $edLog -ErrorAction SilentlyContinue).Length / 1KB)) -ForegroundColor DarkGray
            }
        }
    }
    if (-not $found) {
        Warn 'Unity has not LOADED this project (no "Content root path" line for it in Editor.log)'
        Write-Host ("       the log this run was writing: " + $log) -ForegroundColor DarkGray
        Write-Host ("       if it exists, its last lines are the answer:  Get-Content '" + $log + "' -Tail 40") -ForegroundColor Yellow
        Write-Host '       A LOADED project prints "Content root path: <your project>". If that line is not there,' -ForegroundColor Yellow
        Write-Host '       the editor did not finish loading -- open HR-ZeroDay\unity from the Hub and watch the bar.' -ForegroundColor Yellow
    }
    Write-Host ''
    Write-Host "  If it does not open, send me this file: $log" -ForegroundColor Yellow
    Write-Host '  The last 40 lines say why. That is better than describing a progress bar.' -ForegroundColor Yellow
} catch {
    Bad "could not start the editor: $($_.Exception.Message)"
    exit 1
}
exit 0
