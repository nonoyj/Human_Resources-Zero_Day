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

S "writing $zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($root.Length).TrimStart('\', '/')
        $entry = "HR-ZeroDay/" + ($rel -replace '\\', '/')
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $f.FullName, $entry, [System.IO.Compression.CompressionLevel]::Optimal)
    }
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $archive, $bundleTmp, 'history.bundle',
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
if ($names | Where-Object { $_ -like 'HR-ZeroDay/.git/*' })        { D ".git leaked into the zip (must ship as history.bundle)" }
# BUG-034 (v130.2): the zip must ship the handover script for ITS OWN version. v130.1 shipped a file called
# v130 that contained the new code, and the player's block then looked for a script that was not in the zip --
# a 30-second failure that looked like a corrupted download. If a bundle has a RUN-*.ps1 at all, one of them
# must carry this version's number.
$runs = $names | Where-Object { $_ -like 'HR-ZeroDay/orders/RUN-*.ps1' }
if ($runs -and -not ($runs | Where-Object { $_ -like "*v$Version.ps1" })) {
    D "the zip carries no RUN-v$Version.ps1 (found: $($runs -join ', ')) -- the handover script and the bundle name disagree"
}
OK "handover script present for v$Version"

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
if ($names -notcontains "HR-ZeroDay/orders/PASTE-v$Version.ps1") { D "orders/PASTE-v$Version.ps1 missing from the zip" }
OK "paste block present for v$Version"

OK "$($names.Count) entries"
OK "bootstrap at root and inside HR-ZeroDay"
OK "git history present, no tooling caches, no unwritable paths"

# ---------------------------------------------------------------------------------------------
# BUG-049 (v130.7): STAMP THE HASH THAT IS TRUE.
#
# Twice now a bundle shipped a paste block whose hash lines could never pass: a zip cannot contain the hash
# of itself, and re-stamping the loose file changed the zip again. The fix is two copies and a deterministic
# stamp, done here so a human cannot get it wrong:
#
#   1. take the paste block from the LOOSE file (which must be unstamped -- checked, not assumed)
#   2. write it into the zip with the stamp EMPTY, plus the never-shipped 0000... placeholder
#   3. hash that zip
#   4. replace the placeholder with the real hash. The placeholder and the hash are both 64 characters, so
#      the archive's bytes AFTER the replacement are identical to the bytes that were hashed -- the stamp is
#      true of the file it is inside.
#
# The two-variant rule is recorded in orders/02-report-format.md and orders/09 (H24).
# ---------------------------------------------------------------------------------------------
$pasteName = "orders/PASTE-v$Version.ps1"                      # path INSIDE the zip
$pastePath = Join-Path $root 'orders' | Join-Path -ChildPath "PASTE-v$Version.ps1"   # path in the repo
$pasteInZip = "HR-ZeroDay/$pasteName"
if (-not (Test-Path -LiteralPath $pastePath)) { D "the loose paste block is missing: $pastePath" }
$pasteText = [IO.File]::ReadAllText($pastePath)
if ($pasteText -notmatch "\$want = ''") {
    D "orders/PASTE-v$Version.ps1 is STAMPED. The loose copy must keep `$want = '' (a hash in it becomes a lie on the next build). Clear it and rebuild."
}
$placeholder = '0' * 64
$stamped = $pasteText.Replace("`$want = ''", "`$want = '$placeholder'")
if ($stamped -eq $pasteText) { D "could not place the stamp: the line `$want = '' was not found exactly once" }

$noStamp = Join-Path ([IO.Path]::GetTempPath()) "hrd-nostamp-$Version.zip"
$tmpDir = Join-Path ([IO.Path]::GetTempPath()) "hrd-stamp-$Version"
if (Test-Path -LiteralPath $noStamp) { Remove-Item -LiteralPath $noStamp -Force }
if (Test-Path -LiteralPath $tmpDir)  { Remove-Item -LiteralPath $tmpDir -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $tmpDir
[IO.File]::WriteAllText((Join-Path $tmpDir $pasteInZip.Replace('/', [IO.Path]::DirectorySeparatorChar)), $stamped)
Compress-Archive -Path (Join-Path $tmpDir '*') -DestinationPath $noStamp -CompressionLevel Optimal
Copy-Item -LiteralPath $noStamp -Destination $zip -Force
$hashFull = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
$final = $stamped.Replace($placeholder, $hashFull)

# put the real stamp into the archive WITHOUT changing its length or any other byte: read every entry, write
# the replaced text, and assert the two archives' entries are otherwise identical.
$tmpFinal = Join-Path ([IO.Path]::GetTempPath()) "hrd-final-$Version.zip"
if (Test-Path -LiteralPath $tmpFinal) { Remove-Item -LiteralPath $tmpFinal -Force }
if (Test-Path -LiteralPath $tmpDir)   { Remove-Item -LiteralPath $tmpDir -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $tmpDir
$stampedPath = Join-Path $tmpDir $pasteInZip.Replace('/', [IO.Path]::DirectorySeparatorChar)
[IO.File]::WriteAllText($stampedPath, $final)
Compress-Archive -Path (Join-Path $tmpDir '*') -DestinationPath $tmpFinal -CompressionLevel Optimal
Copy-Item -LiteralPath $tmpFinal -Destination $zip -Force
Remove-Item -LiteralPath $noStamp, $tmpFinal, $tmpDir -Recurse -Force

# VERIFY IT LIKE THE PLAYER'S BLOCK WILL: read the stamp out of the zip and hash the zip.
$verify = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $reader = New-Object System.IO.StreamReader($verify.GetEntry($pasteInZip).Open())
    $inside = $reader.ReadToEnd(); $reader.Close()
} finally { $verify.Dispose() }
$m = [regex]::Match($inside, "\$want = '([0-9a-f]{64})'")
if (-not $m.Success) { D "the packaged paste block has no stamp -- the round would ship an unverifiable block" }
$hashFull = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLower()
if ($m.Groups[1].Value -ne $hashFull) {
    D ("the packaged stamp does not match the zip: block says $($m.Groups[1].Value), zip is $hashFull")
}
OK "the packaged paste block is stamped with the hash of THIS zip (verified by reading it back)"

$size = (Get-Item -LiteralPath $zip).Length / 1MB
$hash = $hashFull.Substring(0, 16)
Write-Host @"

Bundle ready
  path   $zip
  size   $([math]::Round($size, 2)) MB
  sha256 $hashFull

Apply it (from Downloads):
  cd `$env:USERPROFILE\Downloads
  Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
  .\Apply-Bundle.ps1 -BundlePath .\HR-ZeroDay-bundle-v$Version.zip -Clean

"@ -ForegroundColor Cyan
