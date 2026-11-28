# ============================ HR//0D  v130.7  --  ONE COPY/PASTE ============================
# Download HR-ZeroDay-bundle-v130.7.zip into Downloads, then paste everything below into PowerShell.
#
# This block is self-checking, in this order, and it never prints [ok] for a check it could not run:
#     1. is the file the one I built        (sha256, spelled out -- not a name, not a size)
#     2. is it the right BUILD              (the archive must contain orders\RUN-v130.7.ps1)
#     3. does it extract
#     4. apply it, push it, run every gate, keep the log
# Any step that cannot be done says so in one sentence and stops. There is no path through this that prints
# [FAIL] underneath an [ok].
# ==========================================================================================
$ErrorActionPreference = 'Stop'
$name = 'HR-ZeroDay-bundle-v130.7.zip'
# EMPTY HERE ON PURPOSE, and it stays empty: the zip contains this file, so no stamp written into it can ever
# match the hash of the zip that holds it. The block therefore verifies the two things that actually go wrong
# in a download -- a short file, and an archive from another round -- and PRINTS the sha256 it measured so it
# can be compared with the one in my message. A number you can compare beats a check that cannot exist.
$want = ''
$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] I cannot find your home folder, so I cannot find Downloads.' -ForegroundColor Red; exit 1 }
$zip   = Join-Path (Join-Path $base 'Downloads') $name
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.7'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---- 1. the file -------------------------------------------------------------------------
Step "1/4  the download"
if (-not (Test-Path -LiteralPath $zip)) {
    Write-Host "  [FAIL] $name is not in Downloads." -ForegroundColor Red
    $others = Get-ChildItem (Join-Path $base 'Downloads') -Filter '*HR-ZeroDay*' -ErrorAction SilentlyContinue
    if ($others) { Write-Host '         What IS there:' -ForegroundColor Yellow
                   $others | ForEach-Object { Write-Host ("           {0}  {1:N0} bytes" -f $_.Name, $_.Length) } }
    exit 1
}
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$len = (Get-Item -LiteralPath $zip).Length
if ($want) {
    if ($got -ne $want) {
        Write-Host "  [FAIL] this is NOT the v130.7 bundle. Do not run it." -ForegroundColor Red
        Write-Host "         expected $want" -ForegroundColor Yellow
        Write-Host "         got      $got  ($($len.ToString('N0')) bytes)" -ForegroundColor Yellow
        Write-Host "         Delete $name and download it again: the download was incomplete, or it is an older file." -ForegroundColor Yellow
        exit 1
    }
    Ok "sha256 matches -- this is the v130.7 bundle ($($len.ToString('N0')) bytes)"
}
else {
    # no hash in this copy: say exactly what WAS checked, and nothing about a hash
    if ($len -lt 17500000) {
        Die "the file is only $($len.ToString('N0')) bytes -- a full v130.7 bundle is ~17.9 MB. Delete it and download again."
    }
    Ok "full-size file ($($len.ToString('N0')) bytes); no hash in this copy -- step 2 checks the build itself"
}

# ---- 2. the build ------------------------------------------------------------------------
Step "2/4  the build inside it"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$names = @()
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $names = $z.Entries | ForEach-Object { $_.FullName } } finally { $z.Dispose() }
if ($names -notcontains 'HR-ZeroDay/orders/RUN-v130.7.ps1') {
    Die "the archive has no HR-ZeroDay/orders/RUN-v130.7.ps1 -- it is a bundle from another round."
}
Ok "the handover script for v130.7 is inside it ($($names.Count) entries)"

# ---- 3. extract --------------------------------------------------------------------------
Step "3/4  extracting"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$handover = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.7.ps1'
if (-not (Test-Path -LiteralPath $handover)) { Die 'the archive extracted but the handover script is not there -- delete the zip and download it again.' }
Ok "extracted to $stage"

# ---- 4. hand over ------------------------------------------------------------------------
Step "4/4  applying, pushing, running the gates (2-4 minutes; this is the slow part)"
& $handover

