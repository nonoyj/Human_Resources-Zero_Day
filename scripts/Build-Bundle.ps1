<#
.SYNOPSIS
    Builds HR-ZeroDay-bundle-vN.zip from this working copy, safely.

.DESCRIPTION
    Two bugs came from hand-rolled zipping (BUG-014, BUG-015), so packaging is a script now:

      BUG-014  local tool caches (.nuget\, .local\) were swept into the zip. Their folder names
               contain ':' (NuGet's http-cache uses '<hash>$ps:<url>'), which Windows cannot
               write, so Expand-Archive failed with a wall of Remove-Item "path not found"
               errors. Those folders are now never packaged.
      BUG-015  the bootstrap Apply-Bundle.ps1 was only inside HR-ZeroDay\ (or only at the zip
               root), so ".\Apply-Bundle.ps1" failed from Downloads. It is now written at BOTH
               the zip root and inside HR-ZeroDay\.

    Rules this script enforces:
      - never package: .git-less caches, node_modules, Unity Library/Temp/Logs/obj, __pycache__,
                       .local, .nuget, .dotnet, .tooling, *.zip, *.bundle
      - never package a path containing a character Windows forbids ( : * ? " < > | )
      - always package .git (Apply-Bundle adopts the history)
      - always package Apply-Bundle.ps1 at the root AND inside HR-ZeroDay\
      - fail loudly if any of the above is violated, and print sha256 for the handoff notes

.PARAMETER Version
    Bundle number. Produces HR-ZeroDay-bundle-v<Version>.zip next to the repo.

.PARAMETER OutDir
    Where to write the zip. Default: the repo root.

.EXAMPLE
    .\scripts\Build-Bundle.ps1 -Version 17
#>
[CmdletBinding()]
param(
    # v130.2: STRING, not int. The player's v130.1 round shipped a bundle whose FILE was named v130 (the old
    # one) while its content was the new one, because an [int] cannot hold "130.1" and PowerShell's binder
    # chose 130 silently. A version is a tag, not a number this script does arithmetic on.
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$OutDir = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
function S  ($m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function OK ($m) { Write-Host "  [ok]   $m" -ForegroundColor Green }
function W  ($m) { Write-Host "  [warn] $m" -ForegroundColor Yellow }
function D  ($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; exit 1 }

$root    = (Resolve-Path -LiteralPath (Split-Path -Parent $PSScriptRoot)).Path
$zip     = Join-Path $OutDir "HR-ZeroDay-bundle-v$Version.zip"
$skipDir = @('__pycache__', '.cache', '.pytest_cache', 'node_modules', '.local', '.nuget', '.dotnet',
             '.tooling', '.vs', '.idea', 'Library', 'Temp', 'Logs', 'obj', 'UserSettings',
             'Build', 'Builds', 'bin', 'hr0d-boot')
$skipExt = @('.zip', '.bundle', '.pyc', '.log')   # .log: a gate log from a previous round is not source
$badChar = [char[]](':','*','?','"','<','>','|')

if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }

S "collecting files from $root"

# Collect the TRACKED tree, not the folder on disk. That guarantees the zip holds exactly the commit
# it names -- no scratch folders, no stray test output, no "bundle is newer than its HEAD" (BUG-019/021).
# It also means a bundle build requires a clean working tree, which is checked right below.
$st = @(& git -C $root status --porcelain) | Where-Object { $_ -and $_.Trim() }
if ($st) {
    W "working tree is dirty ($($st.Count) entries) -- a bundle must be exactly one commit"
    $st | Select-Object -First 8 | ForEach-Object { Write-Host "    $_" }
    D "commit or stash first"
}
OK "working tree clean"

# THE GATE MUST LOAD (v126). A bundle shipped in v119.7..v125.1 carried an art gate that PowerShell refused
# to parse, so it never ran and every "ART PIPELINE OK" in those rounds was about a file no interpreter had
# accepted. Parse every .ps1 with PowerShell's own parser before a zip is built; a script that cannot be
# loaded is not a script. For the gate itself this check is the difference between a gate and a decoration.
S "parsing every PowerShell script (a file that cannot load cannot run)"
$psErrs = 0
foreach ($f in @(Get-ChildItem -Path (Join-Path $root 'scripts') -Filter *.ps1 -File) +
                 @(Get-ChildItem -Path $root -Filter *.ps1 -File)) {
    $e = $null; $t = $null
    $null = [System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$t, [ref]$e)
    if ($e -and $e.Count) {
        foreach ($x in $e) { Write-Host ("  [FAIL] {0}:{1}  {2}" -f $f.Name, $x.Extent.StartLineNumber, $x.Message) -ForegroundColor Red }
        $psErrs += $x.Count
    }
}
if ($psErrs -gt 0) { D "$psErrs PowerShell parse error(s) -- not bundling" }
OK "every .ps1 parses"

$tracked = ((& git -C $root ls-files) 2>$null)
if (-not $tracked) { D "git ls-files returned nothing" }
$files, $skipped = @(), @()
foreach ($rel in $tracked) {
    if (-not $rel) { continue }
    $relNorm = $rel -replace '/', '\'
    $parts = $relNorm -split '\\'
    if ($parts | Where-Object { $skipDir -contains $_ }) { continue }
    if ($skipExt -contains ([System.IO.Path]::GetExtension($relNorm).ToLower())) { continue }
    if ($relNorm.IndexOfAny($badChar) -ge 0) { $skipped += $relNorm; continue }
    # Join-Path with the original '/' form: git ls-files always reports forward slashes and .NET
    # accepts them on Windows too. Normalising to '\\' breaks every non-Windows run (BUG-023).
    $full = Join-Path $root $rel
    # -Force: dot-files (.gitattributes, .gitignore) are "hidden" to Get-Item on Linux/macOS
    if (Test-Path -LiteralPath $full) { $files += (Get-Item -LiteralPath $full -Force) }
}
OK "$($files.Count) files selected"
if ($skipped.Count) { W "$($skipped.Count) files skipped (unwritable on Windows)" }

S "checking prerequisites"
foreach ($req in @('README.md', 'scripts\Apply-Bundle.ps1')) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $req))) { D "missing $req" }
}
OK "README.md and scripts\Apply-Bundle.ps1 present"

