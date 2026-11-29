<#
.SYNOPSIS
    v130.18, one paste: verify the bundle, extract it, apply it, push, and capture every gate to a log.

.DESCRIPTION
    Run this from anywhere (PowerShell 5.1 or 7).

    THE NIGHT IS ON THE DESK. That is the whole round.

    When a day closes -- on night 4 of a clean run, or any night from 3 if the floor is already
    corrupt -- the alarm goes up. You get 75 seconds and a card with:

        the alarm line          FILES ARE BEING ENCRYPTED.
        the log that decides    EVERY SHARED DRIVE IS RENAMING ITSELF .LOCKED. A NOTE DEMANDS 4.2 BTC.
        three answers, on 1/2/3  1 RESTORE OFFLINE   2 ISOLATE THE HOST   3 PAY THE DEMAND
        the manual              TAB, and it costs 8 of your 75 seconds

    Answer it and the card stops; leave it and the clock runs out at -8, which is worse than any
    wrong answer, because silence is not a decision. All six nights are in docs/22 and in the card:
    ransomware, password spray, phishing, a USB drive at reception, MFA push fatigue, data leaving.

    TWO BUGS OF YOURS ARE CLOSED IN THIS ROUND, BOTH LAYOUT BUGS, BOTH WITH THE FIX MEASURED:

    1. THE DEBRIEF CARD OVER THE MONITOR (your screenshot, v130.16). It hung off the middle of the
       desk. It now hangs in the band between the applicant's head and the CRT's bezel -- x 258 to
       x 152 -- and, more to the point, the card's placement and the TEST that checks it are now the
       same function. That is why it survived a green run before: the test was measuring a second
       copy of the maths.

    2. "CONTAIN / ED". That was one of FIVE word-wraps in this codebase and they disagreed about
       long words. There is now one (Core/Rules/TextWrap.cs): a word either fits, or it moves to the
       next line whole, or it is marked with '~'. Nothing is ever cut in half. Every surface -- the
       monitor, the walk, the intro, the letter, the night card, the callout -- calls it, and a gate
       fails if a sixth appears.

    WHAT I GOT WRONG ON THE WAY, because you should know how the card ended up where it is: my first
    version put it in the left column, which the HUD tests call "empty in every state". An offline
    render showed it covering half the applicant's face -- his head's ink starts at x 75, and "empty
    of objects" is not "empty of person". Second version moved to the band that is actually empty.

    WHAT TO LOOK AT IN PLAY MODE, in this order:
      1. play to the end of day 3, close the day, and watch for the alarm. If nothing happens on
         night 4, the run is clean and the night was night 4 -- keep going to day 4's close.
      2. the card should sit BESIDE the monitor, never on it, and never on a face.
      3. press 1, 2 and 3 on different nights, and let one run out, and read the day summary.
      4. press TAB once and watch the clock drop 8 seconds.
      5. contain a real person, then open the reference line on the next applicant: some calls now
         ring out, and the summary says why.

        What it leaves behind for me:
        <repo>\gate-v130.18.log     every gate's full output, plus the ERROR/FAIL lines at the end

    Change $zip / $repo below if your paths differ. Nothing else needs editing.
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
$zip   = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.18.zip'
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.18'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- 0. the bundle is the one I built
Step "checking the bundle"
if (-not (Test-Path -LiteralPath $zip)) { Die "bundle not found: $zip  (put the v130.18 zip in Downloads, or edit `$zip)" }
# The zip carries THIS file, so it cannot carry its own final hash -- that is why there is no hardcoded
# checksum here. What it checks instead is the thing a bad download actually looks like: a short file.
# The delivery message quotes a sha256; this prints the one it found, so the two can be compared.
$size = (Get-Item -LiteralPath $zip).Length
if ($size -lt 15MB) { Die "the zip is only $([int]($size/1MB)) MB -- a full v130.18 bundle is about 17.7 MB, re-download it" }
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
Write-Host "  sha256 $got" -ForegroundColor Cyan

# BUG-034: a bundle whose CONTENT is new but whose FILE still has the old name is indistinguishable from a
# good download until something looks inside it. The last round failed exactly there. So: the zip must
# contain the handover script that names this version, or the block stops with one sentence and no stack.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$inZip = @()
$zipCheck = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $inZip = $zipCheck.Entries | ForEach-Object { $_.FullName } } finally { $zipCheck.Dispose() }
if ($inZip -notcontains 'HR-ZeroDay/orders/RUN-v130.18.ps1') {
    Die ("this zip is not the v130.18 bundle -- it has no HR-ZeroDay/orders/RUN-v130.18.ps1.`n" +
         "  The file in Downloads is an older one with the same name. Delete it, download the new bundle, " +
         "and check that its size is about 18.8 MB (19,500,000 bytes or more).")
}
Ok "this is the v130.18 bundle ($($inZip.Count) entries, handover script present)"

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
$log = Join-Path $repo 'gate-v130.18.log'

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

    '=== the round is where I said it is (expect: the card, the clock, one wrap) ==='
    if (Test-Path (Join-Path $repo 'docs\22-the-night-shift.md')) { 'doc 22 present' } else { 'FAIL doc 22 MISSING' }
    if (Test-Path (Join-Path $repo 'unity\Assets\Scripts\Game\Desk\IncidentCard.cs')) { 'IncidentCard present' } else { 'FAIL IncidentCard MISSING' }
    if (Test-Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\TextWrap.cs')) { 'TextWrap present' } else { 'FAIL TextWrap MISSING' }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs') -Pattern 'public const int CardX|public const int AnswerY0|HintCostSeconds' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs') -Pattern 'HudId.Incident|AlarmX = 386' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\RunLedger.cs') -Pattern 'TrustRuinEach|FloorPenaltyEach' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Data\Enums.cs') -Pattern 'Contain = 4' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\HudRules.cs') -Pattern 'ContainW = 74, ContainH = 20' | ForEach-Object { '    ' + $_.Line.Trim() }
    Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\Core\Rules\RunLedger.cs') -Pattern 'public int EvasionLevel' | ForEach-Object { '    ' + $_.Line.Trim() }
    if (Test-Path (Join-Path $repo 'orders\05-phases.md')) { Select-String -Path (Join-Path $repo 'orders\05-phases.md') -Pattern '^\| P7 ' | ForEach-Object { $_.Line } }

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
$bad = Select-String -Path $log -Pattern 'ALL TESTS PASSED|TEST\(S\) FAILED|error CS|Error\(s\)|ART PIPELINE OK|CHECK\(S\) FAILED|^\s*PASS:|^\s*FAIL|Exception|IncidentCard|AnswerY0|HintCostSeconds|TextWrap' |
       ForEach-Object { $_.Line.Trim() } | Select-Object -Unique
$bad | ForEach-Object { Write-Host "  $_" }

Write-Host "`nLog written: $log" -ForegroundColor Cyan
Write-Host 'Send me that file AND a screenshot of Play mode with the alarm card on screen. The card is the round; your eye on it is the only verdict that counts.' -ForegroundColor Cyan

# ---- the window is HELD OPEN on purpose (BUG-049): the log is the deliverable --------------------
Write-Host ''
Write-Host '==========================================================================' -ForegroundColor Cyan
Write-Host ' DONE. This window stays open so you can read and copy the log above.' -ForegroundColor Cyan
Write-Host (" Log: " + $log) -ForegroundColor Yellow
Write-Host ' Press Enter to close it.' -ForegroundColor Cyan
Write-Host '==========================================================================' -ForegroundColor Cyan
try { Read-Host | Out-Null } catch { Start-Sleep -Seconds 600 }
