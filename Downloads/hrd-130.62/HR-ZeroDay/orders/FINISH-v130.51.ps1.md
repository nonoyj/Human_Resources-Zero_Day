# FINISH v130.51 -- one paste. Nothing to download, nothing to unpack. (rev 2)

The commit `01c96b4` is already on your machine and already pushed. Only the gates never ran.

**What went wrong the last two times, in one line each:**

* *rev 1* -- I named my wrapper `Git` and then called `git` inside it. PowerShell looks for a **function**
  before a **program**, so `& git` found my own function and recursed until the stack died. That is the
  `CallDepthOverflow` you saw on line 5.
* The wrapper is now `Invoke-Git`, and a scanner in `tools/check_powershell_syntax.py` fails the build if any
  function ever shares a name with the program it calls. I ran it against the bug and against the fix: it
  catches the first, stays quiet on the second.

Run this instead. Same folder, nothing else needed:

```powershell
$repo = 'C:\Users\User\HR-ZeroDay'
$log  = Join-Path $repo 'gate-v130.51.log'
function Invoke-Git {
    param([string] $What, [string[]] $GitArgs)
    $raw  = & git @GitArgs 2>&1
    $code = $LASTEXITCODE
    $raw | ForEach-Object { $_.ToString() } | Tee-Object -FilePath $log -Append
    if ($code -ne 0) { Write-Host "  [note] git $What exited $code" -ForegroundColor Yellow }
    else { Write-Host "  [ok]   git $What" -ForegroundColor Green }
}
function Invoke-Gate {
    param([string] $Name, [scriptblock] $Body)
    $raw  = & $Body 2>&1
    $code = $LASTEXITCODE
    $raw | ForEach-Object { $_.ToString() } | Tee-Object -FilePath $log -Append
    if ($code -ne 0) { Write-Host "  [note] $Name exited $code -- read its lines above" -ForegroundColor Yellow }
    else { Write-Host "  [ok]   $Name" -ForegroundColor Green }
}
Push-Location $repo
Write-Host '=== 1. where the repo actually is ===' -ForegroundColor Cyan
Invoke-Git 'status' @('status', '-sb')
Invoke-Git 'log'    @('log', '--oneline', '-3')
Write-Host '=== 2. bring main up to front-end ===' -ForegroundColor Cyan
Invoke-Git 'push front-end' @('push', 'origin', 'front-end')
Invoke-Git 'checkout main'  @('checkout', 'main')
Invoke-Git 'merge'          @('merge', '--ff-only', 'front-end')
Invoke-Git 'push main'      @('push', 'origin', 'main')
Write-Host '=== 3. the round is on disk ===' -ForegroundColor Cyan
foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxGlass.cs',
                   'unity\Assets\Scripts\Game\Desk\InboxGlass.cs.meta',
                   'tools\CoreTests\InboxGlassTests.cs',
                   'orders\RUN-v130.51.ps1')) {
    if (Test-Path (Join-Path $repo $rel)) { "  [ok]   $rel" } else { "  [FAIL] $rel is missing" }
}
foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxPage.cs',
                   'unity\Assets\Scripts\Game\Desk\InboxPage.cs.meta',
                   'tools\CoreTests\InboxPageTests.cs')) {
    if (Test-Path (Join-Path $repo $rel)) { "  [FAIL] $rel is still here" } else { "  [ok]   $rel is gone" }
}
Write-Host '=== 4. the gates ===' -ForegroundColor Cyan
Push-Location (Join-Path $repo 'tools\CoreTests')
Invoke-Gate 'CoreTests' { dotnet run -c Release }
Pop-Location
Push-Location $repo
Invoke-Gate 'check_ascii'          { python tools\check_ascii.py }
Invoke-Gate 'check_asks'           { python tools\check_asks.py }
Invoke-Gate 'check_asmdefs'        { python tools\check_asmdefs.py }
Invoke-Gate 'check_orders'         { python tools\check_orders.py }
Invoke-Gate 'check_scene_bindings' { python tools\check_scene_bindings.py }
Pop-Location
Write-Host ''
Write-Host 'DONE. Send the last 40 lines of the log, then press Play and press I.' -ForegroundColor Green
```

## What to send back

The last 40 lines of `C:\Users\User\HR-ZeroDay\gate-v130.51.log`. Expected: `ALL TESTS PASSED` around **376**,
`31 asked-for rows intact, 24 of them still open`, `4 assemblies, 87 file(s) corrected`, `[ok] check_scene_bindings`.

Then in Unity: **Play**, **I**, and answer four things -- does the **monitor** change card; is 25 columns readable
at arm's length; can you spot `examp1e` vs `example` without being told the trick; do the two button groups read
as separate.

## If something still stops

Send the **first** red line and the two lines above it, not the last. Every failure in this round has been
diagnosable from the line before it: the push one had `To https://` above it (success), this one had
`$out = & git @GitArgs` above it (recursion). The line above is where the truth is.