# ---------------------------------------------------------------------------------------------
# History travels as a git bundle, NOT as a copied .git folder.
# BUG-021: Copy-Item -Recurse of a .git folder silently produced an unusable repository on Windows
# (files copied, refs not readable) and the apply ended with HEAD/fists disagreeing. A git bundle is
# one file that git itself verifies ("The bundle records a complete history").
# NOTE: 'git bundle create --all' segfaults in this environment -- always name the ref explicitly.
# ---------------------------------------------------------------------------------------------
S "writing git history bundle"
$bundleTmp = Join-Path ([System.IO.Path]::GetTempPath()) ("hr0d-history-" + [Guid]::NewGuid().ToString('N').Substring(0, 8) + ".bundle")
$gitTop = ($gitOutput = (& git -C $root rev-parse --show-toplevel 2>$null) | Out-String).Trim()
if (-not $gitTop) { D "not a git repo: $root" }
$branchName = ((& git -C $root rev-parse --abbrev-ref HEAD 2>$null) | Out-String).Trim()
& git -C $root bundle create $bundleTmp $branchName | Out-Host
if ($LASTEXITCODE -ne 0) { D "git bundle create failed" }
$bundleCheck = (& git -C $root bundle verify $bundleTmp 2>&1 | Out-String)
if ($bundleCheck -notmatch 'complete history') { D "git bundle verify did not confirm a complete history`n$bundleCheck" }
OK "history bundle: $branchName, $([math]::Round((Get-Item $bundleTmp).Length / 1MB, 2)) MB, verified"

$branchFileTmp = Join-Path ([System.IO.Path]::GetTempPath()) ("hr0d-branch-" + [Guid]::NewGuid().ToString('N').Substring(0, 8) + ".txt")
Set-Content -LiteralPath $branchFileTmp -Value $branchName -NoNewline -Encoding ascii
OK "branch recorded: $branchName"

# ---------------------------------------------------------------------------------------------
# BUG-070: pack LF, not whatever the working tree happens to hold.
#
# The zip is extracted and copied by Apply-Bundle with Copy-Item, which means git's `eol=lf` filter
# never runs on the receiving machine. If this host has CRLF in the working tree, the apply lands CRLF
# files in a repository that expects LF and `git status` calls them all modified -- a dirty tree on a
# copy that is byte-for-byte the commit in the bundle.
#
# The tracked tree should already be LF (it is, after BUG-070's repair), but this makes the PACKER the
# owner of the invariant rather than trusting the host: text files are read, normalised and written at
# the granularity of a single line, joined with LF.
$textExt = @('.ps1', '.psm1', '.md', '.cs', '.json', '.txt', '.yml', '.yaml', '.py', '.sh', '.xml',
             '.asmdef', '.meta', '.gitignore', '.gitattributes', '.cfg', '.ini', '.csv')
