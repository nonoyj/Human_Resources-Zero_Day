<#
.SYNOPSIS
    v130.25, one paste: verify the bundle, extract it, apply it, push, and capture every gate to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    THIS ROUND: THE TOP-LEFT COLUMN FITS, A HOVER IS A LOOK, AND THE ALERTS PANEL EXISTS AT ALL.

    You said:

        (your screenshot of the top-left corner: the day line, HIRED 2/3, and the LETTER plate, all in one
         column, with the plate's edge cutting through the number)

        "Btw make a full run on the UI to make it more visible and clean later, okay? For the alert tab btw
         can you put a hover animation if its being long pressed or hovered"

        "Reaching 2/5 in night 5 greys out all the choices"

        "Alarm things does work"   -- kept, not re-opened. Keys 1/2/3 answer.

    THREE BUGS, all mine, all found by measuring instead of guessing:

    BUG-104  THE COLUMN. Three lines were printed into a two-row budget and the third landed inside the
             LETTER plate. Worse, the greeting chip had been declared retired last round and its DRAW CALL was
             still there, so a 112 x 20 panel kept painting behind the numbers. Now: two rows (y 6 and y 16,
             both clear of the plate at y 26), a dark band that hugs exactly the type it holds, 21 cells of
             width instead of 13 (the readings sit ABOVE the plate, so the plate's width was never the
             budget), and the day line lifted from luma 0.32 to 0.76. Row one:  D5/5 S5/5 HIRED 3/3
             Row two:  MIRA VOSS  T62   (a long name is cut at the column and keeps its score)

    BUG-105  THE PRESS. Every pad, the night's three rows and the ALERTS plaque acted on the button going DOWN.
             That is why "reaching 2/5 greys out all the choices": a press made to see whether a pad was alive
             had already spent the decision, the day closed, and the next screen had nothing you wanted to
             press. A press is now DOWN AND UP in the same place inside 0.30 s; a hold (0.45 s) only makes the
             pad look held and does nothing at all; a drag does nothing. New rules file: Core/Rules/PointerRules.cs.

    BUG-106  THE ALERTS PANEL was never on the screen. HudRules stopped drawing the desk while the panel was
             open and drew ONE grey CLOSE button; the model that builds the rating, the bar, the three parts
             and the day's alerts had no painter and no caller. So pressing ALERTS greyed the desk down to a
             single button and showed an empty corner -- "it greys out all the choices", literally. It is a
             painted panel now (Game/Desk/AlertsPanel.cs), inside the same painter the offline dump uses.

    THE UI PASS YOU ASKED FOR IS MEASURED, NOT EYEBALLED. A new gate walks every object and fails unless it is
    BRIGHTER when pointed at and never darker when chosen. It found five controls that were not:
        REJECT     did not change at all on hover (its hover step WAS its idle step)
        CONTINUE   its chosen step equalled its hover step
        ALERTS     its chosen step was DARKER than its hover
        night rows all three states were the same fill
        ALERTS / HELP / flag tabs  went DIM on hover (a darker step than their own idle)
    All five are fixed, and the gate stays.

    WHAT TO LOOK AT IN PLAY MODE -- seven things, in this order:
      1. the top-left corner: exactly two lines, and nothing crossing the LETTER plate under them.
      2. point at APPROVE, then REJECT, then ALERTS, then HELP: each one gets BRIGHTER under the pointer.
      3. HOLD the mouse on APPROVE for a second: the pad goes INSET (pressed in) and NOTHING happens.
         Let go after a second: still nothing, just a quiet deny sound.
      4. TAP it: that is the stamp. Down-and-up, quickly, in the same place.
      5. press ALERTS: a real panel -- security rating, the bar, TRUST/CORRUPT/HIRES adding up, and the day's
         alerts -- with CLOSE in its own corner. Nothing underneath it is clickable.
      6. on the night: hover a row (it lifts), hold a row (it goes inset, nothing answers), tap it (it answers).
         The TAB line is printed ONCE now, not twice through itself.
      7. at 3/3 hires the strip above the monitor says NEXT HIRE ENDS IT.

    IF YOU STILL SEE "ALL THE CHOICES GREY": send the screenshot AND gate-v130.25.log. The dead-end gate now
    walks 64 reachable desk states and fails if any of them draws no pressable object, so a grey desk is either
    a state nobody has described yet -- in which case the screenshot names it -- or it is not what it looked like.

    MERGE TO MAIN: you asked for it last round and it stands. scripts\Merge-To-Main.ps1 fast-forwards main onto
    front-end, never a force, and refuses if the tree is dirty or main has anything front-end lacks. The undo
    is still: git push origin b468bd6:main

    What it leaves behind for me:
        <repo>\gate-v130.25.log     every gate's full output, plus the ERROR/FAIL lines at the end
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.25.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.25'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.25 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.25 bundle is about 20 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.25.ps1') {
    Die ("this zip is not the v130.25 bundle -- it has no HR-ZeroDay/orders/RUN-v130.25.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.25 bundle ($($inZip.Count) entries, handover script present)"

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
$log = Join-Path $repo 'gate-v130.25.log'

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

    '=== the round is where I said it is (expect: the four fixes, all present) ==='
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
    # 5. v130.25: the readings are two rows of 21 cells, above the plate
    Select-String -Path $hud  -Pattern 'public const int ReadRows = 2|public const int ReadCols = 21|public const int ReadBottom = 26' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 6. v130.25: the pointer has three gestures and only one of them commits
    $ptr  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\PointerRules.cs'
    if (Test-Path $ptr) { '    PointerRules.cs present'; Select-String -Path $ptr -Pattern 'LongPressSeconds = 0.45f|TapSeconds = 0.30f|public static bool IsTap' | ForEach-Object { '    ' + $_.Line.Trim() } } else { 'FAIL PointerRules.cs MISSING' }
    # 7. v130.25: the ALERTS panel is PAINTED, and the HUD carries its model
    $panel = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\AlertsPanel.cs'
    if (Test-Path $panel) { '    AlertsPanel.cs present' } else { 'FAIL AlertsPanel.cs MISSING' }
    Select-String -Path $hud  -Pattern 'public const int PanelX = 258' | ForEach-Object { '    ' + $_.Line.Trim() }
    $plate = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\ObjectPlate.cs'
    Select-String -Path $plate -Pattern 'AlertsPanel.Draw\(buffer' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Test-Path (Join-Path $repo 'art\preview\hudalerts.png')) { '    alerts render present (art\preview\hudalerts.png)' } else { 'FAIL alerts render MISSING' }
    if (Test-Path (Join-Path $repo 'art\preview\night-card.png')) { '    night render present (art\preview\night-card.png)' } else { 'FAIL night render MISSING' }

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

# ---------------------------------------------------------------- 5. the lines I actually need
Write-Host "`n=== THE LINES I NEED ===" -ForegroundColor Cyan
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|PointerRules|AlertsPanel|ReadRows|ReadCols|the readings|hold is never a press|hover|dead control|nothing the player can press|MISSING' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND three screenshots: the top-left corner, APPROVE while it is HELD, and the ALERTS panel open.' -ForegroundColor Cyan
Write-Host 'If any of the seven things above still looks wrong, that is the whole reply -- say which number, and I will fix it.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
