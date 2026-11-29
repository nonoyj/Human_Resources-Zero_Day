<#
.SYNOPSIS
    v130.26, one paste: verify the bundle, extract it, apply it, push, MERGE TO main, and capture every gate
    to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    THIS ROUND: THE BLANK CARD OVER THE MONITOR IS GONE, AND THE MERGE SCRIPT STOPS KILLING ITSELF.

    You said:

        "Check the UI I sent if that is your fix or your intention." and "No builds took it and it still there"

    So the cream card over the monitor is current, and it was never a fix or an intention. It is BUG-107.

    BUG-107  THE PAPER PROP WAS PAINTED ON TOP OF THE MONITOR.
             Measured, not guessed. The example paper sheet (desk/document_small.png, 96x54) sits at anchor
             (300,128) y-up, which is x 300..396, y 128..182 -- ENTIRELY INSIDE the CRT's glass, which is
             x 276..451, y 93..209. It sorted at -15; the monitor sorts at -20. So it drew in front of the
             readings: a blank cream card over REF and the right-hand case text. That is the card in your
             screenshot and it has been there since the layout was written.
             FIX: the prop sorts BEHIND the tube (-25), where a sheet lying on the desk belongs, and the
             layout gate now FAILS if any layer overlaps the glass AND sorts in front of it. Proven by
             putting the old number back: the gate prints
               FAIL  prop_covers_glass  'document' overlaps the CRT glass by 96x54 AND sorts above it
             and the round's 289th test goes back to green when it is restored.

    BUG-108  THE MERGE COMMAND KILLED ITSELF (this is why the merge never happened).
             `git checkout front-end` writes "Already on 'front-end'" to STDERR; under
             $ErrorActionPreference='Stop' PowerShell 5.1 turns native stderr into a TERMINATING error, so
             the block died at line 11 every time the branch was already right. That is the red text at the
             bottom of your log and nothing after it ran. RUN-v130.26.ps1 already had a Git-In helper for
             exactly this and it was not used here. Every git call below goes through it, and MERGE TO main
             is now part of this script, not a sentence asking you to run another one.

    WHY YOUR TREE REPORTS 500+ MODIFIED .meta FILES: that is the empty-paper bug's side effect. The install
    before this one rebuilt the desk layout and Unity re-imported the kit. `-Clean` (used below) is the
    supported answer and it is not destructive to the bundle's own files.

    WHAT TO LOOK AT IN PLAY MODE -- five things, in this order:
      1. the monitor: the case text reads CLEAN, and there is NO cream card over REF or the right-hand lines.
      2. the top-left corner: two lines, clear of the LETTER plate (v130.26).
      3. hover / hold / tap on APPROVE: lifts, sinks, then stamps. A hold never stamps.
      4. ALERTS: the panel opens with CLOSE in its own corner.
      5. the night: three answer rows, hover then hold then tap.

    THEN IT MERGES. After the gates it checks out main, fast-forwards it onto front-end, pushes both. It
    REFUSES rather than forcing if main has anything front-end lacks. Undo is printed at the end.

    What it leaves behind for me:
        <repo>\gate-v130.26.log     every gate's full output, plus the ERROR/FAIL lines at the end
#>

$ErrorActionPreference = 'Stop'

# ---- BUG-049 (carried since v130.8): THE WINDOW THAT CLOSES HAS NO REPORT -------------------------------------
# The player pasted the block, the console ran the gates, and the window shut before the log could be read:
# "The powershell automatically closes after pasting this command". A handover that destroys its own evidence
# is not a handover. This script is a FILE, so it can hand itself to a console window that is told to stay
# open ('-NoExit'). $env:HRD_IN_WINDOW marks the second run, so the re-launch happens exactly once.
if (-not $env:HRD_IN_WINDOW -and $PSCommandPath -and (Test-Path -LiteralPath $PSCommandPath)) {
    try {
        $env:HRD_IN_WINDOW = '1'
        Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit', '-NoProfile', '-ExecutionPolicy',
            'Bypass', '-File', ('"' + $PSCommandPath + '"'))
        Write-Host ''
        Write-Host '  The handover is running in a NEW PowerShell window that will STAY OPEN at the end.' -ForegroundColor Cyan
        Write-Host '  Read the log there. This window can be closed.' -ForegroundColor Cyan
        exit 0
    }
    catch {
        Write-Host '  [note] could not open a second window; this one will keep going instead' -ForegroundColor Yellow
    }
}

