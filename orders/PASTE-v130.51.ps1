# ---- HR//0D v130.51: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THIS ROUND IS YOUR DESIGN, AND IT IS THE FIX FOR THE ONE THING YOU SAW.
#
#   You said, after playing v130.50:
#
#       "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant details"
#
#       "why does the page close when looking at another email, maybe the page itself should transition not
#        overlap each other"
#
#   Both sentences describe the same fault. The v130.50 inbox printed the day's mail onto a SHEET laid over the
#   desk -- a second paper surface, in a game where paper already means the applicant's letter -- and the desk
#   plate and the two turn pads crowded each other. You did not ask for the sheet to be moved. So it is gone.
#
#   WHAT YOU WILL SEE NOW, once this is applied and you press Play:
#
#     * press I, or the INBOX plate under ALERTS and HELP. THE MONITOR ITSELF changes card: the applicant's
#       face goes away, the day's mail comes up on the CRT, green on black, at the tube's own 25 columns.
#       Nothing is laid over the desk. The desk stays a desk.
#     * at the top of the tube: INBOX 1/3 SHEET 1/2. Then FROM, ADDR, SUBJ, then the body.
#     * at the bottom of the tube, three pads under the words they belong to: ALLOW, REFUSE, REPORT.
#       Then, to the right, CLOSE, PREV, NEXT. The two groups do not touch; a gate measures the gap.
#     * pressing NEXT does not close anything and open something else. The same tube repaints to the next
#       page. Pressing I again, or ESC, puts the applicant back on the tube.
#     * answer an email and the bottom of the tube becomes the receipt: what you said, and the tell you were
#       meant to see, in its own words.
#
#   WHAT DID NOT CHANGE: the rules. Real IT mail from hr-it@company-hr.example is ALLOW. The same mail from
#   hr-it@company-hr.examp1e -- one character swapped -- is not. A hostile email waved through costs ten
#   trust and counts as a breach; refusing real mail costs six; refusing or reporting a hostile one pays, and
#   reporting pays most. Three emails a day, no hostiles on day one.
#
#   THE PAGE IS GONE ON PURPOSE, and two gates now assert it stays gone: nothing in the project may paint the
#   inbox as a full-screen sheet, and `PaintPage` may not draw the mail. If a later round reintroduces it, the
#   build says so in words rather than letting you find it with your eyes.
#
#   THE ONE THING I NEED IS THE SAME AS LAST ROUND, and it is worth less this time: PLAY IT. Is the mail
#   readable on the tube at arm's length, are the three verdicts where your thumb looks, and can you tell
#   hr-it@company-hr.examp1e from hr-it@company-hr.example WITHOUT knowing that is the trick. If the third is
#   no, the tube's address row is too dim and I change one colour.
#
#   STILL NOT BUILT, so nothing surprises you:
#     * no arrival pacing -- the whole day's mail is there when you open it (A31's plan owns that)
#     * no clickable links -- the URLs are words in the body; the tells are readable as words
#     * the day summary does not print your inbox line yet -- that is A08's debrief row, and the hook
#       `LastInboxLine` is already in place for it
#
# Nothing below needs your hands until the gate log is in front of you.