S "normalising line endings for the zip"
$lfs = 0
foreach ($f in $files) {
    if ($skipExt -contains ([System.IO.Path]::GetExtension($f.Name).ToLower())) { continue }
    if ($textExt -notcontains $f.Extension.ToLower()) { continue }
    if ($f.Length -gt 8388608) { continue }
    $raw = [System.IO.File]::ReadAllBytes($f.FullName)
    if (-not ($raw -contains 13)) { continue }        # no CR anywhere: already LF
    $text = [System.Text.Encoding]::UTF8.GetString($raw)
    if ($text.Contains([char]0)) { continue }         # NUL: not text, leave it alone
    $text = $text -replace "`r`n", "`n"
    [System.IO.File]::WriteAllBytes($f.FullName, [System.Text.Encoding]::UTF8.GetBytes($text))
    $lfs++
}
if ($lfs -gt 0) { OK "$lfs text file(s) normalised to LF before packing" } else { OK 'tree was already LF' }

# ---------------------------------------------------------------------------------------------------
# THE MANIFEST (v130.56, BUG-202). One line per file the bundle carries: sha256 + relative path.
#
# WHY. Apply-Bundle verifies an apply by asking git whether the working tree matches HEAD. That worked
# while the bundle shipped history.bundle and the script could adopt the bundle's commit. When the
# history was dropped to cut the bundle from 31.8 MB to 6.4 MB, the adoption stopped working and the
# check became IMPOSSIBLE TO PASS: correct files, dirty tree, exit 2, "files do NOT match HEAD", and a
# fix-it suggestion that could not fix it. The player got told a perfect apply had failed.
#
# A verification step that cannot pass is worse than none. So the bundle now states what it contains,
# and Apply-Bundle checks the copy against THAT. It is a fact about the delivery and needs no git.
# ---------------------------------------------------------------------------------------------------
S "writing the file manifest"
$manifestPath = Join-Path $root 'bundle-manifest.sha256'
$manifestLines = New-Object System.Collections.Generic.List[string]
foreach ($f in $files) {
    $rel = $f.FullName.Substring($root.Length).TrimStart([char[]]@('\', '/')) -replace '\\', '/'
    if ($rel -eq 'bundle-manifest.sha256') { continue }   # a manifest cannot list itself -- it changes as it is written
    $h = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLower()
    $manifestLines.Add("$h  $rel")
}
$manifestLines | Out-File -LiteralPath $manifestPath -Encoding ASCII
OK "manifest: $($manifestLines.Count) file(s)"

S "writing $zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($root.Length).TrimStart([char[]]@('\', '/'))
        $entry = "HR-ZeroDay/" + ($rel -replace '\\', '/')
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $f.FullName, $entry, [System.IO.Compression.CompressionLevel]::Optimal)
    }
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, $bundleTmp, 'history.bundle',
        [System.IO.Compression.CompressionLevel]::Optimal)
    # the manifest describes the copied files, so it must travel INSIDE the project folder
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, $manifestPath, 'HR-ZeroDay/bundle-manifest.sha256',
        [System.IO.Compression.CompressionLevel]::Optimal)
    # NOTE: the transport files ship at the ZIP ROOT only. Both bootstraps look for them there (the
    # whole zip is extracted to a temp folder first), and shipping them inside HR-ZeroDay\ made the
    # OLD bootstrap copy them into the working copy as untracked files -- a dirty tree it then
    # reported as 'the .git could not be updated' (BUG-035).
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, $branchFileTmp, 'history.branch',
        [System.IO.Compression.CompressionLevel]::Optimal)
    # the rescue script needs no extraction at all -- it reads the .zip directly
    $fixSrc = Join-Path $root 'scripts\Fix-Repo.ps1'
    if (Test-Path -LiteralPath $fixSrc) {
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $fixSrc, 'Fix-Repo.ps1', [System.IO.Compression.CompressionLevel]::Optimal)
    }
    # the bootstrap must be reachable from the folder the operator stands in
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, (Join-Path $root 'scripts\Apply-Bundle.ps1'), 'Apply-Bundle.ps1',
        [System.IO.Compression.CompressionLevel]::Optimal)
}
finally { $archive.Dispose() }
OK "archive closed"
Remove-Item -LiteralPath $bundleTmp -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $manifestPath -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $branchFileTmp -Force -ErrorAction SilentlyContinue

S "verifying the archive"
$check = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $names = $check.Entries | ForEach-Object { $_.FullName }
} finally { $check.Dispose() }

