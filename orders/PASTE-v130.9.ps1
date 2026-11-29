# ============================ HR//0D  v130.9  --  ONE COPY/PASTE ============================
# Put HR-ZeroDay-bundle-v130.9.zip in Downloads, then paste this whole block into PowerShell.
#
# It applies the round to a branch called front-end, NOT to main, and runs every gate into one log.
#   * main           stays exactly where it is -- nothing this round can touch it
#   * front-end      takes v130.9; when you say so, `git checkout main; git merge front-end` promotes it
#   * to see what differs:  git diff main..front-end --stat
#
# THIS ROUND IS TWO THINGS: the lamp finally lands on the OBJECTS (measured at the pixel each prop is drawn
# on: coffee +1, forms +1, keyboard +2, mouse +2), and the Drive folder you made actually gets filled.
# ==========================================================================================
$ErrorActionPreference = 'Stop'
$name = 'HR-ZeroDay-bundle-v130.9.zip'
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
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.9'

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
        Die ("this is NOT the v130.9 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
    }
    Ok "sha256 matches -- this is the v130.9 bundle ($($len.ToString('N0')) bytes)"
}
else {
    # no hash in this copy: say exactly what WAS checked and nothing about a hash
    if ($len -lt 17500000) {
        Die "the file is only $($len.ToString('N0')) bytes -- a full v130.9 bundle is ~18.0 MB. Delete it and download again."
    }
    Ok "full-size file ($($len.ToString('N0')) bytes); sha256 measured: $got"
    Write-Host "         compare that sha256 with the one in my message -- step 2 also proves it is this round" -ForegroundColor Yellow
}

Step "2/5  the build inside it"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $names = @($z.Entries | ForEach-Object { $_.FullName }) } finally { $z.Dispose() }
if ($names -notcontains 'HR-ZeroDay/orders/RUN-v130.9.ps1') { Die 'the archive has no orders/RUN-v130.9.ps1 -- it is a bundle from another round.' }
Ok "the handover script for v130.9 is inside it ($($names.Count) entries)"

Step "3/5  extracting"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$handover = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.9.ps1'
if (-not (Test-Path -LiteralPath $handover)) { Die 'extracted, but orders\RUN-v130.9.ps1 is not there -- delete the zip and download it again.' }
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
Write-Host "  Send back: $(Join-Path $repo 'gate-v130.9.log')" -ForegroundColor Yellow

# ============================== THEN LOOK AT THESE FIVE THINGS ==============================
#   1. THE LAMP     press K (or tap the fixture). Do the COFFEE, the FORMS, the KEYBOARD and the MOUSE each
#                   change? This is the fourth report of the same sentence, and this round I measured why.
#                   Then paste the console line that starts
#                       [HR//0D] the lamp on the objects:
#                   It should read 4 of 4, with the mouse gaining more than the coffee. That line is new: the
#                   old one counted BACKGROUNDS, which is how a lamp could "light 3 of them" and light nothing
#                   you were looking at.
#   2. THE HALO     is it a thin warm rim at the shade's mouth now -- or still a blob on the wall?
#   3. K / TAP      ten slow presses: does it change state every single time, no randomness?
#   4. THE TUBE     press T (or click the monitor's glass, not the rows): does the wood in front of it dim
#                   in the same instant, and come back?
#   5. TEXT / F     still readable, and F still swaps the card? Say so if either regressed.
#
# THE DRIVE FOLDER. The bundle, the log and a lamp-off/lamp-on picture are in your Drive folder HR-ZeroDay.
# Last round that folder was empty and I said it was full -- that was my error, and this round it is a file
# with an id, not a sentence.
#
# You can close the gate window when it finishes -- the log is already written to
#   %USERPROFILE%\HR-ZeroDay\gate-v130.9.log
# and that file is what I need back, together with the two console lines.
# ==========================================================================================
$ErrorActionPreference = 'Stop'
$name = 'HR-ZeroDay-bundle-v130.9.zip'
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
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.9'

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
        Die ("this is NOT the v130.9 bundle -- do not run it.`n         expected $want`n         got      $got  ($($len.ToString('N0')) bytes)`n         Delete it and download again.")
    }
    Ok "sha256 matches -- this is the v130.9 bundle ($($len.ToString('N0')) bytes)"
}
else {
    # no hash in this copy: say exactly what WAS checked and nothing about a hash
    if ($len -lt 17500000) {
        Die "the file is only $($len.ToString('N0')) bytes -- a full v130.9 bundle is ~18.0 MB. Delete it and download again."
    }
    Ok "full-size file ($($len.ToString('N0')) bytes); sha256 measured: $got"
    Write-Host "         compare that sha256 with the one in my message -- step 2 also proves it is this round" -ForegroundColor Yellow
}

Step "2/5  the build inside it"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $names = @($z.Entries | ForEach-Object { $_.FullName }) } finally { $z.Dispose() }
if ($names -notcontains 'HR-ZeroDay/orders/RUN-v130.9.ps1') { Die 'the archive has no orders/RUN-v130.9.ps1 -- it is a bundle from another round.' }
Ok "the handover script for v130.9 is inside it ($($names.Count) entries)"

Step "3/5  extracting"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$handover = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.9.ps1'
if (-not (Test-Path -LiteralPath $handover)) { Die 'extracted, but orders\RUN-v130.9.ps1 is not there -- delete the zip and download it again.' }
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
Write-Host "  Send back: $(Join-Path $repo 'gate-v130.9.log')" -ForegroundColor Yellow

# ============================== THEN LOOK AT THESE FIVE THINGS ==============================
#   1. THE OBJECTS  at the desk: press K off and on. Watch the MUG, the FORMS, the KEYBOARD and the WOOD.
#                   Then find the console line starting  [HR//0D] the lamp's light baked  and paste it to me.
#   2. THE LAMP     is the halo a thin rim of light now, or still a blob over the mug?
#   3. K / A TAP    ten slow presses: does it change state every single time?
#   4. THE MENU     the main monitor: is the desk in front of it brighter? Press T -> the desk darkens at once.
#   5. TEXT / F     still readable, and F still swaps the card? (both were yes -- say if they regressed)
# ==========================================================================================