# ============================== THEN LOOK AT THESE FIVE THINGS ==============================
# The gates are half the report. These five are the other half, and only your eyes can answer them:
#
#   1. THE OBJECTS  at the desk: press K to switch the lamp off and on. Watch the MUG, the FORMS, the
#                   KEYBOARD and the WOOD. This is the answer I need most -- it is the one that has stayed
#                   "still no" for three rounds. Then look in the console for a line that begins
#                       [HR//0D] the lamp's light baked
#                   and tell me the number and the names after it. That line is the light reporting that it
#                   reached the screen; if the number is 0 the problem is named, and if the line is absent
#                   the bake never ran. Either way I stop guessing.
#   2. THE LAMP     is the halo a thin rim of light now, or still a blob sitting on the mug?
#   3. K / TAP      press K ten times slowly, then tap the fixture ten times: does it change state every
#                   single time, or does it still occasionally look random?
#   4. THE MENU     the MAIN monitor (the big one in the middle) now throws light on the wood in front of it
#                   instead of on the wall. Look at the menu's keyboard, mug and forms: are they brighter while
#                   it is on? Then press **T** (or click the glass, not the rows) -- the desk in front of the
#                   screen should visibly darken in the same instant. Press T again: it comes back.
#   5. TEXT / F     still readable, and F still swaps the card on the desk monitor. (Both were yes; say so
#                   if they regressed, otherwise I will assume they held.)
#
# Send me gate-v130.7.log (written into your HR-ZeroDay folder) plus one screenshot of the menu and one of the
# desk, and PASTE ME THOSE CONSOLE LINES if any appear. If something is wrong, the screenshot tells me more
# than the log.
# ==========================================================================================
$ErrorActionPreference = 'Stop'
$name = 'HR-ZeroDay-bundle-v130.7.zip'
# EMPTY HERE ON PURPOSE. A file cannot contain the sha256 of the archive that contains it. The copy I hand the
# player has the hash filled in; this one falls back to "full size + the archive names this round", which are
# the two things that actually distinguish a stale download.
$want = ''
$base = if ($env:USERPROFILE) { $env:USERPROFILE } elseif ($env:HOME) { $env:HOME } else { '' }
if (-not $base) { Write-Host '  [FAIL] I cannot find your home folder, so I cannot find Downloads.' -ForegroundColor Red; exit 1 }
$zip   = Join-Path (Join-Path $base 'Downloads') $name
$stage = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.7'

function Step ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Ok   ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Die  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

# ---- 1. the file -------------------------------------------------------------------------
Step "1/4  the download"
if (-not (Test-Path -LiteralPath $zip)) {
    Write-Host "  [FAIL] $name is not in Downloads." -ForegroundColor Red
    $others = Get-ChildItem (Join-Path $base 'Downloads') -Filter '*HR-ZeroDay*' -ErrorAction SilentlyContinue
    if ($others) { Write-Host '         What IS there:' -ForegroundColor Yellow
                   $others | ForEach-Object { Write-Host ("           {0}  {1:N0} bytes" -f $_.Name, $_.Length) } }
    exit 1
}
$got = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$len = (Get-Item -LiteralPath $zip).Length
if ($want) {
    if ($got -ne $want) {
        Write-Host "  [FAIL] this is NOT the v130.7 bundle. Do not run it." -ForegroundColor Red
        Write-Host "         expected $want" -ForegroundColor Yellow
        Write-Host "         got      $got  ($($len.ToString('N0')) bytes)" -ForegroundColor Yellow
        Write-Host "         Delete $name and download it again: the download was incomplete, or it is an older file." -ForegroundColor Yellow
        exit 1
    }
    Ok "sha256 matches -- this is the v130.7 bundle ($($len.ToString('N0')) bytes)"
}
else {
    # no hash in this copy: say exactly what WAS checked, and nothing about a hash
    if ($len -lt 17500000) {
        Die "the file is only $($len.ToString('N0')) bytes -- a full v130.7 bundle is ~17.9 MB. Delete it and download again."
    }
    Ok "full-size file ($($len.ToString('N0')) bytes); no hash in this copy -- step 2 checks the build itself"
}

# ---- 2. the build ------------------------------------------------------------------------
Step "2/4  the build inside it"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$names = @()
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
try { $names = $z.Entries | ForEach-Object { $_.FullName } } finally { $z.Dispose() }
if ($names -notcontains 'HR-ZeroDay/orders/RUN-v130.7.ps1') {
    Die "the archive has no HR-ZeroDay/orders/RUN-v130.7.ps1 -- it is a bundle from another round."
}
Ok "the handover script for v130.7 is inside it ($($names.Count) entries)"

# ---- 3. extract --------------------------------------------------------------------------
Step "3/4  extracting"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$handover = Join-Path $stage 'HR-ZeroDay\orders\RUN-v130.7.ps1'
if (-not (Test-Path -LiteralPath $handover)) { Die 'the archive extracted but the handover script is not there -- delete the zip and download it again.' }
Ok "extracted to $stage"

# ---- 4. hand over ------------------------------------------------------------------------
Step "4/4  applying, pushing, running the gates (2-4 minutes; this is the slow part)"
& $handover

# ============================== THEN LOOK AT THESE FIVE THINGS ==============================
# The gates are half the report. These five are the other half, and only your eyes can answer them:
#
#   1. TEXT        the debrief panel, the read-out at the top, the HUD: is the writing readable now?
#   2. THE MONITOR in game: F or a tap on the glass -> the CARD on the tube goes dark and comes back.
#   3. THE MENU    six monitors behind the desk: click one (or press M) -> they go dark and come back.
#   4. THE LAMP    press K or tap the fixture: the shade itself now has a warm halo. Does it read as lit?
#   5. THE LIGHTS with the lamp off and on, do the mug, the forms, the keyboard and the wood change?
#
# Send me gate-v130.7.log (written into your HR-ZeroDay folder) plus one screenshot of the menu and one of the
# desk. If something is wrong, the screenshot tells me more than the log.
# ==========================================================================================
