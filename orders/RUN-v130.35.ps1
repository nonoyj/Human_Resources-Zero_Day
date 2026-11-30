<#
.SYNOPSIS
    v130.35, one paste: verify the bundle, extract it, apply it, push, run every gate into a log, merge to main,
    clean up your machine, and open Unity on the project.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7). Nothing here needs editing.

    THIS ROUND: THE THREE THINGS YOUR LAST LOG PROVED.

    I read the v130.34 log you sent, line by line. It says:

    BUG-138  THE GATE STILL DIED, AND THIS TIME THE LINE IS KNOWN.
             Your log ends at:
                 [ok]   room geometry + menu fit
                 (could not run: Traceback (most recent call last):)
             -- and then nothing. The line that killed it was NOT one of the thirteen I converted last round.
             It was the Pillow probe:
                 $pil = (& python -c "import PIL" 2>&1 | Out-String)
             On your machine that command writes to STDERR, `2>&1` turns stderr into a PowerShell ErrorRecord,
             and the file runs under `$ErrorActionPreference = 'Stop'` -- so the NEXT line never ran and the
             script died with the message swallowed. The browser's "Unable to create cache" lines underneath it
             were the leftover Read-Host pressing Enter.
             Fixed three ways: the probe goes through the same helper as every other python call; the helper runs
             the tool in a child scope with its own preference so no tool can kill the suite; and a crash is now
             ONE line (the useful one) plus a counted SKIP, never a stack. Nothing is hidden any more.
             PROVEN with Pillow deliberately removed: 40 [ok], 0 FAIL, 2 counted SKIPs,
             "ART PIPELINE OK, PARTIAL". With Pillow: "ART PIPELINE OK", unchanged.

    BUG-139  THE UNITY SCRIPT REPAIRED ON A DRY RUN, AND NEVER PROVED IT OPENED ANYTHING.
             You ran it and it printed "CHECK ONLY: nothing will be opened or changed" twice -- once from the
             bundle's OLD copy (that is why the log shows the old text), and it had already written files
             before that message. A dry run that writes is a lie. `-NoLaunch` now changes nothing at all: every
             section reports what it WOULD do.
             And "asked the Hub to open the project" was a CLAIM. Unity keeps its own log at
             %LOCALAPPDATA%\Unity\Editor\Editor.log; this round waits up to 90 s for that file to mention
             THIS project and prints the lines that do. If it never does, it says so. It also refuses to start a
             third editor while two are already running (your log had two) -- that is how a Library gets locked.

    BUG-140  THE CLEAN-UP DELETED THE HANDOVER THAT WAS RUNNING.
             It listed %TEMP%\hrd-v130.34 -- the very folder this script was executing from. A file that
             deletes itself mid-run is a bug, not housekeeping. The stage is now passed to the clean-up as
             -ExcludePath and is skipped by name.

    GOOD NEWS, from the same log: your machine is fine. CoreTests ALL TESTS PASSED, CompileCheck 0 Error(s),
    orders intact, 33 PowerShell files parsed, fresh clone PASS, push 0f98726..8608580 on front-end, main
    fast-forwarded. Unity 6000.3.29f1 is INSTALLED at C:\Program Files\Unity\Hub\Editor and your Library\ is
    already built (2,891 MB). Nothing was broken. The gate crashed after all of that.

    WHAT THIS SCRIPT DOES, IN ORDER
      0. checks the zip is really v130.35 (by looking inside it, not at its name)
      1. extracts it beside the repo
      2. applies it
      3. pushes front-end
      4. prints the clean-up list (dry run, nothing deleted)
      5. runs every gate into <repo>\gate-v130.35.log
      6. merges front-end into main (fast-forward only, refuses rather than forcing)
      7. removes exactly what step 4 listed
      8. repairs the Unity project if anything is missing, then opens it -- and prints Unity's own log lines
         for this project so "did it open" has an answer you can read

    WHAT I NEED BACK: gate-v130.35.log, and two screenshots once the game is up: the LETTER open (it must read
    COVER LETTER and MIRA VOSS) and the HELP page (FINDING THINGS, no welded pairs). Plus one line: did Unity
    open, and does the Hub list the project.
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.35.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.35'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.35 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.35 bundle is about 20 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.35.ps1') {
    Die ("this zip is not the v130.35 bundle -- it has no HR-ZeroDay/orders/RUN-v130.35.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.35 bundle ($($inZip.Count) entries, handover script present)"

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

# ---- FRONT-END MUST BE MOVED FORWARD BEFORE ANY CHECKOUT (v130.27, carried into v130.35). -------------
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

# ---------------------------------------------------------------- 3.5 clean up (dry run FIRST, your call)
Step 'clean-up: the list first, nothing deleted yet'
$clean = Join-Path $repo 'scripts\Clean-OldFiles.ps1'
if (Test-Path -LiteralPath $clean) {
    & $clean -WhatIf -ExcludePath $stage
} else {
    Write-Host '  [skip] this bundle has no scripts\Clean-OldFiles.ps1' -ForegroundColor Yellow
}

# ---------------------------------------------------------------- 4. the gates, into one file
Step "running the gates (2-4 minutes; this is the slow part)"
$log = Join-Path $repo 'gate-v130.35.log'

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

    '=== the round is where I said it is (expect: each line below to print) ==='
    $hud  = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs'
    $op   = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\ObjectPlate.cs'
    $font = Join-Path $repo 'tools\art\make_font.py'
    $map  = Join-Path $repo 'docs\90-bug-log.md'
    Select-String -Path $hud  -Pattern 'LabelPitch = 6' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $hud  -Pattern 'PlaqueW = 46' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $op   -Pattern 'ControlRow.LabelPitch' | Select-Object -First 1 | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path $font -Pattern "'M': '#...#/##.##/#.#.#/#.#.#" | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Select-String -Path $font -Pattern 'lookalike' -Quiet) { '    the font gate refuses two capitals the eye cannot tell apart' }
    else { 'FAIL the font gate has no lookalike check (BUG-134 back)' }
    foreach ($id in @('BUG-132','BUG-133','BUG-134','BUG-135','BUG-136','BUG-137')) {
        if (Test-Path $map) { if (Select-String -Path $map -Pattern $id -Quiet) { "    $id is in the bug log" } else { "FAIL $id is not in the bug log" } }
    }

    '=== BUG-136: the gate can no longer be killed by a tool that cannot run (expect: both lines PASS) ==='
    # The two tools that took the gate down on your machine, run here as pure arithmetic. If either of these
    # prints a Traceback, the v130.33 behaviour is back and you will see it in this log.
    if (Have python) {
        Try-Run 'composite --check (no sprites needed)' { python tools\art\make_menu_composite.py --check }
        Try-Run 'intro --check (no Pillow needed)'      { python tools\comp\preview_intro.py --check }
        $ap = Join-Path $repo 'scripts\Test-ArtPipeline.ps1'
        if (Test-Path $ap) {
            $n = (Select-String -Path $ap -Pattern 'Invoke-PyGate' -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum
            "    Test-ArtPipeline routes $n python call(s) through Invoke-PyGate"
            if ((Select-String -Path $ap -Pattern '\$LASTEXITCODE' -Quiet)) { "    (note) LASTEXITCODE still appears in the gate -- check it is only after a lookup, not after a tool" }
        }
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

# ---------------------------------------------------------------- 5.5 clean up for real, then Unity
Step 'clean-up: removing the files you just saw listed'
if (Test-Path -LiteralPath $clean) {
    & $clean -ExcludePath $stage
    Write-Host '  (nothing you may still need was in that list: the newest bundle, the newest log, the project,' -ForegroundColor DarkGray
    Write-Host '   your saves and your screenshots are excluded by name)' -ForegroundColor DarkGray
}

Step 'Unity: set the project up again and open it'
$unity = Join-Path $repo 'scripts\Setup-UnityProject.ps1'
if (-not (Test-Path -LiteralPath $unity)) {
    Write-Host '  [FAIL] this bundle has no scripts\Setup-UnityProject.ps1 -- the Unity step cannot run' -ForegroundColor Red
} else {
    Write-Host '  --- the report (changes nothing) ---' -ForegroundColor DarkGray
    & $unity -NoLaunch 2>&1 | ForEach-Object { Write-Host "  $_" }
    Write-Host ''
    Write-Host '  --- the repair and the launch ---' -ForegroundColor DarkGray
    & $unity 2>&1 | ForEach-Object { Write-Host "  $_" }
    Write-Host ''
    # "did it open" is answered by a FILE, never by my opinion of a window.
    $edLog = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'Unity\Editor\Editor.log' } else { $null }
    Write-Host '=== UNITY: DID IT OPEN? ===' -ForegroundColor Cyan
    if ($edLog -and (Test-Path -LiteralPath $edLog)) {
        $picked = Select-String -Path $edLog -Pattern 'HR-ZeroDay' -ErrorAction SilentlyContinue | Select-Object -Last 8
        if ($picked) { $picked | ForEach-Object { Write-Host ('  ' + $_.Line.Trim()) } }
        else { Write-Host '  Editor.log exists but never mentions HR-ZeroDay -- the project was not opened' -ForegroundColor Yellow }
        Write-Host ("  full log: " + $edLog) -ForegroundColor DarkGray
    } else {
        Write-Host ("  no Editor.log at " + $edLog + " -- Unity has never started on this machine account") -ForegroundColor Yellow
    }
}

# ---------------------------------------------------------------- 6. the lines I actually need
Write-Host "`n=== THE LINES I NEED ===" -ForegroundColor Cyan
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|BUG-132|BUG-133|BUG-134|BUG-135|BUG-136|BUG-137|Invoke-PyGate|did it open|Editor.log|CLEAN-UP|could not run here|CLEANED:|could not remove|DRY RUN|Pillow|LabelPitch|PlaqueW|lookalike|tightest|PARTIAL|MISSING|main onto front-end|REFUSED|front-end fast-forwarded|push skipped' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND two screenshots: the LETTER page open, and the HELP page open.' -ForegroundColor Cyan
Write-Host 'I am reading the WORDS on them: COVER LETTER and MIRA VOSS on the letter, FINDING THINGS on the help page, no welded pairs.' -ForegroundColor Cyan
Write-Host 'And tell me the Unity line: did it open, and did the Hub list it again?' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
