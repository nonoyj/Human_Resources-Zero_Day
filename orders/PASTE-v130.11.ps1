# ============================ HR//0D  v130.11  --  ONE COPY/PASTE ============================
# Put HR-ZeroDay-bundle-v130.11.zip in Downloads, then paste this whole block into PowerShell.
#
# It applies the round to a branch called front-end, NOT to main, and runs every gate into one log.
#   * main           stays exactly where it is -- nothing this round can touch it
#   * front-end      takes v130.11; when you say so, `git checkout main; git merge front-end` promotes it
#   * to see what differs:  git diff main..front-end --stat
#
# THIS ROUND IS THE RESEARCH YOU ASKED FOR, TURNED INTO A FIX. Your screenshots proved the mug was its
# unlit sprite in both states; the light pass was failing silently. It now reports what it did, the lamp's
# halo finally switches off with the lamp, and the halo is a cast on the desk instead of a fog on the wall.
# ==========================================================================================
$ErrorActionPreference = 'Stop'
$name = 'HR-ZeroDay-bundle-v130.11.zip'
# THE TWO-VARIANT RULE (BUG-049). This loose copy keeps $want EMPTY: any hash written here becomes a lie the
# moment the next bundle is built. Build-Bundle.ps1 stamps THE PACKAGED COPY inside the zip with the hash of the
# zip it is in, and reads it back to prove it. With an empty stamp this block still refuses a short file and a
# bundle from another round, and it PRINTS the sha256 it measured so you can compare it with my message.
$want = ''

# ---- BUG-049 (carried since v130.8): A PASTE HAS NO FILE, SO IT HANDS OVER TO ONE THAT DOES --------------------
# "The powershell automatically closes after pasting this command". Work is done in the pasted window, so when
# that window goes the log goes with it. From step 4 on, the work happens in a console window started with
# -NoExit against the handover FILE, and that window stays open whatever happens.

$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] I cannot find your home folder, so I cannot find Downloads.' -ForegroundColor Red; exit 1 }
$zip   = Join-Path (Join-Path $base 'Downloads') $name
$repo  = Join-Path $base 'HR-ZeroDay'
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.11'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

Step "1/5  the download"
if (-not (Test-Path -LiteralPath $zip)) {
    Write-Host "  [FAIL] $name is not in Downloads." -ForegroundColor Red
    Get-ChildItem (Join-Path $base 'Downloads') -Filter '*HR-ZeroDay*' -ErrorAction SilentlyContinue |
        ForEach-Object { Write-Host ("         what IS there: {0}  {1:N0} bytes" -f $_.Name, $_.Length) }
    exit 1
}
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$len = (Get-Item -LiteralPath $zip).Length
if ($want) {
    if ($got -ne $want) {
        Die ("this is NOT the v130.11 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
    }
    Ok "sha256 matches -- this is the v130.11 bundle ($($len.ToString('N0')) bytes)"
}
else {
    # no hash in this copy: say exactly what WAS checked and nothing about a hash
    if ($len -lt 17500000) {
        Die "the file is only $($len.ToString('N0')) bytes -- a full v130.11 bundle is about 17.3 MB. Delete it and download again."
    }
    Ok "full-size file ($($len.ToString('N0')) bytes); sha256 measured: $got"
    Write-Host "         compare that sha256 with the one in my message -- step 2 also proves it is this round" -ForegroundColor Yellow
}

Step "2/5  the build inside it"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $names = @($z.Entries | ForEach-Object { $_.FullName }) } finally { $z.Dispose() }
if ($names -notcontains 'HR-ZeroDay/orders/RUN-v130.11.ps1') { Die 'the archive has no orders/RUN-v130.11.ps1 -- it is a bundle from another round.' }
Ok "the handover script for v130.11 is inside it ($($names.Count) entries)"

Step "3/5  extracting"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$handover = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.11.ps1'
if (-not (Test-Path -LiteralPath $handover)) { Die 'extracted, but orders\RUN-v130.11.ps1 is not there -- delete the zip and download it again.' }
Ok "extracted to $stage"

Step "4/5  applying, pushing to front-end, running the gates (2-4 minutes)"
# run it in a window that STAYS OPEN (BUG-049). -Wait so step 5 below still reports afterwards, and
# HRD_IN_WINDOW stops the handover from opening a third window of its own.
$env:HRD_IN_WINDOW = '1'
Write-Host '  the gates are running in the new window; it will stay open at the end' -ForegroundColor Cyan
Start-Process -FilePath 'powershell.exe' -Wait -ArgumentList @('-NoExit', '-NoProfile', '-ExecutionPolicy',
    'Bypass', '-File', ('"' + $handover + '"'))

Step "5/5  confirming where you are"
Set-Location $repo
Write-Host ("  branch now : " + (git rev-parse --abbrev-ref HEAD)) -ForegroundColor Cyan
Write-Host ("  main is at : " + (git rev-parse --short main) + "   <- untouched until you say so") -ForegroundColor Cyan
Write-Host ("  front-end  : " + (git rev-parse --short front-end)) -ForegroundColor Cyan
Write-Host ""
Write-Host "  Send back: $(Join-Path $repo 'gate-v130.11.log')" -ForegroundColor Yellow

# ============================== THEN LOOK AT THESE FIVE THINGS ==============================
#   1. THE CONSOLE LINE. In Play mode, before touching anything, find:
#          [HR//0D] menu light: N of M surface px moved a step, 6 sources, ladder 26 rungs.
#            Objects: mug YES, keyboard YES, ...
#      COPY THAT LINE. It is the whole diagnosis. If it says mug NO, the light pass is not reaching the
#      mug on your machine and the line next to it says which rung is missing. If it says mug YES and you
#      still cannot see a change, the problem is the value being too small, not the path.
#   2. THE LAMP, ON AND OFF. Press K once. The wood under the lamp and the mug, keyboard, mouse and
#      papers should each change shade -- and the lamp's own shade should NOT. Look at the wall above
#      the desk: it should stay dark. That is the thing that has been wrong for five rounds.
#   3. ONCE MORE, SLOWLY. Press K again. If you cannot tell which state is which, say so plainly --
#      "I can't see a difference" is the most useful answer you can give me at this point.
#   4. THE DESK SCENE. Press K there too: coffee, forms, keyboard, mouse.
#   5. TEXT / F     still readable, and F still swaps the card? Say so if either regressed.
#
# TWO PICTURES ARE IN YOUR DRIVE FOLDER with the bundle, both lamp-OFF over lamp-ON, both drawn from the
# same three light passes the game runs:
#   v130.11-menu-lamp.png     the front door
#   v130.11-props.png         the desk's four props
#
# You can close the gate window when it finishes -- the log is already written to
#   %USERPROFILE%\HR-ZeroDay\gate-v130.11.log
# and that file plus the menu-light console line is what I need back.
# ==========================================================================================