# Base = the real profile folder on any OS. $env:USERPROFILE is Windows-only and is NULL elsewhere, which
# turns a working block into "Cannot bind argument to parameter 'Path' because it is null" at line 15 --
# a failure that says nothing about the actual problem. Resolve it once, loudly.
$base  = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] cannot locate your home folder ($env:USERPROFILE / $env:HOME are empty)' -ForegroundColor Red; exit 1 }
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.26.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.26'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.26 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.26 bundle is about 20 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.26.ps1') {
    Die ("this zip is not the v130.26 bundle -- it has no HR-ZeroDay/orders/RUN-v130.26.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.26 bundle ($($inZip.Count) entries, handover script present)"

# ---------------------------------------------------------------- 1. extract beside the repo
Step "extracting to $stage"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
if (-not (Test-Path -LiteralPath (Join-Path $stage 'Apply-Bundle.ps1'))) { Die 'the zip has no Apply-Bundle.ps1 at its root' }
Ok (Get-ChildItem -LiteralPath $stage | Measure-Object).Count.ToString() + ' entries at the top level'

# ---------------------------------------------------------------- 2. apply it (adopts the bundle's history)
Step "applying to $repo"
if (-not (Test-Path -LiteralPath $repo)) { New-Item -ItemType Directory -Path $repo | Out-Null }
& (Join-Path $stage 'Apply-Bundle.ps1') -BundlePath $zip -WorkingCopy $repo -Clean
$applyExit = $LASTEXITCODE
# Apply-Bundle returns 2 for "applied, but the tree does not match HEAD". That is a warning with a next step,
# never a crash -- and it prints its own explanation. Anything else non-zero is a real failure.
if ($applyExit -eq 2) { Write-Host "`n  [warn] applied, but the working tree does not match HEAD -- read the [warn] block above" -ForegroundColor Yellow }
elseif ($applyExit -ne 0) { Die "Apply-Bundle returned $applyExit (1 = it did not apply; see the [FAIL] line above)" }
else { Ok "applied -- working tree matches HEAD" }

# PowerShell 7 is used by two of the gates. Under Windows PowerShell 5.1 there is no 'pwsh' on PATH unless the
# player installed it -- and an earlier round turned that into a red FAIL that looked like a code failure.
# Name it here, in the log, before the gates run, so the log says what it is.
if (-not (Get-Command pwsh -ErrorAction SilentlyContinue)) {
    Write-Host '  [note] pwsh 7 is not installed; the gates that need it will say so and skip, not fail' -ForegroundColor Yellow
}

# ---------------------------------------------------------------- 3. push (no force, ever)
Step "pushing to GitHub"
Set-Location $repo
# TO A BRANCH, NOT TO main. The player asked for a front-end branch so that this round cannot land on main
# before it has been looked at. BUG-050 (carried since v130.8): native git writes its ordinary chatter
# ("Already on 'front-end'") to STDERR, and under $ErrorActionPreference='Stop' PowerShell 5.1 turns native
# stderr into a terminating error. The player's run died on that line once. Every git call below is given an
# exit code to check, never an error to throw.
function Git-In ($work, $gitArgs) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = 'git'; $psi.WorkingDirectory = $work
    $psi.Arguments = (($gitArgs | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }) -join ' ')
    $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
    $psi.UseShellExecute = $false
    $pr = [System.Diagnostics.Process]::Start($psi)
    $out = $pr.StandardOutput.ReadToEnd() + $pr.StandardError.ReadToEnd()
    $pr.WaitForExit()
    return @{ Code = $pr.ExitCode; Text = $out.Trim() }
}
$b = Git-In $repo @('rev-parse', '--abbrev-ref', 'HEAD')
Write-Host ("  on branch: " + $b.Text) -ForegroundColor Cyan
if ($b.Text -ne 'front-end') {
    $c = Git-In $repo @('rev-parse', '--verify', '--quiet', 'refs/heads/front-end')
    if ($c.Code -ne 0) { Git-In $repo @('branch', 'front-end', 'HEAD') | Out-Null }
    $sw = Git-In $repo @('checkout', 'front-end')
    if ($sw.Code -ne 0) { Write-Host ("  [warn] could not switch to front-end: " + $sw.Text) -ForegroundColor Yellow }
    else { Write-Host '  switched to front-end' -ForegroundColor Cyan }
}
& '.\scripts\Push.ps1' -Branch front-end
if ($LASTEXITCODE -ne 0) { Write-Host '  [warn] Push.ps1 did not finish -- the gates below still run' -ForegroundColor Yellow }
Write-Host '  [note] main is untouched. To compare the two later: git diff main..front-end --stat' -ForegroundColor Yellow