$ErrorActionPreference = 'Stop'
# ---- WHERE THINGS ARE, FOUND RATHER THAN ASSUMED (BUG-179) ----------------------------------------------
# The first paste of this round died with "put HR-ZeroDay-bundle-v130.51.zip in Downloads first" -- and the
# zip was not in Downloads. Browsers put downloads in Home\Downloads, in OneDrive\Downloads (Windows
# redirects Downloads there when Known Folder Move is on), in the Desktop when dragged, and in a Temp folder
# for their own session; and a console started "as administrator" has a DIFFERENT user profile than the one
# that did the downloading. So the folders are SEARCHED, the newest match is used, and what was found is
# printed. $repo is found the same way, because it is not always under the current directory either.
$home_dirs = @()
foreach ($b in @($env:USERPROFILE, $env:OneDrive, $env:OneDriveConsumer, $env:OneDriveCommercial)) {
    if ($b) { foreach ($l in @('Downloads','Desktop','Documents')) { $home_dirs += (Join-Path $b $l) } }
}
$home_dirs += (Get-Location).Path
$home_dirs += ([IO.Path]::GetTempPath())
$root = if ($env:USERPROFILE) { Split-Path -Parent $env:USERPROFILE } else { $null }
if ($root -and (Test-Path -LiteralPath $root)) {
    Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        $home_dirs += (Join-Path $_.FullName 'Downloads')
        $home_dirs += (Join-Path $_.FullName 'Desktop')
    }
}
$home_dirs = $home_dirs | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | ForEach-Object { $_.TrimEnd('\') } | Select-Object -Unique

$zip = $null
foreach ($d in $home_dirs) {
    $hit = Get-ChildItem -LiteralPath $d -Filter 'HR-ZeroDay-bundle-v130.5*.zip' -File -ErrorAction SilentlyContinue |
           Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($hit -and (-not $zip -or $hit.FullName -ne $zip)) {
        if (-not $zip -or (Get-Item -LiteralPath $hit.FullName).LastWriteTime -gt (Get-Item -LiteralPath $zip).LastWriteTime) { $zip = $hit.FullName }
    }
}
if (-not $zip) {
    Write-Host '=== 0. the bundle ===' -ForegroundColor Cyan
    Write-Host '  [FAIL] no HR-ZeroDay-bundle-v130.5*.zip found in:' -ForegroundColor Red
    $home_dirs | ForEach-Object { Write-Host "         $_" }
    Write-Host ''
    Write-Host '  Download HR-ZeroDay-bundle-v130.51.zip from Drive, then run this block again.' -ForegroundColor Yellow
    Write-Host '  If it is already on disk somewhere else, paste this instead, with your own path:' -ForegroundColor Yellow
    Write-Host '      $zip = "C:\the\path\to\HR-ZeroDay-bundle-v130.51.zip"' -ForegroundColor Yellow
    throw 'the bundle was not found -- see the folders listed above'
}
Write-Host "  bundle: $zip" -ForegroundColor Green
Write-Host "  $([int]((Get-Item -LiteralPath $zip).Length/1MB)) MB, sha256 $((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash)" -ForegroundColor DarkGray
if ((Get-Item -LiteralPath $zip).Length -lt 20MB) { throw "that zip is too small to be this round -- delete it and download again" }

$repo = $null
foreach ($cand in @((Get-Location).Path, (Split-Path -Parent (Get-Location).Path), $env:USERPROFILE)) {
    if ($cand -and (Test-Path -LiteralPath (Join-Path $cand 'HR-ZeroDay\.git'))) { $repo = Join-Path $cand 'HR-ZeroDay'; break }
    if ($cand -and (Test-Path -LiteralPath (Join-Path $cand '.git')) -and (Test-Path -LiteralPath (Join-Path $cand 'unity'))) { $repo = $cand; break }
}
if (-not $repo) { throw 'could not find your HR-ZeroDay clone (no HR-ZeroDay\.git and no .git+unity beside the current folder). cd to the folder that holds the clone and run this again.' }
Write-Host "  repo:   $repo" -ForegroundColor Green
$stage  = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.51'
$log    = Join-Path $repo 'gate-v130.51.log'

Write-Host ''
Write-Host '=== 1. unpack the round ===' -ForegroundColor Cyan
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
Expand-Archive -LiteralPath $zip -DestinationPath $stage -Force
$src = Join-Path $stage 'HR-ZeroDay'
if (-not (Test-Path $src)) { throw "the zip has no HR-ZeroDay folder -- wrong zip?" }

Write-Host '=== 2. copy the round over your clone (no deletes, no .git touched) ==='
robocopy $src $repo /E /NFL /NDL /NJH /NJS /XD .git /XF *.log | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy failed with $LASTEXITCODE" }
$global:LASTEXITCODE = 0

# ---- THE DELETIONS HAVE TO BE DONE BY HAND, AND THIS IS THE ROUND WHERE THAT MATTERS ----------------
# robocopy /E copies and overwrites; it never deletes. v130.51 deletes the sheet, so a plain copy would leave
# InboxPage.cs sitting in your clone next to a rules file that no longer has PageLines in it -- and the real
# failure of that is a COMPILE ERROR in the editor, not a missing feature. So the three retired paths go now.
Write-Host '=== 3. delete the retired sheet (v130.51), then commit and push ===' -ForegroundColor Cyan
$retired = @(
    'unity\Assets\Scripts\Game\Desk\InboxPage.cs',
    'unity\Assets\Scripts\Game\Desk\InboxPage.cs.meta',
    'tools\CoreTests\InboxPageTests.cs',
    'orders\PASTE-v130.50.ps1',
    'orders\RUN-v130.50.ps1',
    'orders\98-v130.50-what-I-need.md'
)
foreach ($rel in $retired) {
    $p = Join-Path $repo $rel
    if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force; Write-Host "  removed $rel" -ForegroundColor Yellow }
    else { Write-Host "  already gone: $rel" }
}
# A stale Unity meta for a deleted script is worse than the script: the editor reports a missing script on
# every prefab that pointed at it. If anything still references the old class, say so instead of guessing.
$stale = Select-String -Path (Join-Path $repo 'unity\Assets\Scripts\*\*\*.cs') -Pattern 'InboxPage\.' -ErrorAction SilentlyContinue
if ($stale) { Write-Host "  [warn] something still mentions InboxPage.:" -ForegroundColor Yellow; $stale | ForEach-Object { '    ' + $_.Filename + ':' + $_.LineNumber } }

Write-Host '=== 4. commit and push, then merge front-end that fast-forwards main ===' -ForegroundColor Cyan
Push-Location $repo
git add -A
git -c user.name="HR" -c user.email="hr@local" commit -m "v130.51: A07 -- the mail is printed on the CRT, and the sheet is deleted

- Game/Desk/InboxGlass.cs: the day's mail painted onto the monitor's 175x116 glass, 25 cols x 11 rows,
  heading, FROM/ADDR/SUBJ, body, answer block at the bottom, ink count returned so a gate can prove it is
  not blank.
- MonitorScreenView: Mail / ShowMail(InboxDay) / ShowingMail -- ONE tube, TWO cards. The applicant's card
  and the mail can never be on it at once, and the repaint signature carries every part of the mail state.
- DeskBootstrap: ShowMailOnGlass drives it from open, close, turn, answer and a new day. The presenter is
  no longer hidden when the inbox opens -- the desk stays a desk.
- InboxRules: the glass's budget (GlassCols/GlassRows/GlassFirstRow/GlassContentRows/GlassLines/GlassPads)
  is now the ONLY budget. The sheet's PageCols/PageRows/PageLines/ContentRowsOnSheet block is deleted;
  SheetCount is computed from the glass and still frozen once answered, so a receipt cannot invent a page.
- HudRules: three verdicts left (ALLOW 20, REFUSE 64, REPORT 114, ending 160), screen controls right
  (CLOSE 268, PREV 312, NEXT 390, ending 464) -- a 108 px gap where v130.50 had pads touching.
- InboxPage.cs and its meta: DELETED, on the player's instruction. PASTE deletes them by hand because
  robocopy only copies: a leftover sheet would not fail a gate, it would fail the EDITOR.
- Gates: InboxGlassTests (11) replaces InboxPageTests (15); two of the eleven assert the sheet's absence
  and the switch's five call sites. InboxRulesTests now reads GlassLines.
- RuntimeStateDump names which card the glass is printing, and reads version 130.51." 2>&1 | Tee-Object -FilePath $log -Append
git push origin front-end 2>&1 | Tee-Object -FilePath $log -Append
git checkout main 2>&1 | Tee-Object -FilePath $log -Append
git merge --ff-only front-end 2>&1 | Tee-Object -FilePath $log -Append
git push origin main 2>&1 | Tee-Object -FilePath $log -Append
Pop-Location

Write-Host '=== 5. the gates, into gate-v130.51.log ===' -ForegroundColor Cyan
Push-Location (Join-Path $repo 'tools\CoreTests')
dotnet run -c Release 2>&1 | Tee-Object -FilePath $log -Append
Pop-Location
Push-Location $repo
python tools\check_ascii.py        2>&1 | Tee-Object -FilePath $log -Append
python tools\check_asks.py         2>&1 | Tee-Object -FilePath $log -Append
python tools\check_asmdefs.py      2>&1 | Tee-Object -FilePath $log -Append
python tools\check_orders.py       2>&1 | Tee-Object -FilePath $log -Append
python tools\check_scene_bindings.py 2>&1 | Tee-Object -FilePath $log -Append
git status --short | Tee-Object -FilePath $log -Append
Pop-Location

Write-Host ''
Write-Host "DONE. The log is $log" -ForegroundColor Green
Write-Host 'Send me that log -- or just the last 40 lines of it -- and play the inbox.'
