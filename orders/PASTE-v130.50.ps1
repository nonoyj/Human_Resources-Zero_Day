# ---- HR//0D v130.50: extract, apply, push, MERGE, capture the gate log, clean up, re-open Unity ----------
#
# THIS ROUND BUILT THE FIRST OF THE FOUR FEATURES YOU SAID HAD GONE MISSING.
#
#   A07, THE DAY'S EMAILS. Your words, from the list:
#
#       "The email events where the player receives different emails through out the day in which they
#        have to check and identify emails from AI and from an actual human, what to click and what not to
#        click like suspicious links, what to approve and what not to approve."
#
#   WHAT YOU WILL SEE, once this is applied and you press Play:
#
#     * a plate in the corner of the desk under ALERTS and HELP, reading "INBOX 0/3" -- the day's mail
#       waiting for you. Press it, or press I.
#     * a page the size of the letter's. At the top, which email of how many and which sheet of that email.
#       Then FROM, ADDR, SUBJ, then the body. Every word of it wrapped to the page, never cut mid-word.
#     * at the bottom of the page, three pads: ALLOW, REFUSE, REPORT. That is the whole game of it. Real
#       IT mail from hr-it@company-hr.example is ALLOW. The same mail from hr-it@company-hr.examp1e -- one
#       character swapped -- is not. Press one and the page becomes the receipt: it prints what you said and
#       names the tell you were meant to see, in its own words.
#     * PREV and NEXT walk the day's mail. Answers are final. A hostile email you let through costs you ten
#       points of trust and is counted as a breach; refusing real mail costs six; refusing or reporting a
#       hostile one PAYS you, and reporting pays the most.
#
#   WHAT I DID NOT BUILD, so you are not surprised:
#     * the day summary does not print your inbox line yet -- that is A08's debrief row
#     * the emails do not arrive one at a time during the shift; the whole day's mail is there when you open
#       the plate. Arrival pacing belongs with the shift clock and A31's pacing plan.
#     * no link clicking yet. The templates carry their URLs inside the body text and the tells are readable
#       as words on the page; a clickable link is the NEXT film on this same page, not a rewrite.
#
#   THE ONE THING I NEED FROM YOU, and it is the same thing as last round: PLAY IT AND TELL ME.
#   Specifically: is the page readable, are the three pads where your thumb expects them, and can you tell
#   the lookalike address from the real one WITHOUT knowing that is the trick. If the third answer is no,
#   the page's address row is too dim and I will change one colour.
#
#   ALSO IN THIS ROUND: the FAIL you saw four times in the v130.49 log --
#
#       FAIL A07 is not in docs/95  ... A10
#
#   -- was the CHECKER lying, not the list. The rows are written with the id in bold ("| **A07** |") and the
#   checker searched for "| A07". It has been run against the real file this time, and prints PASS. Nothing
#   was wrong with your bundle. Two gates now guard it: the fixed spot-check and check_asks.py.
#
# Nothing below needs your hands in the game until the gate log is in front of you.

$ErrorActionPreference = 'Stop'
$base   = (Get-Location).Path
$zip    = Join-Path (Join-Path $base 'Downloads') 'HR-ZeroDay-bundle-v130.50.zip'
$stage  = Join-Path ([IO.Path]::GetTempPath()) 'hrd-v130.50'
$repo   = Join-Path $base 'HR-ZeroDay'
$log    = Join-Path $repo 'gate-v130.50.log'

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

Write-Host '=== 3. commit and push, then merge front-end that fast-forwards main ===' -ForegroundColor Cyan
Push-Location $repo
git add -A
git -c user.name="HR" -c user.email="hr@local" commit -m "v130.50: A07, the day's emails -- rules, page, loader, three verdicts, and the gates

- Core/Rules/InboxRules.cs: day selection from (run seed, day), the three verdicts, the prices, the
  fairness invariant, pagination, and PageLines (the one definition of what the page says).
- Game/Desk/InboxPage.cs: the sheet at the letter's own geometry, painted through PageSurface.
- Game/Interaction/InboxLoader.cs: the fifteen content/emails/*.json, with every refusal named.
- HudRules: HudId.Inbox* (appended), the desk plate, the page's four pads, the reading line.
- DeskBootstrap: the live day, one verdict per email, the verdict priced into ShiftController.
- Router: I opens it, A/D turn it, 1/2/3 are the verdicts, ESC/X close it.
- Gates: InboxRulesTests (24), InboxPageTests (15), InboxLoaderTests (5), plus HudTests fixtures.
- The v130.49 spot-check FAIL was the checker: '| A07' never matched '| **A07** |'. Fixed and tested." 2>&1 | Tee-Object -FilePath $log -Append
git push origin front-end 2>&1 | Tee-Object -FilePath $log -Append
git checkout main 2>&1 | Tee-Object -FilePath $log -Append
git merge --ff-only front-end 2>&1 | Tee-Object -FilePath $log -Append
git push origin main 2>&1 | Tee-Object -FilePath $log -Append
Pop-Location

Write-Host '=== 4. the gates, into gate-v130.50.log ===' -ForegroundColor Cyan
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
