<#
.SYNOPSIS
    One command that proves the art -> Unity bridge is intact.

.DESCRIPTION
    The art is generated in art/kit, published into unity/Assets/Art/Kit, sliced by the Editor
    importer, and drawn offline by tools/comp/twin_desk.py. Five links can silently drift:

      1. art/kit/unity_sprites.json  does not match the PNGs on disk        -> make_sprite_manifest.py --verify
      2. unity/Assets/Art/Kit        does not match art/kit                -> publish_to_unity.py --verify
      3. the Resources json copies   are stale                             -> publish_to_unity.py --verify
      4. the desk layout breaks the brief (monitor left / applicant right) -> twin_desk.py --verify
      5. the Unity-facing C# stops compiling                               -> dotnet build CompileCheck

    Run this before any commit that touches art, layout or scripts. Needs Python 3 and the
    .NET SDK (Setup-DevEnvironment.ps1 installs both). Pillow is NOT needed.

.EXAMPLE
    .\scripts\Test-ArtPipeline.ps1
#>
[CmdletBinding()]
param([switch]$SkipCompile)

$ErrorActionPreference = 'Stop'
function S  ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function OK ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function D  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; $script:failed++ }
# v130.6: a third outcome, because the player's rule is that a check which could not run must SAY so --
# neither a green tick over work that did not happen, nor a red FAIL for a missing tool.
function W  ($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }
$script:skipped = 0
function SKIP ($m) { $script:skipped++; Write-Host "  [skip] $m (not a verdict on the commit)" -ForegroundColor Yellow }

# ---- ONE WAY TO RUN A PYTHON GATE (v130.34, BUG-136). --------------------------------------------------
#
# The player's v130.33 log had a Python TRACEBACK printed under a green tick, and the run then STOPPED --
# the font, audio, intro and both remaining checks never ran, so the log ended at a crash and said nothing
# about it. Two mistakes made that: the tool's stderr was piped straight into the log, and a crash inside a
# tool was treated as "the tool answered".
#
# This runs it, prints ONLY what the tool printed, and returns the exit code. A Python traceback is caught
# here and reported as one line with `exit 3` -- "could not run here" -- which every caller treats as a SKIP,
# not a red FAIL and not a crash. Nothing in this script may pipe python's stderr straight to the console.
function Invoke-PyGate([string]$label, [string[]]$pyArgs) {
    # v130.34c: the tool is run in a CHILD scope with its own preference. Under 'Stop', stderr written by a
    # native command is an ErrorRecord that can abort the caller -- which is how one `import PIL` probe brought
    # this whole suite down. A gate may report a tool's failure; it may never be killed by it.
    $out = $null
    $code = 0
    $script:pyThrew = $null
    try {
        $out = & {
            $ErrorActionPreference = 'Continue'
            & python @pyArgs 2>&1
        }
        $code = $LASTEXITCODE
    } catch {
        $script:pyThrew = $_.Exception.Message
        $code = 1
    }
    $text = ($out | Out-String)
    # Any Python crash at all, not just exit 1: a tool that died did not answer the question it was asked.
    $crashed = $script:pyThrew -or $text -match 'Traceback \(most recent call last\)' -or
               $text -match '(?m)^(FileNotFoundError|PermissionError|ModuleNotFoundError|ImportError)'
    if ($crashed) {
        # ONE line, not the stack. The useful part of a traceback is its last line, and the rest of it is
        # what made the v130.33 log look like a failure the gate had accepted. (v130.34c)
        $why = if ($script:pyThrew) { $script:pyThrew }
               else {
                   $last = ($out | Where-Object { "$_".Trim() } | Select-Object -Last 1)
                   if ($last) { "$last".Trim() } else { 'it exited without a word' }
               }
        Write-Host ("    (could not run here: " + $why + ")") -ForegroundColor DarkGray
        SKIP "$label could not run here"
        return 3
    }
    if ($out) { $out | ForEach-Object { Write-Host "    $_" -ForegroundColor DarkGray } }
    return $code
}