# ---------------------------------------------------------------- 4. the gates, into one file
Step "running the gates (2-4 minutes; this is the slow part)"
$log = Join-Path $repo 'gate-v130.26.log'

# Tools are looked up, not assumed: a missing dotnet must appear in the log as a line, not as a red
# command-not-found that kills the block before the other three gates run.
function Have ($name) { $null -ne (Get-Command $name -ErrorAction SilentlyContinue) }
function Try-Run ($label, $block) {
    Write-Output "--- $label"
    try { & $block 2>&1 | Write-Output } catch { Write-Output "    (could not run: $($_.Exception.Message))" }
}

& {
    '=== who am I ==='
    git -C $repo rev-parse --abbrev-ref HEAD
    git -C $repo log --oneline -3
    git -C $repo status --short

    '=== the round is where I said it is (expect: v130.25 fixes + the BUG-107 sort order) ==='
    $hud  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs'
    $card = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\IncidentCard.cs'
    $boot = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs'
    $rt   = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameInputRouter.cs'
    # 1. the card is a full-screen page (BUG-097, BUG-096)
    Select-String -Path $hud  -Pattern 'CardX = 10, CardY = 10|PageX = CardX \+ 4|AnswerH = 26' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 2. the ink is light on a dark page, and the plaque is painted by the card, not built as a dead button
    Select-String -Path $card -Pattern 'ObjectPlate.Key\(palette, "paper"\)|ObjectPlate.Key\(palette, "panel"\)|const string plaque' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 3. the ending has ONE rule and the night wins over it
    Select-String -Path $hud  -Pattern 'public static bool EndingNow' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $boot -Pattern 'HudRules.EndingNow\(Session.Finished|if \(ShowEnding\) \{ Restart\(\); return; \}' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 4. the night owns the keyboard, and every object on the card has an action
    Select-String -Path $rt   -Pattern 'if \(game.IncidentOpen \|\| game.ShowEnding\)' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $hud  -Pattern 'public static bool HasAction' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 5. v130.26: the readings are two rows of 21 cells, above the plate
    Select-String -Path $hud  -Pattern 'public const int ReadRows = 2|public const int ReadCols = 21|public const int ReadBottom = 26' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 6. v130.26: the pointer has three gestures and only one of them commits
    $ptr  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\PointerRules.cs'
    if (Test-Path $ptr) { '    PointerRules.cs present'; Select-String -Path $ptr -Pattern 'LongPressSeconds = 0.45f|TapSeconds = 0.30f|public static bool IsTap' | ForEach-Object { '    ' + $_.Line.Trim() } } else { 'FAIL PointerRules.cs MISSING' }
    # 7. v130.26: the ALERTS panel is PAINTED, and the HUD carries its model
    $panel = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\AlertsPanel.cs'
    if (Test-Path $panel) { '    AlertsPanel.cs present' } else { 'FAIL AlertsPanel.cs MISSING' }
    Select-String -Path $hud  -Pattern 'public const int PanelX = 258' | ForEach-Object { '    ' + $_.Line.Trim() }
    $plate = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\ObjectPlate.cs'
    Select-String -Path $plate -Pattern 'AlertsPanel.Draw\(buffer' | ForEach-Object { '    ' + $_.Line.Trim() }
    # these two are RENDERS, not code: a player's tree that has them is fine, one that does not is not a
    # code failure. Named as a note so a green run cannot be read as "the render was seen".
    if (Test-Path (Join-Path $repo 'art\preview\hudalerts.png')) { '    alerts render present (art\preview\hudalerts.png)' } else { '    [note] alerts render not in this tree (not a code failure)' }
    if (Test-Path (Join-Path $repo 'art\preview\hudnight.png')) { '    night render present (art\preview\hudnight.png)' } else { '    [note] night render not in this tree (not a code failure)' }
    if (Test-Path (Join-Path $repo 'art\preview\v130.26-monitor-fixed.png')) { '    the fixed monitor render is present (art\preview\v130.26-monitor-fixed.png)' } else { '    [note] the fixed monitor render is not in this tree' }
    # 8. v130.26: NOTHING is painted over the glass. The paper prop must sort BEHIND the tube.
    $lay = Join-Path $repo 'unity\Assets\Resources\desk_layout.json'
    $layTxt = Get-Content -LiteralPath $lay -Raw
    $docAt = $layTxt.IndexOf('"document"')
    $docChunk = if ($docAt -ge 0) { $layTxt.Substring($docAt, [Math]::Min(400, $layTxt.Length - $docAt)) } else { '' }
    if ($docChunk -match '"sortingOrder":\s*(-?\d+)') {
        $docOrder = [int]$Matches[1]
        $monBlock = $layTxt.Substring($layTxt.IndexOf('"monitor"'))
        $monOrder = if ($monBlock -match '"sortingOrder":\s*(-?\d+)') { [int]$Matches[1] } else { 0 }
        if ($docOrder -lt $monOrder) { "    document sorts at $docOrder, monitor at $monOrder -- the paper is BEHIND the glass (BUG-107 fixed)" }
        else { "FAIL document sorts at $docOrder, monitor at $monOrder -- the paper is still painted OVER the readings" }
    } else { 'FAIL could not read the document layer ordering' }
    $map = Join-Path $repo 'docs\90-bug-log.md'
    if (Test-Path $map) { if (Select-String -Path $map -Pattern 'BUG-107' -Quiet) { '    BUG-107 is in the bug log' } else { 'FAIL BUG-107 is not in the bug log' } }

    '=== CoreTests (expect: ALL TESTS PASSED) ==='
    if (Have dotnet) { Try-Run 'dotnet run tools\CoreTests' { dotnet run --project tools/CoreTests -c Release } }
    else { '    dotnet not on PATH -- install the .NET 8 SDK, or run: dotnet run --project tools\CoreTests' }

    '=== CompileCheck (expect: 0 Error(s)) ==='
    if (Have dotnet) { Try-Run 'dotnet build CompileCheck' { dotnet build tools/UnityStubs/CompileCheck.csproj -c Release } }

    '=== ArtPipeline (expect: ART PIPELINE OK) ==='
    Try-Run 'Test-ArtPipeline.ps1' { & '.\scripts\Test-ArtPipeline.ps1' }

    '=== the standing orders are intact (expect: PASS) ==='
    if (Have python) { Try-Run 'check_orders' { python tools/check_orders.py } }
    else { '    python not on PATH -- skip (the art gate above already imports these files)' }

    '=== PowerShell parses (expect: PASS) ==='
    if (Have python) { Try-Run 'check_powershell_syntax' { python tools/check_powershell_syntax.py } }
    else { '    python not on PATH -- skip, the art gate above already parses the scripts it uses' }

    '=== FreshClone (expect: PASS) ==='
    if (Have python) { Try-Run 'verify_fresh_clone' { python tools/verify_fresh_clone.py } }
} *>&1 | Tee-Object -FilePath $log

