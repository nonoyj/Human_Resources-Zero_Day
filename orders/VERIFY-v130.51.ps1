# ---- HR//0D v130.51: WHAT IS ACTUALLY ON DISK. Read-only. No wrapper functions, nothing can recurse. ----
$repo = 'C:\Users\User\HR-ZeroDay'
Write-Host "=== A. the round's files ===" -ForegroundColor Cyan
$must = @(
  'unity\Assets\Scripts\Game\Desk\InboxGlass.cs',
  'unity\Assets\Scripts\Game\Desk\InboxGlass.cs.meta',
  'unity\Assets\Scripts\Core\Rules\InboxRules.cs',
  'unity\Assets\Scripts\Core\Rules\HudRules.cs',
  'unity\Assets\Scripts\Game\Desk\MonitorScreenView.cs',
  'unity\Assets\Scripts\Game\Interaction\DeskBootstrap.cs',
  'tools\CoreTests\InboxGlassTests.cs',
  'unity\Assets\Resources\Content\emails'
)
foreach ($rel in $must) {
  $p = Join-Path $repo $rel
  if (Test-Path -LiteralPath $p) { "  [ok]   $rel" } else { "  [MISS] $rel" }
}
Write-Host "=== B. the sheet must be GONE ===" -ForegroundColor Cyan
foreach ($rel in @('unity\Assets\Scripts\Game\Desk\InboxPage.cs',
                   'unity\Assets\Scripts\Game\Desk\InboxPage.cs.meta',
                   'tools\CoreTests\InboxPageTests.cs')) {
  $p = Join-Path $repo $rel
  if (Test-Path -LiteralPath $p) { "  [BAD]  $rel is still here" } else { "  [ok]   $rel is gone" }
}
Write-Host "=== C. the tube can switch cards ===" -ForegroundColor Cyan
$view = Join-Path $repo 'unity\Assets\Scripts\Game\Desk\MonitorScreenView.cs'
if (Test-Path $view) {
  foreach ($sym in @('ShowMail','ShowingMail','Mail ')) {
    if (Select-String -LiteralPath $view -Pattern $sym -Quiet) { "  [ok]   MonitorScreenView has $sym" }
    else { "  [MISS] MonitorScreenView has no $sym" }
  }
} else { "  [MISS] MonitorScreenView.cs" }
Write-Host "=== D. the version stamp ===" -ForegroundColor Cyan
$dump = Join-Path $repo 'unity\Assets\Scripts\Game\Interaction\RuntimeStateDump.cs'
if (Test-Path $dump) { Select-String -LiteralPath $dump -Pattern 'BuildVersion' | ForEach-Object { '  ' + $_.Line.Trim() } }
Write-Host "=== E. git, without any wrapper ===" -ForegroundColor Cyan
git -C $repo status -sb
git -C $repo log --oneline -3
Write-Host ''
Write-Host 'Send me A-E as they printed.' -ForegroundColor Green
