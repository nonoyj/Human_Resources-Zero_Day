# FINISH v130.51 -- one paste. Nothing to download, nothing to unpack.

The commit is already on your machine (`01c96b4`, 24 files, all six deletions done). Only the second half of
the block never ran, because `git push` writes its progress to stderr and PowerShell 5.1 turned that into a
terminating error. **The push succeeded.** Run this in the same folder as before:

```powershell
$repo = 'C:\Users\User\HR-ZeroDay'
$log  = Join-Path $repo 'gate-v130.51.log'
function Git {
    param([string] $What, [string[]] $GitArgs)
    $out = & git @GitArgs 2>&1 | ForEach-Object { $_.ToString() }
    $code = $LASTEXITCODE
    $out | Tee-Object -FilePath $log -Append
    if ($code -ne 0) { throw "git $What failed with exit $code -- read the lines above" }
}
function Gate {
    param([string] $Name, [scriptblock] $Body)
    $out = & $Body 2>&1 | ForEach-Object { $_.ToString() }
    $code = $LASTEXITCODE
    $out | Tee-Object -FilePath $log -Append
    if ($code -ne 0) { Write-Host "  [note] $Name exited $code" -ForegroundColor Yellow } else { Write-Host "  [ok]   $Name" -ForegroundColor Green }
}
Push-Location $repo
Write-Host '=== 1. what is actually on disk ===' -ForegroundColor Cyan
Git 'status' @('status', '-sb')
Git 'log'    @('log', '--oneline', '-3')
Write-Host '=== 2. push front-end and bring main up to it ===' -ForegroundColor Cyan
Git 'push front-end' @('push', 'origin', 'front-end')
Git 'checkout main'  @('checkout', 'main')
Git 'merge'          @('merge', '--ff-only', 'front-end')
Git 'push main'      @('push', 'origin', 'main')
Write-Host '=== 3. the round is on disk (each line must print) ===' -ForegroundColor Cyan
foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxGlass.cs',
                   'unity\Assets\Scripts\Game\Desk\InboxGlass.cs.meta',
                   'tools\CoreTests\InboxGlassTests.cs',
                   'orders\RUN-v130.51.ps1')) {
    if (Test-Path (Join-Path $repo $rel)) { "  [ok]   $rel" } else { "  [FAIL] $rel is missing" }
}
foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxPage.cs',
                   'unity\Assets\Scripts\Game\Desk\InboxPage.cs.meta',
                   'tools\CoreTests\InboxPageTests.cs')) {
    if (Test-Path (Join-Path $repo $rel)) { "  [FAIL] $rel is still here -- the sheet was not deleted" } else { "  [ok]   $rel is gone" }
}
Write-Host '=== 4. the gates, into gate-v130.51.log ===' -ForegroundColor Cyan
Push-Location (Join-Path $repo 'tools\CoreTests')
Gate 'CoreTests' { dotnet run -c Release }
Pop-Location
Push-Location $repo
Gate 'check_ascii'          { python tools\check_ascii.py }
Gate 'check_asks'           { python tools\check_asks.py }
Gate 'check_asmdefs'        { python tools\check_asmdefs.py }
Gate 'check_orders'         { python tools\check_orders.py }
Gate 'check_scene_bindings' { python tools\check_scene_bindings.py }
Pop-Location
Write-Host ''
Write-Host 'DONE. Send me the last 40 lines of the log, then press Play and read your mail.' -ForegroundColor Green
```

## What to send back

1. The last 40 lines of `C:\Users\User\HR-ZeroDay\gate-v130.51.log` -- I expect `ALL TESTS PASSED` around **376**,
   `31 asked-for rows intact, 24 of them still open`, `4 assemblies, 87 file(s)`, and `version 130.51`.
2. Then, in Unity: press **Play**, press **I**, and tell me four things:
   * does the **monitor** change card (applicant gone, mail up), or does anything get laid over the desk?
   * is 25 columns readable at arm's length on that tube?
   * can you tell `hr-it@company-hr.examp1e` from `hr-it@company-hr.example` **without knowing that is the trick**?
   * do ALLOW / REFUSE / REPORT and CLOSE / PREV / NEXT read as two separate groups, not one row of buttons?

## If the merge says "not possible to fast-forward"

That means `main` has moved ahead on its own since the last round. Do **not** force anything. Run
`git log --oneline origin/main -3` and `git log --oneline main -3` and send me both -- a non-fast-forward merge is
a decision, not a step, and I would rather look than guess.
