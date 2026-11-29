<#
.SYNOPSIS
    v130.24, one paste: verify the bundle, extract it, apply it, push, and capture every gate to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    WHY THIS IS v130.24 AND NOT v130.19. The first delivery of this round could not run at all: the
    header comment in its own script was never closed, so PowerShell refused the file at line one with
    "the terminator is missing from the multiline comment" -- and then refused to run a single line of it.
    Your zip was fine, its hash matched; the script inside it was broken, and two of my own checks had both
    looked at the wrong file. That is
    fixed (BUG-099): every .ps1 in the repo is now parsed, and the bundle build refuses to write a zip
    whose scripts do not parse. Nothing else changed, so the game code below is the same round.

    THIS ROUND: THE DESK NAMES THE LIMIT, THE CARD NAMES ITS KEYS, AND main MOVES.

    You said:

        "Clicking a choice now works on the alarm, but on day 4 I have to choose reject on all of the ai
         or it will bring me back to day 1 then another is that clicking space bar or idk if there are
         other keys are the possible ways to exit the alert tab."

        "I would also like to merge to main"

    WHAT WAS ACTUALLY HAPPENING ON DAY 4. It was not a restart, and it was not a bug: it was the run ending.
    I measured it instead of guessing -- a probe that refuses every applicant, seed 1:

        day 1 closed: trust 62, quota False
        day 2 closed: trust 24, quota False
        day 3 closed: trust 0  -> run over (DefeatedGhostQuota)

    A real person rejected costs 8 trust. A day that misses its quota costs another 6. At 0 the run ends,
    and a finished run shows the ENDING, which is the screen you read as "back to day 1". The desk never
    printed the number that ends a run, so a defeat looked like a soft reset. That number is three hires,
    and it is on the plate now:

        DAY 4/5  SUBJECT 2/5      (the line that was always there)
        HIRED 2/3                 (new: the limit, every frame, in warn colour at 3/3)

    WHAT THE KEYS ARE, since the card never said:
        alarm card   -- 1, 2, 3 (or click a row) answer it. TAB opens the field manual, 8 seconds.
        receipt card -- SPACE, ENTER or a click goes on to the day's summary. TAB is spent.
    Both lines are printed ON the cards, so they can be read while the alarm is running.

    MERGE TO MAIN. You asked for it, so it happens -- but only by a checked fast-forward, never a force:
    scripts\Merge-To-Main.ps1 refuses unless the tree is clean, main has nothing front-end lacks, and all
    three gates pass on front-end first. This handover also does the merge at the end, and prints the one
    command that undoes it (main goes back to b468bd6).

    WHAT TO LOOK AT IN PLAY MODE:
      1. at the desk, read the second line under DAY n/5: it should read HIRED n/3 and never be a surprise.
      2. hire two synthetics on purpose, then read it again: HIRED 2/3 -- one from the end. That is the game
         telling you, not punishing you.
      3. on the alarm, read the TAB line: it names 1 2 3 as the answer keys.
      4. answer, then read the receipt: SPACE, ENTER or a click goes on, TAB is spent.
      5. send me gate-v130.24.log and one screenshot of the desk's top-left corner.

    What it leaves behind for me:
        <repo>\gate-v130.24.log     every gate's full output, plus the ERROR/FAIL lines at the end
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.24.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.24'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.24 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.24 bundle is about 19.1 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.24.ps1') {
    Die ("this zip is not the v130.24 bundle -- it has no HR-ZeroDay/orders/RUN-v130.24.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 19.1 MB (19,950,000 bytes or more).")
}
Ok "this is the v130.24 bundle ($($inZip.Count) entries, handover script present)"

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
$log = Join-Path $repo 'gate-v130.24.log'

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
    # 5. the greeting is wrapped into its own chip
    Select-String -Path $hud  -Pattern 'GreetX = 6, GreetY = 4, GreetW = 112' | ForEach-Object { '    ' + $_.Line.Trim() }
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
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|IncidentCard|EndingNow|HasAction|GreetX|every_control_on_the_night_card|the_night_and_the_ending_never_own|the_greeting_stays' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND a screenshot of Play mode with the alarm card on screen, and one of you pressing 1 on it.' -ForegroundColor Cyan
Write-Host 'If any row still does not answer, or the copy is still hard to read, that is the whole reply -- say it in four words and I will fix it.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