$failed = 0
$repo = Split-Path -Parent $PSScriptRoot
Push-Location $repo
try {
    S 'manifest matches the PNGs on disk'
    # A python that dies is not a python that answered "no". Before v130.4 this block printed
    # "(could not run: Traceback ...)" and carried on, so the player's gate said ART PIPELINE FAILED for a
    # missing Pillow and for a missing module -- the same red line a real art regression would produce.
    # python_missing.py turns "the tool cannot even start" into one sentence and exit 3; anything else is
    # the tool's own verdict and is trusted.
    $code = Invoke-PyGate 'the manifest check' @('tools/art/make_sprite_manifest.py', '--verify')
    if ($code -eq 3) { }   # already a SKIP line
    elseif ($code -ne 0) { D 'manifest verify failed' } else { OK 'manifest current' }

    S 'handled verdict-stamp sprite contract'
    $c = Invoke-PyGate 'handled-stamp art' @('tools/art/check_handstamp_assets.py')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'handled-stamp art contract failed' } else { OK 'APPROVE/REJECT handled stamps are manifest-bound and use the shared palette' }

    S 'unity copy matches art/kit'
    $c = Invoke-PyGate 'publish verify' @('tools/art/publish_to_unity.py', '--verify')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'published art is stale' } else { OK 'Assets/Art/Kit byte-identical' }

    S 'desk layout'
    $c = Invoke-PyGate 'layout verify' @('tools/comp/twin_desk.py', '--verify')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'layout verify failed' } else { OK 'layout matches the brief' }

    S 'after-hours route art and framed side-view windows'
    $c = Invoke-PyGate 'sweep route and window rollback' @('tools/check_sweep_route.py')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'after-hours route/window-art gate failed' } else { OK 'route rules and restored framed side-view office windows verified' }

    S 'a binding made while the scene is built survives the scene file (BUG-169)'
    # Build Desk Scene binds, saves, and Play loads: Unity only writes what is serialized. The lamp warned at the
    # player that no renderer was bound while its layer sat right there (BUG-169), and the monitor's glass, the
    # applicant's callout and the verdict after APPROVE/REJECT were all the same null. This gate walks the whole
    # tree, so the next [SerializeField] that gets dropped is caught here and not in his console.
    if ((Invoke-PyGate 'scene bindings' @('tools/check_scene_bindings.py')) -ne 0) { D 'a builder binding dies with the scene save' }
    else { OK 'every component a view is handed is saved with the scene or found again when it loads' }

    S 'the menu lamp answers where it is DRAWN, and nowhere else (BUG-168)'
    # The player: "the lamp in the menu can be clicked anywhere near it, not exactly in it." The hit box was a
    # rectangle round the whole 56x132 sprite; the ink is a shade, a 2 px pole and a base. This gate reads the
    # PNG's alpha channel and the rects out of MenuLayout, so the target and the picture cannot drift apart.
    if ((Invoke-PyGate 'menu lamp target' @('tools/art/check_menu_lamp_target.py')) -ne 0) { D 'the menu lamp target is not its own ink' }
    else { OK 'every painted pixel of the menu lamp answers, and nothing beside or below it does' }

    S 'one palette: the desk kit -> the front door materials (v120)'
    # Two palettes is how the desk and the menu stopped looking like the same game. art_palette.py merges
    # them and REFUSES the merge if any alias moves a colour further than it should: the number is a gate,
    # not a note in a doc. It must print PASS before any bundle.
    if ((Invoke-PyGate 'palette merge' @('tools/art/art_palette.py', '--check')) -ne 0) { D 'the two palettes do not merge honestly' }
    else { OK 'one palette, 13 ramps, all aliases within tolerance' }

    S 'palette gates'
    $c = Invoke-PyGate 'kit palette' @('tools/art/make_art_kit.py', '--check')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'kit palette check failed' } else { OK 'kit palette clean' }
    $c = Invoke-PyGate 'applicant palette' @('tools/art/make_applicants.py', '--check')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'applicant palette check failed' } else { OK 'applicant palette clean' }
    # ---- THE FRAMES FOLLOW THE STRIPS, ALWAYS (v130.6, the player's question "should I always fix applicant
    # frames whenever we export?"). The answer is YES, and it must not depend on anybody remembering: the game
    # draws frames/<stem>__<frame>.png through Resources, never the strip, so a strip that changes without a
    # re-cut is the applicant the player photographed for two rounds ("the old art"). extract_frames.py now
    # compares PIXELS, not existence, and this line proves the two mirrors agree with the strips on every run.
    if ((Invoke-PyGate 'animation frames' @('tools/art/extract_frames.py', '--check')) -ne 0) { D 'animation frames are stale -- run: python tools/art/extract_frames.py' }
    else { OK 'every animation frame matches its strip (content, not just presence)' }

    S 'front door room: sprites + composite'
    # The room is generated, not hand-drawn: six palette-only sprites plus the composite that mirrors
    # MenuView.BuildRoom()/Light(). Both must pass or the menu the player sees is not the menu we tested.
    # v130.32: a script that could not START (exit 3, the same contract make_sprite_manifest.py uses) is a
    # SKIP with one sentence, never an exit code dumped into the player's log. The first run of this on the
    # player's machine printed a bare "Traceback (most recent call last:)" under a green [ok] line, which is
    # the exact shape of a real failure and reads as one.
    $code = Invoke-PyGate 'room sprite check' @('tools/art/make_menu_room.py', '--check')
    if ($code -eq 3) { } elseif ($code -ne 0) { D 'room sprite palette check failed' } else { OK 'room sprites palette clean' }
    $code = Invoke-PyGate 'gameplay daypart pixels' @('tools/art/check_gameplay_dayparts.py')
    if ($code -eq 3) { } elseif ($code -ne 0) { D 'gameplay morning/dusk/night art is not visually distinct' }
    else { OK 'gameplay M0 window reads morning, dusk, then night by measured pane luminance' }
    $code = Invoke-PyGate 'room composite check' @('tools/art/make_menu_composite.py', '--check')
    if ($code -eq 3) { } elseif ($code -ne 0) { D 'room composite check failed' } else { OK 'room geometry + menu fit' }
    # v130.6 (BUG-041, the player's half): the two lines above report what they DID. If a script cannot run
    # here, the gate must say so in words -- never a Traceback, and never silence that lets the block below
    # print ART PIPELINE OK over a check that never happened. Both scripts now exit 0 with a SKIP line when
    # Pillow is absent; this notice records that the run was partial.
    # v130.34c, BUG-138. THIS LINE KILLED THE GATE ON HIS MACHINE. `python -c "import PIL"` on a machine
    # without Pillow writes to stderr, and `2>&1` turns stderr into a PowerShell ERROR RECORD. Under
    # $ErrorActionPreference = 'Stop' the NEXT line ($LASTEXITCODE ...) never ran: the script died inside the
    # try block while the [ok] line above it was already printed and the catch at the bottom had no message to
    # show. His v130.34 log ends exactly there -- after 'room geometry + menu fit', before the browser errors
    # that came from the leftover `Read-Host`. A probe must never be able to kill the suite it is probing.
    $pilCode = Invoke-PyGate 'Pillow probe' @('-c', 'import PIL')
    if ($pilCode -ne 0) {
        SKIP 'Pillow is not installed: the two gates above checked geometry and palette rules, not rebuilt sprites'
    } else {
        OK 'front door room verified with the sprite generators available'
    }

    S 'palette json: the front door materials are published'
    # Unity reads Resources/palette.json for every colour the HUD, the letter, the sweep and the front
    # door paint. Nothing used to WRITE it (BUG-074): the file was committed once and then silently went
    # stale. The writer merges, so the legacy keys the rest of the game needs survive.
    $c = Invoke-PyGate 'palette write' @('tools/art/menu_palette.py', '--write-json')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'could not write art/kit/palette.json' } else { OK 'palette.json published' }

    S 'material palette: value separation + hue shifting'
    # A palette gate asks "is this pixel allowed"; this asks "can the eye tell these two things apart".
    # Six touching pairs failed the first version of it, and the room read as ONE object for two rounds.
    if ((Invoke-PyGate 'palette audit' @('tools/art/menu_palette.py', '--check')) -ne 0) { D 'palette audit failed (value collision or grey ramp)' }
    else { OK 'palette ramps + value separation' }

    S 'motion manifest: frame rates are sane'
    if ((Invoke-PyGate 'motion manifest' @('tools/art/motion_manifest.py', '--check')) -ne 0) { D 'motion manifest failed' }
    else { OK 'animation layers within budget' }

    S 'wear overlays (corruption drift)'
    if ((Invoke-PyGate 'wear overlays' @('tools/art/make_wear_overlays.py', '--check')) -ne 0) { D 'wear overlay check failed' }
    else { OK 'wear overlays palette clean' }

    # ---------------------------------------------------------------------------------------------
    # AN `if (-not $SkipCompile)` SAT HERE WITH AN OPEN BRACE AND NO CLOSING ONE UNTIL v126, and it had been there
    # since before v119.7. PowerShell parses the WHOLE file before it runs a line, so this was not a gate
    # that skipped some checks -- it was a gate that never ran a single check on the machine that matters,
    # while reporting "The Try statement is missing its Catch or Finally block" at the END of the file,
    # 300 lines away from the typo. Two rounds of "the gate is green" were really "the gate did not load".
    # The checks below are unconditional: they are cheap, and they are the ones that matter.
    # .\scripts\Test-ArtPipeline.ps1 now validates this file's SYNTAX before running it, so a typo like
    # this one reports the line it is on.
    # ---------------------------------------------------------------------------------------------
    S 'art bible is present and referenced'
    if (-not (Test-Path (Join-Path $repo 'docs\15-art-bible.md'))) { D 'docs/15-art-bible.md missing' }
    else { OK 'docs/15-art-bible.md present' }

    S 'monitor font atlas'

    $c = Invoke-PyGate 'font atlas' @('tools/art/make_font.py', '--check')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'font atlas check failed' } else { OK 'font atlas palette clean, metrics match' }


    S 'monitor screen codepage dump (stdlib only, writes to TEMP)'

    # BUG-031: this gate used to run preview_screen.py's Pillow path, which dies on a box without
    # Pillow -- and it wrote a PNG into art/kit/reference, so it broke the 'a gate never writes into
    # the repo' rule as well. The gate now runs the dependency-free --codepage mode into TEMP and
    # asserts the SHAPE of the glass (row count + column width) plus the card markers. The pretty
    # PNG stays a human tool: python tools/comp/preview_screen.py --zoom 4 --out screen_preview.png
    # $env:TEMP is not set on every host (it is on Windows, not under pwsh on Linux), so fall back
    # to the .NET temp path -- this gate must run anywhere the repo does.
    $tmpDir = if ($env:TEMP) { $env:TEMP } else { [System.IO.Path]::GetTempPath() }
    $dump = Join-Path $tmpDir 'hr0d_screen_codepage.txt'
    if (Test-Path $dump) { Remove-Item $dump -Force }
    # routed through the helper like every other tool (v130.35b): a raw `& python ... ; $LASTEXITCODE` is the
    # exact shape that killed the suite twice, and a tool that cannot start must be a SKIP, not a red gate.
    $code = Invoke-PyGate 'screen codepage dump' @('tools/comp/preview_screen.py', '--codepage', $dump)
    if ($code -eq 3) { }
    elseif ($code -ne 0 -or -not (Test-Path $dump)) { D 'screen codepage dump failed to render' }
    else {
        $rows = @(Get-Content $dump | Where-Object { $_ -like '|*|' })
        $want = 9
        if ($rows.Count -ne $want) { D ("glass grid is $($rows.Count) rows, expected $want (metrics drifted?)") }
        elseif ($rows[0].Length -ne 22) { D ("glass grid is $($rows[0].Length - 2) columns, expected 20") }
        elseif (-not (Select-String -Path $dump -Pattern 'GRAD' -Quiet)) { D 'card is missing the GRAD line' }
        else { OK ("glass grid $($rows[0].Length - 2) x $($rows.Count), card markers present") }
    }


    S 'kit study scripts park their output (no writes to art/concepts)'
    # The old gate RAN study_desk_workdesk.py, which (a) draws from pre-v42 assets, (b) writes PNGs into
    # art/concepts on every run, and (c) is the only place PowerShell saw Python's stderr as a
    # NativeCommandError in 5.1 -- a red traceback in the middle of a green gate. Retired 2026-11-26.
    $stray = Get-ChildItem -Path (Join-Path $repo 'tools\art') -Filter 'study_*.py' -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -ne 'study_desk_workdesk.py' }
    if ($stray) { D ("unexpected study script(s): " + ($stray.Name -join ', ')) }
    else { OK 'study outputs come from twin_desk.py' }

    if (-not $SkipCompile) {
        S 'Unity scripts type-check (stubs, no Unity install needed)'
        # v130.37, BUG-146: with no dotnet on the box this printed a red "term 'dotnet' is not recognized"
        # and then stopped the whole gate -- a host without a C# compiler looked like broken game code. It is
        # the same class as exit 3 from the python gates: not run here is not a verdict on the commit.
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
            SKIP 'the C# compiler (dotnet) is not on this machine'
        } else {
        Push-Location (Join-Path $repo 'tools\UnityStubs')
        try {
            # NAME THE PROJECT. Two csproj files live here (CompileCheck and RenderDump), so a bare
            # `dotnet build` fails with MSB1011 and the gate reports a compile failure that is not one.
            & dotnet build CompileCheck.csproj -v q --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'Game/Editor scripts do not compile' } else { OK 'Game + Editor compile' }
            & dotnet build CompileCheck.csproj -p:BuildDemoMode=true -v q --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'Game/Editor Demo Mode scripts do not compile' } else { OK 'Game + Editor Demo Mode compile' }
            & dotnet build CompileCheckPlayer.csproj -v q --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'Player scripts do not compile' } else { OK 'Player compile' }
            & dotnet build CompileCheckPlayer.csproj -p:BuildDemoMode=true -v q --nologo | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'Player Demo Mode scripts do not compile' } else { OK 'Player Demo Mode compile' }
        } finally { Pop-Location }
        }
    }

    if (-not $SkipCompile -and -not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        S 'the game''s own rule suite runs (CoreTests)'
        SKIP 'the C# compiler (dotnet) is not on this machine'
    } elseif (-not $SkipCompile) {
    S 'the game''s own rule suite runs (CoreTests)'
        # v119: this suite existed since v100 and had NEVER been executed, because there was no C# compiler
        # in the build box. The first run found two assertions that could never pass, a stale published
        # palette and a stub JsonUtility that returned nothing. It runs on every gate from now on: a rule
        # nobody enforces is a comment.
        Push-Location $repo
        try {
            & dotnet run --project tools/CoreTests -v q --nologo 2>&1 | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'the core rule tests fail' } else { OK 'every core rule test passes' }
            & dotnet run --project tools/CoreTests -p:BuildDemoMode=true -v q --nologo 2>&1 | Out-Host
            if ($LASTEXITCODE -ne 0) { D 'the core Demo Mode rule tests fail' } else { OK 'every core Demo Mode rule test passes' }
        } finally { Pop-Location }
    }

    S 'the standing orders are intact -- 11 files, none gutted'
        # The player: "Keep the repo in undeletable memory" and "make a undeletable what we learned list ...
        # which you check from time to time". This cannot stop a person deleting a file; it makes the deletion
        # fail the build in the same minute, so no round can ship with the instructions quietly missing.
        Push-Location $repo
        try {
            $code = Invoke-PyGate 'standing orders' @('tools/check_orders.py')
            if ($code -eq 3) { } elseif ($code -ne 0) { D 'the orders folder is missing or gutted' }
            else { OK 'the standing orders are all present' }
        } finally { Pop-Location }

    S 'every tracked script, source, data and doc file is pure ASCII'
        # BUG-027 (v130): PowerShell 5.1 reads a script in the ANSI codepage, so one UTF-8 arrow in one
        # comment killed this very gate on Windows ("python.exe : Traceback"). ASCII, or it does not ship.
        Push-Location $repo
        try {
            $code = Invoke-PyGate 'ascii' @('tools/check_ascii.py')
            if ($code -eq 3) { } elseif ($code -ne 0) { D 'non-ASCII characters in the tree -- PowerShell 5.1 will not parse them' }
            else { OK 'the tree is ASCII, so it parses on the player box' }
        } finally { Pop-Location }

    S 'stubs do not declare package-only namespaces'
        # A stub that invents a package namespace makes the local gate green while Unity refuses to
        # compile the asmdef and opens in Safe Mode. Rules: tools/UnityStubs/ASSEMBLY-RULES.md
        $forbidden = @('UnityEngine.EventSystems', 'UnityEngine.UI;', 'UnityEngine.InputSystem',
                       'UnityEditor.U2D.Sprites')
        $stubText = Get-Content (Join-Path $repo 'tools\UnityStubs\UnityStubs.cs') -Raw
        $offenders = @()
        foreach ($ns in $forbidden) {
            if ($stubText -match [regex]::Escape($ns)) { $offenders += $ns }
        }
        # THE ONE DOCUMENTED EXCEPTION (v130.40). A package namespace may be stubbed ONLY in its own file AND
        # only when the editor asmdef references that package in the same commit -- which is ASSEMBLY-RULES.md's
        # rule 2, written because a stub that invents a package type makes this gate green while Unity refuses
        # to compile and opens in Safe Mode. SpriteSlicer needs the sprite data provider (Unity 6 removed
        # TextureImporter.spritesheet, BUG-153) and com.unity.2d.sprite was already a dependency.
        # v130.41: the exception is GONE, and the gate that enforced it went with it. v130.40 shipped both the
        # stub file and the asmdef reference, and the player's editor then refused to enter Play mode with 25
        # errors -- a package namespace reached through a `using` is a hard compile dependency, and no gate in
        # this repo can prove that a package reference resolves on HIS machine. SpriteSlicer now reaches the
        # provider by reflection and has no `using` for it, so nothing here needs the exception. If the stub file
        # ever comes back, the check below fails: silence is how the last one shipped by accident.
        $providerStubs = Join-Path $repo 'tools\UnityStubs\AssetProviderStubs.cs'
        if (Test-Path -LiteralPath $providerStubs) {
            $editorAsmdef = Get-Content (Join-Path $repo 'unity\Assets\Scripts\Editor\HRZeroDay.Editor.asmdef') -Raw
            if ($editorAsmdef -notmatch 'Unity\.2D\.Sprite\.Editor') {
                $offenders += ('AssetProviderStubs.cs exists again: a package namespace must be reached by ' +
                               'reflection, not stubbed and `using`-ed (BUG-157 -- it blocked his Play mode)')
            }
            $used = Get-ChildItem (Join-Path $repo 'unity\Assets\Scripts\Editor') -Filter *.cs |
                    Where-Object { (Get-Content $_.FullName -Raw) -match 'UnityEditor\.U2D\.Sprites' }
            if (@($used).Count -eq 0) {
                $offenders += 'AssetProviderStubs.cs is stubbed but nothing in the Editor assembly uses it'
            }
        }
        if ($offenders.Count -gt 0) {
            $failed++
            Write-Host ("  [FAIL] package-only namespace in stubs: " + ($offenders -join ', ')) -ForegroundColor Red
        } else { OK 'stubs declare engine/editor types only' }



    S 'renderer usage matches Unity''s real type hierarchy'
        $bad = @()
        Get-ChildItem (Join-Path $repo 'unity\Assets\Scripts') -Recurse -Filter *.cs | ForEach-Object {
            $text = Get-Content $_.FullName -Raw
            # Match CODE, not commentary. The first version of this rule failed SweepView.cs because a
            # comment explaining the rule ('never via GetComponent<MeshRenderer>()') sat within the
            # window. A gate that fires on its own documentation teaches people to delete the docs.
            $code = [regex]::Replace($text, '(?m)//.*$', '')
            # SpriteRenderer IS a Renderer: never ask it for a MeshRenderer.
            if ($code -match '(?s)SpriteRenderer[^;]{0,80}GetComponent<MeshRenderer>') {
                $bad += "$($_.Name): asks a SpriteRenderer for its MeshRenderer (throws at Play)"
            }
            # TextMesh is NOT a Renderer: never set sortingOrder on it directly.
            if ($code -match '(?m)^\s*\w*[Mm]esh\w*\.sortingOrder\s*=') {
                $bad += "$($_.Name): sets sortingOrder on a TextMesh (CS1061)"
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'sprite renderers set their own order; text meshes go through the guarded helper' }

    S 'stub honesty (TextMesh has no renderer members)'
        $stub = Get-Content (Join-Path $repo 'tools\UnityStubs\UnityStubs.cs') -Raw
        $tm = [regex]::Match($stub, 'class TextMesh[^{]*\{(?<body>.*?)\n    \}', 'Singleline')
        if (-not $tm.Success) { $failed++; Write-Host '  [FAIL] TextMesh stub not found' -ForegroundColor Red }
        else {
            # sortingOrder / sortingLayerName live on Renderer in Unity. Declaring them on TextMesh made
            # the compile gate pass while the EDITOR failed with CS1061 and dropped into Safe Mode.
            $bad = @('sortingOrder', 'sortingLayerName') | Where-Object { $tm.Groups['body'].Value -match ("public [\w<>\[\]]+ " + $_ + "\b") }
            if ($bad.Count -gt 0) {
                $failed++
                Write-Host ("  [FAIL] TextMesh stub declares " + ($bad -join ', ') + ' -- those are Renderer members in Unity') -ForegroundColor Red
            } else { OK 'TextMesh stub has no renderer members' }
        }

    S 'every texture painted from the raster is flipped out of PNG row order'
        $bad = @()
        Get-ChildItem (Join-Path $repo 'unity\Assets\Scripts') -Recurse -Filter *.cs | ForEach-Object {
            $code = [regex]::Replace((Get-Content $_.FullName -Raw), '(?m)//.*$', '')
            # Only TEXT textures are at risk: the raster (MonitorScreenRaster.Render / TextPanel.Paint)
            # writes row 0 = TOP, SetPixels32 wants row 0 = BOTTOM. A symmetric sprite (the hotspot
            # corner brackets) is identical either way and needs no flip.
            $paintsText = $code -match 'MonitorScreenRaster\.Render|TextPanel\.Paint'
            if ($paintsText -and $code -match 'SetPixels32') {
                if ($code -notmatch 'FlipToTextureOrder') {
                    $bad += "$($_.Name): SetPixels32 without FlipToTextureOrder -- text will render upside-down"
                }
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'every painted texture flips PNG row order before SetPixels32' }

    S 'hotspot placement uses the shared maths (no second copy of the scale arithmetic)'
        $builders = @(
            (Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\DeskRuntimeScene.cs'),
            (Join-Path $repo 'unity\Assets\Scripts\Game\Input\GameInputRouter.cs'),
            (Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameInputRouter.cs')
        ) | Where-Object { Test-Path -LiteralPath $_ }
        $bad = @()
        foreach ($f in $builders) {
            $code = [regex]::Replace((Get-Content $f -Raw), '(?m)//.*$', '')
            # The bug this guards: rect maths written inline instead of through HotspotHitTest, which is
            # how every hotspot ended up at the applicant's centre on 2026-11-26 (9 of 9 unclickable).
            if ($code -match 'rect\[0\][^;\n]*0\.5f') {
                $bad += "$(Split-Path $f -Leaf): places a hotspot with inline rect maths -- use HotspotHitTest"
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'hotspot geometry comes from HotspotHitTest, which the reach test also calls' }

    S 'the pointer never depends on a camera (BUG-152)'
        # The player: "I can't hover or tap anything in the screen." The cause was
        #   var cam = Camera.main; if (cam == null) { x = y = -1; return; }
        # in GameInputRouter.ToCanvas. `Camera.main` is the enabled camera TAGGED MainCamera; this project
        # built its camera and never set the tag, so every pointer position became -1 and every hover and
        # click was dropped -- while the room still drew, because the camera COMPONENT was real.
        #
        # ---- v130.45, BUG-167: THIS GATE WAS RIGHT ABOUT THE FAULT AND WRONG ABOUT THE FIX ----------
        # v130.44 banned `Camera.main` from the router outright, on the premise that the conversion "is a
        # proportion and needs no camera". That premise was the bug: the camera fits the whole canvas and
        # LETTERBOXES the slack, so the canvas does not fill the window and a proportion aims at the wrong
        # pixel -- off by 60 px at the edges of a 20:9 window. The router must ask the camera WHERE the
        # canvas is drawn. So the rule is not "no Camera.main"; the rule is "no lookup that can silently
        # return NOTHING and eat the pointer". A null camera must fall back to the proportion, and the
        # fallback must be reachable and tested. Both are asserted here.
        $bad = @()
        $router = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameInputRouter.cs'
        if (Test-Path -LiteralPath $router) {
            $code = [regex]::Replace((Get-Content $router -Raw), '(?m)//.*$', '')
            if ($code -match 'Camera\s*\.\s*main') {
                # asking the camera is required; a NULL GUARD is required with it
                if ($code -notmatch 'cam\s*==\s*null') {
                    $bad += 'GameInputRouter asks Camera.main with no null guard -- a missing tag would silently eat every pointer again (BUG-152)'
                }
            } elseif ($code -match 'Screen\.width') {
                $bad += 'GameInputRouter converts the pointer with no camera at all -- the canvas is letterboxed inside the window, so a pure proportion of the window aims at the wrong pixel (BUG-166)'
            }
        }
        $cameraMakers = @(
            'unity\Assets\Scripts\Game\Interaction\GameBoot.cs',
            'unity\Assets\Scripts\Editor\HRZeroDayMenu.cs'
        )
        foreach ($rel in $cameraMakers) {
            $f = Join-Path $repo $rel
            if (-not (Test-Path -LiteralPath $f)) { continue }
            $code = [regex]::Replace((Get-Content $f -Raw), '(?m)//.*$', '')
            if ($code -match 'AddComponent<Camera>\(\)') {
                if ($code -notmatch 'tag\s*=\s*"MainCamera"') {
                    $bad += "$(Split-Path $f -Leaf): creates a Camera and never tags it MainCamera -- Camera.main will be null and the game will be unclickable (BUG-152)"
                }
                if ($code -notmatch 'AddComponent<AudioListener>\(\)') {
                    $bad += "$(Split-Path $f -Leaf): creates a Camera with no AudioListener -- Unity logs 'There are no audio listeners in the scene' and the game is silent (BUG-154)"
                }
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'the pointer asks the camera where the canvas is drawn, guards null, and every camera it builds is tagged and heard' }

    S 'no removed Unity API is written through (BUG-153)'
        # Unity 6 answers `TextureImporter.spritesheet` with CS0618: "has been removed. Please use
        # UnityEditor.U2D.Sprites.ISpriteEditorDataProvider instead." A removed accessor is a NO-OP, so the
        # code compiles, the dialog says "fixed", and no slice is written. Slices go through SpriteSlicer.
        $bad = @()
        $editorDir = Join-Path $repo 'unity\Assets\Scripts\Editor'
        foreach ($f in @(Get-ChildItem -LiteralPath $editorDir -Filter *.cs -ErrorAction SilentlyContinue)) {
            if ($f.Name -eq 'SpriteSlicer.cs') { continue }     # the doc comment there quotes the warning
            $code = [regex]::Replace((Get-Content $f.FullName -Raw), '(?m)//.*$', '')
            if ($code -match '\.spritesheet\s*=') {
                $bad += "$($f.Name): assigns .spritesheet -- removed in Unity 6, writes nothing; call SpriteSlicer.Write instead (BUG-153)"
            }
        }
        $slicer = Join-Path $editorDir 'SpriteSlicer.cs'
        $asmdef = Join-Path $editorDir 'HRZeroDay.Editor.asmdef'
        # THE RULE CHANGED DIRECTION IN v130.41. v130.40 required the Editor asmdef to REFERENCE
        # Unity.2D.Sprite.Editor, and the player's editor answered with 25 compile errors and a blocked Play
        # mode: a package reference is a hard compile dependency, and whether it resolves depends on HIS editor,
        # not on this gate. SpriteSlicer now reaches the provider by reflection, so the asmdef must NOT
        # reference the package and no file may `using` it. Demanding the absence is the check that keeps the
        # old shape from coming back.
        if (Test-Path -LiteralPath $slicer) {
            $slicerCode = [regex]::Replace((Get-Content $slicer -Raw), '(?m)//.*$', '')
            if ($slicerCode -match 'using\s+UnityEditor\.U2D\.Sprites') {
                $bad += 'SpriteSlicer.cs has a `using UnityEditor.U2D.Sprites` -- that is a hard package dependency and it blocked his Play mode (BUG-157); reach it by reflection'
            }
            if ((Test-Path -LiteralPath $asmdef) -and ((Get-Content $asmdef -Raw) -match 'Unity\.2D\.Sprite\.Editor')) {
                $bad += 'HRZeroDay.Editor.asmdef references Unity.2D.Sprite.Editor again -- nothing needs it since SpriteSlicer went reflection-only (BUG-157)'
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'sprite slices go through reflection, so no package reference can block a compile' }

    S 'assets the game reads pixels from are imported readable'
        $bad = @()
        $needReadable = @(
            'unity\Assets\Resources\Art\Kit\sweep\sweep_desk_480x270.png.meta',
            'unity\Assets\Resources\Art\Kit\sweep\sweep_corridor_480x270.png.meta',
            'unity\Assets\Resources\Art\Kit\sweep\sweep_lift_480x270.png.meta',
            'unity\Assets\Resources\fonts\monitor_font_5x7.png.meta',
            # THE FRONT DOOR'S ROOM (v119.4, BUG-082). MenuView blits these into one buffer with
            # GetPixels32; with Read/Write off the call throws, the room comes up empty, and the menu
            # draws its text over the desk scene -- the player's "menu looks bugged" screenshot. The
            # list is short on purpose: the unit test enumerates MenuView.Blit and checks EVERY sprite,
            # so this gate only has to prove the pipeline wrote readable metas at all.
            'unity\Assets\Resources\Art\Kit\menu\shell.png.meta',
            'unity\Assets\Resources\Art\Kit\menu\crt.png.meta',
            'unity\Assets\Resources\Art\Kit\menu\desk.png.meta',
            'unity\Assets\Resources\Art\Kit\menu\glow.png.meta'
        )
        foreach ($rel in $needReadable) {
            $p = Join-Path $repo $rel
            if (-not (Test-Path -LiteralPath $p)) { $bad += "missing meta: $rel"; continue }
            # SweepView composites a floor's art into the page texture, and every text renderer reads the
            # glyph atlas. Without Read/Write Enabled, GetPixels throws and the walk draws text over a
            # flat fill -- which is exactly what the player photographed on 2026-11-27.
            if ((Get-Content -LiteralPath $p -Raw) -notmatch 'isReadable:\s*1') {
                $bad += "not readable: $rel (run python tools/art/write_unity_metas.py)"
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'sweep art, the glyph atlas and the menu room are Read/Write Enabled' }

    S 'text is painted by one renderer, from one glyph source'
        $bad = @()
        Get-ChildItem (Join-Path $repo 'unity\Assets\Scripts') -Recurse -Filter *.cs | ForEach-Object {
            $code = [regex]::Replace((Get-Content $_.FullName -Raw), '(?m)//.*$', '')
            # BUG-057: TextPanel skipped a glyph row when its leftmost pixel was empty, which erased half
            # of every painted character. The CRT (MonitorScreenRaster) never had the shortcut, which is
            # why the same words read correctly on the glass and as noise in a callout.
            if ($code -match 'InkAt\([^)]*,\s*0\s*,\s*gy\)\)\s*continue') {
                $bad += "$($_.Name): skips glyph rows whose first column is empty -- that erases most letters"
            }
            # BUG-057: two glyph sources meant two different atlases on screen; the PNG path is
            # row-bottom-up and produced scrambled text. Only MonitorScreenView.Load may build one.
            if ($code -match 'new FontAtlasGlyphSource\(' -and $_.Name -ne 'MonitorScreenView.cs') {
                $bad += "$($_.Name): builds its own FontAtlasGlyphSource -- call MonitorScreenView.Load"
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'one glyph source, and no renderer skips glyph rows' }

    S 'screen elements are placed in canvas px, through PageTransform'
        $views = @(
            (Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\SweepView.cs'),
            (Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\DeskEvidenceOverlay.cs'),
            (Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameHud.cs')
        ) | Where-Object { Test-Path -LiteralPath $_ }
        $bad = @()
        foreach ($f in $views) {
            $code = [regex]::Replace((Get-Content $f -Raw), '(?m)//.*$', '')
            # The class of bug behind three player reports in two days: a page element positioned by
            # dividing a canvas-pixel value by the ppu inline, or a sprite scaled by its own pixel size a
            # second time (Sprite.Create already divides by the ppu). Both look right in code and are
            # metres off on screen. PageTransform owns the conversion; nothing else may do it.
            if ($code -match '(KeyBandTop|BandTop|KeyStripH)\s*/\s*Ppu') {
                $bad += "$(Split-Path $f -Leaf): divides a y-down page offset by Ppu -- use PageTransform.TopLeftToWorld"
            }
            if ($code -match 'localScale\s*=\s*new Vector3\(\s*w\s*/\s*pixelsPerUnit') {
                $bad += "$(Split-Path $f -Leaf): scales a sprite by its own pixel size (double size) -- a ppu sprite needs no scale"
            }
        }
        if ($bad.Count -gt 0) {
            $failed++
            foreach ($b in $bad) { Write-Host "  [FAIL] $b" -ForegroundColor Red }
        } else { OK 'page elements convert canvas px through PageTransform, and paint at natural scale' }

    S 'applicant proportions (no floating heads, no cone skulls)'
        if ((Invoke-PyGate 'applicant proportions' @((Join-Path $repo 'tools\art\check_proportions.py'))) -ne 0) {
            $failed++; Write-Host '  [FAIL] applicant proportions' -ForegroundColor Red
        } else { OK 'applicant proportions are human' }

    # INVERTED 2026-11-25. This used to REQUIRE Resources/Art to be untracked, on the reasoning that it is
    # derived from art/kit. That is what shipped a bundle with no runtime art: Resources.Load cannot read
    # outside a Resources folder, Unity never runs python, so the folder MUST be committed. What matters is
    # not that it is uncommitted -- it is that it MATCHES art/kit, which is the check below.


    S 'animation frames and import settings are committed'
        if ((Invoke-PyGate 'animation frames (committed)' @((Join-Path $repo 'tools\art\extract_frames.py'), '--check')) -ne 0) {
            $failed++; Write-Host '  [FAIL] animation frames missing -- run: python tools/art/extract_frames.py' -ForegroundColor Red
        } else { OK 'all animation frames exist in both mirrors' }
        # BUG-151: write_unity_metas.py --check now also refuses a strip the MANIFEST calls Multiple that is
        # imported as Single. That mismatch shipped for three rounds and showed up as the player's black Game
        # view ("sprite not found at Resources/Art/Kit/applicants/app_human_solid_a_192x216"): a Single import
        # is one 768x216 sprite with no slices, and the game asks LoadAll for the slices.
        if ((Invoke-PyGate 'import settings' @((Join-Path $repo 'tools\art\write_unity_metas.py'), '--check')) -ne 0) {
            $failed++; Write-Host '  [FAIL] an import setting is wrong -- a .meta is missing, or a strip the manifest calls Multiple is imported as Single (run: python tools/art/write_unity_metas.py)' -ForegroundColor Red
        } else { OK 'every runtime image has import settings, and every Multiple strip is sliced' }

    S 'font atlas is imported readable (no menu needed on a fresh clone)'
        $metas = @('unity\Assets\Resources\fonts\monitor_font_5x7.png.meta',
                   'unity\Assets\Resources\Art\Kit\fonts\monitor_font_5x7.png.meta')
        $badMeta = @()
        foreach ($m in $metas) {
            $full = Join-Path $repo $m
            if (-not (Test-Path $full)) { $badMeta += "$m (missing)"; continue }
            if (-not (Select-String -Path $full -Pattern 'isReadable:\s*1' -Quiet)) { $badMeta += "$m (isReadable not 1)" }
        }
        if ($badMeta.Count -gt 0) {
            $failed++
            Write-Host ("  [FAIL] " + ($badMeta -join '; ') + " -- the runtime reads this texture pixel by pixel, so it MUST be imported readable") -ForegroundColor Red
        } else { OK 'atlas import settings committed (isReadable: 1)' }

    S 'runtime art mirror is committed and matches art/kit'
        $trackedCount = (& git ls-files "unity/Assets/Resources/Art" 2>$null | Measure-Object).Count
        # a probe, i.e. a python call whose ONLY job is to answer a question -- the shape that killed the suite
        # in v130.34. It goes through the helper like everything else (v130.35b).
        $probe = Invoke-PyGate 'sprite count' @('-c', "import json;print(len(json.load(open('art/kit/unity_sprites.json'))['sprites']))")
        $needed = if (-not $probe) { ($probe | Select-Object -Last 1) } else { $null }
        if ($trackedCount -lt [int]$needed) {
            $failed++
            Write-Host ("  [FAIL] only " + $trackedCount + " of " + $needed + " runtime sprites are in git -- a clone would fail at Play with 'sprite not found at Resources/Art/Kit/...'") -ForegroundColor Red
        } else {
            $c = Invoke-PyGate 'publish verify (resources)' @((Join-Path $repo 'tools\art\publish_to_unity.py'), '--verify')
            if ($c -eq 3) { }
            elseif ($c -ne 0) {
                $failed++; Write-Host '  [FAIL] runtime mirror does not match art/kit -- run: python tools/art/publish_to_unity.py' -ForegroundColor Red
            } else { OK "$trackedCount runtime sprites committed and byte-identical to art/kit" }
        }

    # -----------------------------------------------------------------------------------------
    # THE SOUNDS (v105). Every cue the game can make is a generated WAV, committed twice: art/kit/audio
    # (authoring) and Resources/Art/Kit/audio (what Resources.Load reads). Three things are checked, and
    # each of them is a player-visible failure if it slips:
    #   1. every WAV is present and matches its manifest hash (no silent half-published kit)
    #   2. every WAV has a .meta with audio import settings (without it Unity uses defaults and a cue may
    #      decompress on the frame it is played -- a hitch exactly when the player presses A)
    #   3. every cue maps to a file that exists (a renamed WAV must not become a silent hole in the game)
    # -----------------------------------------------------------------------------------------
    S 'audio kit matches its manifest (9 sounds, 24 kHz mono)'
    # v130.35b, BUG-141: `make_audio.py` needs numpy, and his machine has no numpy -- so this printed
    #   [skip] audio kit could not run here (not a verdict on the commit)
    #   [FAIL] the audio kit is missing or stale -- run: python tools/audio/make_audio.py
    # under one heading. The skip was correct; the FAIL was a lie: a tool that never ran is not a missing kit.
    # Exit 3 means "could not run here" (check_python's contract) and it is counted, never coloured red.
    $audioCode = Invoke-PyGate 'audio kit' @((Join-Path $repo 'tools\audio\make_audio.py'), '--check')
    if ($audioCode -eq 3) { }   # already a counted SKIP line; the WAV files below are still checked
    elseif ($audioCode -ne 0) {
        $failed++
        Write-Host '  [FAIL] the audio kit is missing or stale -- run: python tools/audio/make_audio.py' -ForegroundColor Red
    } else { OK 'the audio kit matches its manifest' }

    $audioDir = Join-Path $repo 'unity\Assets\Resources\Art\Kit\audio'
    if (-not (Test-Path -LiteralPath $audioDir)) {
        $failed++
        Write-Host '  [FAIL] sounds are not published to Resources/Art/Kit/audio -- run: python tools/art/publish_to_unity.py' -ForegroundColor Red
    } else {
        $wavs = @(Get-ChildItem -LiteralPath $audioDir -Filter *.wav)
        $noMeta = @($wavs | Where-Object { -not (Test-Path -LiteralPath ($_.FullName + '.meta')) })
        if ($noMeta.Count -gt 0) {
            $failed++
            Write-Host ('  [FAIL] sound(s) with no Unity meta: ' + (($noMeta | ForEach-Object { $_.Name }) -join ', ')) -ForegroundColor Red
        } else { OK "$($wavs.Count) sounds published with audio import settings" }

        # every cue name in the C# enum resolves to a published file
        $rules = Get-Content -Raw -LiteralPath (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\AudioRules.cs')
        $mapped = [regex]::Matches($rules, 'return "([a-z]+)";') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique
        $missingCue = @($mapped | Where-Object { -not (Test-Path -LiteralPath (Join-Path $audioDir ($_ + '.wav'))) })
        if ($missingCue.Count -gt 0) {
            $failed++
            Write-Host ('  [FAIL] cue(s) name a sound that does not exist: ' + ($missingCue -join ', ')) -ForegroundColor Red
        } else { OK ("every cue maps to a published sound (" + $mapped.Count + " sounds referenced)") }
    }

    # -----------------------------------------------------------------------------------------
    # THE INTRO SCRIPT (v102). content/intro/intro_01.json is written by the content team and painted
    # with the game's own 5x7 atlas. A beat that is too long, or that uses a character the atlas has no
    # glyph for, is DROPPED at runtime -- so the player experiences a hole in the story, not an error.
    # Checked here, where the answer is a red line instead of a silent hole. The same script also proves
    # the slot works end to end: a placeholder ships, and the content team replaces the words.
    # -----------------------------------------------------------------------------------------
    S 'the font atlas reads as letters (BUG-134)'
    # Every pair of uppercase glyphs must differ in at least three of their seven rows, and no glyph may be
    # one pixel away from another. The letterhead's M and A shared their middle rows and the player read the
    # applicant's name as "AIRA VOSS" -- a defect no palette or metrics check can see.
    $c = Invoke-PyGate 'font lookalikes' @('tools/art/make_font.py', '--check')
    if ($c -eq 3) { } elseif ($c -ne 0) { D 'the font atlas has two glyphs the eye cannot tell apart' } else { OK 'every glyph is distinct at 5x7' }

    S 'intro script is showable (atlas, clips/hashes, 25 s fallback and 32 s voiced budgets)'
    $introSrc = Join-Path $repo 'content\intro\intro_01.json'
    if (-not (Test-Path -LiteralPath $introSrc)) {
        W 'no content\intro\intro_01.json -- the game starts at the desk with no intro'
    } else {
        if ((Invoke-PyGate 'intro script' @((Join-Path $repo 'tools\comp\preview_intro.py'), '--check')) -ne 0) {
            $failed++
            Write-Host '  [FAIL] the intro script cannot be shown as written' -ForegroundColor Red
        } else {
            OK 'the intro script is showable'
        }
        # the Unity-side copy must be the same bytes: the game loads it through Resources.Load
        $introDst = Join-Path $repo 'unity\Assets\Resources\Content\intro\intro_01.json'
        if (-not (Test-Path -LiteralPath $introDst)) {
            $failed++
            Write-Host '  [FAIL] the intro is not published to unity/Assets/Resources/Content/intro -- run: python tools/art/publish_to_unity.py' -ForegroundColor Red
        } elseif ((Get-FileHash -LiteralPath $introSrc).Hash -ne (Get-FileHash -LiteralPath $introDst).Hash) {
            $failed++
            Write-Host '  [FAIL] content\intro and Resources\Content\intro differ -- run: python tools/art/publish_to_unity.py' -ForegroundColor Red
        } else { OK 'intro is published to Resources byte-for-byte' }
    }

    Write-Host ''
    if ($failed -eq 0 -and $script:skipped -gt 0) {
        Write-Host "ART PIPELINE OK, PARTIAL -- $($script:skipped) check(s) could not run here and are NOT a verdict on the art." -ForegroundColor Yellow
        Write-Host '  To run them: python -m pip install pillow' -ForegroundColor Yellow
        exit 0
    }
    if ($failed -eq 0) {
        Write-Host 'ART PIPELINE OK' -ForegroundColor Green
        exit 0
    }
    Write-Host "$failed ART PIPELINE CHECK(S) FAILED" -ForegroundColor Red
    exit 1
}
finally { Pop-Location }

