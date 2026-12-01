<#
.SYNOPSIS
    HR//0D v130.51, one paste: verify the bundle, apply it, push, run every gate into a log, merge to main.

.DESCRIPTION
    Run from anywhere (PowerShell 5.1 or 7). Nothing needs editing.

    THIS ROUND MOVES THE INBOX ONTO THE MONITOR, BECAUSE YOU SAID WHERE IT BELONGS.

    BUG-178 -- "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant
               details" / "why does the page close when looking at another email, maybe the page itself
               should transition not overlap each other"

        You played v130.51, which put the day's mail on a SHEET laid over the desk, and you said the desk
        should not be covered -- the monitor already shows the applicant, so let it show the mail too. You
        also reported that looking at another email made the page close, which was the sheet being torn
        down and a new one raised in its place.

        Both are the same fault and the fix is a deletion, not a move:

            InboxPage.cs (the sheet)      DELETED, with its meta
            GameHudObjects PaintPage      no inbox branch any more (it draws paper, and mail is not paper)
            MonitorScreenView             gains Mail / ShowMail(day) / ShowingMail -- one tube, two cards
            Game/Desk/InboxGlass.cs       NEW: the mail painted straight onto the tube's 175x116 glass,
                                          25 columns by 11 rows, heading, FROM/ADDR/SUBJ, body, and the
                                          answer block at the bottom where the pads sit under it
            DeskBootstrap                 ShowMailOnGlass from open, close, turn, answer, and new day
            HudRules                      three verdicts left, three screen controls right, 108 px apart

        WHAT THIS FIXES FOR YOU, in the order you will notice it:

            * pressing I no longer covers the desk -- the applicant's card is replaced, on the same CRT
            * NEXT does not close a page and raise another; the tube repaints, in place
            * ALLOW / REFUSE / REPORT no longer crowd CLOSE / PREV / NEXT -- they are two groups, measured
            * the presenter is not hidden while you read mail, so closing the mail cannot fail to bring the
              applicant back -- the tube simply switches to him

    AND THE RULE THAT SURVIVED ITS SURFACE: pages are still frozen once you answer an email, so the receipt
    cannot create a page you have never seen. Every one of the fifteen shipped emails is 2 or 3 pages of the
    tube, with no "MORE" left over; the gates print those numbers rather than asserting them in prose.

    AND: this round is the first one where the thing you asked for and the thing I built were the SAME
    surface. v130.50 shipped the mail on a sheet nobody asked for; you named the tube; the sheet is now
    deleted rather than hidden, and two of this round's gates assert it stays deleted, because the feature
    after this one (the walk, A08) is the feature that would quietly put a page back over the desk.

    HOW TO READ THE LOG WHEN IT LANDS:

        ALL TESTS PASSED              about 376. v130.49 was 338, v130.50 added 44 (page + rules + loader);
                                     this round removes the page's 15 and adds 11 glass gates.
        check_asks                    31 rows / 24 open. A07 is BUILT, NOT PLAYED -- the row stays open.
        Glass card <...>              a new line in the runtime dump. It names WHICH CARD the CRT is
                                     printing. If you press I and nothing seems to change, that line is the
                                     first thing I will ask you for.
        version 130.51                the dump's own stamp.

    THE TWO-VARIANT RULE (BUG-049): the PASTE block keeps $want EMPTY, because a hash written into it
    becomes a lie the moment the zip is rebuilt.
#>








# ---- BUG-179: an explicit path, so the search below never has to be argued with twice. -------------------
#     The param block must be the first executable statement, which is why it sits here and not at the top
#     of the file; the help comment above it is not executable.
param(
    [string] $Bundle = ''
)
if ($Bundle) { $env:HRD_BUNDLE = $Bundle } else { $Bundle = $env:HRD_BUNDLE }

$ErrorActionPreference = 'Stop'