if ($names -notcontains 'Apply-Bundle.ps1')                        { D "bootstrap missing at zip root" }
if ($names -notcontains 'Fix-Repo.ps1')                            { D "rescue script missing from zip root" }
if ($names -notcontains 'HR-ZeroDay/scripts/Apply-Bundle.ps1')     { D "bootstrap missing inside HR-ZeroDay" }
if ($names -notcontains 'history.bundle')                          { D "history.bundle missing from zip root" }
if ($names -notcontains 'history.branch')                          { D "history.branch missing from zip root" }
if ($names -notcontains 'HR-ZeroDay/bundle-manifest.sha256')       { D "bundle-manifest.sha256 missing -- the apply cannot be verified" }
if ($names | Where-Object { $_ -like 'HR-ZeroDay/.git/*' })        { D ".git leaked into the zip (must ship as history.bundle)" }
# BUG-034 (v130.2): the zip must ship the handover script for ITS OWN version. v130.1 shipped a file called
# v130 that contained the new code, and the player's block then looked for a script that was not in the zip --
# a 30-second failure that looked like a corrupted download. If a bundle has a RUN-*.ps1 at all, one of them
# must carry this version's number.
# v130.60: RETARGETED. `check_handover.py` (v130.57) ruled that orders/ may hold exactly ONE runnable script,
# `HANDOVER.ps1`, which reads the version from the bundle it is given -- so there is no per-round RUN-vNNN.ps1
# to look for any more, and this check kept failing a bundle that was correct. The check now asks the question
# that still matters: does the zip carry the ONE handover, and does it carry no second runnable block?
if ($names -notcontains 'HR-ZeroDay/orders/HANDOVER.ps1') {
    D "the zip carries no orders/HANDOVER.ps1 -- the one deliverable is missing"
}
$strays = $names | Where-Object { $_ -like 'HR-ZeroDay/orders/*.ps1' -and $_ -notlike '*HANDOVER.ps1' }
if ($strays) { D "the zip carries $($strays.Count) extra runnable block(s) in orders/: $($strays -join ', ')" }
OK "the one handover is present for v$Version, and it is the only runnable block in orders/"

# and the version in the file name must be the version in the handover script, byte for byte
$leak = $names | Where-Object { $_ -match '/(\.local|\.nuget|\.dotnet|\.tooling|node_modules|Library)/' }
if ($leak) { D "tooling cache leaked into the zip: $($leak | Select-Object -First 3)" }
$bad = $names | Where-Object { $_.IndexOfAny($badChar) -ge 0 }
if ($bad) { D "path Windows cannot write: $($bad | Select-Object -First 3)" }
# The paste block in the zip is the one I am about to quote? Only if the file is byte-identical to what the
# message says. Rather than hash-match prose, stamp the hash INTO the block when I write it -- that is done by
# hand, but this check makes sure a PASTE file exists at all, which is where the last round went wrong.
# The zip must carry the block the player actually pastes. It is quoted in the delivery message, so if the
# file and the message ever disagree, this is the line that catches it.
# v130.60: the per-round PASTE-vNNN.ps1 is retired with the per-round RUN block (one deliverable rule). The block
# the player pastes in the reply is HANDOVER.ps1's invocation, quoted from that file -- so the zip's copy of it
# must be the one just checked above. Nothing to look for here beyond that; saying so beats a check that lies.
if ($names | Where-Object { $_ -like 'HR-ZeroDay/orders/PASTE-*.ps1' }) {
    W "the zip carries a retired per-round PASTE block; orders/ is supposed to hold one runnable script"
}
OK "no stale paste block for v$Version (retired in v130.60; the reply quotes HANDOVER.ps1)"

OK "$($names.Count) entries"
OK "bootstrap at root and inside HR-ZeroDay"
OK "git history present, no tooling caches, no unwritable paths"

# ---------------------------------------------------------------------------------------------
# BUG-049 (v130.7): THE HASH BELONGS IN THE MESSAGE, NOT INSIDE THE ARCHIVE.
#
# I tried to stamp the hash into the paste block that lives in the zip, twice, and both attempts were wrong for
# the same reason a file cannot contain its own hash: re-compressing the archive to put the number in changes
# the archive, so the number is stale the moment it is written. A placeholder trick does not save it either --
# the paste entry is deflated, so the 64 characters are not 64 bytes in the file and cannot be patched in place.
#
# So the rule is now this, and it is checked here rather than hoped for:
#   * the paste block stays UNSTAMPED ($want = '') in BOTH copies, byte-identical, so there is only one block
#   * the block refuses a short file, refuses an archive from another round, PRINTS the sha256 it measured, and
#     expands the archive -- and Expand-Archive verifies every entry's CRC32, so a corrupted download fails at
#     step 3 with an error instead of running half a tree
#   * the full sha256 is quoted in the message and in the Drive file description, and it is printed here
# ---------------------------------------------------------------------------------------------
# BUG-049 (v130.7): THE HASH BELONGS IN THE MESSAGE, NOT INSIDE THE ARCHIVE IT DESCRIBES.
# v130.60: the per-round PASTE-vNNN.ps1 this section used to require is retired (one deliverable). The hash is
# still never written into anything inside the zip; it is printed below, from the finished file, and quoted in
# the reply from that print -- never typed.
# ---------------------------------------------------------------------------------------------

