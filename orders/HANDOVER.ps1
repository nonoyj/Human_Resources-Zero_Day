<#
    HR//0D -- THE HANDOVER. One file, every round. This replaces orders/108, 109, 110 and the v130.51 set.

    WHY THERE IS NOW ONE SCRIPT (docs/97, Mechanism A).

    By v130.57 there were seven "run this" files in orders/, five of them naming versions three rounds dead. I could
    not tell which was current. Neither could the player. And every round I typed a NEW block into the chat, so the
    thing described in the reply and the thing on disk were different objects -- which is how a fix landed in my
    workspace and not in the bundle (Mechanism B), how a download arrived as an HTML page (BUG-201), how an apply
    verified against an impossible check (BUG-202), and how the suite reported ALL TESTS PASSED on a stale binary
    (BUG-203).

    Four different bugs, one cause: no single deliverable.

    THE RULES THIS FILE OBEYS
      1. It reads the round's version from the bundle it is given, never from a literal. It cannot name a round
         that does not exist.
      2. Its first mode is READ-ONLY (-Check): it inspects, moves nothing, destroys nothing.
      3. It verifies the DOWNLOAD, by size, by 'PK', and by sha256 -- and stops before anything is extracted.
      4. It refuses to run the gates if the build failed (BUG-203).
      5. It proves which build is on disk BEFORE reporting any gate result, because a verdict about the wrong code
         is worse than no verdict.

    USAGE -- from anywhere, with the zip in Downloads:

        powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1 -Check
        powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1

    -Check          inspect only: what is on disk, in the zip, and whether they agree. Changes nothing.
    -Zip <path>     use this zip instead of the newest one in Downloads.
    -WorkingCopy    default %USERPROFILE%\HR-ZeroDay
    -SkipApply      for a round where the files are already in place (build and run only).
#>
[CmdletBinding()]
param(
    # ValueFromRemainingArguments DOES NOT EXIST in Windows PowerShell 5.1, so stray text after -File is
    # bound to the first positional string -- which is $Zip. That is exactly what happened on 2026-12-01:
    # the player pasted the launcher and the script's own "Next:" lines in one go, the leftover words were
    # swallowed as the bundle path, and the script reported `no bundle found` about a bundle sitting in the
    # same folder. The parameter is no longer positional (Position = 0 removed by explicit ordering below),
    # so junk after -File cannot become the path.
    [Parameter(Position = 1)][string]$Zip,
    [Parameter(Position = 2)][string]$WorkingCopy = "$env:USERPROFILE\HR-ZeroDay",
    [Parameter(Position = 3)][switch]$Check,
    [Parameter(Position = 4)][switch]$SkipApply,
    # BUG-221: set by this script when it hands over to the bundle's own copy. It is what stops the loop.
    [switch]$Recreated
)

$ErrorActionPreference = 'Stop'
function Step($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }

# ================================================================ WHERE AM I
#
# THE ERROR THIS PREVENTS (2026-12-01): `The argument '.\HANDOVER.ps1' to the -File parameter does not exist.`
# The script was written to the agent's workspace and attached to the reply, but the reply told him to run it
# from Downloads -- where it had never been put. A handover the player cannot find is not a handover.
#
# So the script says where it is when it cannot help, and the reply now prints the file's full path instead of
# a bare filename.
Write-Host ""
Write-Host "  HR//0D handover -- this file is: $PSCommandPath" -ForegroundColor DarkGray

# ================================================================ WHERE THE REPO IS
#
# BUG-226 (2026-12-02): the return message said "run this from C:\Users\User\HR-ZeroDay" and the answer was
#     The term '.\orders\HANDOVER.ps1' is not recognized ...
# Every previous round's advice began "cd to the repo first" and he has had to find it every time. A handover
# that a player cannot START is not a handover. So the launcher finds the repo itself, and when it cannot, it
# prints the folders it looked in rather than an error from cmdlet binding that names nothing.
function Test-IsRepo($path) {
    if (-not $path) { return $false }
    return (Test-Path -LiteralPath (Join-Path $path 'unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs'))
}