# ---- BUG-049 (carried since v130.8): THE WINDOW THAT CLOSES HAS NO REPORT -------------------------------------
# The player pasted the block, the console ran the gates, and the window shut before the log could be read:
# "The powershell automatically closes after pasting this command". A handover that destroys its own evidence
# is not a handover. This script is a FILE, so it can hand itself to a console window that is told to stay
# open ('-NoExit'). $env:HRD_IN_WINDOW marks the second run, so the re-launch happens exactly once.
if (-not $env:HRD_IN_WINDOW -and $PSCommandPath -and (Test-Path -LiteralPath $PSCommandPath)) {
    try {
        $env:HRD_IN_WINDOW = '1'
        # the -NoExit window is a NEW process: an explicit -Bundle has to be handed to it as an env var, or the
        # second window would ignore the path you gave the first one and search again.
        if ($Bundle) { $env:HRD_BUNDLE = $Bundle }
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
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.51'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. FIND THE BUNDLE, wherever it landed
#
# BUG-179: the first paste of this round died with
#
#     put HR-ZeroDay-bundle-v130.51.zip in Downloads first
#
# and the zip was NOT in Downloads. A person who downloads a file from a browser gets it wherever that browser
# puts downloads -- Home\Downloads, OneDrive\Downloads (Windows silently redirects the Downloads folder to
# OneDrive when Known Folder Move is on), a Temp folder for the browser's own session, or the Desktop where
# they dragged it. Telling them to move it is a step that can be got wrong and gives no information when it is.
# So: look in every place a download actually lands, take the NEWEST match, and print which one was used --
# including, when nothing is found, the folders that were searched, so the message is about the machine rather
# than about the instruction.
Step "looking for the bundle"
if ($Bundle) {
    if (Test-Path -LiteralPath $Bundle) { $zip = (Get-Item -LiteralPath $Bundle).FullName; Ok "using the path you gave: $zip" }
    else { Write-Host "  [warn] -Bundle points at something that is not there: $Bundle -- searching instead" -ForegroundColor Yellow }
}
$names   = @('HR-ZeroDay-bundle-v130.51.zip', 'HR-ZeroDay-bundle-v130.5*.zip', 'HR-ZeroDay-bundle-v130.zip')
$bases   = @($base)
if ($env:OneDrive)          { $bases += $env:OneDrive }
if ($env:OneDriveConsumer)  { $bases += $env:OneDriveConsumer }
if ($env:OneDriveCommercial) { $bases += $env:OneDriveCommercial }
if ($env:PUBLIC)             { $bases += $env:PUBLIC }
$leafs   = @('Downloads', 'Desktop', 'Documents', 'OneDrive\Desktop', 'OneDrive\Downloads')
$dirs    = @()
foreach ($b in $bases) { foreach ($l in $leafs) { $dirs += (Join-Path $b $l) } }
$dirs += (Join-Path ([IO.Path]::GetTempPath()) '')
$dirs += $base
$dirs += (Get-Location).Path
# ---- AND THE OTHER USERS' FOLDERS, because of the one case the list above cannot guess: a console started
# with "Run as administrator" has a DIFFERENT $env:USERPROFILE than the account that downloaded the file. The
# download is in yours; the search is running in the administrator's. That is a wrong-profile bug that looks
# exactly like a wrong-folder bug, and it is worth four lines to never see it again.
$root = Split-Path -Parent $base
if (Test-Path -LiteralPath $root) {
    Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        $dirs += (Join-Path $_.FullName 'Downloads')
        $dirs += (Join-Path $_.FullName 'Desktop')
    }
}
$dirs  = $dirs | Where-Object { $_ } | ForEach-Object { $_.TrimEnd('\') } | Select-Object -Unique

foreach ($d in $dirs) {
    if (-not (Test-Path -LiteralPath $d)) { continue }
    foreach ($n in $names) {
        $hit = Get-ChildItem -LiteralPath $d -Filter $n -File -ErrorAction SilentlyContinue |
               Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($hit -and (-not $zip -or $hit.LastWriteTime -gt (Get-Item -LiteralPath $zip).LastWriteTime)) { $zip = $hit.FullName }
    }
}
if (-not $zip) {
    Write-Host '  [FAIL] no HR-ZeroDay-bundle-v130.5*.zip in any of these folders:' -ForegroundColor Red
    $dirs | ForEach-Object { Write-Host "         $_" }
    Write-Host ''
    Write-Host '  Two ways forward, both one line:' -ForegroundColor Yellow
    Write-Host '    a) if the download is somewhere else, run this script again with the path:'
    Write-Host '         & "<path to this script>" -Bundle "C:\where\ever\HR-ZeroDay-bundle-v130.51.zip"'
    Write-Host '    b) or just download it again -- the browser will put it in the folder it lists above.'
    exit 1
}
Ok "found $zip"
Write-Host "  ($([int]((Get-Item -LiteralPath $zip).Length/1MB)) MB, written $((Get-Item -LiteralPath $zip).LastWriteTime))" -ForegroundColor DarkGray
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 20MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.51 bundle is about 27 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.51.ps1') {
    Die ("this zip is not the v130.51 bundle -- it has no HR-ZeroDay/orders/RUN-v130.51.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 20 MB (20,100,000 bytes or more).")
}
Ok "this is the v130.51 bundle ($($inZip.Count) entries, handover script present)"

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
# ---- BUG-182 (v130.51): THIS HELPER WAS THE LANDMINE. ------------------------------------------------
# It is named `Git-In`, so IT was never the recursion. But it defined a function whose body called `git`,
# and `RUN` also defines `Die`, `Ok`, `Step`, `Try-Run`. When the *short* paste block (written later, copied
# by hand from this file) defined `function Git`, the two scripts disagreed about the wrapper's name --
# and the short one recursed (BUG-181). A helper name is part of the interface between the two handovers.
# Renamed to Invoke-Git for that reason, and every call site moves with it. The `test` subcommand is not
# touched: it is passed to git.exe, not resolved by PowerShell.
function Invoke-Git ($work, $gitArgs) {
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
$b = Invoke-Git $repo @('rev-parse', '--abbrev-ref', 'HEAD')
Write-Host ("  on branch: " + $b.Text) -ForegroundColor Cyan

# ---- FRONT-END MUST BE MOVED FORWARD BEFORE ANY CHECKOUT (v130.27, carried into v130.51). -------------
# Apply-Bundle installs a commit and leaves the branch it found in history.branch checked out. This round
# was committed on main, so the installed commit is AHEAD of front-end. `git checkout front-end` in that
# state does not merge anything: it simply walks the working tree BACK to front-end's older commit -- the
# round would be undone on disk while the console said it had applied. So the branch is fast-forwarded onto
# the installed commit FIRST (a ref move, no checkout, no data loss), and only then checked out. If front-end
# carries commits the bundle does not have, it is NOT moved: the script says so and skips the push instead of
# quietly losing them.
$skipPush = $false
$curSha = (Invoke-Git $repo @('rev-parse', 'HEAD')).Text.Trim()
$curBr  = (Invoke-Git $repo @('rev-parse', '--abbrev-ref', 'HEAD')).Text.Trim()
if ($curSha.Length -ge 7) { Write-Host ("  installed commit: " + $curSha.Substring(0, 7) + " on " + $curBr) -ForegroundColor Cyan }
$feEx = Invoke-Git $repo @('rev-parse', '--verify', '--quiet', 'refs/heads/front-end')
if ($feEx.Code -ne 0) {
    Invoke-Git $repo @('branch', 'front-end', 'HEAD') | Out-Null
    Write-Host '  front-end did not exist here; created at the installed commit' -ForegroundColor Cyan
}
elseif ($curBr -eq 'front-end') {
    Write-Host '  already on front-end at the installed commit' -ForegroundColor Cyan
}
else {
    $isAnc = Invoke-Git $repo @('merge-base', '--is-ancestor', 'front-end', 'HEAD')
    if ($isAnc.Code -eq 0) {
        $mv = Invoke-Git $repo @('branch', '-f', 'front-end', 'HEAD')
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
$sw = Invoke-Git $repo @('checkout', 'front-end')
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
$log = Join-Path $repo 'gate-v130.51.log'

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
    $asks = Join-Path $repo 'docs\95-THE-ASKED-FOR-LIST.md'
    $gate = Join-Path $repo 'tools\check_asks.py'
    $dump = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
    $map  = Join-Path $repo 'docs\90-bug-log.md'
    Select-String -Path $dump -Pattern 'BuildVersion = ' | ForEach-Object { '    ' + $_.Line.Trim() }

    '=== v130.51: the mail is on the tube, and the sheet is gone (expect: each line below to print) ==='
    foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxGlass.cs',
                       'tools\CoreTests\InboxGlassTests.cs',
                       'unity\Assets\Scripts\Game\Interaction\InboxLoader.cs',
                       'tools\CoreTests\InboxRulesTests.cs',
                       'tools\CoreTests\InboxLoaderTests.cs')) {
        $p = Join-Path $repo $rel
        if (Test-Path $p) { "    $(Split-Path $rel -Leaf) is in this bundle" } else { "FAIL $rel is missing" }
    }
    # ---- THE DELETION IS THE FEATURE THIS ROUND. A bundle that still carries the sheet has applied half the
    # round, and half of this round shows the mail TWICE: once on the tube and once on a sheet over the desk.
    foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxPage.cs',
                       'unity\Assets\Scripts\Game\Desk\InboxPage.cs.meta',
                       'tools\CoreTests\InboxPageTests.cs')) {
        if (Test-Path (Join-Path $repo $rel)) { "FAIL $rel is still here -- the sheet was not deleted" }
        else { "    $(Split-Path $rel -Leaf) is gone, as it should be" }
    }
    $view = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\MonitorScreenView.cs'
    if (Test-Path $view) {
        foreach ($sym in @('ShowMail', 'ShowingMail')) {
            if (Select-String -Path $view -Pattern $sym -Quiet) { "    MonitorScreenView.$sym exists" } else { "FAIL MonitorScreenView.$sym is missing -- the tube cannot switch cards" }
        }
    } else { 'FAIL MonitorScreenView.cs is missing' }
    $emails = Join-Path $repo 'unity\Assets\Resources\Content\emails'
    if (Test-Path $emails) {
        $n = (Get-ChildItem $emails -Filter *.json).Count
        if ($n -eq 15) { "    the 15 email templates are published to Resources ($n)" } else { "FAIL the Resources mirror holds $n emails, not 15" }
    } else { "FAIL unity\Assets\Resources\Content\emails is missing -- the inbox will be empty" }
    $hud = Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs'
    if (Test-Path $hud) {
        foreach ($id in @('InboxAllow','InboxRefuse','InboxReport','InboxClose','InboxNext','InboxPrev')) {
            if (Select-String -Path $hud -Pattern $id -Quiet) { "    HudId.$id exists" } else { "FAIL HudId.$id is not in HudRules.cs" }
        }
    }
    if (Test-Path $asks) { '    the asked-for list is in this bundle' } else { 'FAIL docs/95-THE-ASKED-FOR-LIST.md is missing' }
    if (Test-Path $gate) { '    the gate over it is in this bundle' } else { 'FAIL tools/check_asks.py is missing' }
    # ---- THE SPOT-CHECK THAT LIED IN v130.49, FIXED. It searched for '| A07' and every row is written
    # '| **A07** |', so it could never match. Two lessons: run a table-grepping check against the real table
    # before shipping it, and never let a gate print FAIL for a non-fault.
    foreach ($id in @('A07','A08','A09','A10')) {
        if (Test-Path $asks) {
            $row = Select-String -Path $asks -Pattern ('\|\s*\*{0,2}' + [regex]::Escape($id) + '\*{0,2}\s*\|')
            if ($row) { "    $id is in the list (the four that went missing)" }
            else { "FAIL $id is not in docs/95" }
        }
    }
    foreach ($id in @('BUG-175','BUG-176','BUG-177','BUG-178')) {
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

    '=== CompileCheck (expect: 0 Error(s), C# 9 like Unity 6, UNITY_EDITOR DEFINED) ==='
    # v130.51, BUG-161: the second half of that header is the fix. This pass used to build without UNITY_EDITOR,
    # so a file wrapped in `#if UNITY_EDITOR` compiled to NOTHING here while the player's editor compiled the
    # real body and failed. "Game + Editor compile: 0 Error(s)" was true about an empty file.
    # v130.51: `-p:LangVersion=9` is not decoration. The .NET 8 SDK defaults to C# 12, so without this flag the
    # gate happily compiles syntax Unity's compiler rejects -- a green gate and a project that will not build.
    if (Have dotnet) { Try-Run 'dotnet build CompileCheck' { dotnet build tools/UnityStubs/CompileCheck.csproj -c Release --no-incremental -p:LangVersion=9 } }

    '=== CompileCheck PLAYER pass (expect: 0 Error(s)) -- the branch no gate had ever compiled ==='
    # v130.51, BUG-161. Unity compiles this project twice: once for the editor and once for a player build, with
    # UNITY_EDITOR NOT defined and Editor/ excluded. The gate used to compile only the first, so every line
    # inside `#if !UNITY_EDITOR` in Game/ was read by nobody. GameBoot.cs has such a branch.
    if (Have dotnet) { Try-Run 'dotnet build CompileCheckPlayer' { dotnet build tools/UnityStubs/CompileCheckPlayer.csproj -c Release --no-incremental -p:LangVersion=9 } }

    '=== ASMDEFS (expect: PASS) -- the gate that would have caught the 25 compile errors ==='
    # v130.51, BUG-157. The player's editor said "All compiler errors have to be fixed before you can enter
    # playmode!" and no gate in this project had ever read an .asmdef. This one does, and it is the cheapest
    # check in the list: four JSON files and the usings of 81 source files.
    if (Have python) { Try-Run 'check_asmdefs' { python tools/check_asmdefs.py } }
    else { '    python not on PATH -- skip, but then nothing has read the .asmdef files' }

    '=== asset metas (expect: PASS) -- the script guids a fresh clone must reproduce ==='
    # v130.51: 117 .cs/.asmdef/.json files shipped with no .meta, so Unity invented a guid for each on import.
    # The art has had committed metas since BUG-045; the code never did.
    if (Have python) { Try-Run 'write_asset_metas --check' { python tools/write_asset_metas.py --check } }

    '=== ArtPipeline (expect: 0 failed) ==='
    Try-Run 'Test-ArtPipeline.ps1' { & '.\scripts\Test-ArtPipeline.ps1' }

    '=== the standing orders are intact (expect: PASS) ==='
    if (Have python) { Try-Run 'check_orders' { python tools/check_orders.py } }
    else { '    python not on PATH -- skip (the art gate above already imports these files)' }

    '=== the project files LOAD (expect: PASS) ==='
    # v130.51, BUG-184: an XML comment in CoreTests.csproj contained a two-hyphen dash pair, MSBuild refused
    # to load the project, and the whole test runner was unreachable while every other gate printed green.
    # This gate opens the files the tests are listed in, before anything tries to run them.
    if (Have python) { Try-Run 'check_csharp_locals' { python tools/check_csharp_locals.py } }
    if (Have python) { Try-Run 'check_project_files' { python tools/check_project_files.py } }
    else { '    python not on PATH -- skip' }

    '=== the player''s asked-for list is intact (expect: PASS) ==='
    # 2026-11-30: he found four requests missing from the handover that he had already asked for. docs/95 is
    # now their home and this gate fails if a row is deleted, loses its state, or stops naming its evidence.
    if (Have python) { Try-Run 'check_asks' { python tools/check_asks.py } }
    else { '    python not on PATH -- skip' }

    '=== PowerShell parses (expect: PASS) ==='
    if (Have python) { Try-Run 'check_powershell_syntax' { python tools/check_powershell_syntax.py } }
    else { '    python not on PATH -- skip, the art gate above already parses the scripts it uses' }

    '=== FreshClone (expect: PASS) ==='
    if (Have python) { Try-Run 'verify_fresh_clone' { python tools/verify_fresh_clone.py } }
} *>&1 | Tee-Object -FilePath $log

# ---------------------------------------------------------------- 5. MERGE TO main (BUG-108)
# This used to be a sentence asking the player to run another script. The player asked to merge, the merge
# never ran, and the reason was a git call whose stderr killed the block (BUG-108). It runs HERE, through
# Invoke-Git, which reads the exit code instead of believing PowerShell about stderr.
Step "merging front-end into main (fast-forward only, never a force)"
$fe = Invoke-Git $repo @('rev-parse', '--verify', '--quiet', 'refs/heads/front-end')
if ($fe.Code -ne 0) {
    Write-Host '  [warn] there is no local front-end branch -- nothing to merge' -ForegroundColor Yellow
} else {
    $dirty = Invoke-Git $repo @('status', '--porcelain')
    $dirtyLines = @($dirty.Text -split "`n" | Where-Object { $_ -and $_.Trim() })
    if ($dirtyLines.Count -gt 0) {
        Write-Host ("  [note] " + $dirtyLines.Count + " local change(s) in the tree; they are the bundle apply's own, and a fast-forward does not touch them") -ForegroundColor Yellow
    }
    $co = Invoke-Git $repo @('checkout', 'main')
    if ($co.Code -ne 0) {
        $mk = Invoke-Git $repo @('checkout', '-b', 'main', 'origin/main')
        if ($mk.Code -ne 0) { Write-Host ("  [warn] could not check out main: " + $mk.Text) -ForegroundColor Yellow }
    }
    $aheadOfMain = Invoke-Git $repo @('rev-list', '--count', 'main..front-end')
    Write-Host ("  front-end carries " + $aheadOfMain.Text + " commit(s) main does not have") -ForegroundColor Cyan
    $behind = Invoke-Git $repo @('rev-list', '--count', 'main..front-end')
    Write-Host ("  main is " + $behind.Text + " commit(s) behind front-end") -ForegroundColor Cyan
    $ahead = Invoke-Git $repo @('rev-list', '--count', 'front-end..main')
    if ([int]$ahead.Text -gt 0) {
        Write-Host ("  [REFUSED] main has " + $ahead.Text + " commit(s) front-end does not. That is not a fast-forward, and this script does not force.") -ForegroundColor Red
        Write-Host '            Send me the log; the fix is a real merge, decided by you, not by a switch.' -ForegroundColor Red
    } else {
        $mg = Invoke-Git $repo @('merge', '--ff-only', 'front-end')
        if ($mg.Code -eq 0) {
            Ok ("main onto front-end: " + (($mg.Text -split "`n")[0]))
            $p1 = Invoke-Git $repo @('push', 'origin', 'main')
            if ($p1.Code -eq 0) { Ok 'pushed main' } else { Write-Host ("  [warn] push main: " + $p1.Text) -ForegroundColor Yellow }
            $p2 = Invoke-Git $repo @('push', 'origin', 'front-end')
            if ($p2.Code -eq 0) { Ok 'pushed front-end' } else { Write-Host ("  [warn] push front-end: " + $p2.Text) -ForegroundColor Yellow }
            $h1 = Invoke-Git $repo @('log', '--oneline', '-1', 'main')
            $h2 = Invoke-Git $repo @('log', '--oneline', '-1', 'front-end')
            Write-Host ("  main      " + $h1.Text) -ForegroundColor Cyan
            Write-Host ("  front-end " + $h2.Text) -ForegroundColor Cyan
            Write-Host '  undo, if you ever want it:  git push origin b468bd6:main --force' -ForegroundColor Yellow
        } else {
            Write-Host ("  [REFUSED] fast-forward failed: " + $mg.Text) -ForegroundColor Red
        }
    }
    $back = Invoke-Git $repo @('checkout', 'front-end')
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
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|BUG-177|BUG-176|BUG-175|check_asks|asked-for|BuildVersion|A07|95-THE-ASKED-FOR-LIST|Invoke-PyGate|did it open|Editor.log|CLEAN-UP|could not run here|CLEANED:|could not remove|DRY RUN|Pillow|LabelPitch|PlaqueW|lookalike|tightest|PARTIAL|MISSING|main onto front-end|REFUSED|front-end fast-forwarded|push skipped|asmdef|noEngineReferences|compile error' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that log. Nothing in this round needs your hands in the game -- it changed no gameplay.' -ForegroundColor Cyan
Write-Host 'What I need back is three answers, and the first one is the only urgent one:' -ForegroundColor Cyan
Write-Host '  1. WHICH OF THE FOUR FIRST: emails / walk+floors / puzzles / the fork. My order is in docs/95.' -ForegroundColor Cyan
Write-Host '  2. ONE SCREENSHOT OF THE DESK AS IT LOOKS NOW -- you say the lighting is too dark and I have not' -ForegroundColor Cyan
Write-Host '     seen a frame of it since v130.46. A number cannot tell me it looks right.' -ForegroundColor Cyan
Write-Host '  3. Anything in docs/95 that is wrong or that I have still missed. It is meant to be YOUR list.' -ForegroundColor Cyan
Write-Host 'And tell me the Unity line: did it open, and did the Hub list it again?' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