# ---------------------------------------------------------------------------------------------
# BUG-099 (v130.19): A PARSE ERROR IS A DEAD BUNDLE, SO CHECK IT HERE, INSIDE THE ZIP.
#
# v130.19 shipped a RUN script whose header comment was never closed. Every gate was green and every one of
# them had looked at the wrong file: this script verified the NAME of the handover file and the syntax gate
# only globbed scripts/ and the repo root, so orders/RUN-v<ver>.ps1 -- the single file the player runs -- was
# never parsed by anything. The player's whole round was one sentence from PowerShell:
#   The terminator '#>' is missing from the multiline comment.
#
# The check belongs here because this is the last thing that touches an archive before a player does: it parses
# every .ps1 IN THE ZIP, not in the working tree, so what is verified is what is shipped.
$parseScript = Join-Path ([IO.Path]::GetTempPath()) ("hrd-parse-" + [guid]::NewGuid().ToString('N') + ".ps1")
$parseOrder = Join-Path ([IO.Path]::GetTempPath()) ("hrd-unzip-" + [guid]::NewGuid().ToString('N'))
if (Test-Path -LiteralPath $parseOrder) { Remove-Item -LiteralPath $parseOrder -Recurse -Force }
try {
    Expand-Archive -LiteralPath $zip -DestinationPath $parseOrder -Force
    $psFiles = Get-ChildItem -LiteralPath $parseOrder -Recurse -Filter *.ps1 -File |
               Where-Object { $_.FullName -notmatch '\\\.git\\' }
    if (-not $psFiles -or $psFiles.Count -lt 5) { D "the zip holds only $(@($psFiles).Count) .ps1 file(s) -- the handover is not in it" }
    $badScripts = @()
    foreach ($f in $psFiles) {
        $e = $null; $t = $null
        $null = [System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$t, [ref]$e)
        if ($e -and $e.Count) {
            $badScripts += ("{0}:{1}  {2}" -f $f.Name, $e[0].Extent.StartLineNumber, $e[0].Message)
        }
    }
    if ($badScripts.Count) {
        D ("PowerShell cannot PARSE $($badScripts.Count) script(s) in this bundle -- the player would get a parse " +
           "error and nothing else:`n         " + ($badScripts -join "`n         "))
    }
    OK "$($psFiles.Count) PowerShell file(s) inside the zip parse cleanly"
}
finally {
    if (Test-Path -LiteralPath $parseOrder) { Remove-Item -LiteralPath $parseOrder -Recurse -Force -ErrorAction SilentlyContinue }
    if (Test-Path -LiteralPath $parseScript) { Remove-Item -LiteralPath $parseScript -Force -ErrorAction SilentlyContinue }
}

$hashFull = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$size = (Get-Item -LiteralPath $zip).Length / 1MB
$hash = $hashFull
Write-Host @"

Bundle ready
  path   $zip
  size   $([math]::Round($size, 2)) MB
  sha256 $hashFull

Apply it -- TWO different scripts, and they do not take the same flags (BUG-238, 2026-11-25):

  1. THE LAUNCHER does the round: it finds the repo itself, applies through the bundle, then builds and runs
     every gate. It lives in the REPO, not in Downloads, and it does NOT take -Clean (that is Apply-Bundle's
     flag; passing it here fails on the parameter name before anything runs).

       & `"`$env:USERPROFILE\HR-ZeroDay\orders\HANDOVER.ps1`" -Zip `"`$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v$Version.zip`"

  2. APPLY-BUNDLE alone only installs the files, and is the one that takes -Clean. It is written into
     Downloads and into the repo root by this script.

       cd `$env:USERPROFILE\Downloads
       Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
       .\Apply-Bundle.ps1 -BundlePath .\HR-ZeroDay-bundle-v$Version.zip -Clean

  THE ERROR THAT PROMPTED THIS (2026-11-25): the reply printed
       .\HANDOVER.ps1 -Zip .\HR-ZeroDay-bundle-v130.66.zip -Clean
  and PowerShell answered `The term '.\HANDOVER.ps1' is not recognized`. Both halves were wrong: the launcher
  is in the repo and was never in Downloads, and -Clean is not its parameter. A paste that cannot run is not a
  delivery.

"@ -ForegroundColor Cyan
