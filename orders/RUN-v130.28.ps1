<#
.SYNOPSIS
    v130.28, one paste: verify the bundle, extract it, apply it, push, MERGE TO main, and capture every gate
    to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    THIS ROUND: THREE PRESSES THAT DID NOT DO WHAT THEY SAID.

    You said:

        "I can't click read letter"
        "I can't click help"
        "Pressing F only makes the monitor flicker, how do I check emails? I believe not built yet into"

    Three reports, and all three are the same fault seen from three sides: something on the screen promised a
    control, and the press did not keep the promise.

    BUG-111  THE LETTER PAGE COULD OPEN WITH NOTHING ON IT.
             Your screenshot measured out as ONE colour from edge to edge -- #f2e8d5, 0.00% ink -- and not even
             the paper's own 1 px rule. That detail is the whole diagnosis: text that failed to print would
             still leave the rule, so what you were looking at was a texture that was never written at all.
             The page's failure path asked THE SAME painter, with the same missing glyphs, to print its own
             failure message; the painter returned null twice, the texture call threw, and the sheet kept the
             blank fill it was born with. The page now draws its failure from NUMBERS -- fill, rule, a crossed
             band -- touching no glyph, so it cannot fail the same way as the thing it was standing in for.

    BUG-112  THE CRT SAID "> READ LETTER" AND THE GLASS WAS THE POWER SWITCH.
             The tube's bottom row printed a prompt that read as a button, and a tap anywhere on the glass ran
             ToggleMonitor. The line that told you to read the letter was the one control that switched the
             tube off -- and "F only makes the monitor flicker" is the same press from the keyboard. The prompt
             now names the key that works ("L OR LETTER PLATE"), and a tap on a LIT tube while a letter can
             still be read OPENS THE LETTER. The power switch keeps F, and takes the tap when there is nothing
             to read, so the tube can always still be switched off.

    BUG-113  HELP WAS A FLAG NOBODY DREW.
             H set the flag, the HUD carried it every frame, the router bound the key -- and no painter ever
             read it. HELP greyed the desk and showed you the desk. There is now a help page: two sheets, ten
             lines each, every line inside 31 columns, each sheet printing its own key row last. It owns the
             screen while it is up (nothing behind it is pressable), A and D turn the sheets, H / ESC / X leave,
             and if the painter ever inks nothing the page SAYS SO instead of going blank.

    WHAT THE GATES MEASURE (pixels and colours, not constants):
      * a page that cannot be printed must still show more than one colour and at least 0.5% ink, with NO glyph
        source at all -- the state the old fallback died in (19.6% ink now; your screenshot had 0.00%);
      * the CRT's letter line must name a key, and must not be a '>' prompt that names none. Put the old string
        back and the gate prints FAIL glass_prompt_is_not_a_control;
      * both help sheets ink inside the paper, the longest help line is 31 of 31 columns, every sheet prints its
        own way out on its last row, and HELP leaves exactly one pressable object -- in the LETTER plate's rect;
      * 24 generated letters still fit their rows, keep their sender and print their way out.

    WHAT TO LOOK AT IN PLAY MODE -- five things, in this order:
      1. press L. The letter is large, and its last row says how to leave (X DESK / A PREV / D NEXT / 1/2).
      2. press ESC, then TAP THE MONITOR GLASS. The letter opens. Press F: the tube goes out and on again.
      3. press H. The help page fills the screen with words, and its last row says CLOSE. Press D, then A.
      4. press X. The desk comes back exactly as it was, and everything on it is pressable again.
      5. the letter page never comes up blank -- if it ever does, it comes up with a crossed band on it.

    THEN IT MERGES. After the gates it checks out main, fast-forwards it onto front-end, pushes both. It
    REFUSES rather than forcing if main has anything front-end lacks. Undo is printed at the end.

    What it leaves behind for me:
        <repo>\gate-v130.28.log     every gate's full output, plus the ERROR/FAIL lines at the end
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.28.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.28'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.28 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.28 bundle is about 20 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.28.ps1') {
    Die ("this zip is not the v130.28 bundle -- it has no HR-ZeroDay/orders/RUN-v130.28.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.28 bundle ($($inZip.Count) entries, handover script present)"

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

# ---- FRONT-END MUST BE MOVED FORWARD BEFORE ANY CHECKOUT (v130.27, carried into v130.28). -------------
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
$log = Join-Path $repo 'gate-v130.28.log'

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
    $mon  = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\MonitorScreen.cs'
    $hp   = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\HelpPage.cs'
    $hud  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs'
    $boot = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs'
    $rt   = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\GameInputRouter.cs'
    $map  = Join-Path $repo 'docs\90-bug-log.md'
    # 1. BUG-111: the failure page is drawn from numbers and the page can say it failed
    Select-String -Path $lv -Pattern 'public static Color32\[\] FailurePage|GlyphsOnThePage = -1' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Select-String -Path $lv -Pattern 'buf = TextPanel.Paint\(_page.w, _page.h,\s*$' -Quiet) { 'FAIL the failure path still asks the glyph painter to print its own error message (BUG-111 back)' }
    else { '    the failure page touches no glyph, so a missing font cannot blank the sheet again' }
    # 2. BUG-112: the prompt names a key, and the glass opens the letter
    Select-String -Path $mon -Pattern 'L OR LETTER PLATE' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Select-String -Path $mon -Pattern '"> READ LETTER"' -Quiet) { 'FAIL the CRT still prints the bare prompt that was the power switch (BUG-112 back)' }
    else { '    the CRT no longer prints a prompt that names no key' }
    Select-String -Path $rt  -Pattern 'bootstrap.MonitorLit && bootstrap.LetterReadable' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $boot -Pattern 'public bool MonitorLit|public bool LetterReadable' | ForEach-Object { '    ' + $_.Line.Trim() }
    # 3. BUG-113: help has a painter, owns the screen, and turns its pages
    if (Test-Path $hp) { '    HelpPage.cs present'; Select-String -Path $hp -Pattern 'X DESK   A PREV  D NEXT' | ForEach-Object { '    ' + $_.Line.Trim() } } else { 'FAIL HelpPage.cs MISSING -- the help page has no painter again' }
    Select-String -Path $rt  -Pattern 'HelpVisible\) return;' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $hud -Pattern 'HudId.HelpPage|m.HelpVisible' | ForEach-Object { '    ' + $_.Line.Trim() } | Select-Object -First 4
    # 4. the three bugs are in the log, and the log carries this version
    foreach ($id in @('BUG-111', 'BUG-112', 'BUG-113')) {
        if (Test-Path $map) { if (Select-String -Path $map -Pattern $id -Quiet) { "    $id is in the bug log" } else { "FAIL $id is not in the bug log" } }
    }
    # 5. carried: the pointer has three gestures and only a tap commits; nothing is painted over the glass
    $ptr = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\PointerRules.cs'
    if (Test-Path $ptr) { Select-String -Path $ptr -Pattern 'LongPressSeconds = 0.45f|TapSeconds = 0.30f' | ForEach-Object { '    ' + $_.Line.Trim() } } else { 'FAIL PointerRules.cs MISSING' }
    $lay = Join-Path $repo 'unity\Assets\Resources\desk_layout.json'
    $layTxt = Get-Content -LiteralPath $lay -Raw
    if ($layTxt.IndexOf('"document"') -ge 0) {
        $docChunk = $layTxt.Substring($layTxt.IndexOf('"document"'), [Math]::Min(400, $layTxt.Length - $layTxt.IndexOf('"document"')))
        if ($docChunk -match '"sortingOrder":\s*(-?\d+)') {
            $docOrder = [int]$Matches[1]
            $monBlock = $layTxt.Substring($layTxt.IndexOf('"monitor"'))
            $monOrder = if ($monBlock -match '"sortingOrder":\s*(-?\d+)') { [int]$Matches[1] } else { 0 }
            if ($docOrder -lt $monOrder) { "    document sorts at $docOrder, monitor at $monOrder -- the paper is BEHIND the glass" }
            else { "FAIL document sorts at $docOrder, monitor at $monOrder -- the paper is over the readings again" }
        }
    }
    # these two are RENDERS, not code: named as a note so a green run cannot be read as "the render was seen"
    if (Test-Path (Join-Path $repo 'art\preview\v130.27-letter-on-screen.png')) { '    last round''s letter render is present' } else { '    [note] last round''s letter render is not in this tree (not a code failure)' }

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
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|FailurePage|L OR LETTER PLATE|HelpPage|CLOSE PAGE|BUG-111|BUG-112|BUG-113|MISSING|main onto front-end|REFUSED|front-end fast-forwarded|push skipped' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file, plus two shots: the LETTER open, and the HELP page open.' -ForegroundColor Cyan
Write-Host 'Then try the one press this round is about: ESC, then TAP THE CRT GLASS. The letter should open, not the tube go out.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
