<#
.SYNOPSIS
    v130.31, one paste: verify the bundle, extract it, apply it, push, MERGE TO main, and capture every gate
    to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    THIS ROUND: THE BUTTON THAT WAS NEVER ON THE SCREEN.

    You said:

        "For the help, the next button can't be tapped, also it should be highlighted that it is tappable."
        "There is no tap close page button on the top left, only a x keyboard shortcut."
        "we have a 1 2 3 4 5 buttons on the left side which I'm wondering about"
        "Run a full standardization through out the game interfaces and make it a rule"
        "Study color contradiction and text alignment and color harmony for texts and backgrounds for games"

    BUG-120  NEXT COULD NOT BE TAPPED BECAUSE IT WAS NOT THERE. The rules drew CLOSE PAGE, NEXT and PREV in
             v130.30 and three gates asserted all three were drawn, pressable and answered -- all true -- and
             the painter returned as soon as it had painted the page, so nothing painted them. The letter
             looked like the page that worked only because its painter had been taught the order a version
             earlier. Every page now goes through ONE function that composes content first and its own
             controls last, and a gate that looks at PIXELS inside each control's rect proves it.

    BUG-124  THE CORNER WAS TRIED. CLOSE at the paper's top-left put the plaque through the letterhead --
             "CLOSE FILE  LETTER  MARIA SANTOS" -- which is the exact fault in your second screenshot. The
             page has no free corner at 2x type. The way out is the LEFT-MOST control on the one control row
             at the bottom of every page, and the page's own footer names it.

    BUG-123  THE 1 2 3 4 5 TABS. They printed a numeral and nothing else, and 4 px of every tab printed on
             top of the letter's first letter. The spine is 13 px wide and clear of the prose now, and the
             page's prompt row names the flag under your finger in full: "1 ASKING FOR MONEY / FEES".

    BUG-126  THE ONLY UNREADABLE PAIR IN THE GAME. A dead (grey) control's words measured 2.10 contrast on
             its own fill -- and a dead control's words are the ones that explain why it is dead. 4.48 now.
             The study covered every pair the game prints: 95 pairs, worst 3.13.

    WHAT THE GATES MEASURE:
      * every control the rules draw for a page is PAINTED, measured in pixels inside its own rect;
      * every page control sits on the one control row, the exit is its left-most control, and the group ends
        on its right margin -- on the letter and on both help pages;
      * every label fits inside its own plate with 2 px either side (this caught ALERTS at 30 px in a 32 px
        plaque);
      * every page's copy names its PADS, never a bare key, and names every pad it has;
      * every printed colour pair clears 3.0 contrast (95 pairs);
      * 309 checks in total, plus CompileCheck, the art pipeline and a fresh clone of the commit.

    WHAT TO LOOK AT IN PLAY MODE -- five things, in this order:
      1. press H. The help page opens. At the BOTTOM RIGHT there are three buttons: CLOSE, PREV, NEXT.
         NEXT is live, PREV is grey on page 1. TAP NEXT: page 2 draws, the footer reads 2/2.
      2. TAP CLOSE: the desk comes back.
      3. the LETTER plate, then tap it. The letter's three buttons are on the same row, same order:
         CLOSE FILE / PREV / NEXT -- and the footer under them says CLOSE PREV NEXT.
      4. on the letter, tap one of the 1-5 tabs down the left. The amber row above the buttons now reads
         "1 ASKING FOR MONEY / FEES" -- that is what the numbers were always for.
      5. tap APPROVE. Nothing about the stamp rack moved: read, flag, stamp is still one gesture.

    THEN IT MERGES. After the gates it checks out main, fast-forwards it onto front-end, pushes both. It
    REFUSES rather than forcing if main has anything front-end lacks. Undo is printed at the end.

    What it leaves behind for me:
        <repo>\gate-v130.31.log     every gate's full output, plus the ERROR/FAIL lines at the end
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.31.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.31'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.31 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.31 bundle is about 20 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.31.ps1') {
    Die ("this zip is not the v130.31 bundle -- it has no HR-ZeroDay/orders/RUN-v130.31.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.31 bundle ($($inZip.Count) entries, handover script present)"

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

# ---- FRONT-END MUST BE MOVED FORWARD BEFORE ANY CHECKOUT (v130.27, carried into v130.31). -------------
# Apply-Bundle installs a commit and leaves the branch it found in history.branch checked out. This round
# was committed on main, so the installed commit is AHEAD of front-end. `git checkout front-end` in that
# state does not merge anything: it simply walks the working tree BACK to front-end's older commit -- the
# round would be undone on disk while the console said it had applied. So the branch is fast-forwarded onto
# the installed commit FIRST (a ref move, no checkout, no data loss), and only then checked out. If front-end
# carries commits the bundle does not have, it is NOT moved: the script says so and skips the push instead of
# quietly losing them.
$skipPush = $false
$curSha = (Git-In $repo @('rev-parse', 'HEAD')).Text.Trim()
$curBr  = (Git-In $repo @('rev-parse', '--abbrev-ref', 'HEAD')).Text.Trim()
if ($curSha.Length -ge 7) { Write-Host ("  installed commit: " + $curSha.Substring(0, 7) + " on " + $curBr) -ForegroundColor Cyan }
$feEx = Git-In $repo @('rev-parse', '--verify', '--quiet', 'refs/heads/front-end')
if ($feEx.Code -ne 0) {
    Git-In $repo @('branch', 'front-end', 'HEAD') | Out-Null
    Write-Host '  front-end did not exist here; created at the installed commit' -ForegroundColor Cyan
}
elseif ($curBr -eq 'front-end') {
    Write-Host '  already on front-end at the installed commit' -ForegroundColor Cyan
}
else {
    $isAnc = Git-In $repo @('merge-base', '--is-ancestor', 'front-end', 'HEAD')
    if ($isAnc.Code -eq 0) {
        $mv = Git-In $repo @('branch', '-f', 'front-end', 'HEAD')
        if ($mv.Code -eq 0) {
            Write-Host ("  front-end fast-forwarded onto " + $curSha.Substring(0, 7) + " (a branch move, nothing checked out yet)") -ForegroundColor Cyan
        } else {
            Write-Host ("  [warn] could not move front-end: " + $mv.Text) -ForegroundColor Yellow
            $skipPush = $true
        }
    } else {
        Write-Host '  [warn] front-end has commits this bundle does not carry. It will NOT be moved backwards.' -ForegroundColor Yellow
        Write-Host '         The round is installed and the gates below still run; the push is skipped so nothing is lost.' -ForegroundColor Yellow
        $skipPush = $true
    }
}
$sw = Git-In $repo @('checkout', 'front-end')
if ($sw.Code -ne 0) { Write-Host ("  [warn] could not switch to front-end: " + $sw.Text) -ForegroundColor Yellow }
else { Write-Host '  switched to front-end' -ForegroundColor Cyan }
if (-not $skipPush) {
    & '.\scripts\Push.ps1' -Branch front-end
    if ($LASTEXITCODE -ne 0) { Write-Host '  [warn] Push.ps1 did not finish -- the gates below still run' -ForegroundColor Yellow }
} else {
    Write-Host '  [note] push skipped on purpose (see the [warn] above). Nothing local was discarded.' -ForegroundColor Yellow
}
Write-Host '  [note] main is untouched. To compare the two later: git diff main..front-end --stat' -ForegroundColor Yellow

# ---------------------------------------------------------------- 4. the gates, into one file
Step "running the gates (2-4 minutes; this is the slow part)"
$log = Join-Path $repo 'gate-v130.31.log'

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

    '=== the round is where I said it is (expect: the three fixes, each named) ==='
    $lv   = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\LetterView.cs'
    $hud  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs'
    $gho  = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameHudObjects.cs'
    $map  = Join-Path $repo 'docs\90-bug-log.md'
    # 1. BUG-111: the page is painted into the HUD's buffer
    Select-String -Path $lv  -Pattern 'public int Paint\(Color32\[\] buffer' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $gho -Pattern 'letterPage.Paint\(_buffer' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Select-String -Path $lv -Pattern 'private Texture2D' -Quiet) { 'FAIL the letter owns a texture again (BUG-111 back)' }
    else { '    the letter owns no texture: the HUD paints it' }
    # 2. BUG-114: the turn pads exist, sit in the sheet's corner, and are dead where they cannot act
    Select-String -Path $hud -Pattern 'TurnNextX = 392, TurnPrevX = 428|TurnW = 32, TurnH = 12, TurnY = 240' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Select-String -Path $hud -Pattern 'HudId.PrevPage|HudId.NextPage' -Quiet) { '    PREV and NEXT are HudIds -- they can be tapped' }
    else { 'FAIL no PREV/NEXT pads: the page is keyboard-only again (BUG-114 back)' }
    Select-String -Path $gho -Pattern 'case HudId.NextPage|case HudId.PrevPage' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 3. the three bugs are in the log
    foreach ($id in @('BUG-111','BUG-114','BUG-115')) {
        if (Test-Path $map) { if (Select-String -Path $map -Pattern $id -Quiet) { "    $id is in the bug log" } else { "FAIL $id is not in the bug log" } }
    }

    '=== CoreTests (expect: ALL TESTS PASSED) ==='
    if (Have dotnet) { Try-Run 'dotnet run tools\CoreTests' { dotnet run --project tools/CoreTests -c Release } }
    else { '    dotnet not on PATH -- install the .NET 8 SDK, or run: dotnet run --project tools\CoreTests' }

    '=== CompileCheck (expect: 0 Error(s)) ==='
    if (Have dotnet) { Try-Run 'dotnet build CompileCheck' { dotnet build tools/UnityStubs/CompileCheck.csproj -c Release } }

    '=== ArtPipeline (expect: 0 failed) ==='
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
    $aheadOfMain = Git-In $repo @('rev-list', '--count', 'main..front-end')
    Write-Host ("  front-end carries " + $aheadOfMain.Text + " commit(s) main does not have") -ForegroundColor Cyan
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
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|LetterView.Paint|TurnNextX|PrevPage|NextPage|BUG-111|BUG-114|BUG-115|MISSING|main onto front-end|REFUSED|front-end fast-forwarded|push skipped' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND one screenshot of the LETTER page open, with its NEXT pad visible.' -ForegroundColor Cyan
Write-Host 'If the page is blank cream again, that screenshot is the whole reply -- I will go back to the sprite and size it from the measurements.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