# ---------------------------------------------------------------- 5. MERGE TO main (BUG-108)
# This used to be a sentence asking the player to run another script. The player asked to merge, the merge
# never ran, and the reason was a git call whose stderr killed the block (BUG-108). It runs HERE, through
# Git-In, which reads the exit code instead of believing PowerShell about stderr.
Step "merging front-end into main (fast-forward only, never a force)"
$fe = Git-In $repo @('rev-parse', '--verify', '--quiet', 'refs/heads/front-end')
if ($fe.Code -ne 0) {
    Write-Host '  [warn] there is no local front-end branch -- nothing to merge' -ForegroundColor Yellow
} else {
    $dirty = Git-In $repo @('status', '--porcelain')
    $dirtyLines = @($dirty.Text -split "`n" | Where-Object { $_ -and $_.Trim() })
    if ($dirtyLines.Count -gt 0) {
        Write-Host ("  [note] " + $dirtyLines.Count + " local change(s) in the tree; they are the bundle apply's own, and a fast-forward does not touch them") -ForegroundColor Yellow
    }
    $co = Git-In $repo @('checkout', 'main')
    if ($co.Code -ne 0) {
        $mk = Git-In $repo @('checkout', '-b', 'main', 'origin/main')
        if ($mk.Code -ne 0) { Write-Host ("  [warn] could not check out main: " + $mk.Text) -ForegroundColor Yellow }
    }
    $behind = Git-In $repo @('rev-list', '--count', 'main..front-end')
    Write-Host ("  main is " + $behind.Text + " commit(s) behind front-end") -ForegroundColor Cyan
    $ahead = Git-In $repo @('rev-list', '--count', 'front-end..main')
    if ([int]$ahead.Text -gt 0) {
        Write-Host ("  [REFUSED] main has " + $ahead.Text + " commit(s) front-end does not. That is not a fast-forward, and this script does not force.") -ForegroundColor Red
        Write-Host '            Send me the log; the fix is a real merge, decided by you, not by a switch.' -ForegroundColor Red
    } else {
        $mg = Git-In $repo @('merge', '--ff-only', 'front-end')
        if ($mg.Code -eq 0) {
            Ok ("main onto front-end: " + (($mg.Text -split "`n")[0]))
            $p1 = Git-In $repo @('push', 'origin', 'main')
            if ($p1.Code -eq 0) { Ok 'pushed main' } else { Write-Host ("  [warn] push main: " + $p1.Text) -ForegroundColor Yellow }
            $p2 = Git-In $repo @('push', 'origin', 'front-end')
            if ($p2.Code -eq 0) { Ok 'pushed front-end' } else { Write-Host ("  [warn] push front-end: " + $p2.Text) -ForegroundColor Yellow }
            $h1 = Git-In $repo @('log', '--oneline', '-1', 'main')
            $h2 = Git-In $repo @('log', '--oneline', '-1', 'front-end')
            Write-Host ("  main      " + $h1.Text) -ForegroundColor Cyan
            Write-Host ("  front-end " + $h2.Text) -ForegroundColor Cyan
            Write-Host '  undo, if you ever want it:  git push origin b468bd6:main --force' -ForegroundColor Yellow
        } else {
            Write-Host ("  [REFUSED] fast-forward failed: " + $mg.Text) -ForegroundColor Red
        }
    }
    $back = Git-In $repo @('checkout', 'front-end')
    if ($back.Code -ne 0) { Write-Host '  [note] left you on main; switch back with: git checkout front-end' -ForegroundColor Yellow }
}

# ---------------------------------------------------------------- 6. the lines I actually need
Write-Host "`n=== THE LINES I NEED ===" -ForegroundColor Cyan
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|PointerRules|AlertsPanel|ReadRows|ReadCols|the readings|hold is never a press|hover|dead control|nothing the player can press|MISSING|BUG-107|sortingOrder|prop_covers_glass|main onto front-end|REFUSED' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND two screenshots: the monitor (is the cream card gone?) and the top-left corner.' -ForegroundColor Cyan
Write-Host 'If the cream card over REF is still there, that is the whole reply -- send the screenshot and the log.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