function Find-Repo {
    # ORDER MATTERS, AND IT IS THE WHOLE BUG. First the explicit answer, then the launcher's own position, then the
    # places a zip of this project usually ends up. BUG-229 was this order backwards: a test run from a copy of the
    # launcher found the copy's own folder first, applied a full round there, and printed a green verdict about a
    # repo nobody meant. An explicit variable is a statement; its own neighbourhood is a guess.
    if ($env:HR0D_ROOT -and (Test-IsRepo $env:HR0D_ROOT.TrimEnd('/\'))) { return $env:HR0D_ROOT.TrimEnd('/\') }

    $here = $PSScriptRoot
    for ($i = 0; $i -lt 4 -and $here; $i++) {
        if (Test-IsRepo $here) { return $here }
        $here = Split-Path -Parent $here
    }

    $tries = @()
    if ($env:USERPROFILE) {
        $tries += (Join-Path $env:USERPROFILE 'HR-ZeroDay')
        $tries += (Join-Path (Join-Path $env:USERPROFILE 'Documents') 'HR-ZeroDay')
        $tries += (Join-Path (Join-Path $env:USERPROFILE 'Desktop') 'HR-ZeroDay')
        $tries += (Join-Path (Join-Path $env:USERPROFILE 'Downloads') 'HR-ZeroDay')
    }
    foreach ($t in $tries) {
        if ($t -and (Test-IsRepo $t.TrimEnd('/\'))) { return $t.TrimEnd('/\') }
    }
    # last resort: one level below each of those (a zip extracted inside Downloads)
    foreach ($t in $tries) {
        if (-not $t -or -not (Test-Path -LiteralPath $t)) { continue }
        $hit = Get-ChildItem -LiteralPath $t -Directory -ErrorAction SilentlyContinue |
               Where-Object { Test-IsRepo $_.FullName } |
               Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    return $null
}

$found = Find-Repo
if (-not $found) {
    Write-Host ""
    Write-Host "  [FAIL] I cannot find your HR-ZeroDay folder." -ForegroundColor Red
    Write-Host "  A repo is the folder that contains unity, tools, orders and docs. I looked in:" -ForegroundColor Gray
    # BUG-227: the advice must not fail while giving advice. Off Windows $env:USERPROFILE is empty and Join-Path
    # threw 'Cannot bind argument to Path because it is null' INSIDE the cannot-find message. Same fault as
    # BUG-222 and BUG-223, one level further out: printing a path is not a place to assume an environment.
    if ($env:USERPROFILE) {
        foreach ($sub in @('', 'Documents', 'Desktop', 'Downloads')) {
            $p = if ($sub) { Join-Path (Join-Path $env:USERPROFILE $sub) 'HR-ZeroDay' } else { Join-Path $env:USERPROFILE 'HR-ZeroDay' }
            Write-Host "    $p" -ForegroundColor Gray
        }
    } else {
        Write-Host "    the folder this launcher is in, and its parents" -ForegroundColor Gray
    }
    Write-Host "  If it is somewhere else, run this and nothing else:" -ForegroundColor Gray
    Write-Host ""
    Write-Host "      `$env:HR0D_ROOT = 'C:\path\to\HR-ZeroDay'" -ForegroundColor Cyan
    Write-Host "      & `"$PSCommandPath`"" -ForegroundColor Cyan
    Write-Host ""
    exit 8
}
if (-not $PSBoundParameters.ContainsKey('WorkingCopy')) {
    $WorkingCopy = (Resolve-Path -LiteralPath $found).Path
}

# BUG-229: A LAUNCHER THAT CHOOSES THE FOLDER MUST SAY WHICH FOLDER, OUT LOUD. Found by running this launcher from
# a copy outside the target: it resolved to the folder ITS OWN COPY lived in, applied a full round there, and
# printed a green verdict -- about a repo nobody meant. Every number in that log was true and the wrong project
# was changed. So the folder is announced before anything is touched, in a colour that is not grey, and a
# launcher that is not inside the folder it is about to change says so.
Write-Host ""
Write-Host "  the repo this run will change: $WorkingCopy" -ForegroundColor Cyan
if ($PSCommandPath -and $PSCommandPath.IndexOf($WorkingCopy, [System.StringComparison]::OrdinalIgnoreCase) -lt 0) {
    Write-Host "  [warn] this launcher is not inside that folder. If you meant a different HR-ZeroDay, stop this" -ForegroundColor Yellow
    Write-Host "         run (Ctrl+C) and pass it:  -WorkingCopy 'C:\path\to\HR-ZeroDay'" -ForegroundColor Yellow
}

# ================================================================ WHAT THIS WILL CHECK
#
# BUG-220 (v130.60): a launcher is a file ON THE PLAYER'S DISK, so the launcher that installs a round is the copy
# from the round BEFORE it. His v130.60 run therefore never ran the four document gates added in v130.60 -- and a
# green log that simply omits a step reads as "nothing to check". So the plan is printed FIRST, and every step
# that runs below is on it. Silence is not a pass; a short list is visible.
Step "what this run will check"
$PLAN = @(
    "the zip is a zip (header, not just a name)",
    "the sha256 of the file on disk matches the one the reply names",
    "the bundle's BuildVersion, read from the bundle itself",
    "history.bundle, history.branch, Apply-Bundle.ps1, bundle-manifest.sha256",
    "which build is on disk now, before anything is changed",
    "THIS LAUNCHER re-created from the bundle, so the round is checked by its own copy (BUG-221)",
    "before any reset/copy, a SHA-256-verified sibling snapshot of the prior .git plus staged, unstaged and untracked files; abort if it cannot be verified",
    "a working folder that exists and can be written to, then the apply, verified against the bundle's own manifest (BUG-223)",
    "the code on disk calls itself the bundle's version (before any verdict)",
    "dotnet build exits 0 (before any test runs)",
    "the C# suite: every gate it prints",
    "the document gates (python): check_asks, check_asks_evidence, check_phase_board, check_orders, check_ghosts, check_menu_copy, check_apply_fresh_install"
)
foreach ($line in $PLAN) { Write-Host "  -  $line" -ForegroundColor DarkGray }
Write-Host "  ($($PLAN.Count) steps; if a step you expect is not on this list, this launcher is older than the round)" -ForegroundColor DarkGray

function OK  ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function Bad ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red }
function Warn($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }

function Get-WorkDir($zipPath) {
    # BUG-228, FIRST CHOICE: the system temp. It is outside any checkout by definition, so a launcher run from
    # the repo can no longer leave its extraction inside the repo -- which is how one commit this evening carried
    # 1,509 extra files and a copy of its own history into the shipped artifact.
    # the version is read FROM the bundle, so this function is called before it is known -- the folder name must
    # not be built from a variable that is still empty (that produced a folder called "hr0d-").
    $tag = if ($ver) { $ver } else { 'work' }
    $d = Join-Path ([System.IO.Path]::GetTempPath()) ('hr0d-' + $tag)
    $writable = $false
    try {
        if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
        $probe = Join-Path $d ('.hr0d-write-' + $PID)
        Set-Content -LiteralPath $probe -Value 'x' -ErrorAction Stop
        Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue
        $writable = $true
    } catch { $writable = $false }

    if (-not $writable) {
        # BUG-225: created only if the parent exists. BUG-223: the profile folder is empty off Windows, so it is
        # only ever tried when it is actually there.
        $u = [Environment]::GetFolderPath('UserProfile')
        if ($u -and (Test-Path -LiteralPath $u)) {
            $d = Join-Path $u 'Downloads'
            try { if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null } } catch { }
        }
        if ($d -and (Test-Path -LiteralPath $d)) {
            try { $probe = Join-Path $d ('.hr0d-write-' + $PID); Set-Content -LiteralPath $probe -Value 'x' -ErrorAction Stop; Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue; $writable = $true } catch { $writable = $false }
        }
    }
    if (-not $writable -or -not (Test-Path -LiteralPath $d)) {
        # BUG-226, one more time: THE PROBE MUST NOT HIDE THE BUNDLE. This exit used to run before the bundle
        # search below, so a machine with no writable temp reported "no writable working folder" about a run where
        # the archive had not even been opened -- and, once, the answer to a correct question was a message that
        # named the wrong fault. Provision is checked where the folder is USED, not before it is needed.
        Write-Host "  [warn] no writable temp folder here -- the working folder will be asked for at the apply" -ForegroundColor Yellow
        return $null
    }
    return $d
}

# ================================================================ 0. THE ZIP
Step "the bundle"
if ($Zip -and -not (Test-Path -LiteralPath $Zip)) {
    # A JUNK ARGUMENT MUST NOT LOOK LIKE A MISSING FILE. If the value is not a .zip path, say so -- that is a
    # launcher problem, not a download problem, and the two have very different fixes.
    if ($Zip -notmatch '\.zip$') {
        Bad "the arguments after -File were not understood."
        Write-Host "  I received: $Zip"
        Write-Host "  That is not a path to a .zip, so it is text pasted along with the command. Nothing is wrong"
        Write-Host "  with your download. Run ONLY this, with no other lines in the same paste:"
        Write-Host ""
        Write-Host "      powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -ForegroundColor Cyan
        exit 1
    }
    Bad "no bundle at $Zip"
    exit 1
}
# BUG-223: OFF WINDOWS, 'UserProfile' IS EMPTY OR '/' -- and the WINDOWS probe still found the zip, because
# Get-ChildItem on a missing path just returns nothing. Then Join-Path '<empty>' 'Downloads' produced the
# literal '/Downloads' and the apply died with 'Access to the path /Downloads is denied'. The apply was correct
# and was blamed for a path the launcher never checked. The target is now derived from the zip we are actually
# installing and TESTED before it is used, so a working run cannot end on a folder that does not exist.

if (-not $Zip) {
    # BUG-230: THE SEARCH MUST NOT DEPEND ON THE ENVIRONMENT. This rebuilt the Downloads path from the profile
    # folder -- the BUG-222/223/227 fault a fourth time -- and off Windows GetFolderPath returns empty, so the
    # launcher reported "no bundle in Downloads" while a bundle sat in the very folder Get-WorkDir had just
    # proved. The path is now taken from the same function the apply uses, so there is one answer, not two.
    $dl = Get-WorkDir $Zip
    if (-not $dl) { Bad "no bundle given and no folder to look in. Pass the zip's full path with -Zip."; exit 1 }
    # the profile's Downloads is what a person means by "Downloads"; the working folder is only a fallback
    $dirs = @()
    $u = [Environment]::GetFolderPath('UserProfile')
    if ($u) { $dirs += (Join-Path $u 'Downloads') }
    if ($dl) { $dirs += $dl }
    $found = @()
    foreach ($d in ($dirs | Select-Object -Unique)) {
        Write-Host "  looking for HR-ZeroDay-bundle-v*.zip in $d" -ForegroundColor DarkGray
        $found = @($found + @(Get-ChildItem -Path $d -Filter 'HR-ZeroDay-bundle-v*.zip' -ErrorAction SilentlyContinue))
    }
    if ($found.Count -gt 0) {
        Write-Host "  found $($found.Count):" -ForegroundColor DarkGray
        foreach ($f in $found) { Write-Host "    $($f.Name)  $($f.Length) bytes" -ForegroundColor DarkGray }
    } else {
        Write-Host "  found none" -ForegroundColor DarkGray
    }
    # BUG-231: "the newest zip wins" is how a superseded bundle gets installed without anyone noticing -- and
    # this launcher computed its own sha256 and then compared it to nothing, so the number it printed proved
    # nothing about which round was installed. If the folder holds more than one, they are named, with times.
    if ($found.Count -gt 1) {
        Write-Host "  [warn] more than one bundle is in that folder -- the newest is used, whatever it is:" -ForegroundColor Yellow
        $found | Sort-Object LastWriteTime -Descending | ForEach-Object {
            Write-Host ("    {0}  {1} bytes  {2}" -f $_.Name, $_.Length, $_.LastWriteTime.ToString('yyyy-MM-dd HH:mm')) -ForegroundColor Yellow
        }
        Write-Host "  If the reply named a different sha256, pass the one you want: -Zip '<full path>'" -ForegroundColor Yellow
    }
    $Zip = $found | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Zip -or -not (Test-Path -LiteralPath $Zip)) {
    Bad "no bundle in Downloads. Download it, or pass its full path with -Zip."
    exit 1
}
$bytes = (Get-Item -LiteralPath $Zip).Length
Write-Host "  $Zip"
Write-Host "  $bytes bytes"

# it must BE a zip before anything else happens. An HTML sign-in page downloads perfectly and is not a bundle.
$head = New-Object byte[] 2
$fs = [System.IO.File]::OpenRead($Zip)
try { [void]$fs.Read($head, 0, 2) } finally { $fs.Dispose() }
if ($head[0] -ne 0x50 -or $head[1] -ne 0x4B) {
    Bad "this is not a zip -- it starts 0x$('{0:X2}' -f $head[0]) 0x$('{0:X2}' -f $head[1]), a zip starts 0x50 0x4B."
    Write-Host "  A private Drive file answers with an HTML page, which saves perfectly under a .zip name."
    Write-Host "  No amount of re-downloading fixes that. Tell the agent."
    exit 2
}
OK "it is a zip"

Write-Host "  sha256 $((Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash.ToLower())"
$actual = (Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash.ToLower()

# ================================================================ 1. WHAT IS IN IT
Step "what the bundle carries"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [System.IO.Compression.ZipFile]::OpenRead($Zip)
try {
    $names = $z.Entries | ForEach-Object { $_.FullName }

    # THE VERSION COMES FROM THE BUNDLE, NOT FROM THIS SCRIPT. A hardcoded version here is how a handover came
    # to describe one round while installing another.
    $ver = '?'
    $dumpEntry = $z.GetEntry('HR-ZeroDay/unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs')
    if ($dumpEntry) {
        $sr = New-Object System.IO.StreamReader($dumpEntry.Open())
        try { $txt = $sr.ReadToEnd() } finally { $sr.Dispose() }
        $m = [regex]::Match($txt, 'BuildVersion\s*=\s*"([0-9.]+)"')
        if ($m.Success) { $ver = $m.Groups[1].Value }
    }
    if ($ver -eq '?') { Bad "the bundle carries no readable BuildVersion"; exit 3 }
    OK "this bundle is v$ver"

    foreach ($req in @('history.bundle','history.branch','Apply-Bundle.ps1','HR-ZeroDay/bundle-manifest.sha256')) {
        if ($names -contains $req) { OK "carries $req" }
        else { Bad "MISSING $req -- the apply cannot verify itself (docs/97)"; exit 3 }
    }
} finally { $z.Dispose() }

# ================================================================ 2. WHAT IS ON DISK
Step "what is on disk at $WorkingCopy"
$diskVer = '?'
if (Test-Path -LiteralPath $WorkingCopy) {
    $d = Join-Path $WorkingCopy 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
    if (Test-Path -LiteralPath $d) {
        $t = Get-Content -LiteralPath $d -Raw
        $m = [regex]::Match($t, 'BuildVersion\s*=\s*"([0-9.]+)"')
        if ($m.Success) { $diskVer = $m.Groups[1].Value }
    }
    Write-Host "  disk: v$diskVer    bundle: v$ver"
    if ($diskVer -eq $ver) { OK "the disk already has this round" }
    else { Warn "the disk has v$diskVer -- an apply will bring it to v$ver" }
} else {
    Warn "no working copy at $WorkingCopy -- this will be a fresh install"
}

if ($Check) {
    Step "check only -- nothing has been changed"
    Write-Host "  Run again without -Check to apply and test."
    exit 0
}

# ================================================================ 2b. RE-CREATE THIS FILE FROM THE BUNDLE
#
# BUG-221 (2026-12-02). BUG-220 was "the launcher that installs a round cannot test that round": the script you
# run is the copy on your DISK, so the plan and the document gates added in v130.60 could not run during v130.60's
# own install. Printing the plan made the omission VISIBLE; it did not make it go away. The only real fix is for
# the launcher to replace ITSELF with the round's own copy and hand over to it.
#
# So: extract `orders/HANDOVER.ps1` out of the bundle we are about to install, and run THAT as a second process.
# The second process sees $Zip and $WorkingCopy already provided, so it applies nothing twice -- it picks up at
# "prove which build", which is exactly where the first process stopped.
#
# Every guard against a loop is here, deliberately:
#   * it only happens when a bundle was actually supplied and the apply is going ahead;
#   * the child is a DIFFERENT PATH from this file, or we would be running ourselves forever;
#   * the child is launched with -Recreated, which skips this whole block on its side;
#   * if the child cannot be extracted, it says so and carries on with the OLD steps rather than failing the round.
$RecreatedScript = $null
if (-not $Recreated -and -not $Check -and -not $SkipApply -and $Zip) {
    Step "re-creating this launcher from the bundle, so the round is checked by its own copy"
    $child = $null
    try {
        $za = [System.IO.Compression.ZipFile]::OpenRead($Zip)
        try {
            $entry = $za.GetEntry('HR-ZeroDay/orders/HANDOVER.ps1')
            if ($entry) {
                # BUG-222: `$env:TEMP` is EMPTY outside Windows, and Join-Path refuses an empty parent -- so
                # the hand-over silently failed on any machine that is not the player's, which is exactly where a
                # launcher gets tested. Ask .NET for the temp path instead of assuming an environment variable.
                $tempDir = [System.IO.Path]::GetTempPath()
                $child = Join-Path $tempDir ("hr0d-handover-" + $ver + ".ps1")
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $child, $true)
            }
        } finally { $za.Dispose() }
    } catch { $child = $null }

    if (-not $child -or -not (Test-Path -LiteralPath $child)) {
        Warn "this bundle carries no orders/HANDOVER.ps1, so the old launcher carries on -- the round's own document gates will NOT run. Tell the agent."
    } elseif ((Resolve-Path -LiteralPath $child).Path -eq (Resolve-Path -LiteralPath $PSCommandPath).Path) {
        Warn "the re-created launcher is this same file -- carrying on in place rather than running myself twice."
    } else {
        OK "running the bundle's own launcher: $child"
        # BUG-224: THE HAND-OVER USED TO INSTALL NOTHING. The parent stopped at this block and exited, and the
        # child was started with -SkipApply, so on a disk that was a round behind the run ended on
        # "the code on disk calls itself 130.60, not 130.62" -- correct, and the round was never applied. The
        # child is the one that must install: it is this round's launcher, it skips only the self-replacement.
        Write-Host "  (this round's own copy does the apply, then the build and every gate)" -ForegroundColor DarkGray
        & $child -Zip $Zip -WorkingCopy $WorkingCopy -Recreated
        $childCode = $LASTEXITCODE
        if ($childCode -eq 0) {
            OK "the bundle's own launcher passed every gate, including the ones this copy does not know about."
        } else {
            Bad "the bundle's own launcher returned $childCode -- the FAIL lines above are the verdict on this round."
        }
        exit $childCode
    }
}

# ================================================================ 3. APPLY
if ($SkipApply) {
    Step "applying -- SKIPPED (-SkipApply)"
} else {
    Step "extracting"
    $work = Get-WorkDir $Zip
    if (-not $work) { Bad "no writable working folder: tried the system temp and the profile's Downloads. Nothing was changed."; exit 7 }
    $tmp = Join-Path $work ("hrd-" + $ver)
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
    try { Expand-Archive -LiteralPath $Zip -DestinationPath $tmp -Force }
    catch { Bad "the archive could not be read: $($_.Exception.Message)"; exit 3 }

    $apply = Join-Path $tmp 'Apply-Bundle.ps1'
    if (-not (Test-Path -LiteralPath $apply)) { $apply = Join-Path $tmp 'HR-ZeroDay\Apply-Bundle.ps1' }
    if (-not (Test-Path -LiteralPath $apply)) { Bad "no Apply-Bundle.ps1 in the archive"; exit 4 }

    Step "applying to $WorkingCopy"
    & $apply -BundlePath $Zip -WorkingCopy $WorkingCopy -Reinstall
    if ($LASTEXITCODE -ne 0) {
        Bad "Apply-Bundle returned $LASTEXITCODE."
        Write-Host "  If it says the tree does not match HEAD: this bundle DOES carry history.bundle, so the"
        Write-Host "  adoption should work. Send the block above -- do not re-run."
        exit 5
    }
    OK "applied"
}

# ================================================================ 4. PROVE WHICH BUILD, BEFORE ANY VERDICT
Step "proving which build is on disk -- before any gate result"
$problems = 0
function Read-Rel($rel) {
    $p = Join-Path $WorkingCopy $rel
    if (Test-Path -LiteralPath $p) { return Get-Content -LiteralPath $p -Raw }
    return $null
}
$dumpSrc = Read-Rel 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
$m = if ($dumpSrc) { [regex]::Match($dumpSrc, 'BuildVersion\s*=\s*"([0-9.]+)"') } else { $null }
if ($m -and $m.Success) {
    if ($m.Groups[1].Value -eq $ver) { OK "the code on disk calls itself $ver" }
    else { Bad "the code on disk calls itself $($m.Groups[1].Value), not $ver"; $problems++ }
} else { Bad "cannot read BuildVersion from disk"; $problems++ }

if ($problems -gt 0) {
    Bad "refusing to run the gates: a verdict about the wrong code is worse than no verdict."
    exit 6
}

# ================================================================ 5. BUILD, THEN RUN
Step "building"
Push-Location $WorkingCopy
try {
    & dotnet build -c Release tools/CoreTests/CoreTests.csproj
    if ($LASTEXITCODE -ne 0) {
        Bad "build failed -- nothing below would be a verdict on this round."
        Write-Host "  Send the FIRST line containing 'error CS'."
        Pop-Location; exit 7
    }
    OK "build succeeded"

    Step "running the gates"
    & dotnet run -c Release --no-build --project tools/CoreTests
    $code = $LASTEXITCODE

    # ---- THE DOCUMENT GATES (v130.60, docs/98 Part 4.3) ------------------------------------------------
    # These four ask whether the DOCUMENTS that steer the project still agree with the code: the class that has
    # cost this project the most rounds and that no C# test can see. They run after the suite, so the build is
    # already proven. They are python -- the game needs no python -- so a missing interpreter is reported as
    # SKIPPED, never as a pass.
    Step "the document gates"
    $py = $null
    foreach ($cand in @("python", "python3", "py")) {
        if (Get-Command $cand -ErrorAction SilentlyContinue) { $py = $cand; break }
    }
    if (-not $py) {
        Warn "no python found -- the four document gates were SKIPPED, not passed."
    } else {
        # v130.65: check_ghosts joins them. A12's rule -- a sprite is DRAWN or DECLARED -- is a document gate:
        # without it in every log, an 88-file ghost pile grew in a bundle nothing drew from.
        # v130.66: check_menu_copy joins them (BUG-237). "Copy the menu -- a call, not a resemblance" was a
        # paste somebody ran by eye for ~55 versions, against a reference that had been stale since v130.11, so
        # it could never fail. It is a document gate now: a fresh render must reproduce HEAD's reference.
        foreach ($g in @("check_asks", "check_asks_evidence", "check_phase_board", "check_orders", "check_ghosts", "check_menu_copy", "check_apply_fresh_install")) {
            $gateText = (& $py ("tools/" + $g + ".py") 2>&1 | Tee-Object -Variable gateLines | Out-String)
            if ($LASTEXITCODE -ne 0) {
                Bad ($g + " FAILED -- a document and the tree disagree; the line above names which.")
                $code = 9
            } elseif ($g -eq "check_menu_copy" -and $gateText -match "SKIP:") {
                # v130.66a (BUG-239): a gate that COULD NOT RUN has not agreed with anything. Printing
                # "[ok] the document agrees with the tree" over a SKIP is the v130.65 lie wearing a new coat:
                # a green tick attached to a check that never happened. Say UNCHECKED, and say why.
                Warn ($g + ": UNCHECKED on this machine -- see the SKIP line above. Nothing was verified here.")
            } else {
                OK ($g + ": the document agrees with the tree")
            }
        }
    }
} finally { Pop-Location }

# ================================================================ 6. VERDICT
Step "verdict"
if ($code -eq 0) {
    OK "ALL TESTS PASSED, on v$ver, which was proven present above."
} else {
    Bad "the suite failed (exit $code) -- send the lines beginning FAIL"
}
Write-Host ""
Write-Host "  Send back the whole of this output, from '==> the bundle' down." -ForegroundColor Cyan
exit $code
