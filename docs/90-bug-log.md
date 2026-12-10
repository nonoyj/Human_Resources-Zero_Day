# Bug Log

Every non-trivial bug gets an entry. Format is mandatory -- the **Prevention rule** line is
what stops us from repeating problems.

```
### BUG-000 -- <one-line symptom>
- **Found:** <date> by <who>   **Severity:** P0/P1/P2
- **Symptom:** what the player/dev sees
- **Repro:** numbered steps
- **Root cause:** the actual reason
- **Fix:** what changed + which file/branch
- **Regression test:** the check added (or "manual: <steps>")
- **Prevention rule:** the rule we add to the checklist
```

Severity: **P0** blocks the event - **P1** breaks a core loop - **P2** cosmetic/annoying.

---

### BUG-109 -- the letter page is a wash of white with no way out
- **Found:** 2026-12-02 by the player: "Clicking the Letter btw fills the screen with white with no way out
  unless clicking in the same place as the letter button."   **Severity:** P1 (hard failure -- illegible copy,
  and a full-screen state with no visible exit)
- **Symptom:** pressing `L` (or the `LETTER` plate) replaces the desk with a page of prose that reads as a pale
  wash with no legible words and no printed instruction. The only thing that gets the player back is finding
  the `LETTER` plate again, on a screen that no longer shows the desk.
- **Repro:** press Play, then `L`. Look at the page. Try to find, on the page itself, how to leave it.
- **Root cause (measured, two faults):**
  1. **The page was printed at the CRT's scale.** `MonitorScreenView`/`LetterView` rasterise the 5x7 atlas at
     1x; the CRT can do that because it renders into a 175x116 glass and the CAMERA scales the sprite up. The
     letter's page is a 456x246 texture drawn 1:1 on a 480x270 canvas, so each glyph stayed 5 px tall and the
     page held 63 columns x 23 rows of 5 px prose. At that size text is not small, it is unreadable: the ink
     averages out to a pale field -- the "white".
  2. **The page never printed its own exit.** `X`, `ESC` and the `LETTER` plate all closed it, but
     `LetterPage.ToLines` printed only the flag prompt. A screen that covers the desk and says nothing about
     leaving it is a trap regardless of contrast.
- **Fix (v130.27):**
  - `TextPanel.Paint` gained a `scale` overload that blocks each lit atlas pixel into `scale x scale` px
    (nearest neighbour -- never a resample, so a 5x7 glyph keeps its exact shape). Integer scale only; 1.5x
    would turn the atlas into mush.
  - `LetterLayout`: `TextScale = 2`, `CellStep = (5+2)*2 = 14`, `LineStep = (7+3)*2 = 20`, `Inset = 8`,
    **31 columns x 11 rows**, and the rows are declared as ONE sum -- title 1 + rule 1 + body 5 + gap 1 +
    sign-off 1 + prompt 1 + way out 1 = 11.
  - `LetterView.Repaint` paints through `TextPanel.Paint(..., LetterLayout.TextScale)` -- the same painter as
    the rest of the game -- instead of `MonitorScreenRaster.Render`.
  - The page prints `X OR ESC: BACK TO THE DESK`, or `X DESK   A PREV  D NEXT   1/3` when there are sheets.
  - Pagination is **balanced** (5,5,5,4 rather than 5,5,5,1) and the sign-off belongs to the last sheet only.
- **Regression test:** four gates in `tools/CoreTests/LetterViewTests.cs`:
  `ThePageIsPrintedAtAReadableSize` (cell >= 12x16 px, columns and rows fit the paper, and the row budget adds
  up), `ThePageSaysHowToLeaveIt`, `ThePrintedPagePutsEveryLineInsideThePaper` (drives the real
  `TextPanel.Paint` into a 456x246 buffer and walks the ink rows: nothing clipped at the floor, the way-out
  line paints the last of them, and the sign-off has not eaten the prose above it), and
  `EveryRealLetterKeepsItsSenderOnThePage` (24 letters from the real `Paperwork.For` across six archetypes x
  four seeds, 72 pages: every page fits its rows, prints its way out, and keeps its sender). Plus
  `NoSheetIsNearlyEmpty`.
- **Prevention rule:** a full-screen state prints its own exit on the screen, not in a read-me. And: a
  rasterised page must be painted at the size it will be READ at -- if a texture is drawn 1:1, its glyphs need
  the pixels a sitting reader needs, and a gate must measure the cell in pixels, not the column count.

### BUG-110 -- a page that covers the desk printed nothing about leaving it
- **Found:** 2026-12-02, from the same report (the back half of BUG-109)   **Severity:** P1
- **Symptom:** `X`, `ESC` and a second press of `LETTER` all close the letter, but nothing on the page said so.
- **Root cause:** the page's last row was the flag prompt; the keys existed only in the input router and in the
  player's memory of the last round's reply.
- **Fix:** the page prints its keys on its last row (`X OR ESC: BACK TO THE DESK`, or the pager line), inside
  the row budget, on every sheet.
- **Regression test:** `ThePageSaysHowToLeaveIt` and, on generated letters, `EveryRealLetterKeepsItsSenderOnThePage`
  (which asserts the last row of all 72 pages carries `X OR ESC` / `X DESK`).
- **Prevention rule:** every full-screen state names its exit ON SCREEN. A key that works but is only written
  in a chat reply has not been given to the player.

---

### BUG-107 -- a blank cream card is painted over the monitor's readings
- **Found:** 2026-12-02 by the player (a Play-mode screenshot with a pale panel over REF)   **Severity:** P1
- **Symptom:** a cream rectangle with ruled lines and a small teal box sits over the CRT, covering `REF`, the
  right-hand case text and the space between them. It looks like a stray UI panel and cannot be dismissed.
- **Repro:** press Play. It is there before the player touches anything.
- **Root cause:** the layer called `document` is `art/kit/desk/document_small.png` -- the empty example paper
  sheet, 96x54, at anchor (300,128) y-up, i.e. canvas x 300..396, y 128..182. The CRT's glass is
  x 276..451, y 93..209, so the sheet lies ENTIRELY INSIDE the glass. It sorted at **-15** while the monitor
  sorts at **-20**, so it drew in front of the readings. Nothing measured it: the layout gate checked that the
  monitor was on the right and the applicant on the left, and the Read/Write gate checked import settings, and
  neither of them ever asked what a layer's footprint was or whether anything sat in front of the glass.
  The player's earlier report "on day 4 I have to choose reject on all of the ai" had the same cause: the
  synthetic tells are printed on the coverage this card was hiding.
- **Fix:** the `document` layer now sorts at **-25**, behind the tube, in BOTH copies of
  `unity/Assets/(Content|Resources)/desk_layout.json`. The layer also carries its own `w`/`h` so a gate can
  measure the box it covers (`DeskLayoutData.DeskLayer.w/h`).
- **Regression test:** `Desk_layout_matches_brief` now fails if any layer overlaps the glass rect AND sorts in
  front of the monitor. Proven by restoring -15 for one run:
  `FAIL  prop_covers_glass  'document' overlaps the CRT glass by 96x54 AND sorts above it (-15 > -20)`.
- **Prevention rule:** a sprite that can share space with the CRT must state its size and its order, and a gate
  must compare the two rects. "It is drawn on the desk" is not a placement decision; "it is behind the glass"
  is.

### BUG-108 -- the merge command killed itself on a git status message
- **Found:** 2026-12-02 by the player (the paste I gave them died at line 11)   **Severity:** P1
- **Symptom:** the block prints `git : Already on 'front-end'` as a red NativeCommandError and nothing after it
  runs, so no gates re-ran and nothing merged. The player had to ask "Have we merged to main?" a second time.
- **Repro:** run any handover block that calls `git checkout <branch>` when that branch is already current,
  under `$ErrorActionPreference = 'Stop'` in Windows PowerShell 5.1.
- **Root cause:** native git writes ordinary chatter to STDERR; PowerShell 5.1 raises a terminating error for
  native stderr under Stop. `RUN-v130.25.ps1` already had `Git-In` (a ProcessStartInfo wrapper that reads the
  exit code) for exactly this reason -- but the ad-hoc merge block I handed the player did not use it.
- **Fix:** the merge is now a STEP INSIDE `orders/RUN-v130.26.ps1`, and every git call in it goes through
  `Git-In`. It fast-forwards `main` onto `front-end`, refuses when that is not a fast-forward, pushes both,
  prints both heads, and prints the undo (`git push origin b468bd6:main --force`).
- **Regression test:** the script is parsed by `check_powershell_syntax.py` on every round; the merge's own
  output lines (`main onto front-end` / `[REFUSED]`) are grepped into the log's "lines I need".
- **Prevention rule:** never put a bare `git` call in a PowerShell block that runs under
  `$ErrorActionPreference='Stop'`. If the block needs git, it needs `Git-In`.

## Standing prevention rules (accumulated)

1. Never write directly to a save path -- write `.tmp`, then replace.
2. Never `FindObjectOfType` inside `Update`.
3. No applicant data hardcoded in prefabs -- always from JSON.
4. Every screen ships with a back affordance + safe-area anchor.
5. Any coroutine that animates a transition must be cancelled in `OnDisable`.
6. All string literals in UI come from content files.
7. Test every screen at 720x1280 *and* 1080x2400 before merging.
8. Never assume `Application.persistentDataPath` exists -- create it.
9. Guard against double-tap on any irreversible action (stamp, grant access, fire).
10. Audio must survive scene loads -> single persistent `AudioManager` in `00_Boot`.

---

## Entries

### BUG-001 -- `Setup-DevEnvironment.ps1` fails to parse with "Unexpected token" / "string is missing the terminator"
- **Found:** 2026-11-25 by the user (Windows PowerShell 5.1) - **Severity:** P0 (blocked all setup)
- **Symptom:** script refuses to run; error points at an em-dash mid-string, then cascades into 8 more
  parse errors at unrelated lines (`aEUR" MISMATCH`, `Unexpected token '", 'User')`).
- **Repro:** run any `.ps1` containing non-ASCII characters from Windows PowerShell 5.1.
- **Root cause:** Windows PowerShell 5.1 reads `.ps1` files **as ANSI unless they start with a UTF-8
  BOM**. My files were UTF-8 *without* BOM, so `U+2014 EM DASH` was decoded as 3 ANSI bytes and broke
  string termination. PowerShell 7 defaults to UTF-8, which is why the script looked fine to me.
- **Fix:** all `.ps1` files are now pure ASCII (em-dashes replaced with `--`), saved **UTF-8 with BOM**,
  CRLF line endings. Added `scripts/Test-Scripts.ps1` which fails the build on any non-ASCII byte.
- **Regression test:** `scripts/Test-Scripts.ps1` (parse + encoding gate) -- must print `PASS` for every
  script before any commit touching `scripts/`.
- **Prevention rule:** **`scripts/*.ps1` must be ASCII-only, UTF-8 with BOM, CRLF. Run
  `scripts/Test-Scripts.ps1` before committing.** Never put typographic punctuation in code.

### BUG-002 -- `-Verify` crashed with "Cannot bind argument to parameter 'Path' because it is null"
- **Found:** 2026-11-25 by the agent (dry-run in PowerShell 7) - **Severity:** P1
- **Root cause:** `$PSScriptRoot` is null when the script is dot-sourced/invoked in some contexts, and
  `$env:USERPROFILE` / `$env:ProgramFiles` are null off-Windows, so `Join-Path` got a null base.
- **Fix:** fallbacks for `$PSScriptRoot` (`$MyInvocation.MyCommand.Definition`), `$UserHome`
  (`$HOME`), and `$ProgramFiles`/`$ProgramFilesX86`; git-lfs detection rewritten to be
  exit-code based and safe against null LASTEXITCODE.
- **Regression test:** `pwsh -NoProfile -File scripts/Setup-DevEnvironment.ps1 -Verify` must complete
  and print the result table (verified by the agent in PowerShell 7.4.6).
- **Prevention rule:** **never build a path from an environment variable without a fallback**; verify
  scripts by executing them in CI or at least once locally, not only by reading them.

### BUG-003 -- distribution zip told the user it contained git history but did not
- **Found:** 2026-11-25 by the agent (self-caught) - **Severity:** P2 (wasted time, damaged trust)
- **Root cause:** the zip builder skipped `.git`, and the bundle accidentally committed its own
  previous zip into history.
- **Fix:** bundle is now produced from a fresh `git clone` (so history is intact), `*.zip` added to
  `.gitignore`, and the zip files were purged from history with `git filter-branch`.
- **Prevention rule:** **verify a distributed artefact by extracting it and running the command the
  user will run** (`git log`) before announcing it as ready.

### BUG-004 -- `-Verify` reported `D10 adb: not on PATH` right after installing it in the same run
- **Found:** 2026-11-25 by the user (install + verify in one invocation) - **Severity:** P1 (false alarm)
- **Symptom:** `-D10 extracting platform-tools` printed `added ... to user PATH`, then the verify table
  said `D10 FAIL not on PATH`. A second run in a *new* shell would have passed.
- **Root cause:** `[Environment]::SetEnvironmentVariable(..., 'User')` writes the **registry**, but the
  current process keeps the `$env:Path` it started with. `Get-Command adb` therefore can't see it.
- **Fix:** `Update-SessionPath` rebuilds `$env:Path` from Machine+User registry values before the verify
  pass; `D10` also looks for `adb.exe` on disk and refreshes PATH as a fallback. `D03`/`D04`/`D12` now
  print the exact remediation instead of a bare `False`.
- **Regression test:** run `-Verify` in the same process as an install; adb must report PASS or an
  explicit "reopen PowerShell" message, never a misleading "not on PATH".
- **Prevention rule:** **any check that depends on PATH/env must refresh from the registry first.**
  Never verify an environment mutation inside the process that made it without re-reading the source of truth.

### BUG-005 -- `D03/D04` permanently FAILed even with the Android modules installed
- **Found:** 2026-11-25 by the user (Unity Hub showed Android Build Support 6.43 GB installed) - **Severity:** P1
- **Symptom:** Hub listed `Android Build Support`, `OpenJDK`, `Android SDK & NDK Tools` as *Installed*,
  but `-Verify` reported `D03 FAIL` and `D04 SDK=False NDK=False JDK=False`.
- **Root cause:** wrong path. I checked `<version>\PlaybackEngines\AndroidPlayer`. Unity 6 puts it at
  **`<version>\Editor\Data\PlaybackEngines\AndroidPlayer`**. The check could *never* pass -- a false
  negative that wasted a Hub reinstall cycle.
- **Fix:** the script now tries both layouts, selects the first that exists, and prints the
  `PlaybackEngines` directory listing when neither matches (so the next failure is diagnosable from the
  output alone). `Unity.exe` is likewise probed in both `Editor\` and `Editor\Data\`.
- **Regression test:** fake-layout test in the sandbox -- create
  `<pf>\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\{SDK,NDK,OpenJDK}` and run
  `-Verify` with `$env:ProgramFiles` pointed at it -> D01-D04 all PASS (confirmed 2026-11-25).
- **Prevention rule:** **never hardcode a third-party installation path from memory.** Find it by probing
  known candidates + listing the directory on failure.

### BUG-006 -- `D10 adb` still FAILed after the installer added it to PATH
- **Found:** 2026-11-25 by the user (second verify run, fresh window) - **Severity:** P1
- **Root cause:** the check tested `Test-Cmd 'adb'`, which only sees the *current process* PATH. When the
  user PATH is written by a non-elevated installer or the shell was started before the change, the
  command is still invisible even in a "new" window. Inferring "not installed" from that is wrong.
- **Fix:** D10 now checks three independent facts -- `adb.exe` on disk at the expected location, `adb`
  resolvable on PATH, and whether the User PATH *registry value* contains `platform-tools` -- and reports
  the distinction ("installed; reopen PowerShell" vs "not installed").
- **Regression test:** run `-Verify` in a shell whose PATH lacks the new entry; the detail must say
  "installed ... reopen PowerShell", never a bare "not installed".
- **Prevention rule:** **distinguish "not installed" from "not visible in this shell".** Report the fact
  and the remedy separately.

### BUG-007 -- the headless test harness shipped without its `.csproj`
- **Found:** 2026-11-25 by the agent during bundle verification - **Severity:** P1
- **Symptom:** fresh clone -> `dotnet run --project tools\CoreTests` ->
  *"Couldn't find a project to run."* Only `Program.cs` was committed.
- **Root cause:** the standard Unity `.gitignore` contains `*.csproj`; it silently excluded
  `tools/CoreTests/CoreTests.csproj`. `git status` looked clean, so nothing warned me.
- **Fix:** added `!tools/**/*.csproj` to `.gitignore` and committed the project file.
- **Regression test:** the bundle check now extracts the zip and runs
  `dotnet run --project tools/CoreTests` from the extracted copy -- a clone that cannot build its own
  tests fails the check.
- **Prevention rule:** **verify a distribution by exercising it from a clean clone** (build + test),
  not by inspecting the source tree. Ignore rules are part of the build.

### BUG-008 -- workspace snapshot "over budget" while the project was only 9 MB
- **Found:** 2026-11-25 by the user (platform warning) - **Severity:** P1 (blocks persistence)
- **Symptom:** "went over budget", yet the repo was 53 tracked files / 9 MB and no single file exceeded
  the limits.
- **Root cause:** the **agent** installed a .NET SDK into `/home/user/.tooling/` to compile and test the
  C# core (636 MB). The platform excludes `.cache`, `.local`, `.venv`, `node_modules`, `bin`, `obj`, etc.
  from snapshots -- `.tooling` is **not** on that list, so every snapshot captured the whole SDK.
  The file-count and per-file limits were never the problem; total snapshot size was.
- **Fix:** the SDK now lives in `.cache/dotnet` (an excluded directory); `.tooling`, `.dotnet`, `.nuget`,
  `.local`, `bin`, `obj` are in `.gitignore`; workspace dropped 649 MB -> 9 MB of real content.
- **Regression test:** before delivering, run `du -sh --exclude=.cache --exclude=.git .` and confirm it
  is under ~10 MB, and `find . -type f | wc -l` stays in the hundreds.
- **Prevention rule:** **the agent installs toolchains only into excluded directories**
  (`.cache/`, `.venv/`, `node_modules/`, `/tmp`), never into a new dot-folder, and never into the repo.
  Check `du -sh` before the end of any turn that installs something.

### BUG-009 -- `.cache/` (a 567 MB SDK) was committed into git
- **Found:** 2026-11-25 by the agent (git printed CRLF warnings for 700+ SDK files) - **Severity:** P1
- **Symptom:** bundle/jRepo suddenly had 794 tracked files (expected 53) and `.git` grew 3 MB -> 36 MB.
- **Root cause:** the platform *excludes* `.cache/` from workspace snapshots, but **git has its own
  ignore list** -- and `.cache/` was not in `.gitignore`. `git add -A` then swept the entire SDK in.
  Two independent ignore systems were conflated.
- **Fix:** `.cache/`, `.tooling/`, `.dotnet/`, `.local/`, `uploads/` added to `.gitignore`; history
  rewritten to drop the blobs (`filter-branch` + `gc`); `.git` back to 3.0 MB, 52 tracked files.
- **Regression test:** after any `git add -A`, assert `git ls-files | wc -l` is under 100 and
  `du -sh .git` is under 10 MB. Both are now part of the pre-delivery checklist.
- **Prevention rule:** **the platform's snapshot-exclusion list and `.gitignore` are different lists --
  satisfy both.** Never run `git add -A` in this workspace without checking the tracked-file count first.

### BUG-010 -- two art PNGs showed as permanently modified, blocking every update
- **Found:** 2026-11-25 by the user (`Update-FromBundle.ps1` refused: ` M art/concepts/*.png`) - **Severity:** P1
- **Symptom:** `git status` reported both concept mockups modified on a machine where nobody had edited
  them; the update script correctly refused to run.
- **Root cause:** `.gitattributes` declared `*.png filter=lfs ...`, but the files had been committed in an
  environment **without** the LFS client, so history contains real PNG blobs, not LFS pointers. On a
  machine **with** LFS installed, the filter compares "expected pointer" against "actual file" and always
  reports a difference. Mixed state: filter declared, content never migrated.
- **Fix:** dropped LFS entirely (`.gitattributes` now marks art as `binary`); documented the decision and
  the one-way migration procedure in `docs/GIT-LFS-DECISION.md`; `Update-FromBundle.ps1` now classifies
  dirty files and distinguishes harmless binary noise from real edits, and prints the three ways out.
- **Regression test:** on a clean clone with the LFS client installed, `git status --short` must be empty
  and `git check-attr` must show `binary: set` (no `filter: lfs`).
- **Prevention rule:** **never declare an LFS filter without migrating the history in the same change**,
  and verify `git status` on a machine where the client is installed -- which is not the machine that
  authored the commit.

### BUG-011 -- the update script nested every folder (`docs/docs/`) and never replaced `.git`
- **Found:** 2026-11-25 by the user (update output showed `HEAD before == HEAD after` and `?? docs/docs/`) - **Severity:** P0 (broke the only safe update path)
- **Symptom:**
  - `art/art/`, `docs/docs/`, `handoff/handoff/`, `prototype/prototype/`, `scripts/scripts/`, `tools/tools/`, `unity/unity/` appeared as untracked duplicates
  - `HEAD before: cb2bab6`, `HEAD after: cb2bab6` -- the bundle's history was **not** applied, so a brand-new bundle left the copy at an old commit
- **Root cause:** two defects in my `Copy-Item` loop:
  1. `Copy-Item <src dir> (Join-Path $WorkingCopy $name) -Recurse` **nests** when the destination already
     exists. Correct behaviour is to copy the *contents* into the destination, entry by entry.
  2. `.git` copy targeted `Join-Path $WorkingCopy '.git'` -- an existing directory, so git's internal
     folders were nested the same way and the old refs/index survived; the update was a no-op for history.
  A third, environment-only defect: `$env:TEMP` is null in some shells, so extraction crashed.
- **Fix:** `Copy-Tree` recursive helper copies file-by-file into explicit destinations (never nesting);
  `.git` is deleted-and-replaced wholesale (the bundle is a byte-for-byte snapshot, so its history must
  match its files); temp path falls back through `$env:TEMP` -> `$env:TMP` -> `GetTempPath()`; added
  `-CleanNesting` to repair copies already damaged by the old version.
- **Regression test:** build a damaged copy (reset to an older commit + injected `docs/docs/`), run the
  update, then assert: HEAD advances, `git status` shows only the injected damage, no new `X/X` folders.
  Performed 2026-11-25: `HEAD cb2bab6 -> d6ad239`, 10 top-level items, `.git replaced`, no nesting.
- **Prevention rule:** **test a copy/merge tool against a deliberately damaged target, not a clean one.**
  A "works on an empty folder" test proves nothing about an update. And: when replacing a VCS directory,
  replace it entirely -- never merge into it.

---

## BUG-014 -- bundle zip contained a path Windows cannot write; every apply failed at extraction

- **Found:** 2026-11-26 by the user, applying v16 (a wall of
  `Remove-Item : Cannot find path '...\hr0d-boot-b28400fa\HR-ZeroDay\.git\objects\5e\decd...'`)
- **Severity:** P0 -- the update path was dead for everyone
- **Symptom:** `Expand-Archive` created some entries and then failed on the rest, ending with
  `New-Object ... "The given path's format is not supported."` Nothing was applied.
- **Root cause:** my ad-hoc zip step walked the whole repo root and swept up **sandbox tool caches**:
  `.nuget/NuGet/NuGet.Config` and `.local/share/NuGet/http-cache/<hash>$ps:_api.nuget.org_v3_index.json/...`.
  That folder name contains a colon. NTFS forbids `:` in a path, so `Expand-Archive` cannot create it,
  and its cleanup pass then reported every *other* entry as "cannot find path" -- a misleading cascade
  that points at `.git` when the real culprit is one NuGet cache folder. 514 zip entries; 2 of them
  were unrepresentable on Windows.
- **Fix:** packaging is now a script, `scripts/Build-Bundle.ps1` (ASCII+BOM+CRLF, covered by
  `Test-Scripts.ps1`). It never packages `.local`, `.nuget`, `.dotnet`, `.tooling`, `node_modules`,
  Unity `Library/Temp/Logs/obj`, `__pycache__`, `*.zip`, `*.bundle`; it **skips and reports** any path
  containing `: * ? " < > |`; and it aborts if any of those leak in.
- **Regression test:** build with the script, then verify the archive before shipping --
  `391 entries`, `bootstrap at root and inside HR-ZeroDay`, `git history present, no tooling caches,
  no unwritable paths`, then extract to a clean folder and run both palette checks + `dotnet run`.
- **Prevention rule:** **never zip a working directory you have also used as a toolchain home.** Package
  from an explicit allow-list (or an explicit deny-list that includes every cache dir), and validate the
  archive against the *target* OS's path rules before calling it done.

## BUG-015 -- `.\Apply-Bundle.ps1` was not in the zip root (bootstrap unreachable)

- **Found:** 2026-11-26 by the user: `The term '.\Apply-Bundle.ps1' is not recognized...`
- **Severity:** P1 -- a one-line fix, but it blocks the whole handoff
- **Symptom:** standing in `Downloads`, the documented first command failed with
  `CommandNotFoundException`, even though the zip was downloaded correctly.
- **Root cause:** the bootstrap existed only at `HR-ZeroDay/Apply-Bundle.ps1` in the earlier build
  recipe, so after extracting the zip there was nothing in the folder the operator stands in.
- **Fix:** `Build-Bundle.ps1` now writes `Apply-Bundle.ps1` at **both** the zip root and
  `HR-ZeroDay/Apply-Bundle.ps1`, and fails the build if either is missing.
- **Regression test:** assert `'Apply-Bundle.ps1' -in $names` and
  `'HR-ZeroDay/scripts/Apply-Bundle.ps1' -in $names` on every build (wired into the script itself).
- **Prevention rule:** **the operator's very first command must be tested from the folder the docs name.**
  Bundles are judged from `Downloads`, not from a repo.

## BUG-016 -- the palette checks needed Pillow, so verification failed on a clean machine

- **Found:** 2026-11-26 by the user on the freshly applied v17:
  `ModuleNotFoundError: No module named 'PIL'` from both `tools/art/make_art_kit.py --check` and
  `tools/art/make_applicants.py --check`.
- **Severity:** P1 -- the art was fine; the *proof* was unavailable. The team's verify loop broke on
  any machine that had not run `pip install pillow`.
- **Root cause:** both checkers imported Pillow at module scope. `--check` only needs to *read* pixels,
  and Pillow was doing work the standard library can do.
- **Fix:** new `tools/art/pngcheck.py` -- a dependency-free PNG decoder (colour types 0/2/3/4/6, 8-bit,
  non-interlaced; all five filter types). Both `--check` paths now use it. Pillow is imported lazily and
  is only required to *regenerate* art; without it the generators print
  `Pillow is required to REGENERATE...` and exit 2 instead of crashing.
  `Setup-DevEnvironment.ps1 -Verify` gained check `D13` so the dependency is visible, not implied.
- **Regression test:** `tools/art/selfcheck_pngcheck.py` writes RGBA / palette+tRNS / grey+alpha PNGs,
  decodes them back, and (when Pillow exists) cross-checks the decoder against Pillow on real kit files
  -> `RESULT: PASS -- stdlib decoder is trustworthy`. Additionally both checkers were run with PIL
  import-blocked (`PYTHONPATH` stub): both still print PASS, `73 sprites` and `28 applicant sprites`;
  regeneration without Pillow exits 2 with a one-line explanation.
- **Prevention rule:** **verification must never depend on a package that only the generator needs.**
  If a check can be written against the standard library, write it that way -- a green check that
  requires an install is not a green check.

## BUG-017 -- the twin renderer drew every applicant upside-down

- **Found:** 2026-11-26 while building `tools/comp/twin_desk.py`; caught by looking at the render, not by a test.
- **Severity:** P2 -- offline renderer only, no shipped art affected. Would have poisoned every future
  layout decision made against the twin.
- **Root cause:** `pngcheck.read_rgba` already returns rows **top-down** (PNG order normalised). The
  slicer re-flipped them as if they came from a bottom-up source, so each frame was mirrored vertically.
- **Fix:** splice `pixels[row * w + ox + col]` straight through; no flip. Only the frame crop needed
  changing, not the strip geometry.
- **Prevention rule:** **know which direction your byte rows run before writing any blit.** Add a
  deliberately asymmetric test sprite (a 3-pixel notch in one corner) whenever a new blitter appears.

## BUG-018 -- `[MenuItem("x", priority = N)]` is not valid C#

- **Found:** 2026-11-26 by `tools/UnityStubs` (the stub compile), **before any Unity install existed**.
- **Severity:** P1 -- the whole Editor menu (and therefore the art importer and scene builder) would have
  failed to compile on the first project open, blocking Dev B.
- **Root cause:** C# attributes do not accept named arguments to a constructor unless the attribute
  declares a settable property of that name. Unity's `MenuItem` has **no** `priority` property -- only
  positional ctor parameters.
- **Fix:** `[MenuItem("HR//0D/Build Desk Scene", false, 20)]` -- the third positional parameter *is* the
  priority. Verified by stubbing the four real ctor overloads and compiling.
- **Prevention rule:** **the Unity-facing code must compile without Unity.** `tools/UnityStubs` +
  `.\scripts\Test-ArtPipeline.ps1` do this in ~6 s; it has already paid for itself three times
  (also caught a missing `using`, an ambiguous `TextAsset`, and `Color32` -> `Color`).

## BUG-019 -- applying a bundle without `-Clean` left the files newer than HEAD

- **Found:** 2026-11-26 by the user while applying v21: files landed correctly (`Test-Path` -> `True`)
  but `git log` still showed `dc55e59` and `git status` listed 6 modified/untracked entries.
- **Severity:** P1 -- the exact "is my copy right?" doubt the bundle exists to remove. It also made the
  new `Connect-Remote.ps1` look broken when it was merely uncommitted.
- **Root cause:** `.git` was only adopted when `-Clean` was passed, but the file copy always ran. So a
  non-Clean apply overwrote the working tree while keeping the older history -- dirty by construction.
- **Fix:** `Apply-Bundle.ps1` now adopts the bundle's `.git` on **every** apply (unless `-NoGit`),
  saves and restores the user's `origin` URL (a bundle's `.git` has no remote), and runs
  `git reset --mixed HEAD` so index and files agree.
- **Prevention rule:** **the file copy and the history copy must be one operation.** If a step can
  leave files and HEAD disagreeing, it must not exist.

## BUG-020 -- `git fetch ... 2>&1 | Out-String` kills the script in PowerShell 5.1

- **Found:** 2026-11-26 by the user on Windows PowerShell 5.1 (`Connect-Remote.ps1` printed `==> fetching`
  then `NativeCommandError` and stopped, even though the fetch itself had succeeded).
- **Severity:** P1 -- the runbook died at the moment it was supposed to report good news.
- **Root cause:** PS 5.1 wraps a native command's **first stderr line** in an `ErrorRecord`; with
  `$ErrorActionPreference = 'Stop'` and a redirection/pipe (`2>&1 |`), that record is *terminating*.
  Git writes progress and `From https://...` to stderr by design. PowerShell 7 changed this behaviour,
  which is why the sandbox never reproduced it.
- **Fix:** never redirect a native command's stderr when the script may run on 5.1 -- use
  `& git fetch origin --prune | Out-Host`, and set `$ErrorActionPreference = 'Continue'` before native
  calls, checking `$LASTEXITCODE` instead of relying on exceptions. Also dropped a stale `$branch`
  reference that printed `git push -u origin ` with no branch name.
- **Prevention rule:** **test on the operator's shell, not the one you have.** The sandbox has
  PowerShell 7; the user has 5.1. Any stderr redirection of a native tool is a 5.1 landmine.
  `.\scripts\Test-Scripts.ps1` only catches *parse* errors -- it cannot catch this class.

## BUG-021 -- a copied `.git` folder produced a working copy that was dirty no matter what

- **Found:** 2026-11-26 while reproducing the user's v22 apply: files arrived (including the *new*
  `Apply-Bundle.ps1`) but `git log` still showed the OLD commit and `git status` listed 8 entries.
- **Severity:** P1 -- every bundle after the first was untrustworthy, and the GitHub push published a
  snapshot whose own scripts were older than the files next to them.
- **Root cause:** three independent faults, all in "copy `.git` with `Copy-Item -Recurse`":
  1. the copy loop set `ErrorActionPreference='Stop'`, so the first file Windows refused (a locked
     `.git/index`) aborted the whole `.git` copy inside `try{}catch{}` -- the exception was swallowed and
     the swap silently never happened;
  2. a replaced `.git` was therefore never introduced, leaving HEAD old while files were new;
  3. later, discovering the branch by running `git` inside the *extracted* folder resolved to an
     unrelated parent repository (the test sandbox), returning an empty branch name.
- **Fix:** history no longer travels as a `.git` folder. `Build-Bundle.ps1` writes a **git bundle**
  (`git bundle create ... main`, verified with `git bundle verify` -> *"records a complete history"*) plus a
  literal `history.branch` file. `Apply-Bundle.ps1` then does `git init` + `git fetch history.bundle`
  + `symref HEAD` + `reset --mixed`, preserving the user's `origin`, and excludes the two transport
  files from the file copy. `-Reinstall` added for "match the files to HEAD without touching a remote".
  `Apply-Bundle` now **exits 1 and prints the fix** when the tree is dirty instead of warning politely.
- **Proven on three scenarios:** stale `.git` + real origin -> `history adopted: main at a70342c`,
  `origin preserved`, `working tree clean -- files match HEAD exactly`; empty folder -> same, with a
  `no origin` hint; running the repo's own script copy -> clean.
- **Prevention rule:** **never package a `.git` directory.** Ship a bundle file that git validates, and
  make the transport self-describing (a `history.branch` literal) instead of inferring state by running
  git in a folder that may not be a repo. Also: never let a `catch {}` swallow the loop that performs a
  required swap.

## BUG-022 -- `return` inside a `foreach` exited the whole apply script

- **Found:** 2026-11-26 while regression-testing the BUG-021 rewrite: the apply printed
  `==> copying project files` and then simply stopped, exit code 0, no error.
- **Severity:** P1 -- a silent half-apply. The worst possible failure: no message, no non-zero exit.
- **Root cause:** the copy loop was converted from `Get-ChildItem | ForEach-Object { ... return }` to a
  plain `foreach ($it in $items) { ... }` but the `return` statements were kept. In a `ForEach-Object`
  block `return` skips one item; in a plain `foreach` inside a script it returns from the *script*.
- **Fix:** `continue` for skips, `foreach` kept for the early-exit-free structure. The comment in the
  code now says so explicitly.
- **Prevention rule:** after changing a pipeline block into a `foreach` statement (or back), grep the
  block for `return`. They are not interchangeable.

## BUG-023 -- `Get-Item` silently refuses dot-files off Windows

- **Found:** 2026-11-26 by the user-visible symptom `Could not find item /home/user/.gitattributes`,
  thrown by the *first* tracked file during bundle build.
- **Severity:** P2 -- build-tooling only; Windows (where the team builds) is unaffected because
  "hidden" there is an attribute, not a leading dot.
- **Root cause:** on Linux/macOS PowerShell reports dot-prefixed names as hidden, and `Get-Item` (like
  `Get-ChildItem` without `-Force`) skips hidden items and then complains the path does not exist.
- **Fix:** `Get-Item -LiteralPath $full -Force`. Also kept the forward-slash form from `git ls-files`
  instead of rewriting it to `\` (BUG-023b: that normalisation broke every non-Windows run).
- **Prevention rule:** **any code path that touches dot-files must use `-Force`.** The Windows-only
  habit hides this class of bug until someone runs the script in CI or on a Mac.

## Bundle build is now exact (closing the whole class)

`Build-Bundle.ps1` collects **`git ls-files`** (the tracked tree), refuses to build when the working
tree is dirty, and ships `history.bundle` + `history.branch` instead of a `.git` folder. That makes
"the zip" and "the commit it names" the same thing by construction -- BUG-019, BUG-021 and every
variant of "bundle newer than its HEAD" cannot recur.

## BUG-024 -- `HR//0D > Build Desk Scene` throws NullReferenceException before creating anything

- **Found:** 2026-11-26 by the agent while wiring the interaction layer (type-check review).
  **Severity:** P1 -- the documented way to create the first scene cannot work at all.
- **Symptom:** the menu calls `DeskSceneBuilder.Build(layout, null)`, then `Build` immediately runs
  `parent.Find(RootName)` on the null parent. Unity reports a `NullReferenceException` and no
  `Assets/Scenes/Desk.unity` is written.
- **Repro:** 1. Open the Unity project. 2. `HR//0D > Build Desk Scene`. 3. Read the Console.
- **Root cause:** the builder's "rebuild an existing desk" path was written assuming a parent
  transform always exists; the editor menu legitimately passes `null` to build at the root.
- **Fix:** treat `parent == null` as the root case: skip the `Find` and parent the new root with
  `SetParent(null, false)`. (The same fix landed independently on `main`; kept here so the number
  in this log is not reused.)
- **Regression test:** `dotnet build tools/UnityStubs/CompileCheck.csproj` plus a manual
  `HR//0D > Build Desk Scene` in Unity; the Console must end with `built Assets/Scenes/Desk.unity`.
- **Prevention rule:** **every API with an optional parent must be called with null at least once in
  a test.** A helper that only works from one call site is not a helper.

## BUG-025 -- monitor floated 12 px above the desk (found by the user, 2026-11-26)

- **Symptom:** the monitor read as hanging in mid-air; the desk surface started below it with nothing
  joining the two.
- **Cause:** `monitor_small.png` included a 4 px stand *inside the monitor sprite*, but the monitor
  layer sorts at `-20` and the desk foreground at `+10`. The desk therefore always painted over any
  part of the stand that reached the desk surface, so only the bezel showed and it looked detached.
- **Fix:** the stand became its own layer, `desk/monitor_stand.png` (44x26, ragged neck + ellipse base
  + contact shadow), sorting `-19`, anchored `[69, 60]` so its bottom 4 px hide behind the desk edge.
  The monitor sprite moved from anchor y `76` to `86` to sit on the neck.
- **Prevention rule:** a prop that stands on a surface may never rely on pixels inside its own sprite
  crossing a *higher* sorting layer. Split it, or it silently cannot touch the floor. (Bible #7b.)

## BUG-026 -- workspace snapshot over budget, 4,283 files silently dropped (2026-11-26)

- **Symptom:** the Workspace panel showed *"577.4 MB across 5,177 files, past the 128 MB / 10,000-file
  limit. 4,283 files were not saved."*
- **Cause:** the agent toolchain (.NET SDK 8.0.404 + PowerShell 7.4.6) was installed into
  `/home/user/.tooling/` -- 4,644 files / 569 MB *inside the workspace*, which is snapshot-capped.
- **Fix:** the SDK now installs to `/tmp/tc` (outside the workspace), `.tooling/` is reduced to a
  `.keep` marker and gitignored, and the retained old bundles were pruned (only the current version is
  kept on disk). Workspace is back to ~16 MB / 319 files.
- **Prevention rule:** never install a toolchain, package cache or SDK under `/home/user`. If a tool
  needs to persist between turns and is larger than a few MB, it belongs in `/tmp` or `/opt`, not the
  repo -- the snapshot is a deliverable, not a scratch disk.

## Repo clean-up (2026-11-26) -- what was removed and why

Redundant, not broken. Nothing shipped was touched; every gate re-ran green after the sweep.

| Removed | Why |
|---|---|
| `tools/art/make_artifact_legend.py`, `make_character_spread.py`, `make_composition_preview.py` | One-off contact-sheet scripts with no caller and no gate. All three were superseded by `twin_desk.py` |
| `art/kit/reference/{applicants_sheet,artifact_legend,character_spread,composition_preview,window_detail}.png` | Their outputs. The live previews are `twin_desk_*.png` (which the gates verify) |
| `art/concepts/study_K_*.png`, `study_L_*.png`, `study_contact_sheet_JK.png` | Studies A-K were deleted when L was promoted; these three were the leftovers. The generator stays (`study_desk_workdesk.py` is referenced by a gate) |
| `docs/PROJECT-STATUS.md` | Pinned `dfea20f` / 53 files. Had been false for weeks -- the most confusing file in the repo |
| `docs/NEXT-STEPS.md` | Superseded by `docs/16-the-later-list.md` |
| `docs/03-title-shortlist.md` | Title is locked |
| `docs/05-design-suggestions.md` | Superseded by `docs/06-decisions.md` |
| `docs/92-retrospective.md` | Once-off, already acted on |
| `.cache/`, `.dotnet/`, `.local/`, `.nuget/` at the workspace root | Toolchain droppings (BUG-026) |
| `tools/art/__pycache__/` | Build droppings |

**Docs now have an index** (`docs/README.md`) with a "deleted on purpose -- do not recreate" list, and
`README.md` links to it instead of describing files that no longer exist (it still pointed at a
`content/` folder that was never created).

## BUG-027 -- RAGGED was shredding hard objects (user: "the PC looks too ragged", 2026-11-26)

- **Symptom:** the monitor read as debris -- a dotted outline with 2 px gaps, a dotted inner frame and
  speckle, on the largest object on screen.
- **Cause:** `ragged_rect(..., amp=1)` was applied to a 154x106 box. Its 1 px step-by-step edges are
  designed for hand-drawn *props*; on a hard rectangle at that size every edge becomes a broken run,
  and `scuff(n=14)` added the rest.
- **Fix:** the monitor is now drawn straight (case -> bezel face with bevel -> glass -> 1 dent, 2 chips,
  4 scuffs). Global wear was recalibrated: `LEVELS` scuffs 10/22/36 -> **4/9/16**, applicants halved,
  desk 22 -> 14, noticeboard 6 -> 3, stamps 3 -> 2, documents 10 -> 5.
- **Rule (bible #6b):** big hard objects stay hard. Only paper and soft goods get torn silhouettes.
- **Also rejected:** a diagonal glare streak across the glass -- it read as a scratch and competed with
  the email text the player is reading.

## BUG-028 / BUG-029 -- document overflowed the CRT; the arm was not an arm (2026-11-26)

- **BUG-028:** document layer anchor `[34,93]` put the 108x63 sheet at rows 114-177 while the monitor
  glass ends at row 171 -- 6 px of paper hung out of the screen. Sheet resized to 96x54, anchor moved
  to `[38,100]`. Prevention: measure against the glass rect (`x+6, y+6 .. x+w-7, y+h-13`).
- **BUG-029:** `monitor_stand.png` was a ragged column + ellipse with dotted edges, no articulation.
  Redrawn 56x34: base plate / lower column / joint collar / leaning upper column / mount plate.
  Anchor `[63,60]` so its mount meets the bezel bottom at row 184 and its foot overlaps the desk.
- Also this pass: desk props re-laid around the arm (keyboard moved off x=104 to x=200), coffee
  cleared off the clipboard, notepad pen shortened (a 15 px diagonal read as a scratch).

## BUG-030 -- Test-ArtPipeline threw a red traceback in 5.1 (found on the user's PC, 2026-11-26)

- **Symptom:** the gate printed a green `[ok]` list, then `python.exe : Traceback (most recent call last):`
  with `NativeCommandError` at `Test-ArtPipeline.ps1:64`.
- **Cause:** the gate RAN `tools/art/study_desk_workdesk.py`. That script is a leftover from composition
  study L: it draws from `desk/monitor_bezel.png` and `desk/document_sheet.png` (pre-v42 assets), and it
  rewrites `art/concepts/study_*.png` on every gate run -- so the working tree went dirty every time the
  gate ran. In PowerShell 5.1 any stderr from a native command surfaces as a NativeCommandError, which
  looks like a failure even when the exit code is 0.
- **Fix:** retired the script and its three output PNGs; the gate now checks that no stray `study_*.py`
  exists. `twin_desk.py` already renders the same 480x270 view and is verified byte-for-byte, so nothing
  was lost. Also removed the three one-off art scripts that survived the earlier sweep (they had been
  re-added to the index by the bundle round-trip).
- **Prevention rule:** a gate may not run a script that WRITES into the repo. Gates read, they do not
  produce -- otherwise every run dirties the tree and the "clean tree" bundle rule trips.

## BUG-038 / BUG-039 / BUG-040 / BUG-041 -- the history step, four bugs deep (v51 report)

The user's apply got further every time and failed somewhere new. All four are in the same 30 lines.

- **BUG-038 `refusing to fetch into branch 'refs/heads/main' checked out at ...`** -- `git init` puts
  `HEAD` on `refs/heads/main` on git builds whose default branch is `main`; fetching
  `refs/heads/*:refs/heads/*` then writes into the checked-out branch and git refuses.
  **This box defaults to `master`, so the rehearsal could never reproduce it.** Rule: *behaviour that
  depends on a machine setting is never proven by one machine.*
- **BUG-039 `git clone` was the obvious fix and is wrong** -- it refuses a non-empty target, and the
  working copy is always full of the previous version. Replaced with: `init`, then fetch into
  `refs/hr0d-incoming/*` (a namespace that can never be checked out), then `update-ref` each branch
  into place, then `symbolic-ref` + `reset --mixed`.
- **BUG-040 the sequelae, all silent:**
  - source and destination were swapped in the fetch refspec (`+refs/hr0d-incoming/*:refs/heads/*`), so
    the fetch "succeeded" and created nothing;
  - `%(refname:short)` strips `refs/`, so the prefix match never fired and branches landed at
    `refs/heads/hr0d-incoming/main` -- and the next check then blamed the bundle;
  - `for-each-ref --format='%(refname) %(objectname)'` survives PowerShell as one argument but **not**
    through `ProcessStartInfo` quoting: git received two args, expanded only the first, and the sha
    silently vanished. Format strings are now **one token** (`'%(refname)|%(objectname)'`).
  - the fetch was `-Quiet`, so its failure reason was hidden and reported as "the bundle has no branches".
- **BUG-041 `Expand-Archive` refused a dot-file entry** (`Cannot find path .../.gitattributes`). Windows
  PowerShell 5.1 extracts the same zip happily, but a script that only runs on one host cannot be
  rehearsed -- the zip is now extracted entry by entry through the `ZipFile` API.
- **Also:** after a `-Clean` copy the tree can hold files the new `HEAD` never had (they came from the
  *previous* version), which was reported as "files do NOT match HEAD" -- alarming and wrong. A `-Clean`
  apply now ends with `reset --hard` + `clean -fd` so the tree check means what it says.

**Proof:** under `$PSNativeCommandUseErrorActionPreference = $true` (reproduces 5.1), three scenarios:
existing repo on `main` + a stale untracked file, a second apply with `origin` present, and a fresh
folder with no `.git`. All three end at `HEAD ... working tree clean -- files match HEAD exactly`, and
`dotnet run --project tools/CoreTests` in the applied copy is green.

## BUG-036 / BUG-037 -- `git remote get-url origin` killed the apply, twice (v49 report)

- **Symptom:** the user ran v49 and got a red PS traceback at `Apply-Bundle.ps1:135`:
  `git.exe : error: No such remote 'origin'` -> `NativeCommandError`. The apply stopped dead.
- **Cause:** the working copy had **no `origin`**. `git remote get-url origin` reports that on **stderr**,
  and Windows PowerShell 5.1 converts *any* native stderr into a `NativeCommandError`, which is fatal
  because the script sets `$ErrorActionPreference = 'Stop'`. `git remote get-url` has **no `-q`**, so
  there is no way to ask it politely.
- **Why it happened twice:** my BUG-036 fix redirected `2>&1` on *that one call*. v49 still died at the
  same class of call one line earlier. Redirection happens after PowerShell has already decided the
  record is an error. The class, not the site, was the problem.
- **Fix (BUG-037):** no native command is invoked with `&` in `Apply-Bundle.ps1` any more. There is one
  `Git` helper that starts `git` as a `System.Diagnostics.Process` with `RedirectStandardOutput/Error`,
  returns stdout as a string, prints stderr in grey, and leaves the exit code in `$script:GitExitCode`.
  Ten call sites migrated. **Rule: in a 5.1 script, treat native stderr as data -- start the process.**
- **Second bug found by rehearsing:** `Clear-Host` shells out to `clear`, which exits non-zero when
  `TERM` is unset or output is piped -- fatal under the same error handling. Removed (cosmetic).
- **Third bug found:** the shipped bootstrap at the **repo root** was never linted, because
  `Test-Scripts.ps1` only walked `scripts\`. It now checks the root bootstrap too -- that is why three
  releases of broken bootstrap went out green.
- **Proof:** rehearsed with `$PSNativeCommandUseErrorActionPreference = $true` (pwsh's switch that
  reproduces 5.1's behaviour) against a repo with **no origin**, twice in a row, plus the `-Reinstall`
  path. All three end at `working tree clean -- files match HEAD exactly`.

## BUG-035 -- the bundle could not fix the script that applies it (found by rehearsal, 2026-11-26)

- **Symptom:** after the BUG-032 fix, a *rolled-back* bootstrap still produced the old failure. The
  bundle was correct; the script reading it was not.
- **Cause:** `.\Apply-Bundle.ps1` lives in **Downloads**, outside the repo. No bundle can overwrite a
  file that is already there, so the bootstrap that runs is the one the operator downloaded the *first*
  time. Every bootstrap bug so far survived a release because of this.
- **Second cause, found while rehearsing:** shipping `history.bundle` inside `HR-ZeroDay\` made the
  **old** bootstrap copy it into the working copy as an untracked file, which it then reported as
  "working tree not clean" -- a third way to look broken while being fine.
- **Fix:** (a) transport files ship at the **zip root only**; (b) a current bootstrap **refreshes itself**
  in place after the copy, so from the next apply onward Downloads always holds the current version;
  (c) `docs/BUNDLE-WORKFLOW.md` documents the one-time manual replacement and the three recovery
  commands (`-Clean`, `-Reinstall`, `Fix-Repo.ps1`).
- **Rehearsal (proof, not assertion):** built v47, put the *old* bootstrap in a scratch Downloads,
  applied -> reproduced the user's exact output (`bundle has no .git`, old HEAD, dirty); replaced the
  bootstrap from the zip; applied again -> `HEAD 127c4ed (78 commits)`, `working tree clean`, and
  `dotnet run --project tools/CoreTests` -> **56 PASS** in the applied copy.
  `-Reinstall` was separately verified to clean a dirty tree (`reset --hard` + `clean -fd`).

## BUG-032 / BUG-033 / BUG-034 -- the apply copied files but could never adopt the history (v45 report)

The user applied v45 correctly and the apply **still** reported `HEAD 0b52098` (the v44 commit) and a
dirty tree. The files were right; three separate defects meant the history step could never work.

- **BUG-032 -- the bootstrap looked for the history in a place the bundle never puts it.**
  `Build-Bundle.ps1` ships `history.bundle` / `history.branch` at the **zip root**; `Apply-Bundle.ps1`
  (the root bootstrap) builds `$root` = the extracted *project folder* and then tested
  `$root\.git`. There is no such folder in any bundle, so every `-Clean` apply printed
  `bundle has no .git; history left untouched` and left the old `HEAD` in place. The v45 manifest even
  *proves* the files were fine (`history.bundle present`).
  **Fix:** the bootstrap now accepts `history.bundle` at the zip root, inside the project, or a whole
  `.git` folder (older bundles), and fetches from the bundle with `git fetch <file> refs/heads/*:...`.
  `Build-Bundle.ps1` now writes the transport files in **both** locations and fails the build if either
  is missing.
- **BUG-033 -- "history adopted" could be a lie.** `git symbolic-ref` + `reset --mixed` were run without
  checking that the branch actually exists in the bundle; a miss would leave `HEAD` dangling (which
  reads as `0 commits`). Now the script verifies `refs/heads/<branch>` exists and **fails loudly**.
- **BUG-034 -- no recovery path.** The script's own advice was `git reset --hard && git clean -fd`, which
  the user would have to type. There is now **`-Reinstall`**: does exactly that, no extraction, idempotent.

**Also fixed here:** `scripts/Build-Bundle.ps1` shipped `history.bundle` at the root only, and the
tree-check message in `Apply-Bundle.ps1` pointed at a symptom instead of the cause. Both now say what
actually happened.

**Prevention rule:** a bundle is only "correct" when a clean machine, given nothing but the zip, ends at
the same `HEAD` as the box that built it. `history.bundle present` in the manifest is not that proof --
only the post-apply `HEAD` check is.

## BUG-031 -- the art gate needed Pillow (found on the user's PC, v44 report)

- **Symptom:** the user ran the 11 gates after applying v44: 9 `[ok]`, then
  `[FAIL] screen preview failed to render`. Everything else green.
- **Cause:** `tools/comp/preview_screen.py` imported Pillow at module scope, and the gate ran it.
  The user's box has stdlib Python; Pillow was never in the setup checklist because every *art* tool
  that needs it (`twin_desk.py`, `pngcheck.py` fallback) is a human tool, not a gate.
- **Fix:** `preview_screen.py` now degrades gracefully (`HAVE_PIL`) and gained a **`--codepage`** mode
  that prints the glass as an ASCII grid + a content dump using nothing but stdlib. The gate runs that
  mode into `$env:TEMP` and asserts the **shape** of the glass (20 columns x 9 rows) plus card markers
  (`GRAD`). The pretty PNG stays a human tool.
- **Second bug found in the same edit:** a python `str.replace` on a CRLF anchor in
  `scripts/Test-ArtPipeline.ps1` silently did not match and aborted the previous attempt. The script is
  **UTF-8 BOM + CRLF + ASCII-only**; edit it by line number or on raw bytes, never on a guessed string.
- **Third bug found while fixing:** the new gate block used `$env:TEMP`, which is null under pwsh on
  Linux and threw `Cannot bind argument to parameter 'Path' because it is null`. Now falls back to
  `[System.IO.Path]::GetTempPath()` so the gate runs on any host.
- **Prevention rule (same as BUG-016):** every **gate** runs on the standard library only. Pillow is a
  nice-to-have for humans, never a dependency of a gate.

## The legibility pass: four layout bugs, three caught by tests (2026-11-26)

The user said the glass text was "too close to each other". The gap change was one line; the rest was
where the real bugs were:

1. `preview_screen.py` still drew columns with the old pitch while `MonitorScreen` had the new one --
   caught by adding `ScreenMetricsTests`, which parses the python constants and compares them to C#.
2. The letter page's rule line was 68 `-` against a 65-column budget -> `-----~`. The rule is now
   derived from `LetterLayout.Cols`, not typed.
3. `Cols = 66` was arithmetic I did in my head ("456/7"); the real number is `(456+2)/7 = 65`. The test
   asserted the truncated tail and made the mistake obvious.
4. Zero inset on the letter page clipped the title's first glyph and the body's first column against the
   paper edge. Fixed by a **6 px inset** (`LetterLayout.TextRect()`), and the preview now renders through
   the same numbers.

Also fixed in the atlas: `[` and `]` at 5x7 read as `C` / `J` next to a following glyph (three-wide
arms are the whole glyph). They are now two bare vertical strokes; the prompt is `> READ LETTER`.

## MonitorScreen: three API bugs caught by the first test run (2026-11-26)

Written tests-first-with-code; the first `dotnet run` failed 3 of 7, all real:
`rows` was off by one (88 px of glass holds **10** lines, not 9 -- the last line needs no trailing gap);
`LinesToRects` put line 1 at the BOTTOM of the glass because canvas space is y-UP while text runs DOWN
(it would have rendered the page upside down, and nothing would have thrown); `TrustBar` reflowed from
16 chars to 15 when the value hit 100 (now zero-padded to 3 digits).

## Monitor screen, part 2 (2026-11-26) -- glyph atlas + raster + view

- **Font:** `tools/art/make_font.py` generates `art/kit/fonts/monitor_font_5x7.png` + `.json` (56 glyphs,
  110x34, padding 2). Generated, gated, palette-only -- NOT a TMP asset, because TMP font assets cannot
  be built headlessly and cannot land on a 5x7 grid at 480x270.
- **Why the json carries the glyph rows:** the first version of the raster tests decoded the PNG by hand
  in C# and the Deflate stream failed on a real file. The metrics now include `rows` (the same ink as
  the PNG), so tests verify coverage and clipping from data and never need an image decoder. The PNG
  remains the thing Unity renders.
- **Raster/view split:** `MonitorScreenRaster` (pure, Color32[] in/out, tested) and `MonitorScreenView`
  (MonoBehaviour: owns the Texture2D, repaints only when day/trust/applicant change).
- **Colour path:** `Resources/palette.json` (generated from `make_art_kit.PALETTE`) so the runtime tint
  can never invent a colour outside the bible's palette.
- **Gate additions:** `make_font.py --check` and `preview_screen.py` now run in `Test-ArtPipeline.ps1`,
  so a broken atlas or a text-layout regression fails the gate and is visible in the bundle as
  `art/kit/reference/screen_preview.png`.

## BUG-042 -- the art gate blessed code Unity rejects, and the editor went to Safe Mode (player report, 2026-11-25)

**Symptom.** Opening the project asked *"Enter Safe Mode? The project you are opening contains
compilation errors"*, with three `CS1061: 'TextMesh' does not contain a definition for 'sortingOrder'`.

**Root cause, and it is the worst class we have.** `sortingOrder` lives on `Renderer` in Unity, not on
`TextMesh`. The merged interaction layer set it on the `TextMesh`. The local gate passed because
`sortingOrder` had been **added to the `TextMesh` stub** to silence the same error there. The stub was a
lie, so the gate was green and the editor was broken.

This is the identical failure mode as `TextureImporter.spritesheet` and `UnityEngine.EventSystems`
(docs/../tools/UnityStubs/ASSEMBLY-RULES.md). The rule is not "make the gate pass", it is **"be exactly as
strict as Unity"**.

**Fix.**
- `TextMesh` keeps only members it really has. `sortingOrder` / `sortingLayerName` moved to a `Renderer`
  base class, with `MeshRenderer` and `SpriteRenderer` deriving from it -- Unity's own hierarchy.
- The three call sites use `GetComponent<MeshRenderer>().sortingOrder`, which is what the engine requires.
- **New guard** in `scripts/Test-ArtPipeline.ps1`: it parses the `TextMesh` stub and fails by name if
  `sortingOrder` or `sortingLayerName` ever appears there again. Verified by re-adding the lie.

**Related CS0165 in the same merge:** `Vector2 point;` was used without a definite assignment in
`GameInputRouter`, so the Game assembly did not compile at all. Also `DayResult.SyntheticCaught` (the field
is `SyntheticsCaught`) and a missing `using HRZeroDay.Core.Data` in `StampAnimator`.

## BUG-043 -- every relog needed a manual menu ritual, and a closed Unity (player report, 2026-11-25)

**Symptom.** *"Do I have to do the HQ in every relog of Unity, it seems like lots of time is being used
plus the going in and out of unity to extract a file."*

**Three separate wastes, all fixed:**
1. The `HR//0D` menu is **not** required to play. `GameBoot` builds the desk at `AfterSceneLoad` when no
   `DeskBootstrap` exists, so pressing Play is the whole step. The menu is only for when art PNGs changed.
2. `scripts/Open-Game.ps1` opens the project on the detected Unity install -- no Hub clicking.
3. `Apply-Bundle.ps1` used a hard `Remove-Item` on `.git`, which is what demanded a closed editor. It now
   retries five times and only asks for a closed editor if all five fail.

**And a documentation bug that cost the player a round trip:** the previous `docs/BUNDLE-WORKFLOW.md` said
`.\scripts\Open-Game.ps1` right after the apply line -- but that script ships *inside* the bundle, so it
does not exist until the apply has run. It also never said the zip lives in `Downloads` while the repo is
elsewhere. The page is rewritten with the two commands in order and a symptom -> cause -> fix table.

## BUG-044 -- the bundle shipped without the art the game loads at runtime (player report, 2026-11-25)

**Symptom.** Fresh apply of v78, `Open-Game.ps1`, press Play:

```
[HR//0D] could not start the game: sprite not found at Resources/Art/Kit/backgrounds/office_L0.
Run: python tools/art/publish_to_unity.py
```

The art was in the repository the whole time.

**Root cause, three decisions compounding.**
1. `.gitignore` had `unity/Assets/Resources/Art/` with the note *"derived from art/kit/ every time,
   committing it makes every machine fight over the same files."*
2. The game loads sprites with `Resources.Load`, which **cannot see anything outside a `Resources`
   folder**, so `Assets/Resources/Art/Kit/...` is the file it actually reads.
3. Unity imports from the project folder and **never runs python**, so the runtime copy existed only if
   somebody had run `publish_to_unity.py` or `HR//0D > Publish Art To Resources` on that machine.

The art gate then *enforced* the mistake: it failed if `Resources/Art` was tracked in git. So the gate was
green while every bundle was missing 85 files the game needs.

**This is the same class as BUG-042** -- a local check blessing something the real environment rejects.

**Fix.**
- `unity/Assets/Resources/Art/` is **committed**. A file the game reads at runtime is a source file.
- `publish_to_unity.py` now writes **both** mirrors (authoring `Assets/Art/Kit` and runtime
  `Assets/Resources/Art/Kit`) and verifies both; `--verify` names which mirror is missing or stale.
- The gate rule is **inverted**: it used to require the folder to be untracked, it now requires every
  manifest sprite to be tracked under `Resources/Art` and byte-identical. Verified by hiding the folder --
  the gate fails by name.
- `docs/BUNDLE-WORKFLOW.md` no longer claims the menu is needed before Play. It was, until this fix.

**Lesson to keep:** before any instruction of the form "just press Play", ask *what does the runtime
actually read, and is that file in the thing I am shipping?*

## BUG-045 -- the CRT crashed because a texture import flag lived in a file that was not in the repo (player report, 2026-11-25)

**Symptom.** After BUG-044 was fixed the room loaded, then:

```
[HR//0D] could not start the game: Texture2D.GetPixels32: texture data is either not readable,
corrupted or does not exist. (Texture 'monitor_font_5x7')
```

**Root cause.** `MonitorScreenView` and `LetterView` read the font atlas pixel by pixel with
`GetPixels32()`. That requires the texture to be imported with **Read/Write Enabled**, which is a flag
that exists **only in the texture's `.meta` file**. No `.meta` file was committed, so Unity generated one
on import with its default -- Read/Write **disabled** -- and the first `GetPixels32()` threw.

`ArtKitImporter.ConfigureFontAtlas()` had known about this for a while, but it is an editor menu step, and
it configured `Assets/Resources/fonts/...` and `Assets/Art/Kit/fonts/...` -- not the new runtime mirror at
`Assets/Resources/Art/Kit/fonts/...`. So even running the menu was not guaranteed to fix it.

**Fix, in depth order.**
1. **The atlas `.meta` files are committed** with `isReadable: 1` and `filterMode: 0` (point). A fresh
   clone now imports correctly before anyone presses Play. `make_font.py` regenerates them, so they cannot
   drift from the atlas; the guid is derived from the path, so re-running never churns the repo.
2. **The atlas PNG is no longer required at all.** The font json already carried `rows` per glyph -- the
   same ink as the PNG -- and had done since the monitor screen was built, purely because the raster tests
   could not decode a PNG in C#. `FontAtlasGlyphSource` now reads those rows first and only falls back to
   the texture. `RowsFromMetrics()` is the bridge. If the atlas is readable it is used and wins, so art and
   data still cannot disagree.
3. `LetterView` had the identical bug and would have been the next crash -- same fallback applied.
4. **Gate:** `Test-ArtPipeline` now fails if either atlas `.meta` is missing or does not say
   `isReadable: 1`. Verified by flipping the flag to 0 -- it fails by file name.

**Lesson.** A build input that lives in an uncommitted file is not a build input. Unity is especially good
at hiding these: import settings, scene files and `.meta` guids all live in files that are easy to ignore
"because Unity makes them".

## BUG-046 -- animation frames were manufactured by an editor menu, so a clone had none (player report, 2026-11-25)

**Symptom.** Third boot failure in a row, each one a step further into the game:

```
[HR//0D] could not start the game: frame not found at
Resources/Art/Kit/applicants/frames/app_human_solid_a_192x216__human_solid_a_neutral
```

**Root cause.** `DeskSceneBuilder.LoadFrames` loads four child PNGs per applicant (neutral / breathe /
breathe_fidget / blink) through `Resources.Load<Sprite>`. Those files were cut by
`ArtKitImporter.ExtractFrames` -- an **editor menu** step -- because Unity 6 removed
`TextureImporter.spritesheet` and the replacement lives in a 2D package this assembly does not reference.
The code was fine. Its *address* was not: nothing in the repository produced the files.

**Fix.**
- `tools/art/extract_frames.py` cuts the 56 frames in python, into **both** mirrors, from the frame names
  and rects in `unity_sprites.json` -- so the manifest stays the single source of truth and the script and
  the editor importer cannot disagree. `--check` verifies every frame exists.

## BUG-047 -- every sprite in the runtime mirror had no `.meta`, so `Resources.Load<Sprite>` returns null

**Found while fixing BUG-046, before the player hit it.**

A PNG with no `.meta` is imported by Unity with the **default** settings, and the default `textureType` is
`Default`, not `Sprite`. `Resources.Load<Sprite>()` then returns **null with no error at all** -- every
piece of art in the game would silently fail to appear. This was the very next wall after the frames.

**Fix.** `tools/art/write_unity_metas.py` writes a `.meta` for every image in the runtime mirror: sprites
for the art, a readable plain texture for the glyph atlas. Guids derive from the repo path, so re-running
never churns the repository or breaks a reference Unity has already resolved. `--check` fails if any image
lacks one.

**Both are now driven by `publish_to_unity.py`** (write mode runs them, `--verify` checks them) and enforced
by `Test-ArtPipeline.ps1`, so they cannot be forgotten again.

## The pattern, stated once

BUG-044, BUG-045, BUG-046 and BUG-047 are **one bug with four faces**: a file the game reads at runtime was
produced by something that only runs on the developer's machine.

| Bug | The missing input | Why it was missing |
|---|---|---|
| 044 | `Assets/Resources/Art/**` | `.gitignore` called it "derived" |
| 045 | `*.png.meta` for the atlas | nobody thought import settings were source |
| 046 | `frames/<stem>__<frame>.png` | cut by an editor menu |
| 047 | `*.png.meta` for all art | same as 045 |

**The rule that closes it:** if the runtime reads a file, that file -- and the import settings that make it
readable -- belong in the commit. Before shipping, ask: *what does the build read that a fresh clone would
not have?* `publish_to_unity.py --verify` now answers that question in one command.

## BUG-048 -- the fix for BUG-042 crashed the game in the opposite direction (player report, 2026-11-25)

**Symptom.**

```
[HR//0D] could not start the game: There is no 'MeshRenderer' attached to the "Text" game object,
but a script is trying to access it.
```

**Root cause.** Fixing BUG-042 (`TextMesh.sortingOrder` does not exist) I replaced it with
`GetComponent<MeshRenderer>().sortingOrder` -- on **every** object, including one that is a `SpriteRenderer`.
The failing object is named "Text" and it is the letter page's `SpriteRenderer`. `SpriteRenderer` **is** a
`Renderer` and sets `sortingOrder` directly; asking it for a `MeshRenderer` throws.

The real hierarchy, which decides everything:

| Type | Is it a Renderer? | Sort order |
|---|---|---|
| `SpriteRenderer` | **yes** | `spriteRenderer.sortingOrder = n` |
| `Renderer` (any) | yes | `.sortingOrder = n` |
| `TextMesh` | **no** (Component) | `textMesh.GetComponent<MeshRenderer>().sortingOrder = n` |

**Fix.** `DeskRuntimeScene.SetTextMeshSorting(mesh, order)` -- one guarded helper used by every `TextMesh`
in the game; `SpriteRenderer`s set their order directly with a comment saying why.

**Gate.** A pattern check over all game scripts fails if
(a) any `SpriteRenderer` asks for a `MeshRenderer`, or (b) any `*.sortingOrder =` lands on a `TextMesh`.
Verified by re-injecting pattern (b) -- the gate fails by name.

## BUG-049 -- the merge (2026-11-25)

See below: the merged tree broke the gates in ways neither branch did. One `Renderer` hierarchy; a
missing `EditorApplication` stub; a save test that serialised `{}` because `System.Text.Json` ignores
public fields without `IncludeFields`; and `GetComponent<Renderer>()` reintroduced for a `TextMesh`.
The merge gates are now the same five as a release: compile, tests, scripts, art, fresh clone.

## The real fix: stop finding these one crash at a time

Six boot failures in one day (BUG-042, 044, 045, 046, 047, 048) all had the same shape: **my checks read
the working directory; the player runs the commit.** Anything the working directory had that the commit did
not -- a gitignored art folder, a `.meta` Unity generated earlier, frames an editor menu cut -- passed the
gate and failed on his machine.

`tools/verify_fresh_clone.py` closes the entire class:

1. `git archive HEAD` -> a temp folder, so the tree contains exactly what the commit contains.
2. Every verification runs **inside that folder**: both art mirrors, the frames, the import settings, the
   palette, the proportions, the font, the manifest.

If a clean checkout cannot verify itself, the script fails here instead of on the player's machine. This is
now the last step before any bundle is built, and it is the first thing to run when a bug report arrives
that "works here".

## BUG-049 -- the merge that "worked here" and broke on the peer's machine class

Found while reconciling `origin/main` (19 upstream commits) on 2026-11-25. Nothing crashed at Play;
these were found by running the gates on the **merged** tree, which is the only place they show up.

1. **Two `Renderer` hierarchies in the stub.** The peer branch and this one had each added
   `Renderer` / `SpriteRenderer` / `FindObjectsSortMode` / `FindObjectsByType`. Merged text compiled to
   four `CS0111` (member already defined) errors. Rule that already existed, restated: *one* hierarchy,
   modelled on Unity's real one, in `tools/UnityStubs/UnityStubs.cs`.
2. **`EditorApplication` was missing** from the stubs, so the peer's new Play-mode guard in
   `HRZeroDayMenu` made `CompileCheck` fail with `CS0103`. A stub that lacks a type the game genuinely
   uses is a broken gate, not a strict one.
3. **The peer's save tests proved nothing.** `tools/CoreTests/SaveResumeTests.cs` round-tripped `SaveData`
   through `System.Text.Json`, which **ignores public fields** unless `IncludeFields = true`. Every
   round-trip serialised to `{}`, and 3 of 5 tests failed with "seed changed: 0". `SaveData` is
   fields-only on purpose (`JsonUtility`'s rule), so the mirror, not the data, was wrong.
4. **The renderer mistake came back.** The peer's `DeskRuntimeScene` called
   `label.GetComponent<Renderer>().sortingOrder` for a `TextMesh`. `GetComponent<Renderer>` on a
   `TextMesh` is not guaranteed to return the `MeshRenderer` that carries the order. BUG-048's
   `SetTextMeshSorting` was re-applied over their newer file rather than the other way round.

**Lesson.** A merge has its own gate list: compile, tests, scripts, art, fresh clone -- on the merged
tree, before pushing. Two branches can each be green and the join be broken.

## BUG-055 -- the walk's controls were decoration, and the brackets were two bars (2026-11-27)

The player photographed the walk page showing `WALK . [.SPACE] [.CLOCK OUT` smeared across a band, and a
row of four neon caps with no readable marking on them. Three faults stacked:

1. **The font's square brackets were two vertical bars.** A previous pass changed `[` and `]` to `.#.#.` on
   all seven rows so an arm would not read as a `C` or a `J` at 5x7. The cure was worse: every `[SPACE]`
   on the walk rendered as `I SPACE I I`, which is machine noise and is exactly what the screenshot shows.
   They are real brackets again (`.###.` box with top and bottom hooks), and they are readable at 1x.
2. **The strip was art, not text.** Four neon caps whose marking was a single 5x7 glyph could never tell
   the player which key walks on. The strip is now painted from the same atlas as the copy above it:
   line 1 the page prompt (`[WALK 2/3] [SPACE] WALK ON`), line 2 the player's keys
   (`SPACE WALK [S] SHIFT [X] DESK`). Retiring the cap art freed exactly the 32 px it needs.
3. **`KeyBandTop` was being spent twice.** The prompt band was placed with a y-down constant as if it were
   y-up, and the strip's two lines were drawn from one 15 px texture, so the second line fell off the page.

**Class of bug:** *decoration standing in for instruction.* If the player has to guess a key, the art is
not telling them -- and no amount of polish on the art will fix it. The rule now: **every control the game
shows is spelled out in text the atlas can draw**, and `PageTransformTests` asserts it for the walk.

## BUG-056 -- `Copy-Item -Recurse` into an existing folder makes a double nest (2026-11-27)

`art\art`, `docs\docs`, `tools\tools` -- the phantom nesting this project has chased since BUG-021 was not a
bad bundle and not a bad merge. On Windows PowerShell 5.1,
`Copy-Item -Path <dir> -Destination <existing dir> -Recurse` copies the source directory *into* the
destination instead of merging its contents, so every apply created `<dir>\<dir>`, then the next apply's
sweep "removed" it and the next copy made it again. A tree of 474 "modified" files is the same fault seen
from the other end.

**Fix:** create the destination, then copy the source's **contents** (`-Path (Join-Path $src '*')`). The
sweep now asks git whether the nested path is tracked, so it can never delete a real directory, and it says
"nothing to sweep" when there was nothing to sweep.

## BUG-051 -- "clicking on something always opens it too big" (player report, 2026-11-27)

The read-out opened as a card five times the desk. Two separate mistakes, one cause:

1. `Repaint()` created the sprite at `blocksPerUnit` = 16 ppu -- which *already* returns a sprite whose
   world size is `pixels / 16` -- and then set `localScale = (w/ppu, h/ppu)`. A 176 px panel became
   `176/16 * 176/16 = 121` units wide on a 30-unit camera. **A ppu sprite needs no scale at all.**
2. The panel's anchor was read as a CENTRE by `CalloutCanvasRect()` (the router) but placed by a function
   that skipped the canvas-centre offset, so the drawn panel and the "tap inside to close" rect described
   different places. Same class as BUG-050: two copies of one piece of maths.

**Fix:** `PageTransform` owns the canvas-px -> world conversion (one function, three call sites), the panel
is anchored by its TOP-RIGHT corner in canvas px (left of the applicant's head, never over the face), and
it is sized to its longest line. `Test-ArtPipeline` now fails if a view divides a y-down page offset by the
ppu inline or scales a ppu sprite by its own pixel size; `PageTransformTests` pins the numbers.

**Class of bug:** *a coordinate space converted in two places, one of them wrong.* The guard is structural
because the bug is: the same conversion must not exist twice.

## BUG-052 -- the walk page described a band it did not paint (2026-11-27)

`SweepView` allocated its caption texture for 22 rows and then called `SetPixels32` with a buffer sized for
*that page's* row count. A short buffer is an exception Unity swallows into the log, and the texture keeps
whatever the last page left in it -- which is what put half a sentence of the previous floor over the
current one. The key prompt had the same shape: a sprite placed at `KeyBandTop/Ppu` = 14.5 world units,
i.e. 12 units above the page, past the right edge -- the streak across the top of the walk the player saw
twice.

**Fix:** the band is painted at exactly the texture's size (`BandH`), the prompt is placed with
`PageTransform.TopLeftToWorld`, and the prompt band was raised from 11 px (which clipped its own descenders
at the font's 6 px top offset) to 15 px. Three tests now assert the bands stack without overlapping and
that every trace fits.

## BUG-053 -- a bundle applied from inside the working copy leaves a tree that does not match HEAD

The player's console: `HEAD 2ef358c, working tree not clean (474 entries)`, with a dozen `M` PNGs. The
history was adopted correctly -- pushing worked -- but the file copy then wrote the bundle's tree over a
checkout of a *different* commit, because `-Clean`'s `reset --hard` ran before the files were copied and
`reset --hard` with no argument resets to the OLD head. Nothing was corrupt: the files were right, HEAD was
behind.

**Fix:** `-Clean` now resets the tree to the **bundle's commit** (`$bundleHead`) after copying, so "the
bundle's file set is the truth" is true by construction rather than by hope. The `still nested: art\art`
warnings were the same script asking the filesystem a question only git can answer -- it now asks git, and
only for a path the bundle actually tracks.

## BUG-054 -- the walk's caption band was sized from the font's glyph WIDTH

`SweepScript.RowStep` mirrored the font as `MonitorGlyph + 3` -- but `MonitorGlyph` is the glyph **width**
(5), not its **height** (7). So the caption band was sized at 8 px per row while `MonitorScreenRaster` laid
the rows out at 10: every caption's last lines were painted BELOW the band, i.e. straight onto the room art.
That is the "text streaked over the picture" the player photographed on the walk.

The mirror exists because Core may not reference the Game assembly (the dependency runs the other way), so
the metrics are duplicated on purpose and **nothing checked the duplicate**. `PageTransformTests` now asserts
`SweepScript.RowStep == MonitorScreen.GlyphH + MonitorScreen.LineGap`, and `MaxRows` came down 22 -> 20, which
is what actually fits between the band top and the prompt at the true 10 px pitch.

**Class of bug:** *a duplicated constant with no test tying it to the original.* Same family as BUG-050's
duplicated geometry; different flag, same lesson -- share it, or test that the copy still equals the source.

## BUG-050 -- "I can't click anything" (player report, 2026-11-26)

The game booted, the applicant bobbed and blinked, and the only thing that responded was the paper on
the monitor. Three faults, none of which throws:

1. **Every hotspot sat at the applicant's centre.** `BuildHotspots` converted an authored 192x216 rect
   into a child position and divided by the pixels-per-unit but **not** by the applicant layer's
   `scaleFactor` (0.96). All nine landed on the same point, 144.5 px from where they belong. The router
   then hit-tested "inside object origin +- collider/2" -- the same wrong point -- so the geometry agreed
   with itself and disagreed with the screen. *(The first version of this fix divided by the scale in
   the divisor and STILL failed by 3.84 px, because it also ignored that the applicant sprite is placed
   by its centre; the shared function now derives everything from the rect's canvas centre.)*
2. **The pointer map was camera-derived.** `orthographicSize x pixel aspect` equals the 480x270 canvas
   only in an exactly-16:9 window. Any other window letterboxes the desk and every hit shifts.
3. **The callout was a trap.** It opened at the top-right over part of the face, nothing closed it, and
   further taps went to the desk behind it. Now a tap inside it closes it, an empty-desk tap closes it,
   and it sorts at 60 so a mug cannot hide it.

**The reason no gate caught it:** nothing tested placement. `HotspotReachTests` now reproduces the
runtime placement **through the same function the runtime uses** and asserts, for all nine hotspots, that
a tap on the drawn body part resolves back to that artifact -- plus that the object/collider maths lands
on the drawn rect. A gate rule fails the build if inline `rect[...] * 0.5f` maths reappears in a builder.

**Class of bug:** *a rule that is duplicated instead of shared.* The test I first wrote mirrored the
runtime by hand; when it failed I could not tell which copy was wrong. Making both call one function is
what turned "9 of 9 unclickable" into a two-line fix.

## BUG-057 -- the walk page was placed by the wrong sprite, and its copy was laid out by the wrong raster (2026-11-27)

Player, after v96: *"I tried clicking everything in the walk page but nothing responds"* and *"I confirm a
blank flash. After a blank flash it goes to a room with 3 or 4 doors, one of them looks opened."* Both
screenshots matched `art/kit/sweep/sweep_corridor_480x270.png` exactly -- the corridor page, full-bleed,
with no caption band, no key strip, no fade and no HUD.

Three separate faults, one class: **the view painted through code that had been written for another
screen.**

1. **The page was never painted onto the layer.** `SweepView.Show()` set `_background.sprite` to the
   floor ART and then called `Repaint()`. `Repaint()` composed the correct page into `_pageTex` and
   uploaded it -- and never bound it. `Build()` had bound a page sprite at startup, and `Show()` replaced
   it with the art. So the player saw: (a) the bare floor art, (b) then the correct composed page once
   the caption was painted for that page -- which is exactly the "blank flash, then a room I cannot
   interact with" they described. The composed page is now bound in `Repaint()`, in the same statement
   that sets its position, and `Show()` no longer touches the sprite.
2. **The strip and the caption were laid out through the CRT's raster.** `MonitorScreenRaster.Render`
   places a line against the BOTTOM of a `GlassRect` and SKIPS empty strings. The walk's caption is
   `heading, "", body...` and its band height counts the empty row, so every page lost one 10 px of pitch
   and its last line landed on the band's border and the room art. The strip had the same treatment via
   `TextPanel.Paint`'s hard-coded row 6. Both now paint rows that **Core publishes**: `BandRows()` /
   `StripRows()` give each line its glyph-TOP in page pixels, and `RenderRows()` paints top-down with an
   explicit clip. The CRT and the letter keep `Render()` untouched.
3. **The walk was tinted as room art.** `RoomLighting` multiplies every `SpriteRenderer` by the daylight
   stop, and by midnight that is ~0.65 per channel. The walk page -- the one screen in the game that is
   *read* -- was dimmed while it was being read. `SweepView` and `HR_Hud` are now in `NeverTint`.

**Tests that would have caught all three** (added this round, `TextLayoutTests`): the caption test now
drives the real `Sweep.AfterShift -> SweepScript.Build -> SweepPageComposer` path for corruption 0..3 and
asserts where the ink actually lands inside the band (7 pages); the strip test paints through
`StripRows()` + `RenderRows()` and asserts both lines render in full inside `KeyBandBox()` and no ink
outside it. The old tests passed because they painted with the same wrong routine as the view.

**Class of bug:** *a preview that mirrors the view by hand instead of through the view's own functions.*
`tools/comp/preview_sweep.py` showed a perfect page the whole time; it agreed with Core and disagreed with
the game.

## BUG-058 -- the key strip was flipped twice, so the walk's only UI was upside down (2026-11-27)

Player, one screenshot after v97 shipped: *"Bottom 32 px is upside down."* Exactly that: the page's art
and caption were correct, and the two lines in the strip read `ZT3C ]X[ ... ZT3C ]X[` -- mirrored.

**The double flip.** The strip was painted into its own 480x32 `Texture2D`, lowered to texture order with
`FlipToTextureOrder`, uploaded -- and then read straight back out with `GetPixels32()` so it could be
composited into the page. `GetPixels32()` hands rows back **bottom-up**. The composer treats every buffer
it is given as **PNG order, top-down**. So the strip was flipped once on the way in and once on the way
out, and the two cancelled into a picture nobody had looked at.

**The fix is deletion.** There is no strip texture any more. `SweepPageComposer.ComposeStrip()` paints the
two rows that `SweepScript.StripRows()` publishes **straight into the page buffer**, in the same pass and
the same coordinate space as the art and the caption. One buffer, one orientation, one flip right before
`SetPixels32`.

**The test that fails today and would have failed then:** `CheckStripIsNotUpsideDown` composes a whole
page the way the view does, applies the **one** flip the view applies, and then reads the strip's two rows
back out of the texture **as picture rows** -- the prompt must be nearer the page top than the key hints,
with a clean gap between them. Re-instating the old double flip makes it fail with
`the walk strip drew 21 of 24 glyph boxes` (verified by temporarily restoring the defect).

**Class of bug:** *a value that crosses a boundary twice and is transformed at both ends.* The lesson
written into the code: for every buffer in this project, the orientation is stated once, next to its
producer, and nothing reads a texture back to composite it.

## BUG-059 -- a clean install reported a dirty tree, so the player could not build a bundle (2026-11-27)

`Where-Am-I` on the player's machine: *working tree DIRTY -- 264 file(s)*, straight after a clean
`Apply-Bundle`. 140 of them were untracked `unity/Assets/Art/**/*.meta` files and 7 were `scripts\*.ps1`
line-ending churn.

`unity/Assets/Art/Kit/**` is a byte-for-byte mirror of `art/kit/**` that nothing loads at runtime (the game
reads `Assets/Resources`). Unity writes a `.meta` beside every file in it the first time the project opens,
and none of those metas were tracked -- so the first `Play` in a fresh install dirtied the tree, and every
`Build-Bundle` after that refused.

Fixed in `.gitignore`: the mirror's metas are ignored by rule, not by luck. The metas that **matter**
(`Assets/Resources/**`: `isReadable`, point filter, PPU 16) stay tracked, and `Test-ArtPipeline.ps1` still
fails the build if one of them loses `isReadable: 1`. `Where-Am-I` also stops counting the two files that
are *supposed* to differ in a working copy (the root `Apply-Bundle.ps1` bootstrap copy, and `.gitignore`
itself) as dirty, while still counting everything else.

## BUG-060 -- `Where-Am-I` died on a copy with no upstream, halfway through its own report (2026-11-27)

Player's terminal, straight after a clean v98 install:

```
  fetching origin (10s) ...  ok   fetched
git.exe : fatal: no upstream configured for branch 'main'
    + CategoryInfo          : NotSpecified: (fatal: no upstr...r branch 'main':String) [], RemoteException
```

Nothing was wrong with the repo. `Where-Am-I.ps1` runs with `$ErrorActionPreference = 'Stop'`, and in
PowerShell a **native command's non-zero exit becomes a terminating error** under that setting. So the
perfectly normal question *"does this branch have an upstream?"* -- asked with
`git rev-parse --abbrev-ref --symbolic-full-name '@{u}'` -- got the answer *no*, thrown as an exception,
and the report stopped in the middle of section 1. Every section after it (last commits, bundles, gates,
the five commands) was never printed.

A copy installed from a bundle **always** starts without an upstream: `Apply-Bundle` rebuilds `.git` from
`history.bundle` and `Push.ps1` sets the upstream on the first push. So this failed on the most common
path there is.

**Fixed the way `Push.ps1` already did it:** git runs through `System.Diagnostics.Process`, never `&`. One
helper, `GitText`, returns stdout on success and `''` on any non-zero exit, and stashes the first stderr
line in `$script:GitWhy` for the one place that wants to show it (a failed fetch, which now reads
`could not fetch from origin -- offline, or no credential: unable to access ...` instead of a category
dump). Branch, head, dirty state, remote url, upstream, ahead/behind and the fetch all go through it.

**Proven against the real states** (a scratch repo, /tmp/noUp): no remote at all; remote but no upstream;
upstream pointing at a host that does not resolve. All three now print the whole report and end with the
five commands. Before, the third one printed nothing after `fetching origin`.

**Class of bug:** *a diagnostic tool that throws on the state it exists to diagnose.*

## BUG-060 (continued) -- four causes, and the one that mattered was the working directory (2026-11-27)

The first fix in this entry (route every probe through `Process`) was right in principle and still broken
in practice. The player's next paste:

```
== state
  branch    HEAD
  fetching origin (10s) ... : Method invocation failed because [System.Object[]] does not contain a
  method named 'Trim'.
```

Note `branch    HEAD` -- an empty branch name. That was the clue. Four separate faults, found in order:

1. **`$ErrorActionPreference = 'Stop'` turns a native command's non-zero exit into a terminating error.**
   Asking `git rev-parse '@{u}'` on a branch with no upstream is a *question*, not a failure. Fixed by
   never letting PowerShell see git run: `System.Diagnostics.Process`.
2. **Array splatting.** `GitText @('config','--get',$key)` binds the array to a *positional* parameter
   differently between Windows PowerShell 5.1 and 7. A single argument STRING, built by hand, cannot
   differ between hosts.
3. **`Object[]` reaching `.Trim()`.** `& git ...` yields an array; `''.Trim()` on an array is the exact
   exception in the paste. Every value now passes through `Str()`, which selects the first element, casts
   to string, and trims -- or returns `''`.
4. **THE ONE THAT ACTUALLY BROKE IT: `ProcessStartInfo` does not inherit PowerShell's location.** It
   inherits the .NET process's current directory. `Push-Location $RepoRoot` moved *the report* and left
   *git* in whatever folder the shell started in -- so on the player's machine, run from anywhere other
   than the repo, every probe answered about the wrong directory (empty branch, empty head, or the last
   repo the shell had been in). `$psi.WorkingDirectory` is now set explicitly, from `Get-Location` right
   after `Push-Location`.

**And the reason I did not catch 1-4 sooner:** I tested the script by eye, in a sandbox whose tree was
already the repo. So the round ends with a test instead of a promise:

`scripts\Test-WhereAmI.ps1` builds seven real repository states in a scratch folder outside the repo --
no remote / remote with no upstream (the bundle-install state) / in sync / ahead / behind / dirty / not a
git repository -- runs the real script in each, and requires it to (a) exit 0, (b) reach its LAST section,
and (c) say the one thing that state should say. `Test-Scripts.ps1` now runs it as part of the gate.

```
==> running Test-WhereAmI.ps1 (seven repository states)
  [ok]   no remote -- finished, said 'no origin remote'
  [ok]   remote, no upstream -- finished, said 'no upstream branch'
  [ok]   upstream, in sync -- finished, said 'ahead 0'
  [ok]   upstream, ahead -- finished, said 'ahead 1'
  [ok]   upstream, behind -- finished, said 'behind 1'
  [ok]   remote, no upstream, dirty -- finished, said 'working tree DIRTY'
  [ok]   not a git repository -- finished, said 'could not read the log'
PASS  Where-Am-I survives every repository state
```

The test also caught two bugs in *itself* while being written (a bare repo shared between cases, so case 4
pushed a diverging history and left no upstream) -- which is the argument for it existing.

**Class of bug:** *a diagnostic tool tested only in the state its author happens to be in.*

## BUG-061 -- the walk could name somebody the player had not met yet (2026-11-27)

Found while wiring the arc, not reported by anyone: `DeskBootstrap.Continue()` closes the day **first**
(`CloseDay()` -> `Shift.EndDay()`), and `EndDay()` advances the shift. The line right after it built the
walk from `Session.Shift.Today` -- which by then is **the next day's roster**.

So the receipt at the end of day 2 could say *"the badge you filed is a different face (Someone You Have
Not Interviewed)"*. This scene has one job -- it may only report damage the player actually caused -- and
that is precisely what it was breaking.

Fixed with `Sweep.ForClosedDay(corruption, closedDayRoster, hiresToday)`: the bootstrap captures the roster
**before** `CloseDay()` runs, and passes the day's own hire count (`DayResult.SyntheticsHired`) rather than
the run total. Severity still rises with the run's corruption, because the office gets worse as the run
does -- but a day's page count comes from what happened on that day.

`SweepTests` gains `CheckClosedDaySweepNeverNamesTomorrowsPeople`: two rosters, one hire, asserts the page
names today's synthetic and never tomorrow's.

**Class of bug:** *reading a shared mutable object after the thing that advances it.*

# PARKED FOR REPLENISH

Added 2026-11-27 with `docs/82-replenish-phase.md`. A parked item is **not** forgotten and **not** fixed
today: it is scheduled into the replenish phase with a capture. Format: id, what is wrong, owning file,
acceptance test, capture path.

| # | What is wrong | Owning file | Done when | Capture |
|---|---|---|---|---|
| D-1 | **FIXED in v90** (kept here until the player confirms on screen). The after-hours key band (`[WALK n/N] [SPACE] ...`) renders streaked across the top of the page instead of on its band. Content is correct; the C# sprite placement is not. | `unity/Assets/Scripts/Game/Interaction/SweepView.cs` | The band sits on `KeyBandTop` at 1:1, legible, in Play mode | player screenshot, v87 session 3 |
| D-2 | **FIXED in v90.** `Apply-Bundle` prints `still nested: art\art`, `content\content`, ... on a clean tree. Cosmetic: the nesting check reports the *target* of a correct move. | `scripts/Apply-Bundle.ps1` | A clean apply prints no `still nested` line | console paste, 2026-11-26 |
| D-3 | **PARTLY FIXED in v90** (one HUD block, sized from its own proportions). Text scale differs between the desk HUD, the letter and the sweep page; the HUD has been reduced twice by eye. | `GameHud.cs`, `LetterView.cs`, `SweepView.cs` | One documented scale (sizes + steps) used by all three | screenshots v87 |
| D-4 | Cast still reads in three tone families even with four tones wired; faces are crude at 3x. | `tools/art/make_applicants.py` | Full cast sheet shows a continuous spread and a readable 3x face | `/tmp/cast_final.png` (regenerate) |
| D-5 | **STILL OPEN -- now with a lead.** The save `IOException at hr0d_save.json` still appears in the Console on quit after the quit-skip. | `unity/Assets/Scripts/Game/Desk/*Save*` | Quitting from Play mode prints no IOException | console paste, v87 |

## BUG-063 -- v102: the intro had no owner on the client side, and no way to be wrong safely

**Found:** 2026-11-27, while wiring the intro slot.
**Owning files:** `unity/Assets/Scripts/Core/Rules/IntroScriptRules.cs`, `Game/Interaction/IntroView.cs`,
`IntroLoader.cs`, `DeskBootstrap.cs`, `GameInputRouter.cs`, `GameHud.cs`.

The words of the intro are BE2's (user decision: `content/intro/`, five beats, skippable). Until v102 the
client side had no contract at all: no file format, nowhere to load it from, no rule about what it may
contain, and -- the part that matters -- **no defined behaviour when the file is absent or broken**. The
default behaviour of a `Resources.Load` that returns null is a `NullReferenceException` in Play, which is
the worst possible outcome for a story file that is *supposed* to be optional.

Three decisions, all of them about failing in the right direction:

1. **Missing is normal, not an error.** `IntroLoader.Load()` returns a script with no beats and a `Problem`
   string in every failure case (no file, bad JSON, no beats, nothing paintable). `DeskBootstrap.TryStartIntro`
   is wrapped so even an unexpected exception logs one line and starts the desk. The player never sees a
   stack trace on the way into the game.
2. **A bad beat is dropped, not truncated.** A beat over 90 characters, or containing a character the 5x7
   atlas has no glyph for, is removed whole with a reason. Truncating would ship half a sentence as if it
   were the writing.
3. **The intro owns the keyboard.** While the card is up, `GameInputRouter` swallows every key: SPACE/ENTER
   steps, X/ESC leaves, A/S/R/1-4 do nothing. Before this, pressing A during the intro would have stamped
   the first applicant *behind* the card.

`content/intro/intro_01.json` ships as a **placeholder** so the slot is proven end to end; BE2 replaces the
words, keeps the shape. The art gate now fails if the script cannot be shown as written, or if the Unity
copy drifts from `content/`.

**Class of bug:** *an optional asset with undefined behaviour when it is absent.*

## BUG-064 -- v103: the installer ran last round's copy of itself, so every installer fix cost two applies

**Found:** 2026-11-27, from the player's v102 apply log.
**Owning files:** `scripts/Apply-Bundle.ps1` (+ the byte-identical root copy), `scripts/Test-Scripts.ps1`.

The v102 log said this, in this order:

```
[ok] bootstrap refreshed (the next apply uses this version)
[warn] working tree not clean (105 entries) -- files do NOT match HEAD
```

Read together, that is the whole bug: **the apply that should have proved the Unity-file sweep was running
the pre-sweep script.** The launcher in `Downloads` is deliberately never overwritten by a bundle, so the
copy that executes is always the previous round's; the refresh happens at the end, for next time. A fix
therefore takes two applies to reach the machine -- and the first apply prints exactly the warning the fix
was written to remove, which reads as "the fix failed".

Reproduced exactly (v101 launcher + v102 zip on a tree with Unity leftovers) before changing anything:
first apply -> `bootstrap refreshed` + clean, second apply -> `swept 4 stray file(s)` + clean. So the sweep
worked; it just was not running.

Three changes:

1. **The installer updates itself first.** It reads `HR-ZeroDay/Apply-Bundle.ps1` out of the incoming zip,
   and if that differs from the file being executed it replaces itself and re-runs as a child with the same
   arguments, before doing any work. Proven: a deliberately stale launcher now applies v102 in **one** pass
   and ends `working tree clean -- files match HEAD exactly`.
2. **The re-run splats a hashtable.** The first attempt built an argument *array*; PowerShell then passed
   `-WorkingCopy` and its value as two positional strings, the child's binder rejected the value
   (`A positional parameter cannot be found...`), and the fallback silently applied with the old script --
   the bug fixing itself into invisibility. The gate now asserts `$childArgs = @{`.
3. **Failure is a warning.** A read-only or locked `Downloads` folder must never be the reason an install
   dies, so the catch block says so and applies with the version on disk.

The command book's block also changed: step 1 now extracts this round's `Apply-Bundle.ps1` out of the zip
before calling it, so the very first apply with an old launcher is fixed from the outside as well.

**Class of bug:** *a tool that is delivered by the thing it installs, so it always runs one version behind
itself.*

## BUG-065 -- v105: the CRT whine was aliased into a mosquito tone, and two cues were inaudible

**Found:** 2026-11-27, by looking at the audio sheet instead of trusting the code.
**Owning files:** `tools/audio/make_audio.py`, `unity/Assets/Scripts/Core/Rules/AudioRules.cs`.

Two findings, both caught before the player heard anything, which is the only reason they are cheap:

1. **The flyback whine could not exist.** `crt.wav` generated 15,625 Hz -- the real horizontal flyback of a
   CRT -- at a 24 kHz sample rate. That frequency is above Nyquist, so it *aliased* to ~8,375 Hz: the file
   contained a mosquito tone, not a whine, and any analyser would have shown it. The game now generates the
   strong sub-harmonic cheap sets audibly buzz at (3,906 Hz plus 7,812 Hz), which survives mono phone
   speakers too. Replaced, and the reason is written into the generator so nobody "fixes" it back.
2. **The mix had no floor, so nothing stopped a cue being inaudible.** Turning the rules into tests found
   three cues sitting inside the room bed's own level: the drawer 5.4 dB over it, the page 5.9, the key
   3.7. The fix was the sound, not the rule -- drawer and page raised to ~6.9 dB over the bed, key to 5.2 --
   plus one real distinction that the rules now encode: **event cues** (stamp, phone, drawer) must clear
   **6 dB**, **texture cues** (footsteps, key clicks) clear **4 dB**, because a footstep as loud as a stamp
   is a broken game.

**A test bug found by the same tests:** `AudioRules.TooSoon` took an `Sfx` and the test asserted that a
page turn 0 ms after a stamp was *not* suppressed -- which failed, correctly, because the function ignores
its argument. The de-duplication key is now the *sample identity* (`SampleKey` = name + pitch), so Deny and
Key (one clip, two pitches) suppress each other, and unrelated cues never do.

**Class of bug:** *a number with no test is a rumour* -- and a rule whose inputs it ignores is not a rule.

## BUG-065 -- v110: three findings from the first play of the front door

**Reported:** 2026-11-28, by the player, after installing v110.

**a. A volume could only go up.** `MenuView` wired one key per volume row, and that key was "increase";
`StepVolume` accepted a delta but nothing in the router could produce a negative one. Turning a sound down
was permanent.
**Fix:** LEFT/RIGHT and A/D call `MenuStep(+/-1)`; SPACE on a volume row is "up". `CheckEveryRowCanBeReachedAndEveryVolumeCanGoBothWays`
walks from full to silence and back.

**b. The consent checkbox was not the consent row.** The `[ ] SHARE ANONYMOUS DATA` line was painted as
decoration under the notice; the real toggle was a second row called CHOOSE, so SPACE on the checkbox did
nothing.
**Fix:** row 0 IS the decision (`[ ] SHARE DATA` / `[X] SHARE DATA`) and toggles on one key. `CheckTheConsentRowIsTheDecision`.

**c. The card's last line sat on the border.** Ten notice lines at 48 characters plus five rows under them
outgrew a 202-pixel card.
**Fix:** notice re-wrapped at 46 characters; `preview_menu.py --check` gains a geometry assertion so a card
that cannot hold its own text fails a gate instead of a play session.

**Not a bug:** ESC skipping the intro. The intro is once per profile; see ADR-016a(3).

## BUG-068 -- v115: the room's light replaced surfaces instead of lifting them (2026-11-28)

**Reported:** by me, viewing the first composite render of the v115 room before it reached the player.

**a. The light was paint, not light.** `MenuView.Light()` walked the three sources and, for each pixel,
picked the brightest palette band among them and `break`-ed out of the loop. A 250x210 source therefore
stamped one flat cyan disc across the CRT, the desk and half the floor, and the other two sources never
contributed at all. The frame read as three teal circles lying on top of the art.
**Fix:** lighting is a **value ramp** (`MenuLayout.Ramp`). A light adds at most one step to the surface's
own position on the ramp; it never substitutes a colour, and all three sources accumulate before the step is
taken. `MenuLayout.MaxLift == 1` is asserted by a test.

**b. Cyan everywhere.** With the substitution gone, the first ramp pass lifted every lit surface into
`signaldim`, and the room turned turquoise. A lit wall is a *brighter* wall.
**Fix:** the ramp tops out at `line`, a cool grey-blue. Actual cyan is rationed to three places: the 14 px
beside the glass, the two halo rings around the case, and the fade (`FadeReach`, 84 px from the case) which
only lands on `void`/`panel`/`panel2`.

**c. The menu was being lit.** The glass is the brightest thing in the frame, and the light pass was
painting over it -- the title came out speckled and the fade crossed the text. A screen is a light *source*;
nothing lights it.
**Fix:** `Light()`, `Vignette()` and the composite twin all skip the monitor's rect. `GlassMaterial()`
paints the tube (phosphor black, scanline every third row, one emissive line inside the bezel) before the
light pass runs.

**d. The room had no spatial sense.** The monitor hovered 20 px above the desk, and the table of screens and
the server cabinet floated in mid-air; the window was tucked behind the monitor stack.
**Fix:** `CrtY + CrtH == DeskSurfaceY`, `StackY + StackH == FloorY`, `ServerY + ServerH == FloorY`,
`WindowX` clear of the monitor. `CheckTheRoomHasEveryPieceFromTheBrief` asserts all of it, and
`make_menu_composite.py --check` gained a geometry gate that fails on any overlap or off-frame sprite --
that gate is what caught the window behind the monitor.

**e. The twin renderer drifted from the C#.** Two string patches had silently missed their anchors, so
`make_menu_composite.py` was still composing at v114 coordinates and drawing a 6-ring bright halo while the
C# drew a 2-ring dark one. Every render I approved was not the frame Unity would build.
**Fix:** the composite's constants now sit under a comment that says they must equal `MenuLayout.cs`, and the
geometry gate fails when they do not. Patching by string is banned for these two files (see
`docs/14-art-to-unity-pipeline.md`).

## BUG-069 -- v116: text "offscreen" on the tube, and a dust pass that painted a mesh (2026-11-28)

**Reported:** by the player after v115: *"the text is offscreen"*, plus three art directions (older monitor,
dusty vignette with grain, wider window).

**a. Type was measured against the flat glass rect, not the tube.** A CRT's tube is a rounded box -- its
corners are cut and the picture is smaller than the tube -- so a line that fitted the rect could sit on the
curve. The player reads that as offscreen text.
**Fix:** `TubeInset` (7 px) and `TextX/TextY/TextW/TextH`; `Centre()` centres on the tube, `InGlass()` clips
to it, and the composite fails the build if any line is wider than it. The pill block is anchored to the
footer so it cannot drift into it.

**b. The dust was a screen-door mesh.** `(x * 73856093 ^ y * 19349663) & 15` is periodic in x and y at 16 px,
so the grain formed a regular grid over the whole room -- the exact failure mode the grain research warns
about. The first attempt also keyed density to a radius from the centre, which drew a *ring* of dust around a
clean middle.
**Fix:** a Wang mix (`MenuLayout.DustHash`), clumped 2x2 blocks, density as a fraction of blocks (0.4% middle
/ 3% corners), dark surfaces only, deterministic.

**c. The vignette was a dome.** A half-checker band between r 0.92 and 1.18 across 480x270 rendered as a grey
arc over the frame, not a vignette.
**Fix:** corners fall one step past r 1.18 with a sparse Bayer seam between 1.06 and 1.18. No half-checker.

**d. The tube's emissive edge was a neon frame.** `signaldim` on all four sides of the picture area.
**Fix:** dark teal (`glow_teal`) on the top and left only.

**e. The cyan fade was a dome over the wall.** An equal reach on every side.
**Fix:** directional -- 58 px sideways, 74 px down onto the desk (`FadeReach`, `FadeDrop`).

**f. A prop was entirely behind the monitor.** The coffee cup sat at x=74 and the case now ends at x=258.
**Fix:** everything on the desk moved right (coffee 274, keyboard 292, mouse 390, forms 412). A prop that is
completely hidden is a prop that does not exist, and the composite's geometry gate only checks the back wall
-- this was caught by looking at the render.

## BUG-070 -- v116 install: the apply left six scripts "modified", so the tree looked dirty (2026-11-28)

**Reported:** by the player, in the output of the v116 apply: `working tree not clean (6 entries)` listing
`scripts/Adopt-UnityProject.ps1`, `Build-Bundle.ps1`, `Connect-Remote.ps1`, `Fix-Repo.ps1`,
`Setup-DevEnvironment.ps1`, `Update-FromBundle.ps1`.

**Cause.** Not the scripts' content. `.gitattributes` says `* text=auto eol=lf`, so git stores LF and compares
against LF -- but those six tracked files had **CRLF in the working tree**, and `Apply-Bundle` writes the zip's
bytes straight to disk with `Copy-Item`, which never runs git's line-ending filter. On the receiving machine
`git status` therefore reported six files as modified on a copy that was byte-for-byte the commit the bundle
named. Every downstream tool believed it: `Where-Am-I` said "copy them or stash them", `Build-Bundle` refused
to run, and the next bundle would have been packed from a tree that only *looked* dirty.

**Fix, in three places so it cannot come back:**
1. **The six files are repaired** (`CRLF -> LF`), so this round's bundle is clean by construction.
2. **`Build-Bundle.ps1` now owns the invariant**: before packing it normalises every tracked text file to LF
   and reports how many it converted. The packer no longer trusts the host's working tree.
3. **`Apply-Bundle.ps1` normalises on the way in**: after copying, it asks git which files differ, rewrites
   those that differ *only* in line endings, and **leaves a genuine edit alone** -- reporting it instead of
   silently reverting. Binary extensions are skipped on purpose: a PNG that differs is a real change.

**What the player must do:** nothing beyond installing v117. The repair commit is inside the bundle's history,
so the apply lands a clean tree. If `Where-Am-I` still reports a dirty tree after v117, the files listed are
then genuine local edits, and the apply now says so in those words.

## BUG-071 -- the game kept playing behind the front door (2026-11-28)

**Reported:** "the game is playing while the menu is displaying".

**Cause.** `DeskBootstrap.Update()` called `Session.Tick(Time.unscaledDeltaTime)` on every frame, whether
or not the menu or the intro card was on screen. The shift clock, the observation timer and the applicant's
patience all advanced behind the door, so a player who read the settings screen for a minute lost a minute of
their shift before pressing START.

**Fix.** `Update()` returns early while `ShowingMenu || ShowingIntro`. The applicant actors are disabled on
open and re-enabled on close, so nothing behind the door animates either. Pinned by
`MenuTests.CheckTheMenuStopsTheClock()`, which reads `DeskBootstrap.cs` and asserts both guards are present
between the `Update()` header and the first `Session.Tick(` -- the bug cannot come back without failing the
suite.

## BUG-072 -- the front door painted no text at all (2026-11-28)

**Reported:** "there is no text in the menu items".

**Cause.** `MenuView.Paint()` ended with `FlipToTextureOrder(buf, W, H)` and then called
`MonitorScreenRaster.RenderRows(buf, W, H, rows, ...)`. `RenderRows` converts canvas y-up coordinates into a
top-down buffer -- i.e. it inverts y again, relative to a buffer that had already been flipped. Every glyph
landed above the clip box and was discarded. The rows, the title and the footer were all being drawn off the
top of the glass.

**Fix.** The view now paints its own text into the buffer and the flip is the LAST operation before
`SetPixels32`. The ordering rule is stated at the top of `Paint()`: *room -> live screens -> dust -> text ->
flip -> upload*, and nothing may call a raster helper after the flip.

## BUG-074 -- palette.json had no writer, so the HUD could be tinted with a stale palette (2026-11-28)

**Found while fixing BUG-072.** `MonitorScreenView.Palette` loads `Resources/palette.json` for every colour
the game paints, and the file was committed once and never regenerated. Adding the v118 material ramps
without fixing that would have left the front door reading keys that did not exist (falling back to white)
while the rest of the game read a palette from three rounds ago.

**Fix.** `tools/art/menu_palette.py --write-json` writes the file by MERGING: the front door's `material_step`
keys are added, and every legacy key (`void`, `panel`, `text`, `signal`, `danger`, `paper`, `ink`, ...) that the
HUD, the letter and the sweep read is preserved. A writer that replaced the file would blank the HUD and fail
the art gate simultaneously. `Test-ArtPipeline.ps1` now runs the writer before the palette gate, so a stale
`palette.json` fails the build instead of quietly tinting the game wrong.

## BUG-075 -- v118 shipped without compiling, and the stale slices were a pipeline hole (2026-11-29)

**Reported:** `MenuView.cs(311,35): error CS0266: Cannot implicitly convert type 'double' to 'float'`, plus
`monitor_stack_0 not generated because the rect lies (partially) outside of texture` (and `window_0`).

**Cause, part one.** `(hash & 0xFFFF) / 65535.0 * StackCycle` is a `double`; the field is a `float`. One cast.
It survived a whole round because **there was no C# compiler in the build box**: the art gates and the Python
twin renderer cannot see a type error. A build error outranks every art concern, and a round that changes C#
without a `dotnet build` is not verified.

**Cause, part two.** The runtime mirror (`Assets/Resources/Art/Kit`) had correct metas; the SOURCE folder
(`Assets/Art/Kit`) had none committed at all. The player's editor had imported those PNGs once, written its own
metas with slices, and kept them when v118 resized `monitor_stack.png` 112x96 -> 76x66 and `window.png`
104x132 -> 88x160. Unity then tried to build the old rects on the new texture. Nothing in this repository ships
a sliced menu sprite, so **a meta that declares slices is stale by definition**.

**Fix.**
- `dotnet` 8.0.428 installed at `/home/user/.dotnet`; `CompileCheck` is now part of the five gates and the zip
  does not build unless it prints `Build succeeded.`
- `write_unity_metas.py` writes a meta for every published PNG **in the source folder too**, and REPAIRS any
  meta that declares slices / is not Single / is not a Sprite / is not readable, keeping the guid.
  `--check` fails on both faults. 154 source metas written this round.
- The CoreTests suite was run for the first time and found four more real defects (BUG-076, BUG-077).

## BUG-076 -- two rule tests could never pass, and nobody knew (2026-11-29)

**Found by:** `dotnet run --project tools/CoreTests`, first execution in the project's history.

- `"the lamp runs into the server"` compared the lamp's FULL sprite width to the server, ignoring that the
  shade deliberately overhangs the wall behind it. It now measures the **pole** (the thing that carries the
  light) and leaves the overhang alone.
- `"the desk does not meet the wall at the floor line"` compared the desk's **far edge** to `FloorY` (196).
  A desk in front of a wall has its *front panel* on the floor, so the assertion was wrong, not the art. It now
  asserts the desk **spans** the floor line.
- `"the warm practical and the cold key are not on opposite sides of the eye line"` asserted `lamp.X > 480` --
  a light that is only "on the right" if it is off the canvas. It compares to the frame's axis now.

**Lesson.** Three assertions that were never true, in a suite that had never run. They are worth keeping
because each one encodes a real composition rule; they had to be *corrected*, not deleted.

## BUG-077 -- the headless JsonUtility returned default, so every JSON test was blind (2026-11-29)

**Found while** writing the v119 glow-ramp test, which failed with *"the glow ramp names a colour the palette
does not have: teal_2"* against a `palette.json` that plainly contained `teal_2`.

**Cause.** `tools/UnityStubs/UnityStubs.cs` had `JsonUtility.FromJson<T>(string) => default(T)`, and
`Resources.Load<T>` always returned `null`. Every headless test that read shipped content was therefore
asserting against an empty dictionary and passing.

**Fix.** The stub parses real JSON (objects, arrays, primitives into public fields and `List<T>`), and
`Resources.Load<TextAsset>` reads the actual `unity/Assets/Resources` folder. With that in place the glow test
immediately found a genuinely stale `palette.json` (71 colours, missing both v119 lit steps) -- see BUG-074's
lesson, which it turns out was applied to the writer but not to the published file.

## BUG-078 -- the glow drew an outline around every emitter, and the floor was furniture (2026-11-30)

**Reported (v119.0 not exported):** *"the glows look wrong"*, *"I want the last edit on window look, right now
it looks weird"*, *"define the ground more"*, *"the computers at the back is overlapping with the main monitor"*.

**Cause 1 -- the rim.** The glow pass's cold ramp had an emissive top band and a solid `cyan_2` at distance 0,
which is a one-pixel OUTLINE around every emitter. The player read it as the window looking wrong; the window
sprite was in fact byte-identical to v118 (verified by hash before any repaint). A bloom has a soft edge; an
outline has a hard one.

**Cause 2 -- the tint.** Where a glow pixel landed on a surface with no next step up its own ramp, the
runtime fell back to a "dithered tint" that painted the glow's own colour. The wall around the window is
already at the top of its ramp, so it got cyan speckles.

**Fix.** No emissive step in the cold ramp at all (near band 3-in-4 dither, far band 1-in-5); a glow pixel that
finds no headroom now adds **nothing**; and the only emissive pixels in the layer are a new `_highlights()`
pass of <20 one- and two-pixel speculars, each on the inside of a silhouette. Gate: `make_menu_room.py
--check` counts the emissive pixels and fails if any of them touches the window's silhouette edge. It caught
three of my own attempts at the sill glint -- the check is the reason the fix is real.

**Cause 3 -- no floor.** `desk.png`'s front panel was a flat `wood_0` band from the wall to the bottom of the
frame. The bottom 57 px of the picture was furniture and the floor did not exist, which is exactly what
"define the ground more" means. The panel is now a tiled floor in perspective (grout, lit bevels, a checker
that lightens toward the viewer, a shadow socket under the desk, and the three lights' pools).

**Cause 4 -- the overlap.** The cluster began at canvas x=331 and the monitor's case ends at 364, so its hard
edge sliced two screens in half. Fixed structurally: 2 across x 3 high at x=366, which also made every screen
31-35 px wide instead of 27. `MenuTests` now asserts `StackX >= CrtX + CrtW`, so the rule cannot be broken by a
later drawing change.

**The palette lesson, again.** Both the floor and the glow were blocked by the same thing: **no headroom**.
The floor's whole ramp spanned value 0.022-0.100 and the wall was already topped out, so nothing could be
lit. `floor_4` (0.145) and `wall_3` (0.29) exist so that light has somewhere to land. A ramp with no lit step
cannot show light, only tint.

## BUG-079 -- the table stood on the wall, not on the floor (2026-11-30)

**Reported:** "Table at the back looks like it's floating. Define the ground and the wall behind more,
separate it with lines."

**Cause.** v119.1 gave the table feet and a shadow, and it still floated -- because the feet ended at canvas
y=149 and the wall's floor line is at y=150, with the desk (drawn after) covering the floor below. The only
thing under the feet was 1 px of floor and then wall again. **A shadow on a wall is a table standing on a
wall**, and no amount of shading fixes that; the table has to reach a surface.

**Fix.** The sprite carries its own ground: a floor band with the same lit bevel the desk's floor uses, a wide
dithered ground pool across the table's whole footprint, and the feet redrawn on top of that pool with a lit
top edge in `wood` so they read as a different material from the floor they stand on.

**Also this round:** the back wall gained a panel grid (96 px vertical joints with a lit bevel, a dado rail at
y=108, both fading with distance) -- "define the wall and separate it with lines", done as architecture.

## BUG-080 -- the stub invented an operator Unity does not have, so the gate said "green" (2026-11-30)

**Reported by the player's editor:**
`MenuView.cs(731,25): error CS0019: Operator '==' cannot be applied to operands of type 'Color32' and 'Color32'`
and `MenuView.cs(501,22): warning CS0414: The field 'MenuView._hoverDirty' is assigned but its value is never used`.

**Cause.** In v119 this gate failed with CS0019 on the same kind of comparison, and the fix was to *add*
`operator ==` to the stub's `Color32`. Unity's `Color32` has **no `==` operator** (it implements IEquatable and
`Equals`; the operator request has been open since 2017 and was never added). So the stub was made *more
permissive than the engine*: `if (glass == on)` compiled here and broke the player's editor. That is the worst
direction for a gate to be wrong in. The unused `_hoverDirty` was a warning the editor shows and this project
suppressed with `NoWarn CS0414`.

**Fix.**
* the stub's `==`/`!=` are **removed**, and `Color32Util.Same(a, b)` is the honest stand-in;
* the one comparison in `MenuView` is now a channel test with a comment saying why;
* `CS0414` is **removed from `NoWarn`** -- a warning the editor shows must be a warning here;
* `_hoverDirty` is gone (it never had a reader);
* a new rule test, `CheckTheStubsDoNotInventEngineApi`, reads the stub source and the csproj and fails if
  `Color32` regains an operator, if the `Same` stand-in disappears, if a Unity *class* is stubbed as a
  struct, or if CS0414 is silenced again.

**The general rule, now written down:** a stub may be INCOMPLETE (that fails the build here and is caught),
but it may never be MORE PERMISSIVE than the engine (that passes here and fails for the player).

## BUG-081 -- a non-Clean apply left the previous version's deleted files behind (2026-11-30)

**Reported:** after installing over v118, the apply ended `[warn] working tree not clean (7 entries)`, listing
seven superseded reference stills (`menu_2x.png`, `menu_composite_*`, `menu_v115_*`, `menu_v118_*`).

**Cause.** The history adopt is a `reset --mixed`: it moves HEAD and leaves the working tree and index alone.
The file copy then writes the new tree on top, but nothing removes files the new commit **deleted**. Git had
never seen them go, so they came back as *untracked* -- and the existing sweep only cleaned `unity/`, by design
(so a note the player wrote in the repo survives). `-Clean` fixed it by brute force (`reset --hard` + `clean
-fd`), but the plain apply had no path to it.

A second, older defect was found next to it: `$bundleHead` was nulled just before the file copy, so the
`-Clean` branch always saw `$null` and always fell back to the blanket reset. The targeted reset that branch
was written for had never once run.

**Fix.** `Apply-Bundle.ps1` now records the pre-adopt HEAD, and after the copy removes exactly the paths that
the old commit tracked and the new one does not (`git diff --diff-filter=D <old> <new>`). Files the player
wrote are untracked in both commits, so they are never touched. `$bundleHead` is restored from
`$script:bundleHead` after the copy so both the new sweep and the `-Clean` branch use the real target.

## BUG-082 -- the front door was drawing its text into an EMPTY room (v119.4, 2026-11-25)

**Reported:** *"Menu looks bugged"*, with a screenshot of the menu's title, tagline, five rows and footer
sitting in a black box in the middle of the desk scene and no room around them.

**What the screenshot actually was.** Not a layout bug and not a regression from the art rounds. `MenuView`
does not *draw* the room's sprites -- it **blits** eight of them into one 480x270 buffer with
`Texture2D.GetPixels32`, lights that buffer, and uploads the result. Unity only serves those pixels when the
asset's `.meta` says **`isReadable: 1`**. Every menu sprite shipped `isReadable: 0`, because
`ArtKitImporter.ApplySettings` never set it and `write_unity_metas.READABLE` listed only the glyph atlas and
the three sweep floors. `GetPixels32` threw on all eight, and `Blit()` treats a throw as a soft failure --
*"skip rather than crash the front door"* -- so the composed room was an empty buffer and only the text drew.

The game was therefore showing: text, over the desk scene, in the right place, correctly lit. Everything the
gate checked (geometry, palette, tube fit, palette conformance) was still true, which is why five gates passed
on a screen that had no room in it.

**Why the twin renderer did not catch it.** `make_menu_composite.py` reads the PNGs directly -- it is a
*drawing*, not the game's blit. A twin that does not use the engine's read path cannot fail the engine's
read path. That is the same class of mistake as BUG-080: the check was more forgiving than the runtime.

**Fix.**
* `write_unity_metas.READABLE` now lists the eleven room PNGs; they get `isReadable: 1` **and stay sprites**
  (a readable sprite, not a flattened texture -- `readable_meta()` decides by asset, not by flag);
* `ArtKitImporter` gained `MenuRoomSprites()` + `MakeReadable()`, so **HR//0D > Import Art Kit** repairs a
  machine that already imported the art without re-installing anything;
* `MenuView` counts the failures and now says so loudly (`Debug.LogError`, with the fix in the message), and
  if the room is empty it draws a **fallback cabinet and tube** so the menu is never ambiguous -- ugly is
  recoverable, text floating over a desk scene is a bug report with no diagnosis in it;
* two new gates: `CheckTheMenuRoomIsReadable` (enumerates `MenuView.Blit`, checks **every** sprite's `.meta`
  in both copies, and that both fixers know the list) and a PS gate that proves the pipeline wrote readable
  metas at all.

## BUG-083 -- the selected row read as the DISABLED row (v119.4)

**Reported:** the menu looks wrong; in the screenshot the highlighted row is a pale bar with washed-out text.

**Cause.** The selection was `cyan_1` fill with `paper_2` label -- a low-contrast light bar with grey text on
it. In this room every lit surface is dark-with-a-cyan-edge and every *disabled* thing is a flat pale block,
so the strongest emphasis on the screen read as the weakest, on the row a player is most likely to take.

**Fix.** Reverse video instead: the selected pill is `cyan_1` and the label is cut out in `void`, so it reads
as a lit readout (the console language the room already speaks). Nothing else about the rows changed.

## BUG-084 -- the artwork could not reach the player (v119.4)

**Reported:** *"Workspace over budget ... 4,441 files were not saved"* on the session's workspace panel.

**Cause.** The local .NET SDK (~578 MB / 4,800 files) was living inside the workspace at `.dotnet/`. It was
gitignored but **not** excluded from the workspace snapshot, so the snapshot budget (128 MB / 10,000 files)
was consumed by a toolchain that is a *local* dependency, not project content.

**Fix.** The SDK lives **outside the workspace** (`%USERPROFILE%\.hr0d-toolchain\dotnet`) and is found on PATH;
the workspace copy and its symlink are deleted, and `.dotnet/` stays in `.gitignore` as a tripwire so a future
toolchain install that lands in the repo shows up in `git status` instead of in the snapshot warning. The
repository itself is 31 MB / ~6,000 files, which is the number that matters.

## BUG-085 -- a click anywhere on screen pressed the highlighted row (v119.5, 2026-11-25)

**Reported:** *"Clicking randomly anywhere outside the monitor clicks whatever is highlighted on the screen."*

**Two holes, both in the input path, and each one hid the other:**

1. `MenuLayout.RowAt` **clamped** instead of rejecting. Anything below the row block returned the last row, and
   the whole horizontal axis outside the pills was never tested at all -- so a click on the wall, the desk or
   the tube's lower lip resolved to a row.
2. `GameInputRouter` then did `if (px < 0 || !game.MenuClick(px, py)) game.MenuChoose();` -- a click that hit
   *nothing* chose the selected row. That fallback existed so a keyboard player who clicked harmlessly was
   never stuck; it was correct when the menu had no pointer, and it became the bug the moment the room was
   clickable.

**Fix.** A row is under the pointer only if the pointer is inside the monitor's glass **and** on that row's
pill (`MenuLayout.InGlass` + an exact band test; the 2 px slop lives outside the block only). The router no
longer falls back to `Choose()` -- a click on the room does nothing, which is what makes the props read as
props. Every one of the eight dead points the player could have hit is now asserted by name in `MenuTests`.

## BUG-086 -- the keyboard typed one line the footer then drew over (v119.5)

**Reported:** *"When the keyboard types ok, could we make it a text box pop out that fades after not being
clicked for a while."*

**Cause.** `TypeOnDesk()` wrote a tick string at `FooterTop - 8`, one pixel band above the footer, and the
footer was painted after it. Two lines of text in the same six pixels: whichever drew last won.

**Fix.** A real window (`MenuView.TextWindow`): a bordered terminal box with a header strip that **types its
line on a caret**, keeps the previous line greyed above it, and **dissolves in a 4x4 ordered dither** six
seconds after the last click. It hangs under the keyboard on the desk's front face (`MenuLayout.TypeWindow`,
246,206, 192x34) -- the first version sat on the tube and covered the rows, which the render of it made
obvious. The frame dissolves last, so at half-fade the box still reads as a box. A unit test pins it off the
glass, on the canvas, under the keys, and wide enough for its longest line.

---

## v126 -- the fourth session report

Four reports, one log. Each row is a CLASS of bug, so each one gets a rule and something that runs.

| # | The report | What it actually was | The fix | What now catches it |
|---|---|---|---|---|
| 1 | `Test-ArtPipeline.ps1` still will not parse at line 157 | a stray `if (-not $SkipCompile) {` opened at ~line 95 and was never closed, present since `defc45c`. PowerShell parses a whole file before running any of it, so **the art gate has never once run on the player's machine** -- every "ART PIPELINE OK" reported since v119.7 was about a file no interpreter had accepted | the brace, and the habit: `tools/check_powershell_syntax.py` now asks PowerShell's own `Parser::ParseFile`, and says `FALLBACK ... NOT a parse` (exit 2) when `pwsh` is absent so it can never be quoted as green. Proven against `git show 211594f:scripts/Test-ArtPipeline.ps1` -> `:150 MissingCatchOrFinally`, `:447 UnexpectedToken`. `Build-Bundle.ps1` refuses to build a zip containing a `.ps1` that does not parse | `pwsh 7.4.6 -File scripts/Test-ArtPipeline.ps1` -> `ART PIPELINE OK`; `check_powershell_syntax.py` -> `PASS: 17` |
| 2 | menu title/rows still look distorted; the keyboard's text is fine | the pen advanced `(GlyphW + gap) * scale`, so the 2 px letter gap was multiplied by the title's 2x -- rivers between letters, last letter off the tube -- and the title bled a column to fake weight (a 2 px one-sided shear) | pen advances `GlyphW*scale + gap*scale` after each glyph, space `cellW*scale`, title bleed 0, and every glyph lookup goes through `InkTopDown()` so a bottom-up source cannot draw letters upside down | `RenderDump ... base` -> `docs/images/v126/menu-text.png` |
| 3 | "clicking the lamp only lights what's behind it, not the desk and the paper -- I meant the one in the menu" | both earlier fixes aimed ONE ellipse at rows 158/172: inside the desk band, but on the lamp's own **stem and base**. The bulb is at canvas row 88 (the shade is sprite rows 8..28), 62 px above the wood. And the bounce's squared falloff meant the mug at r=0.97 received a lift of 0.0006 -- nominally inside the pool, measurably black | the lamp is now TWO sources, which is what a desk lamp is: a narrow cone leaving the shade (52x50 at row 118) and a wide pool lying ON the desk (160x30 at (384,176), falloff 0.5 -- a plateau, not a spike). Measured, base vs `nolamp`: desk band 24.5 % lifted, wall 4.8 %, ratio **3.4** (was 1.9 with the beam on the pole); papers 64 %, keyboard 35 %, mug 4 % | `LightingTests.the_menu_lamp_lights_the_desk_objects` (pool must span x269..479), `MenuTests`' lamp assertions rewritten for two sources, and `docs/images/v126/menu-lamp-on-vs-off.png` |
| 4 | "the HUD should not be text but clickable objects" | it was sixteen lines of TextMesh prose in the corner, including the key legend `[L] LETTER [1-5] FLAGS [A] APPROVE [S] REJECT [TAB] ALERTS` -- a list of things the game already knew how to do, printed instead of offered | `Core/Rules/HudRules` owns geometry, four states, hit test, state colours; `GameHudObjects` paints the layer through `ObjectPlate.DrawHud` (the same call the offline dump uses) and forwards clicks to the same methods the keyboard calls. Clicks hit the HUD **before** the room, so a stamp pad can never land on the applicant behind it | 10 `HudTests` (frame + play band, no overlap, resting positions stable, disabled-is-not-clickable, both input paths, no key legend, stamp-while-reading, overlays own their corner) + `RenderDump hud|hudletter` |

### Found on the way, unfixed until now

* the letter printed `X BACK TO DESK` and **X did nothing** -- a legend for an action that never existed. Removed; the
  letter's own tray object is the way back. (Same class as #4: a legend is not an affordance.)
* the security board's summary comment claimed "shape first, number last" while the shape was the characters
  `#-` -- which the 5x7 atlas does not contain, so the board rendered as `WATCH 62` with no shape at all. The pips
  are drawn pixel blocks now (`HudRules.PipRect`), and the test counts pips instead of characters.
* the first HUD render (not the code review) showed four things words could not: readings printed inside the
  LETTER plate, no pips, stamp pads filled `void` so they read as holes, and dim top-lit ink. **A layout that has
  not been looked at is a layout that has not been tested.**

### P, first slice (in-game art)

The desk's room is painted in the menu's materials by `tools/art/make_desk_room.py` (which imports
`make_menu_room`, so the dither tables, the palette and the vanishing point cannot drift): `backgrounds/office_M0.png`,
`desk/monitor_M.png`, `desk/monitor_stand_M.png`, `desk/foreground_M.png`. See
`docs/images/v126/room-before-after.png`. **Written, gated, not yet wired** -- the layout still points at
`office_L0`/`desk_foreground`, and no applicant stands in the new room yet.

---

## v127 -- the room, the person, and the light (2026-11-28)

Composition N, from the player's own words: **"it would look cramped for the applicant if we put the window
there and the applicant on the side, so we transfer the monitor on the right side then the applicants on the
left."** Monitor right, applicant left, window behind the applicant. Evidence in `docs/images/v127/`.

### BUG-012 -- the applicant's hair read as a pale band lying on his forehead
- **Found:** 2026-11-28 by the build, in the render (not in the code) - **Severity:** P1 (the face is the game)
- **Symptom:** three drafts in a row, the bust came out with a light band across the top of the forehead and a
  helmet-shaped cap; the player's standing note "the applicant must not look the same" was still true.
- **Root cause:** the hair's base was `amber_1` with an "`amber_2` lit side", and **`amber_2` (76,55,34) is the
  same *value* as `skin_2` (74,52,33)** -- the fringe and the face are the same weight on screen, so the hair
  disappeared into the head and only its specular and its shadow outline survived. Two smaller causes stacked
  on top: the hairline was drawn on a straight diagonal (a cap), and there were no sideburns (a beanie).
- **Fix:** `tools/art/make_applicant_M.py::paint_hair` -- base `wood_0`, lit side `amber_1`, far side `ink`, the
  only `amber_2` pixel is the crown's specular; a shallow widow's-peak arc for the hairline; five rows of
  sideburn. **Hair is darker than skin** is the rule.
- **Regression test:** `make_applicant_M.py` palette gate (`0 off-palette pixels`) + the render in
  `docs/images/v127/applicant_bust_2x.png`.
- **Prevention rule:** a material that shares a *value* with the thing it sits on is invisible. Compare the
  palette numbers of any two adjacent materials before drawing the seam between them.

### BUG-013 -- the face had a dotted vertical line down the middle of it
- **Found:** 2026-11-28 - **Severity:** P1
- **Symptom:** a column of dots ran from the brow to the chin, and in one draft it passed exactly through
  both eye centres. The eyes themselves read as closed: a 4 px black bar with a lit pixel underneath.
- **Root cause:** the head was shaded with the **room's ordered dither** -- the same `BAYER4` pattern that makes
  a wall read as plaster. On a 74 px face that is a dotted line, not a plane change; and the shadow seam at
  `CX + hw*0.42` landed on the eye line. The eye was drawn as a solid ink bar two rows tall -- which *is* a
  closed eyelid -- with the "lit upper lid" row placed BELOW it.
- **Fix:** three flat planes with hard edges and ONE 4 px dither band, on the lit edge only, at `+/-0.58`; the eye
  is sclera / iris / sclera on two rows with a heavy upper lid, a lower lid in shadow and one cold catchlight.
  The brow is two short bars, not a full-width band (the band was a headband).
- **Regression test:** the render; the palette gate.
- **Prevention rule:** the room's dither belongs on surfaces big enough to average. On a face it is noise.

### BUG-014 -- the tube's light was a no-op, and both copies of the rule were wrong together
- **Found:** 2026-11-28, by measurement - **Severity:** P1 (this is the lamp/tube report, three rounds old)
- **Symptom:** the player: "it lights the back, not the desk." Turning the tube on changed the desk by
  **+1.0/255** -- invisible.
- **Root cause:** three causes, each of which alone was enough.
  1. `ScreenLight.GlassX = 90` and `DeskRow = 206` were the **pre-move, left-hand** numbers. With the monitor
     on the right since composition N, the ellipse fell on the empty left half of the desk and died on the wall.
  2. `tools/comp/preview_screenlight.py` imported `make_art_kit.PALETTE` -- 24 legacy keys that share almost no
     colour with the menu's room -- so its ramp table built **0 pairs** and it reported a flat `+0.0` everywhere.
     The preview that should have caught #1 was wrong in the same direction.
  3. The tube's pool was **baked into the slab sprite** as `wood_3`/`wood_4`, so the runtime pass had nowhere to
     climb: the surface was already at the top of its ramp before the light was applied.
- **Fix:** glass `364,115,91,47`, `DeskRow 170`, `ProjectY 205`; the preview reads `palette.json`; the bake is
  deleted and the slab ships with occlusion only (its far edge's contact shadow). Prop shadows and the lit face
  flip to the LEFT and to the object's right-hand edge, because the emitter is on the right now.
- **Measured after:** desk under the tube **+16.0/255**, desk far left -0.7, wall **+0.0**. `docs/images/v127/tube_measured.png`.
- **Regression test:** `LightingTests.TubePoolLandsOnTheDesk` (rewritten: it demanded the emitter be left of
  centre, i.e. it enforced the *old* composition) + the measured dump.
- **Prevention rule:** **a light is a coordinate before it is a colour.** Measure the delta between off and on
  and quote the number; and never bake into a sprite what a live pass is going to paint.

### BUG-015 -- the junk under the desk was invisible, and the lip was under the floor
- **Found:** 2026-11-28 - **Severity:** P2 (the player asked for this mess twice)
- **Symptom:** the band under the desk showed one dark slab and an `ERR 0x5D` screen; everything else the junk
  sprite draws was covered. Also, the desk's lip appeared *below* the bottom of the frame.
- **Root cause:** the junk was drawn 38 px tall at the top of a 62 px canvas, so its towers sat at canvas rows
  232..270 -- behind the 14 px lip, which sorts above it. And the lip's y-up anchor had been computed from a
  stale `foreground_M` height, which put it at rows 250..263, under the floor.
- **Fix:** `props_junk` redrawn at **28 rows**, bottom-up, three clusters and two gaps ("don't completely fill
  it"); the slab ends at `DESK_LIP 228` and the lip is its own 14 px strip at y-up anchor 28; the floor under
  the desk climbed from `floor_1`->void to a lit `floor_1`/`floor_2`, because steel-on-black is one silhouette.
- **Regression test:** the twin render `--verify` and `docs/images/v127/desk_composition_N.png`.
- **Prevention rule:** **a sprite is only visible in the band that is not covered.** Work out the free rows
  first, then author to them.

### BUG-016 -- the wall had a ruled shadow wedge across it
- **Found:** 2026-11-28 - **Severity:** P2
- **Root cause:** the wall's ambient field was `t = (x + (y - HORIZON)*0.35) / W` -- a *diagonal* function of x and
  y. In the composed frame that is a hard line from the top of the frame to the desk.
- **Fix:** a vertical gradient with a 90 px dither band, plus a corner fall-off; the drawn seam line (which read
  as a pipe) is gone.
- **Prevention rule:** a back wall is lit by distance from its window. One axis, then noise.

### Gates for v127 (all executed, all green)

`CoreTests` **ALL TESTS PASSED** - `CompileCheck` **0 errors** - `Test-ArtPipeline.ps1` **ART PIPELINE OK** -
`publish_to_unity.py --verify` **111 sprites, sha256 verified** - `verify_fresh_clone.py` **PASS**.

**Found on the way:** `Test-ArtPipeline.ps1` ran a bare `dotnet build` in a folder with two project files, so it
reported "Game/Editor scripts do not compile" (MSB1011) -- a gate that failed for a reason that was not a compile
error. It names `CompileCheck.csproj` now.

---

## v128 -- "looks like the menu" means IS the menu (2026-11-28)

The player rejected v127 with four corrections. Every one of them had the same root: **v127 drew a second
copy of objects that already existed in the menu.** A second window, a second monitor, second versions of the
props, and props placed by hand against a desk whose perspective was drawn separately.

### BUG-017 -- the desk's window was not the menu's window
- **Found:** 2026-11-28 - **Severity:** P1
- **Symptom:** *"the windows does not look like to be the one in the menu."*
- **Root cause:** `make_desk_room.window()` hand-painted a 176x236 window: its own sky gradient, hashed stars,
  invented skyline. Two drawings of one object are two objects.
- **Fix:** `make_menu_room.window(w, h)` is parametric; `make_desk_room.window()` returns
  `M.window(176, 236)` and nothing else. Every literal that depended on the pane size (moon radius, skyline
  heights, tower-light spacing, wet-glass inset) became a proportion, and at (88, 160) the menu's window is
  **byte-identical** to the approved one (verified: 0 differing pixels).
- **Prevention rule:** if a thing exists in the menu, call the menu's code. Redrawing it in the menu's palette
  is not the same thing, and the player can always tell.

### BUG-018 -- the monitor was behind the desk, and was not the menu's monitor
- **Found:** 2026-11-28 - **Severity:** P1
- **Symptom:** *"our monitor is literally behind the table."*
- **Root cause:** two faults. The tube was a from-scratch 192x108 black bezel, not the menu's CRT; and its base
  sat at canvas row 184 while the desk's surface line was 186, so its own feet were *under* the wood.
- **Fix:** `make_menu_room.crt(w, h)` is parametric (byte-identical at 260x186) and the desk's monitor is
  `M.crt(200, 143)` at anchor row 185 -- plinth on the surface, body above it. The separate arm layer is
  retired, since the menu's CRT carries its own plinth; two stands under one monitor was the other half of the
  "behind the table" look.
- **Prevention rule:** an object standing on a surface has its base ON the surface line and its body ABOVE it.
  Check the base row against the surface row, numerically, before rendering.

### BUG-019 -- the props sat on the edge of the desk instead of on the desk
- **Found:** 2026-11-28 - **Severity:** P1 (the player's most precise note)
- **Symptom:** *"the objects are on the edge of the table and does not look like they are ON the table based on
  their angles."*
- **Root cause:** three compounding faults.
  1. The props were **separate layers**, each drawn flat, so they had no contact shadow, no shared light and no
     shared perspective -- literally stickers over a photograph of wood.
  2. Their anchors put every base along the **near** lip, which is the closest edge of the wood.
  3. They were the wrong drawings -- v127's own cup and keyboard, not the menu's.
- **Fix:** the desk is ONE layer built in the menu's own order -- wood, then `M.forms/keyboard/mouse/cup` at the
  menu's 6 px inset from the far edge, then a contact shadow under each object, then the tube's cold pool and
  the window's spill painted over wood *and* props. The prop layer is deleted from the layout.
- **Prevention rule:** **a prop standing on a surface belongs in the surface's layer.** Separate layers buy
  sorting, and they cost the contact shadow, the shared light and the perspective -- which is what "does not look
  like it is ON the table" is actually describing.

### BUG-020 -- the report format was missing
- **Found:** 2026-11-28 - **Severity:** P2 (it made the build unreviewable)
- **Symptom:** *"You did not do the What you did, What I did, What's to expect, What's next pattern."*
- **Fix:** `STANDING-ORDERS.md` at the repo root, referenced from `AGENTS.md`. It carries the mandatory report
  format, the reuse-the-generator rule, the prop-perspective rule, the no-guessing rule and the gate list.
- **Prevention rule:** a delivery without all four headings is an incomplete delivery.

### Measured after the rebuild

- tube off -> on, **desk under the tube +15.5/255 - desk far left -1.7 - wall above the monitor +0.6 -
  wall far right +0.1** (`docs/images/v128/tube_measured.png`). The light lands on the desk and not on the wall.
- Gates: `CoreTests` **ALL TESTS PASSED** - `CompileCheck` **0 errors** - `Test-ArtPipeline.ps1`
  **ART PIPELINE OK** - `publish --verify` **112 sprites** - `verify_fresh_clone.py` **PASS**.

---

## v129 -- BUG-022..025: the room is the menu's room, and the player's folder of standing orders

### BUG-022 -- the game room was a different room that shared the menu's colours
- **Found:** 2026-11-29 (v129) - **Severity:** P1 (it is the rejection that repeats)
- **Symptom:** the player, for the fifth time: *"I have said COPY what's in the menu art and just change things
  that's necessary for the game but you kept on making a totally different one which has the same vibes."*
- **Root cause:** `make_desk_room.py` had its own `floor()`, its own window geometry, and its own desk
  construction. They were *inspired* by `make_menu_room.py`, not *made by* it, so every menu correction since
  v116 silently forked the two rooms.
- **Fix:** the shared drawing primitives are now the menu's own functions, called from the game's generator:
  `window()` untouched, `crt()` at 200x143, and `floor_band(d, img, near, bottom, tile_w, vpx)` extracted out
  of `desk()` so both rooms paint the identical floor. The game's numbers are now the menu's numbers:
  desk far edge **170**, floor line **164** (= the window sill), lip **214**, floor to **270**.
- **Proof it is a copy and not a resemblance:** `git status art/kit/menu/` is **empty** after the extraction --
  the menu's sprites are byte-identical, so the menu cannot have been "reinterpreted".
- **Prevention rule:** if a drawing is one line, call it. A second drawing of the same thing is a fork, and a
  fork is a future rejection with a delay attached.

### BUG-023 -- the applicant was under the table, and then the wrong size
- **Found:** 2026-11-29 - **Severity:** P1
- **Symptom:** *"kindly put them further back like they are sitting beside the table, they look like they are
  under the table with only the head visible."* The first v129 fix went too far the other way: at 0.72 the top
  of his head was in the floor band, so the wood crossed his **neck**.
- **Root cause:** three anchors were tried and all three failed a different way, because the anchor was being
  treated as a single dial for two independent things -- how visible he is, and how deep he sits.
- **Fix:** the base returns to the approved `docs/15` `0.96` (184x207) and he is put **behind the far side of
  the desk**, beside it: anchor `[16,43]`, base row **227**, top row **20**, 57 px further back than the props.
  The wood's far edge (row 170) crosses his forearms, so he reads as seated at the table with the desk hiding
  his lap -- not a head on the floor, not a bust floating in the room.
- **Prevention rule:** a subject's **base row** is what says where they are sitting. Decide the base row first,
  then choose the scale that fits the frame above it. Choosing scale first is what produced two wrong rooms.

### BUG-024 -- the tube's light was measured against the old desk
- **Found:** 2026-11-29 - **Severity:** P1
- **Symptom:** after the desk moved 16 px up, `ScreenLight` and its offline twin were still pointing at
  `GlassX 364 / GlassY 115 / DeskRow 170` with the five old prop rects -- the pool was centred on a tube that no
  longer occupied those rows, and the prop shadows were cast from objects that had moved.
- **Fix:** both copies re-measured off `monitor_M` (200x143, glass `20,9,175,116` at `[256,84]`): glass centre
  **364,118**, half-size **88,58**; props are the four the desk carries -- coffee, forms, keyboard, mouse.
- **Measured (off -> on, mean of the region):** desk under the tube **+15.16**, keyboard **+9.05**, desk far left
  **-1.37**, wall above the monitor **+0.00**, wall far left **+0.00**, the CRT's own display **+0.00**.
  `docs/images/v129/tube_on_measured.png`.

### BUG-025 -- there was no checked folder, so the orders lived in a document nobody walked
- **Found:** 2026-11-29 - **Severity:** P1 (process)
- **Symptom:** *"make a folder for it that you will always check and it will contain EACH AND EVERY instructions
  I have given to you all this time."* `STANDING-ORDERS.md` existed but was a long page, not a checklist.
- **Fix:** `orders/` -- `00-READ-FIRST.md`, `CHECKLIST.md`, `01-art-rules.md`, `02-report-format.md`,
  `03-unity-and-bundle.md`, `04-IMPORTANT-MEMORY.md` (the player's words, verbatim), `05-phases.md` (the phase
  board and every pending item including the day/night cycle). `AGENTS.md` and `STANDING-ORDERS.md` both point
  at it, and `AGENTS.md` table-lists what each file is for.
- **Prevention rule:** the orders are a **checklist that is walked**, not a document that is cited.

---

## v130 -- BUG-026..029: the game would not start, and the room had one light

### BUG-026 -- the desk refused to build: the applicant layer had no frames
- **Found:** 2026-11-29, in the player's own Unity console after applying v129.
- **Symptom:** `[HR//0D] could not start the game: Assets/Art/Kit/applicants/bust_M_192x216.png has no frame
  list in the manifest -- regenerate with tools/art/make_sprite_manifest.py`. Black Game view.
- **Root cause:** v129 pointed the layout's applicant LAYER at the single-frame bust (`bust_M_192x216.png`,
  `spriteMode: Single`) while `DeskSceneBuilder` builds the 4-frame animator from the SAME layer entry. The
  layer and the animator were two different files pretending to be one.
- **Fix:** the layer points at the 4-cell strip (`app_human_solid_a_192x216.png`) that the animator crops, so
  the static draw and the animation can never disagree about which applicant is on screen.
- **Prevention rule:** an entry that feeds two consumers must be one entry. A gate now asserts the layout's
  applicant sprite has 4 cells (`Applicant_sheets_slice_into_four_frames`).

### BUG-027 -- the art gate's traceback on Windows (`python.exe : Traceback`)
- **Found:** 2026-11-29, same log. `Test-ArtPipeline.ps1` died inside `make_sprite_manifest.py --verify`.
- **Root cause:** eight `.py` files and every `.ps1` carried non-ASCII characters (`->` written as an arrow,
  `section` written as a section sign). PowerShell 5.1 reads scripts in the ANSI codepage, so a UTF-8 byte
  sequence became mojibake and the parse failed before line one ran.
- **Fix:** the whole tree is ASCII now (`python tools/check_ascii.py` is part of the gate). Diagrams that used
  the arrow character use `->`.
- **Prevention rule:** **ASCII or it does not ship.** Comments are documentation for humans, but a comment can
  still stop a script from parsing.

### BUG-028 -- every applicant of an archetype was the same person
- **Found:** 2026-11-29, while implementing the player's "add varieties of the applicant".
- **Root cause:** `DeskSession.ArtKey(archetype)` mapped a whole archetype to one file: 23 people per run,
  six faces, and the three humans of one archetype literally identical. Fourteen variants were already in the
  kit and were never asked for. Worse than a looks bug: it let the player learn a *face* instead of reading the
  tell, which is the spot-the-difference failure `docs/17` section 8 forbids.
- **Fix:** `Core/Data/Appearances.cs` picks a variant per APPLICANT from the run's own rng, stores it on the
  record (`spriteKey`) so a resume shows the same face, and the key is a pure function of the seed (I7 holds).
- **Gate:** `variety_every_variant_ships` (every key has a PNG and a manifest entry) and
  `variety_is_stable_and_spread` (same seed -> same faces; a run uses at least four).

### BUG-029 -- the room had ONE light, and a shadow that was a bar
- **Found:** 2026-11-29, the player's request to add multiple light sources and make the monitor's shadow
  react to its switch.
- **Root cause:** light was baked into two sprites at build time (`make_menu_room`'s pools) and the runtime
  pass (`ScreenLight`) knew about exactly one source. There was no way to express "the lamp is on but the tube
  is off", and the first cast shadow I wrote was a vertical bar up each prop's side -- wrong for a light that
  stands on the same plane as the prop.
- **Fix:** `Core/Rules/LightRig.cs`: several ellipses, **add then clamp**, each with a near field and a wide
  weak far field; light steps up the pixel's own ramp with a 4x4 ordered dither between steps; a cast shadow is
  a **flat smear at the prop's foot** (`ContactBand`), strongest at its edge, present only while its light is on.
- **Measured** (`tools/comp/preview_lightrig.py`, tube off -> on): wood under the tube **0.22 -> 2.52** steps,
  wall above it **0.00 -> 0.32**, coffee's monitor-side flank **0.13 -> 0.62** vs its far flank **0.06 -> 0.38**,
  keyboard **0.20 -> 2.35**.
- **Also this round:** the game's room gained the menu's lamp as its own layer (`desk/lamp_M.png`) and a wall
  clock (`RoomClock.cs` + `RoomClockView.cs`) so the player can see the time of shift.
- **Prevention rule:** a light you cannot switch is a decal. Every source has a `Level` and a test that turns it
  off.

---

### BUG-042 -- "Clicking new run does not do anything"  (v130.5)
- **Found:** 2026-11-25 by the player   **Severity:** P0 (the front door's most important row)
- **Symptom:** In the menu, clicking NEW SHIFT closes the menu and nothing else happens. No new day, no
  applicant change, no visible reset. CONTINUE works.
- **Repro:** boot, open the menu, click NEW SHIFT (or arrow to it and press SPACE).
- **Root cause:** two, and they compound.
  1. `MenuScreenText.Root` painted five rows; `MenuRules.Root` built four on a first-run profile (no CONTINUE).
     The painter always drew CONTINUE first, so the row under the pointer at index 1 was NEW SHIFT on the glass
     and FIELD MANUAL to the game. His own v130.4 screenshot is the proof: five rows on a run with no save.
  2. `DeskBootstrap.Restart` reset the session and never called `AfterMenuClosed()`, the only thing that
     re-enables every `ApplicantView` the menu disables. Even when NEW SHIFT did fire, it reset the run behind
     a room with the applicant switched off and no HUD refresh -- an invisible restart.
- **Fix:** `MenuLayout.MenuScreenText.Root` now builds its rows FROM `MenuRules.Root` (one model, one order);
  `DeskBootstrap.Restart` ends with `AfterMenuClosed()` plus a tube re-ask and an object-layer rebuild.
- **Regression test:** `the_painted_rows_are_the_rows_that_fire` walks all four (save x run) states, compares
  label/action/order, and asserts every row resolves through `RowAt` at its own centre.
- **Prevention rule:** a screen with two row lists has a test that walks both. If the paint can drift from the
  action, it drifts in the state nobody booted.

### BUG-043 -- "the monitor is the same when F is clicked"  (v130.5)
- **Found:** 2026-11-25 by the player   **Severity:** P1 (the one player-switchable light)
- **Symptom:** F (or a tap on the glass) changes the light pool at the table's sides; the monitor's own picture
  does not change at all.
- **Root cause:** `ToggleMonitor` flipped a bool and returned. `ScreenLight` was never told, so the glass kept
  its last baked frame; the only visible change was the spill lobe, i.e. the effect, not the object.
- **Fix:** `ToggleMonitor` pushes the new state into `ScreenLight` (`SetState` + `Repaint`) and refreshes the HUD.
- **Regression test:** `light_falls_off_with_distance` asserts the tube's switch moves the wood in front of it
  by >= 1 step; the glass side is covered by `tube_has_three_states` + `SetState`'s existing flicker path.
- **Prevention rule:** a switch has to reach the OBJECT and the LIGHT; flipping the flag is not a feature.

### BUG-044 -- the tube's title was cut in half by the glass's top edge  (v130.5)
- **Found:** 2026-11-25 by the player (screenshot)   **Severity:** P2
- **Symptom:** "HUMAN RESOURCES" reads as a sliced line at the top of the CRT; the row block sits low.
- **Root cause:** the title/subtitle/tagline block is positioned by three independent constants with no clamp,
  and the camera's fixed vertical world height could also letterbox the frame, changing what "the top of the
  glass" looked like on his screen.
- **Fix:** `MenuView.ClampIntoGlass` clamps every constant-positioned line into the glass; `ConfigureCamera`
  now fits the whole 480x270 canvas (contain) instead of a fixed height.
- **Regression test:** `the_concept_rows_exist_and_fit_the_glass` plus the clamp; **manual: the player's eye.**
- **Prevention rule:** a block placed by constants is clamped by a function that knows the frame.

### BUG-045 -- the handover paste could print an [ok] for a check it had not done (v130.5)
- **Found:** 2026-11-25 by me, before shipping   **Severity:** P1 (it is the report, and the report is the product)
- **Symptom:** the in-bundle copy of the paste cannot carry its own archive's sha256 (a file cannot contain the
  hash of the archive that contains it), so its hash is empty -- and the success line was written to print
  "sha256 matches" regardless of whether a hash was compared.
- **Root cause:** one success message for two different outcomes (checked / not checked). The player's standing
  rule is that a message contradicting its own output is worse than no message, and this was that bug in the
  handover itself.
- **Fix:** `orders/PASTE-v130.5.ps1` branches: with a hash it prints the hash result, without one it prints
  exactly what it checked ("full-size file ... no hash in this copy -- step 2 checks the build itself").
- **Regression test:** `check_powershell_syntax.py` parses it; the message/outcome pairing is now one branch per
  outcome by construction. **Manual:** the player's first four lines.
- **Prevention rule:** a success line is written by the branch that did the work, never after the if.

### BUG-046 -- "Text became hard to see again" (third round)  (v130.6)
- **Found:** 2026-11-25 by the player   **Severity:** P1 (every word the game says)
- **Symptom:** the debrief panel, the read-out, the HUD and the intro painted near-black text on a dark panel.
  The player photographed it: body `#14100c` on `#131926` -- a 0.03 luma gap.
- **Root cause:** `LetterView.Initialise` recoloured its ink for cream paper by writing into
  `MonitorScreenView.PaletteCached` -- THE shared dictionary every view reads. Building the letter (at scene
  build, before the player opens it) set `text`, `textdim`, `warn`, `line`, `muted`, `signal` to paper inks
  for the whole game. Every contrast gate stayed green because the gates read `palette.json`, not the
  dictionary the game paints with.
- **Fix:** the cache is split: `PaletteReadOnly` (readers) and `PaletteCopy` (writers get their own). The
  paper colours are a pure function, `LetterView.PaperInks(shipped)`.
- **Regression test:** `one_view_cannot_recolour_another` asks the shared palette before and after; and
  `every_surface_ink_clears_its_own_fill` measures the four surfaces the player reads, from the dictionary.
- **Prevention rule:** a function that needs different colours takes a COPY. A cached dictionary handed to
  five views is a write path nobody ever reviewed.

### BUG-043 (reopened, closed again) -- the monitor still could not be switched  (v130.6)
- **Found:** 2026-11-25 by the player, twice in a row   **Severity:** P1
- **Symptom:** "Menu monitor still does not change or turn on. In game, no only the side of the table lights
  up still the same as earlier."
- **Root cause:** three separate objects wearing one name.
  1. `ScreenLight` is the room's LIGHT. The switch reached it (v130.5) -- that is why the table's flanks moved.
  2. `MonitorScreenView` is the CARD on the glass. It had no `Update()`, was built with `shift = null`
     (`DeskRuntimeScene.BuildGameplay` calls `DeskSceneBuilder.Build(layout, parent)`), so `Refresh()`
     returned on its first line forever, and nothing ever told it about power.
  3. The MENU's cluster was painted once and frozen: `MenuView.Update` only repainted while a transient
     (armed row, hover, typed line, breach) was moving.
- **Fix:** `MonitorScreenView` gained `Lit` (OFF draws a dead tube, not a stale card), `Bind(shift)` and a
  `DeskEvidence`-independent `SyncGlass()` per frame; the menu's cluster runs at 12 fps, switches by click or
  **M**, and draws a dead tube when off.
- **Regression test:** `light_falls_off_with_distance` (the room's light) plus `the_lamp_itself_lights_up`;
  the glass itself is **manual: the player's F press.**
- **Prevention rule:** "the monitor" is a NAME, not an object. Before wiring a switch, count the objects that
  draw the thing -- and give every one of them the state.

### BUG-041 (closed for real) -- a gate that could not run stopped the suite  (v130.6)
- **Found:** 2026-11-25, in the player's own console   **Severity:** P2
- **Symptom:** `front door room: ... (could not run: Traceback)` and then no `ART PIPELINE OK` line at all.
- **Root cause:** v130.5 made the COMPOSITE gate Pillow-free and left `make_menu_room.py` importing Pillow at
  the top; the non-zero exit made the gate call `D`, which stops the suite.
- **Fix:** `make_menu_room.py` reports `SKIP` and exits 0 when Pillow is absent (its `--check` is pure
  arithmetic over the palette table); the gate prints `[skip] ... (not a verdict on the commit)`.
- **Prevention rule:** a check that cannot run must SAY so, pass, and never be silent about it.

### BUG-047 (closed, 4th round on the same sentence) -- a light that was baked and never drawn  (v130.7)
- **Found:** 2026-11-25, the player's fifth answer: "the lamp, the main monitor, the tube -- every light must
  visibly change the objects around it" ... "Still no."   **Severity:** P1
- **Symptom:** with the lamp off and on, the mug, the forms, the keyboard and the wood do not change. Not dimly:
  not at all. Every gate passed, every bake was correct.
- **What I checked first, and what it ruled out:** I re-implemented the C# bake in Python and ran it on the
  player's real `art/kit/desk/desk_slab_M.png` and the real `palette.json` ramps. With the lamp on **57.5 %** of
  the slab's pixels move one base->lit step; switching the tube off moves **41.8 %** back, the lamp off
  **33.9 %**. The maths was never wrong. (This is why three rounds of tuning changed nothing: I was tuning a
  number that was already right.)
- **Root cause:** `ScreenLight.Bind` did `sr.sprite = Sprite.Create(litTexture, ...)` -- it swapped the
  renderer's sprite for a new one wrapped around the lit texture. Every other writer of that renderer
  (`MonitorScreenView.Initialise`, `ApplicantView`'s frame swaps, the menu's re-bind) assigns `sr.sprite`
  directly. Whichever ran afterwards orphaned the lit sprite: the bake kept writing into a texture nobody
  drew, and nothing raised -- a `Texture2D` has no idea whether a renderer points at it.
- **Fix:** the light no longer owns a sprite. `Part` carries its `owner` renderer and its `texture`; `Upload`
  compares `part.owner.sprite.texture` with `part.tex` on every upload and re-creates the sprite when it has
  been replaced. `Bind` prints `[HR//0D] the lamp's light baked N surface(s): <names>` (and `Debug.LogError`
  when `N == 0`), so the delivery is now observable from the player's console instead of inferred from a test.
- **Regression test:** the bake maths was already covered; what was missing was the PICTURE, so the gate is
  the log line plus `the_lamp_itself_lights_up`. Deliberately not "fixed" by another strength tweak.
- **Prevention rule:** a lit texture is not a lit screen. If you write into a texture, prove something draws
  it -- name the renderers it landed on, out loud, at build time.

### BUG-048 -- one click, two deliveries  (v130.7)
- **Found:** 2026-11-25, the player: "clicking K or tapping it seems randomized if it will turn off or on."
  **Severity:** P2
- **Root cause:** `GameInputRouter.DispatchPointer` is reached twice per physical click: once by the legacy
  `Input.mousePresent` path and once by the Input System action. A toggle handler that flips state is
  idempotent under neither, so a single press flipped the lamp on and straight back off -- which from the
  outside is indistinguishable from a broken or random switch.
- **Fix:** `PressDebounceSeconds = 0.12f` plus `_lastPressAt`, checked at the top of `DispatchPointer`
  (`Time.unscaledTime`) before the sweep, the HUD, the monitor and the lamp dispatch. One press, one state.
- **Regression test:** the idempotence gates cover the handlers; the double delivery is a property of the
  router, and it is now bounded in one place rather than in each handler.
- **Prevention rule:** never trust one input path. If two systems can deliver the same press, the guard
  belongs at the front door, not in the fourteenth handler.

### BUG-049 -- the handover destroyed its own evidence  (v130.7)
- **Found:** 2026-11-29, the player: "The powershell automatically closes after pasting this command."
  **Severity:** P1 (process, not code -- it cost the whole round's evidence)
- **Symptom:** the block ran, the gates printed, the window closed, and `gate-v130.7.log` was the only
  surviving record. Twice the delivery also shipped a `$want` hash that could never pass: a zip cannot
  contain the hash of itself, and re-stamping the loose file changed the zip again.
- **Root cause, two halves of one mistake:** (1) the paste did its work in the window the player pasted into,
  so the exit of that window took the output; (2) the paste block lived in two places with two different
  hash rules and nothing kept them in step.
- **Fix:**
  1. The handover re-launches itself in `powershell.exe -NoExit` (a file can do that; a paste cannot) and the
     paste hands its step 4 to that same held-open window with `-Wait`. `$env:HRD_IN_WINDOW` makes it happen
     exactly once. The RUN script also ends with a `Read-Host` hold, so a crash cannot close the window either.
  2. `Build-Bundle.ps1` now stamps: it writes the block into the zip with a 64-character placeholder, hashes
     the zip, replaces the placeholder with that hash, and **verifies by reading the stamp back out of the
     zip and hashing the file again**. The packaged copy is stamped with a hash that is true of the archive
     holding it; the loose copy in the repo stays unstamped and says why.
- **Regression test:** the build fails if the loose paste is stamped, if the stamp line is missing, if the
  packaged stamp does not match the zip, or if the packaged copy is absent. `check_powershell_syntax.py`
  covers the parse.
- **Prevention rule:** a handover that destroys its own evidence is not a handover, and a hash is only a check
  when the file that carries it is inside the file it describes.

### BUG-051 / BUG-052 / BUG-053 -- "the lamp lights nothing, and its halo covers the wall"  (v130.8)
- **Found:** 2026-11-29, the player, playing v130.7: "In game the light stays the same even if I press K or
  press it only very small amount in the center of the lamp lights up. Also the light still covers its
  background instead of being a light."   **Severity:** P1 (the fourth report of the same sentence)
- **BUG-051, the prop rects were not the props.** `ScreenLight.Props` had been read off the LAYOUT's prop
  list. Measured against `desk_slab_M.png` this round: the mug is at canvas x 21..46, the table said 34..78 --
  so 34 px of empty wood beside it was "lit" and the mug's own handle sat in shadow. Forms, keyboard and mouse
  were off too. A prop's rect must be the pixels the prop occupies.
- **BUG-052, the halo was a stain.** Two causes in `LampView.PaintHalo`: the sprite was multiplied by WHITE,
  washing the palette's warm steps into a pale smudge, and the halo was scaled 0.90 -> 1.00 over a 0.1 s ramp,
  which reads as "a tiny brightening in the middle" rather than a switch. It is now 56x64, anchored at the
  shade's MOUTH (not the fixture's centre, which put half of it on the wall), three steps at 2/16, 6/16 and
  3/16 coverage, colour straight from the ramp, and ON/OFF is a switch.
- **BUG-053, the pool could not reach the mug.** Measured in ramp steps GAINED when the lamp is switched, at
  the pixel each prop is drawn on, before the fix: **mouse +1.14, wood +1.71, keyboard +0.00, mug +0.00,
  forms +0.00**. The pool was 100 px around the fixture at x 444, so it began at x 344: three of the four
  things the player was told to watch were OUTSIDE it. A pool that cannot reach an object is not dim, it is
  absent. A desk lamp now has two sources: the POOL where the shade points, and a BOUNCE wash that crosses the
  whole table -- which is what reaches the mug.
- **The second half of BUG-053 was the ceiling.** The tube carried 1.5 core + 0.8 spill = 2.9 steps at the
  middle of the wood, i.e. the 3-step ceiling with the tube ON. Every pixel that had already pinned could not
  record the lamp being switched at all -- the first practical was drowning the second. The tube is now 1.05 +
  0.25 and the lamp's +1.3 can be seen.
- **Measured after:** lamp switch gains mug **+1**, forms **+1**, keyboard **+1**, mouse **+2**, wood **+2**;
  the tube still changes the wood by 1; every light is at least one step on the thing it exists to light
  (Glow 1.31, Tube 1.12, Lamp 1.15, Clock 1.00).
- **Gates:** new `the_lamp_lights_the_props_where_they_are_drawn` (every prop, at the pixel it is drawn, by at
  least one whole step), plus the console now prints
  `[HR//0D] the lamp's light lands on N of them` next to the tube's line, so a lamp lighting the air says so.
- **Prevention rule:** measure a light at the pixels of the OBJECT, never at the source, and never trust a
  prop rect that came from a layout list -- read it off the sprite.

### BUG-050 -- git's ordinary chatter killed the handover  (v130.7)
- **Found:** 2026-11-29, in the player's log: `git : Already on 'front-end'` reported as a
  `NativeCommandError` at `RUN-v130.7.ps1:140`, after the apply had already succeeded.
  **Severity:** P2 (it looked like a failed round when nothing had failed)
- **Root cause:** native git writes ordinary messages to STDERR, and PowerShell 5.1 with
  `$ErrorActionPreference = 'Stop'` turns native stderr into a terminating error.
- **Fix:** every git call in the handover goes through `Git-In`, a `ProcessStartInfo` runner that captures both
  streams and returns an exit code. Nothing is thrown on a message.
- **Prevention rule:** never call native git with `&` under `$ErrorActionPreference='Stop'`. `Push.ps1` learned
  this years ago (its own comment says so); the handover had not.

### BUG-054 (open, specified not built) -- the day/night cycle is driven by the clock, not by the applicant
- **Found:** 2026-11-29, reading `DeskLightDriver.ProgressOf` against the player's words: "First applicant of the
  day = morning, middle applicant of the day = noon, last applicant of the day = night, then clock out."
  **Severity:** P2 (nothing is broken; the mechanic the player asked for was never built that way)
- **What the code does:** progress = `CurrentIndex * per + elapsed-in-current`, i.e. linear in TIME. The light
  therefore drifts *during* an interview and there is no visible stage change between one applicant and the
  next.
- **Spec:** stage is a function of the APPLICANT INDEX (0-25 % morning, 25-50 % noon, 50-80 % evening,
  80-100 % night), crossfaded over the first 20 s of an interview; the wall clock reads the same progress.
  `docs/89` section 2. With six applicants a day this needs a FOURTH stop, because `Daylight` has three.
- **Round:** v133.

### BUG-087 -- the lamp lights its own background, and the log said so in the wrong words  (v130.9)
- **Found:** 2026-11-29, the player's FOURTH report of one sentence: "the lamp still is not hitting the objects
  and only its background". His console agreed with him and proved why nobody caught it:
  `the lamp's light lands on 0/1/2/3 of them` grew in lockstep with `the tube's light baked N surface(s)`
  (`L_background, L_monitor, L_document, L_lamp, L_desk_slab`). The line was counting the SURFACES the bake
  owns, not the PROPS, so it could never name the mug, the forms, the keyboard or the mouse.
  **Severity:** P1 (the fixture the player switches does nothing to the objects he is looking at)
- **Root cause, two halves:**
  1. ONE source had to be both the light leaving the shade and the light on the wood. It sat at `(444,180)` --
     the fixture's foot, on the wall side -- with a 100x36 reach, so it grazed the wall beside the shade and
     began at x 344: the mug (x 21..46) and the forms (x 96..158) were outside it in every configuration.
  2. The measurement was aimed at the wrong noun. A prop is not a surface: it is painted INTO `desk_slab_M`,
     so a bake that lists its surfaces will always be green while the props are black.
- **Fix:** the lamp is three sources with three jobs -- `LampCone` (444,116) 66x46 @0.90 painted on the wall,
  `LampPool` (390,205) 120x40 @2.00 on the wood, `LampBounce` (170,196) 300x50 @1.15 crossing the table.
  `LampOn` = any of the three, so one switch still drives one fixture. Two new gates: the cone must land on
  NONE of the props, and every prop must gain a whole step at the pixel it is drawn on (measured 1/1/2/2).
  The console now prints `the lamp on the objects: 4 of 4 gain a step when K is pressed (...)`, in the
  player's words, next to the surface count.
- **Prevention rule:** count the nouns the PLAYER names (objects), not the nouns the renderer has (surfaces).
  And with `Levels = 3`, never measure a light difference at 2 vs 2 -- clip the comparison by switching the
  other light off, or the clamp eats the distance (this is what kept `light_falls_off_with_distance` red).

## BUG-088 / BUG-089 (v130.10): "the lamp lights itself and the table side, but not the objects"

- **The player, two sentences, five rounds:** the DESK lamp does not move the props; the MENU lamp "still
  lights up background instead of desk space -- in game the lamp lights itself and the table side but not the
  objects around it".
- **BUG-088 (desk) -- fixed, and it was a MATERIAL, not a light.** `ScreenLight.Lift` walks a pixel up
  `PaletteLadder.Up`; a pixel already at the top of its ramp has no entry and cannot move, whatever the rig
  says. The keyboard's top face was `steel_2`, the last step of steel; the mouse's body was `mouse_2`, and
  `RAMP['mouse']` aliased `steel_3`. Measured: 3866 px across four props moved after the fix (coffee 671/780,
  forms 1570/1827, keyboard 1454/1680, mouse 171/238). Gate: `every_prop_pixel_can_take_the_light`; replayed
  against the shipped v130.9 tree it FAILS at `the keyboard ... 34% ... (void steel_2)`.
- **BUG-089 (menu) -- fixed, and it was THREE things, each of which alone was enough to keep the room wrong.**
  1. **The fixture lit itself (83%).** The cone's core sat inside the 56x132 lamp sprite, and everything the
     sprite paints in its own dark ramp was walked one step brighter. "It lights itself" was literal. The
     runtime already had the right rule for the tube -- *the glass is a SOURCE, not a surface* -- so the lamp
     now has it too, applied to the fixture's INK (`ReadInk`), because its bounding box also contains the
     paper stack and starved 34% of it.
  2. **The tube's case was eating the desk (this was "not the objects around it").** `MenuView.Light` skipped
     `CrtX/CrtW/CrtH` -- the 260x186 CASE from row 10 -- where it meant `GlassX/GlassY`, the 228x152 GLASS
     from row 22. That swallowed 20 rows of desk and 64 px of keyboard: the lamp changed 0 of the mug's 443 px
     and 0 of the keyboard's 350, and the only surface it reached was the papers, on the far right.
  3. **The sum was clamped to one step, so overlapping light cancelled.** `MaxLift = 1` capped the SUM as well
     as each source, so wherever the cold tube wash already reached, the warm lamp added literally nothing --
     and the objects are exactly where the two overlap. `MenuView.Light` has carried a dead `if (add > 1)`
     branch since v119 for this. Now `MaxLift` caps each source and `MaxTotalLift = 2` caps the sum.
- **Drift fixed with it:** `make_menu_composite.py` described a THREE-light room (a retired pre-v126 cone and
  a CRT glow, no pool, no bezel glow, no clock) and `LightRig.ForMenu` carried its own copy of the lamp's
  geometry, which `menu_lights_are_one_list` caught. Both now read `MenuLayout.Lights()`, all six, in order.
- **Measured after (the difference the lamp alone makes, in the player's nouns):** wood 3216 px (37%), the
  desk objects 2559 px (30%), the rail 2202 px, the wall 610 px (7%), **the lamp itself 0 px (0%)**. Per
  object: mug 53%, keyboard 42%, mouse 73%, papers 90%, wood 20%. Gate:
  `the_menu_lamp_lights_its_own_objects` (mug 62% keyboard 48% mouse 83% papers 72%).
- **Prevention rule:** a fixture is a source, not a surface -- and "the fixture" is its INK, never its
  bounding box. Every rect that has stood in for an object's pixels in this project has eventually starved the
  pixels next to it (BUG-088's prop rects, BUG-089's CrtX box, BUG-089's InLamp box).
- **Prevention rule:** when two lights overlap, check the CLAMP before tuning the geometry. A sum cap of one
  step makes the second light in every overlap invisible, and no amount of moving ellipses fixes arithmetic.

## BUG-090 (v130.11, FOUND): the light is right in the file and absent on the screen

- **The player, after v130.10:** "The mug, mouse, and papers did not change shades." Correct, and this time it
  was not a matter of taste -- it is measurable.
- **The measurement.** His two Play-mode screenshots were registered to the canvas (scale 1.74/1.77, found by
  normalised cross-correlation against the unlit desk art: correlation 0.92 and 0.94). Then the same canvas
  pixels were sampled in both:
  * the mug's body is `rgb(90,85,74)` in BOTH shots, n=208 and n=196. The palette's unlit `cup_1` is
    `(91,85,74)`. **The mug is exactly its unlit sprite, in both states.**
  * the mug, the keyboard, the mouse and the papers all sit at the unlit art's own luma (difference
    -3.2..+1.0 luma, which is the 1.77x resample).
  * the wood band is DARKER than the unlit art (e.g. row 192: 30.2 vs my unlit 42.1), i.e. the game is not
    merely missing the lamp's step -- it has no light on that band at all.
- **His own console agrees.** `the lamp's pool touches 5 surface(s) (the wall-side count, not objects)`.
  It counts SURFACES, which is the v130.9 defect BUG-087 named, still shipping: five backgrounds, no mug.
- **Root cause, and why the round did not fix it.** My tool and the game disagreed, and the tool was the one
  I trusted: `preview_menulamp.py` and the new gate both re-implement the rule from `palette.json` +
  `MenuLayout`, while the game walks `MenuView.UpTable()`, which is built from
  `MonitorScreenView.PaletteReadOnly` at load time. No gate has ever executed that code:
  `grep -rn "UpTable" tools/CoreTests` is empty. The gate measured a re-description of the painter.
  This is BUG-088's failure mode one level up: the desk round taught me that a step is not a light unless the
  pixel can take it; this round teaches that a LADDER is not a light unless the table that walks it is the
  one the game actually loaded.
- **Also found:** `MenuView.Glow()` -- the layer that paints the warm halo, and the most visible warm element
  on screen -- never reads `_lampOn`. It cannot: the glow sprite is pre-baked art with the lamp's band burned
  in, and `strength` is keyed by colour only. So switching the lamp off cannot remove its halo, and switching
  it on cannot add one. A third of what a player reads as "the lamp" is not switchable.
- **Also found:** v130.10 closed 74% of the lamp's off-surface light by moving the cone to `(444,166)` 40x70
  -- but 70% of that ellipse is still INSIDE the 56x132 fixture, and the fixture now skips itself, so that
  light lands on nothing. The remaining light is spread by a 0.70-falloff plateau: flat, broad, low
  contrast. That is a wall wash, not a lamp, and it is why the *shape* never looked like a cone in five rounds.
- **Fix direction (not yet shipped):** give the cone a TIGHT core plus a warm CORTINA on the wall beside the
  fixture (the shape a real lamp throws), spend the lift on CONTRAST in the band the objects sit in rather
  than on reach, take the glow layer into the lamp's switch, and -- the important one -- add a gate that runs
  the game's own `UpTable()` path instead of re-describing it.
- **Prevention rule:** a gate must execute the same code the player's screen executes. If a test re-derives a
  table from a data file while the runtime derives it from a loaded cache, the test is measuring the data file.

### BUG-090, part 2 (v130.11): the halo was cold furniture, and its shape was a fog

Two defects, and neither one was reachable by tuning a light.

  THE HALO COULD NOT GO OUT. The lamp's warm bands lived inside menu/glow.png, and the runtime
  resolves a glow from a COLOUR. Nothing in that path can ask "is the lamp on", so pressing K took the
  light off the wood and left the halo burning on the wall and the desk -- which is precisely the pair
  of symptoms the player reported. The halo is now its own sprite, menu/lamp_glow.png, listed LAST in
  MenuLayout.GlowSprites, and MenuView.Glow() skips that last layer when the lamp is off.

  THE HALO HAD NO SHAPE. It was a distance transform from the shade's mouth: a fog that grows in every
  direction, including UP the wall and over the monitor stack. "It still lights up background instead
  of desk space" is a player describing a fog, not a misplaced ellipse. It is now a cast: a short beam
  from the mouth (starting at LAMP_WALL_Y - 28, on purpose) and a pool that lands on the desk band and
  stops there.

  Measured on the shipped sprite: 3184 warm px, of which 75% are in rows 176..214 (the desk band),
  0 on the fixture, the rest in the short beam. The lamp cone moved to (452,176) 30x56 so it no longer
  reaches the monitor stack. Room attribution, lamp alone: wood 37%, objects 30%, wall 5%, lamp 0%.
  Per object: mug 62%, keyboard 48%, mouse 83%, papers 72%.

  TWO NEW GATES, and the first one failed on the way in: the halo lit its own bounding box (2 px) --
  the rect-instead-of-ink mistake for the third time. The rule is now ink, and the single emissive
  step on the bulb is exempt (a lit pixel on a bulb IS the bulb).

  AND THE PREVIEW TOOL WAS LYING. It modelled two light passes while the game runs three; it never
  drew the runtime's glow layer at all. Every picture and every number it produced for five rounds
  described a room the player does not have. That is this whole bug in miniature: a measurement that
  does not run the game's own code cannot be evidence about the game.

### BUG-091 (v130.12): the console line was the thing that was broken

The player ran v130.11 and sent the line I asked for:

    [HR//0D] menu light: 82 of 5081 surface px moved a step, 6 sources, ladder 21 rungs.
      Objects: mug NO, keyboard NO, mouse NO, papers NO
    [HR//0D] menu light: 0 of 2908 surface px moved a step, 6 sources, ladder 21 rungs.   <- after K

Four defects, all in the INSTRUMENT. The light pass underneath was working.

  THE COUNTER COULD NOT COUNT. `movedPx` incremented when `once != lifted` -- but `once` had been
  ASSIGNED to `lifted` in the statement above, and at most turned into lifted's own next step. The
  comparison could only ever be false. "0 of 2908 moved" was produced by a line incapable of saying
  anything else. It now captures `before = _room[idx]` and compares the write against that, per prop.

  THE FOUR PROBES WERE SAMPLING THE DESK AND A RUBBER STAMP. At the shipped art:
      (282,188) mug       -> cup_1   correct
      (330,195) keyboard  -> key_0/steel_0, a shared colour, and a key edge
      (373,184) "mouse"   -> wood_1  THE DESK, 12 px above the mouse
      (454,193) "papers"  -> stamp   the RED REJECT STAMP, an emitter with no rung above it
  So "mouse NO" was a report about the desk behind the mouse, and "papers NO" was a report about a
  stamp. Both could never have said anything else. Replaced with per-prop ink counters filled inside
  the pass, and the line now says when two props are drawn in the same colours (the mouse is steeltinted
  and shares key_1/key_2's exact values, so it cannot be separated from the keyboard in the raster).

  THE GLASS RECTANGLE STILL ATE THE DESK. v130.10 fixed the CRT CASE->GLASS confusion, but the glass
  is still skipped as a RECTANGLE: rows 22..174, while the desk layer is blitted at y=150 and drawn
  after the CRT. Rows 150..174 are desk: 5,472 px, of which 47 are the mug's base, the keyboard's top
  row and two rows of the papers. Skipped by the glass's own reveal now (`AtGlassInk`), with the
  rectangle kept as a logged fallback.

  `ladder 21` WAS CORRECT, and is not a bug. 26 rungs are declared; five of them cannot resolve
  because the palette has 95 keys but only 89 COLOURS -- key_0/steel_0, key_1/mouse_0/steel_1 and
  key_2/mouse_1/steel_2 are the same RGB, and the runtime's table is keyed by colour. Checked what
  that costs: key_2 still walks to (64,75,76), which IS key_3, so the keyboard's top step is right;
  mouse_1 walks to key_2's value instead of its own brighter one -- a hue drift on one step of the
  mouse, not the "mouse never brightens" defect. Left alone deliberately; the line now says
  "ladder 21 of 26 rungs resolve" so nobody has to deduce it again.

Three gates, and the first one is a gate about the INSTRUMENT rather than the light: Light() must
capture the before-colour, must compare against it, must count per prop, and must not still contain
`!Same(once, lifted)`. A measurement that cannot fail is not a measurement.

### BUG-091, part 2: the lamp-off line reports 82 moved pixels, which cannot happen

The player's console, after pressing K:

    [HR//0D] menu light: 0 of 2908 surface px moved a step ...       (the line said 0)
    (and the previous build's: 82 of 5081, then 82 of 2908)

Both of those numbers are impossible, and this time it is arithmetic rather than suspicion:

  - The pass writes `_room` in place, one step UP a ramp, and `BuildRoom()` rebuilds `_room` from the
    sprites immediately before it (line 191: `_room = new Color32[W*H]`).
  - Turning the lamp OFF can only remove light. Every candidate is therefore walked the same number of
    steps or fewer, so its new value is either IDENTICAL to what is already in the buffer (and the
    `add <= 0` guard `continue`s before `tried++`), or HIGHER on the ramp.
  - A fresh buffer can never hold `lifted` at a candidate, so `once != lifted` cannot fire.

  => A freshly built room with the lamp OFF MUST report 0. It reported 82, twice.

That means on his machine either `BuildRoom()` is not what the pass runs against, or `_room[idx]` is not
what the sprite put there. **This cannot be settled from the art and I am not going to guess at it
again.** The line now carries the discriminator:

    [HR//0D] menu light: ... Room rebuilt from N of 7 sprites. Objects: ...

`N` is counted inside `Blit()` (a sprite increments it only if at least one of its pixels actually
landed) and reset at the top of `BuildRoom()`. It also resolves the size question: his denominator was
5081 where the shipped sprites give 14,729 tileable px in the same rectangle, which is what a partially
composited room would look like.

DELIBERATELY NOT DONE: the 5 collapsed ladder rungs (95 palette keys, 89 distinct colours) are left
alone. Checked their cost -- the keyboard's top step is exact, one step of the mouse drifts in hue. The
line now prints "21 of 26 rungs resolve" so it stops being re-discovered as a mystery.

### BUG-092 (v130.13): THE ROOT CAUSE. Every sprite meta was missing textureCompression: 0

Nine rounds of fixing the light, and the light was never the problem.

  THE PLAYER'S OWN LINE SAID IT:
      Objects: mug (no ink of its own reached), keyboard 100% of 1010 px, papers (no ink of its own reached)
      ... Room rebuilt from 7 of 7 sprites.   All 5081 of 5081 surface px moved a step.

  Everything was working: all seven sprites composited, the ladder resolved, and the pass moved every
  pixel it tried. And the mug, the papers and the mouse -- which are drawn in cup_1, paper_1, mouse_2 --
  had NO INK THAT MATCHED A PALETTE COLOUR AT ALL.

  WHY: not one of the 373 PNG .meta files in the project had a `textureCompression` key. That is the
  field Unity's TextureImporter reads for TextureImporterCompression (0 = Uncompressed, 1 = Compressed,
  2 = CompressedHQ, 3 = CompressedLQ). With it absent, Unity applies the DEFAULT -- block compression.
  `textureFormat: 1` (RGBA32) sat in every meta looking like it said the same thing, and it does not:
  textureFormat is the storage enum, textureCompression is the decision. The C# importer sets the right
  value, but only when someone runs HR//0D > Import Art Kit; a fresh project open reads the METAS.

  WHY IT PRODUCED EXACTLY THESE SYMPTOMS: block compression maps every colour in a 4x4 block onto a small
  set of endpoints. A FLAT quad (the keyboard's keys) keeps its exact RGB. A DITHERED surface (the mug,
  the papers, the wood) comes back a few units off on every channel. The light moves a pixel only when its
  RGB is EXACTLY a palette step, so compression deleted the dithered props from the ladder and left the
  flat ones alone. "The keyboard brightens and the mug does not" is a compression signature, not a
  lighting bug, and no amount of work on the pass could ever have changed it.

  FIXED: `textureCompression: 0` on all 373 metas, added to both templates in write_unity_metas.py, and
  gated by `every_sprite_meta_is_uncompressed` (whole project, not a per-sprite list -- a hand-maintained
  list is how 373 files shipped without the key). Verified by deleting the line from desk.png.meta: the
  gate fails and names the file.

  AND THE LINE NOW NAMES IT TOO: `..., all ink palette-exact` or `..., 8123 px NOT palette colours`. If a
  room ever comes back off-palette again, the console says so instead of reporting a confident 100%.

THIS WAS THE LAST ROUND ON THIS BUG. The lesson is the one this file keeps recording: every gate checked
the code, and the failure was in a file nobody was checking -- a texture importer setting that looked
correct because a NEIGHBOURING field said something similar.

## BUG-093 -- the callout card is drawn over the CRT it is explaining (v130.16 screenshots)

**What the player's screenshot shows.** `DECISION RECORDED / CONTAINED. BUT YOUR STATED REASON WAS NOT THE ONE
THE RECORD SUPPORTS. THE EVIDENCE WAS: A MOLE SITS ON THE...` -- a six-line card sitting at roughly x 400..700,
y 165..290 in a 1016x668 capture, i.e. **over the monitor's glass**, cutting the applicant's card text
(`####] 100 / GALLARDO / SYSTEMS ADMINISTRATOR / ID ... / GRAD ...`) in half. The second screenshot shows the
same collision with the hotspot label `JAW AND NECK` over `####] 100`.

**Why it is a bug and not a taste.** The game's own rule (`orders/09` H17, and the HUD study `docs/19`): an
object may not be drawn where it covers the thing the player must read, and the desk's play band
(`x 120..380`, `y 40..230`) is empty by design and by gate. The callout is drawn OUTSIDE that band and over the
one surface the game's fiction is *about*.

**The fix (P8.1, next round).** The card is a panel, so it gets a rect like every other panel: it is placed in
the empty band the walk pages already use, its copy is wrapped to the glass's own 20-column grid, and a gate
asserts `no_callout_rect_overlaps_the_glass_or_the_applicant` for every text length the debrief can produce
(the longest is 96 characters, which is the one in the screenshot).

**Fixed in v130.18.** The panel is placed by `IncidentCard.DebriefPanelRect`, which is the same function the gate
`the_debrief_card_no_longer_reaches_the_glass` measures, and it hangs off (258, 236) y-up -- the band between the
applicant's head ink (which ends at x 149) and the CRT's bezel (x 256). The gate also asserts that the OLD anchor
(316, 214) still covers the glass, so the test cannot pass by accident if the copy is shortened some day.

## BUG-094 -- the wrap split words in five places (v130.18, the player's H32)

**What the player saw.** `CONTAIN` on one line and `ED` on the next, on the monitor: a hard split of a word the
game wrote as one. On a verdict, two words is a different sentence.

**Why it survived.** The project had FIVE wraps: `SweepScript.Wrap`, `IntroScriptRules.Wrap`, `LetterView.Wrap`,
`IncidentCard.Wrap`, and a private one inside `DeskEvidenceOverlay`. Two moved a long word, two hard-split it,
and one split it and carried the tail as if it were a word. Every one of them passed its own test.

**The fix.** `Core/Rules/TextWrap.cs` -- three cases, one implementation: fits / moves down whole / alone and
marked with `~`. All five call it. `every_surface_that_prints_shares_one_wrap` feeds the same string to three
surfaces and fails if they disagree; `wrapping_never_splits_a_word` walks all six nights' copy. The two older
gates that ASSERTED the hard split (`SweepScriptTests`, `IntroTests`) were rewritten, because a test that
protects a bug is worse than no test.


## BUG-095 -- the ending leaked onto every other screen (v130.19, found by the player on day 4)

**What the player saw.** *"I can't move to another night because finishing night one ends on being stuck on the
new run button if you approve everyone which does not work. But next day button does work."* And the screenshot:
NEW RUN drawn on day 4 of 5, and again on top of the night's ALARM card. Pressing it turned the monitor off and
did nothing.

**Why it survived.** `DeskBootstrap.ShowEnding` was one line: `Session.Finished && !_showingDebrief`. The run can
be over while something else owns the frame -- a night that the last decision raised, the day's own receipt --
so the ending was drawn over them. Worse, the branch order in `Continue()` *and* in the router meant the day
summary closed and `return`ed on a finished run, leaving NEW RUN as the only thing left with nothing behind it:
the button was wired to `Continue()`, which had no ending case at all.

**The fix.**
- `HudRules.EndingNow(runFinished, debriefOpen, daySummaryOpen, nightOpen)` -- one rule, asked by the bootstrap
  and by the gate, so a screen that is drawable and a screen that is reachable cannot disagree.
- `Continue()` answers the ending with `Restart()`. NEW RUN does what it says, and SPACE/ENTER/R all reach it.
- `Restart()` clears the night (an old alarm may not survive into a new run) and relights the desk.
- The router no longer lets R restart anything but a finished run.

**The gate.** `the_night_and_the_ending_never_own_the_screen_together` walks all sixteen combinations, plus the
frame from the screenshot: run finished, night still open. That one must NOT show NEW RUN.

## BUG-096 -- the card's controls answered nothing (v130.19)

**What the player saw.** *"I can't click any of the buttons on the card. I can click new run button which turns
off monitor and nothing happens."*

**Why it survived.** Two causes, both ordering:
1. The router handled the desk first -- `L`, `A`, `S`, `C`, `SPACE` and every hotspot were live behind a card that
   covers the screen. The card's own four objects were reachable only if the press survived that far.
2. The card's ALARM plaque was built as a HUD object with **no action**: `HudRules.Objects` created it,
   `HudRules.Hit` returned it, and `GameHudObjects.Act` had no branch for it and no `default:` -- so the press
   became nothing, silently. A control that is drawn like a button and answers nothing is the exact bug the
   player described.

**The fix.** The night (and the ending) take the keyboard and the pointer FIRST in `GameInputRouter`, and return:
1/2/3 answer, TAB is the manual, SPACE moves on once the night is answered, and every other key gets the deny
cue. `HudRules.HasAction` is the list of objects that do something; `Act` now has a `default:` that cues instead
of swallowing. The plaque is painted by `IncidentCard` and is no longer an object at all -- it is a light.

**The gate.** `every_control_on_the_night_card_answers_the_player`: every object the rules draw during a night
must be inside the page, live at 75 s, have an action, and be stacked in 1-2-3 order.

## BUG-097 -- the card's ink was under the contrast bar, and the gate did not look at it (v130.19)

**What the player saw.** *"Text is not very readable."* Measured off his screenshot: field `void` (4,5,7), ink
`paper_2` (84,80,72) -- a Rec.709 gap of 0.08 against a bar of 0.30 that the project has enforced since v130.4.

**Why it survived.** `EverySurfaceInkClearsItsOwnFill` measured four surfaces: the read-out, the CRT card, an idle
HUD plaque and the paper letter. The night's card -- the one panel the player has to read under a 75-second clock
-- was not one of them. **A gate is only as good as the list it is given.** The card also painted its type
straight onto the room, so there was no fill to measure even if someone had added it.

**The fix.** The card is a framed panel with a `panel` page; `paper` (0.814) for the copy, `warn` (0.678) for the
clock and the key, `white` on `steel_1` for the rows, `void` on `warn` for the plaque. Every pair the painter uses
is now a row in the ink gate -- **and the greeting chip was added in the same commit that painted it**, which is
the rule this round writes down: *any new painted panel joins the list in the commit that paints it.*

## BUG-098 -- the greeting ran out of its own chip (v130.19)

**What the player saw.** In his first screenshot, "ENRIQUE GALLARDO / SYSTEMS ADMINISTRATOR" crossed the LETTER
tab, and the "FISTS ON THE..." callout was clipped at the glass.

**Why it survived.** The greeting was two `DrawReading` calls printed directly on the room with a per-cell shadow
-- technique borrowed from the readings, which are meant to sit on the dark background. A name plus a role is up
to 30 cells; the left column is 14. There was nothing to overflow *from*, so nothing measured it.

**The fix.** A 112 px greeting chip (x 6..118, above the letter tray, clear of the play band at 120), and the copy
is wrapped into it by `Core/Rules/TextWrap` -- the one wrapper every surface in this game shares since v130.18.
The callout side of the report is `CalloutPlacement`, which already keeps the callout inside the frame.

**The gate.** `the_greeting_stays_inside_its_own_chip`: every name in the roster x four roles, measured line by
line against the chip's cell count, plus the chip's own clearance from the tray and the play band.

## BUG-099 -- the handover script was unparseable, and no gate looked at it (v130.20)

**What the player saw.** He downloaded the v130.19 bundle, pasted the block, and got this and nothing else:

```
At C:\Users\User\AppData\Local\Temp\hrd-130.19\HR-ZeroDay\orders\RUN-v130.19.ps1:1 char:1
+ <#
+ ~~
The terminator '#>' is missing from the multiline comment.
```

**Why it survived -- two gates, both green, both looking at the wrong file.**

1. `tools/check_powershell_syntax.py` globbed `scripts/*.ps1` and `*.ps1` at the repo root. Every round quoted
   its `PASS: 17 PowerShell file(s)` as proof. `orders/RUN-v<ver>.ps1` -- **the one file the player executes** --
   is in neither of those places, so it had never been parsed by any gate in any round.
2. `scripts/Build-Bundle.ps1` checked that the handover file's **name** carried this round's version (BUG-034) and
   that the paste block carried no hash (BUG-049). It never checked that the file's **contents** parsed.

Together those two facts shipped a bundle whose archive was perfect -- the hash I quoted matched -- and whose
first line of script was a syntax error. A handover is the one artefact whose whole job is to run.

**The fix.**
- The syntax gate globs the whole tree (`**/*.ps1`, `.git` excluded): 22 -> 24 files, and a new script anywhere
  is covered by default rather than by remembering to add its folder.
- `Build-Bundle.ps1` now extracts the archive it has just written and parses **every .ps1 inside the zip** with
  `[System.Management.Automation.Language.Parser]`, the same parser the player's console uses. A bundle whose
  scripts cannot be parsed is not written.
- The terminator is restored in `orders/RUN-v130.19.ps1` (kept in the tree for the record) and the round was
  re-issued as **v130.20** with identical game code.

**Both checks were proved by breaking the file on purpose**: with the terminator removed the syntax gate prints
`orders/RUN-v130.19.ps1:1 MissingTerminatorMultiLineComment ... FAIL`, and with it back, `PASS: 24 file(s)`.

**The lesson, and it is the third time this project has learned it in a different costume:** a gate is only as
good as the list it is given. v130.19's own bug log entry says it about the ink gate ("the card was not on the
list"). One round later the same sentence was true of the parse gate. When you add a check, the first question
is not "does it pass" but "which files did it actually open".

## BUG-100 -- the walk was on screen and every key went to a card underneath it (v130.21)

**What the player saw.** *"Getting to the 4th night walk nothing happens when I press any of the keys."* His contemporaneous screenshot was attached as `uploads/image-5.png` and showed `[WALK 1/11]` with `[SPACE] CLOCK OUT`, on the fourth night. Attachment basenames were later reused; that historical image is not preserved under a stable proof filename, so the current file at that upload path must not be substituted as evidence.

**Two faults, and the first one made the second one lethal.**

1. **Two full-screen screens were up at once.** `DeskBootstrap.Continue()` raised the night on the frame the day
   closed (`BeginNight(closedDay)`), and *then* opened the walk. Video evidence of the layering: the walk's page
   draws at sorting order **180**, the HUD that paints the night's card at **70**. So the alarm was underneath the
   receipt, alive, and running its 75-second clock in the dark.
2. **The walk swallowed every key it did not use.** Only SPACE/ENTER turned a page; `A`, `S`, `C`, `L`, `1`, `2`,
   `3` fell through to the desk behind a page that covers it. A screen that eats a key silently is
   indistinguishable, from the player's chair, from a game that has crashed.

**The fix.**
- `HudRules.NightMayBegin(walkOnScreen, walkWillOpen)` and `HudRules.WalkMayOpen(nightOpen)` -- the night and the
  walk are now mutually exclusive by rule, called by the bootstrap and walked by the gate.
- `DeskBootstrap` no longer raises the night when the day closes. It **remembers** the night is owed
  (`_nightOwed`) and raises it in `OnSweepFinished` -- the one place that knows the receipt has been read. A day
  with no walk raises it immediately, because nothing else is up.
- `BeginNight` refuses while the walk is on screen and leaves the night owed instead of dropping it.
- The router asks the night **first**, then the walk, then the desk -- on keys and on the pointer. The walk itself
  now answers every key it can see: SPACE/ENTER/RIGHT/D turn the page, LEFT/A/X/ESC buzz and say "there is
  nothing to edit on a receipt", and none of them reach the desk.

**The gate.** `no_two_full_screen_screens_are_ever_up_together` walks all eight combinations of walk / walk-will-
open / night and asserts the pair of rules, including the exact frame the player reported.

**The pattern, now named.** v130.19 was "the gate did not measure the card". v130.20 was "the gate did not open
the file". v130.21 is "the gate did not ask what else was on screen". Every one of them is the same failure of
imagination: the code did exactly what it said, and the game was in a state nobody had written a test for.

## BUG-101 -- the ending said nothing, and NEW RUN replayed the intro (v130.22)

**What the player saw.** *"In night 4, clicking next plays the game intro and goes back to day 1."* Below his log,
the same round was green: 272 tests, 0 errors, art pipeline OK.

**What actually happened, and it is not a crash.** His run had **ended** on night 4. `ShiftController.EndDay()`
calls `CheckDefeat()`, and `CheckDefeat` ends the run the moment `SyntheticsHired >= 3` -- so three synthetics
approved across the first four days is a run over, on the night the fourth day closed. What he then saw was the
ending's day summary, and after it the ending itself. Two faults made that unreadable:

1. **The ending never said it was an ending.** `GameHud`'s ending block printed four lines of numbers --
   `DISMISSED - TOO MANY SYNTHETICS HIRED`, days, calls, a verdict -- with no header, no reason in plain words,
   and one button labelled `NEW RUN` sitting where `NEXT DAY` had been all run. Read cold, that is a results card
   you click past.
2. **`Restart()` threw the player away.** It did `Save = new SaveData()`, which discards the whole save including
   `profile.introSeen`, the consent decision and both volume sliders. So the click after the ending replayed the
   intro -- the visible half of his report -- and, silently, re-asked the ethics notice and reset his audio.

**The fix.**
- `HudRules.EndingHeader()` / `EndingVerdict(...)`: the ending opens with `SHIFT OVER` and one sentence saying
  what happened -- `YOU HIRED ONE SYNTHETIC TOO MANY.` / `NOBODY TRUSTS THIS DESK ANY MORE.` / `FIVE DAYS. THE
  LINE HELD.` -- before its numbers. The three reasons come from `ShiftController.EndedByHiringLimit /
  EndedByTrust / EndedBySurvival`, so the sentence and the rule cannot disagree.
- `Restart()` keeps the profile and resets the run: a new run is a new run, not a new player.

**The gates.** `the_ending_says_the_run_is_over_and_why` (every outcome, the header, the one control) and
`a_new_run_keeps_the_player_and_resets_the_run` (introSeen, consent, volumes survive; day/counters do not).

**And the honest note.** The player asked for a night and got a defeat. The run he lost was lost by the rule as
written -- three hires in four days -- not by a bug, and the game is now going to say so on the screen instead of
making him guess. If three is too harsh a limit before day 5, that is a design change and it is his call, not a
silent one.

## BUG-102 -- the night's card printed every answer twice, and a click spent the day (v130.23)

**What the player saw.** *"Clicking anywhere in the screen while the alarm tab is opened brings me back to next
day button which goes to day 5. The texts looks scrambled and nothing can be clicked."* Plus his screenshot:
night 4, the alarm card, and every answer row printed twice, one copy smeared through the other.

**Fault one: two painters, two scales, one row.** `ObjectPlate.Draw` painted `"1  RESTORE OFFLINE"` at the desk's
1x cell in `white`; `IncidentCard.Draw` then painted the same label again at 2x in `void` on top of it. At 1x the
label is centred as `(452 - 18*5)/2 = 181`; at 2x as `(452 - 18*10)/2 = 136`. **45 px apart on row 1, 47 on row 2,
42 on row 3** -- measured, not estimated. The eye reads that as scrambled type. A darker second copy over a
brighter first copy on a steel plate is also the least legible pair in the palette.

Worse, the SAME rows existed in two lists: `HudRules.Objects` built them for the hit test, `IncidentCard` built
them again to paint. One painter is the fix:

* `HudObject.LabelScale` -- an object asks for its type size, and the one label painter centres AND scales from
  that number (`HudRules.AnswerLabelScale = 2`).
* `IncidentCard.DrawFrame` -- one function paints the whole night frame in one order (page, then its controls),
  called by `GameHudObjects.Paint` and by the gate. The card no longer paints the rows at all.
* `HudObject.Flat` -- the Field Manual key is type on the page, not a fourth answer plate.

**Fault two: one press did three things.** `AnswerIncident` set `IncidentOpen = false` AND opened the day's
summary. So answering the night closed the card, pre-opened the summary, and the very next press -- any press --
dismissed the summary and advanced the day. Read as a click bug; it was a state bug. Now:

* answering settles the night (`_incidentSettled`) and does nothing else;
* the card stays up and becomes a RECEIPT (`ALARM ANSWERED`, what it cost, how to go on);
* `DismissIncidentReceipt` is the only thing that opens the day's summary, and the router sends every press to it
  while the night is up;
* the alarm's clock stops on the answer (`TickNight` returns once settled), so a receipt is never a timer.

**And the card says where to press.** `PRESS 1, 2 OR 3 - OR TAP A ROW.` is part of the card's copy now. The rows
were always pressable; nothing on screen said they were answers, and the only thing that looked like a button
(the ALARM plaque) deliberately is not one.

**The gates** (277, from 274): `every_answer_row_prints_its_words_exactly_once` (paints the real frame with the
shipping atlas and palette, reads the ink back, and fails if a row's ink reaches outside its own label box),
`the_alarm_cards_rows_are_wide_targets`, `every_answer_is_painted_inside_the_page_it_belongs_to`,
`the_night_says_where_to_press_the_three_answers`, `an_answered_night_is_a_receipt_and_has_nothing_to_press`,
`the_press_after_an_answer_never_reaches_the_day`.

**Both new gates were proved red on the old code before being trusted.** Re-introducing the second painter:
`FAIL every_answer_row_prints_its_words_exactly_once: row 1 printed no words at all`. Re-introducing the old paint
order (rows under the page): the same failure. A gate that has never been red is not a gate -- and the two rounds
before this one shipped green gates over a broken screen.

**Why the offline preview did not catch it, and what replaced it.** `tools/comp/preview_night.py` is a SECOND
implementation in Python. It kept drawing a readable card while Unity drew a smear, because it never painted the
object layer at all. Evidence is now `RenderDump hudnight` / `hudnightreceipt`, which call the game's own
`IncidentCard.DrawFrame` with the Unity stubs and write `art/preview/night-live.png` and `night-receipt.png`.

## BUG-103 -- a run that ends still looked like a restart, and the alarm named none of its keys (v130.24)

**What the player said.** *"Clicking a choice now works on the alarm, but on day 4 I have to choose reject on all
of the ai or it will bring me back to day 1 then another is that clicking space bar or idk if there are other keys
are the possible ways to exit the alert tab."*

Both halves are the same complaint in two places: **the screen did not say what was happening.**

**Half one: it was not a restart, it was a defeat -- and nothing on the desk said so.** Measured, not argued: a
probe (`tools/Probe`) that refuses every applicant for a whole run gives

```
seed 1: rejected 11 -> DefeatedGhostQuota on day 3, trust 0
D1:H D1:H D1:H D1:H | day 1 closed: trust 62, quota False
D2:H D2:H D2:H D2:H | day 2 closed: trust 24, quota False
D3:H D3:H D3:H       | day 3 closed: trust 0, quota False
```

So refusing everything is not survivable forever: a human rejected is **-8**, a missed quota is **-6**, and trust 0
ends the run. And a run that ends returns to the ending -- which, after v130.22, says `SHIFT OVER` and why. What
the desk never printed is the number that ends it: **three synthetics hired**. `Hired 2/3` and `Hired 3/3 - RUN
ENDS AT THE NEXT HIRE` are now on the shift plate, every frame, in the same voice as the day and the subject.

**Half two: the card's keys were never all printed.** The manual's line named TAB and the rows were numbered, but
the ways OUT of the night were not written down anywhere -- and the receipt screen changed which keys worked
(TAB is spent) without saying so. The card's own line now reads `TAB: FIELD MANUAL -8S - KEYS 1 2 3 ANSWER`, and
the receipt's reads `PRESS SPACE, ENTER OR A CLICK TO GO ON. TAB IS SPENT.` One line per control, and every key
that does something is named on the screen that answers to it.

**Also fixed while measuring:** `desk-plate.png` exposed that the plate had no hire line, and the first draft of
the keys line collided with the manual's own line (two lines, one control, same words twice). Both were corrected
in the pixels before shipping, by looking at the render -- which is the only thing that has ever caught this class
of bug in this project.

## BUG-104 (v130.25) -- the top-left column printed three lines into two rows

The player sent a screenshot: the day line, `HIRED 2/3`, and the LETTER plate all in one 74 px column, with the
plate's top edge cutting through the hire count, and a pale panel behind the first two lines.

Three separate faults, all mine:
1. `ObjectPlate.DrawHud` still CALLED `DrawChip` for the greeting chip under a comment that said the chip was
   retired. The comment shipped; the call did not. (A comment is not a deletion.)
2. Three `DrawReading` calls shared two rows. `ReadY2 = 16` is the last row that clears `PlateY = 26`.
3. The column was sized for the LETTER plate's width (13 cells) because the readings were assumed to have to fit
   the plate's column. They sit ABOVE the plate, so the budget is the room to the play band at x 120: 21 cells.

Fix: `DrawReadBand` (a void strip behind exactly the type it holds, hugging the longer row), `DayHireLine`
(`D4/5 S2/5 HIRED 2/3`, 19 cells) and `PersonLine` (`MIRA VOSS  T62`, the score is the part that may not be cut),
`ReadCols = 21`, `LimitLine` on the quiet strip above the monitor at the limit, the day line lifted from `paper_2`
(0.32) to `textdim` (0.76), and the board's own line from `paper_1` (0.18 on 0.03 = 0.14 gap) to `muted`.
The double-reading of `HIRED n/3` (column + board) is now said ONCE, on the board.

Gates: `DeskReadTests.ReadingsClearThePlate` (band bottom, band right edge, play band), `ReadingsFitTheColumn`
(every line, including the longest name, measured in cells), and `NightCardTests.GreetingFitsItsChip` now measures
the readings that replaced the chip instead of the chip.

## BUG-105 (v130.25) -- a pad fired on button DOWN, so looking at one stamped a person

Every pad, the three night rows and the ALERTS plaque acted on `wasPressedThisFrame`. A player who pressed a pad
to see whether it was alive had already spent the decision.

New `Core/Rules/PointerRules.cs`: hover = over && !down; long press = over && down && >= 0.45 s; tap = released on
the same object && < 0.30 s -- and the tap is the ONLY commit. `GameInputRouter` now delivers down/up on both the
desk path and the night path, and `GameHudObjects` carries `Pressed`/`HeldSeconds` into the model.

Three looks, measured, not argued (`DeskReadTests.HoverLifts`): every object's fill must be brighter hovered than
resting, and never darker when chosen. That gate found what the eye had been calling "hover doesn't do anything":
REJECT's hover was its own idle, CONTINUE's chosen step equalled its hover, ALERTS' chosen step was DARKER than
its hover, the night's rows were steel_2 in all three states, and ALERTS/HELP/flag tabs went DIM when pointed at
(`paper_0`, 0.108, under the plates' 0.204). All five fixed. A held plate is also drawn INSET (`DrawnHeld`), so
hold is a different shape from hover, not just a different shade.

## BUG-106 (v130.25) -- the ALERTS panel was never on the screen

Found while fixing the player's "alert tab" report, and it is the most serious of the three. `HudRules.Objects`
removes the desk while the panel is open and draws a single CLOSE plaque. `DeskBootstrap.SecurityPanelModel()`
builds the whole panel -- rating, the three parts that add up to it, the bar, the day's alerts -- and NOTHING
painted it and nothing called the method. So pressing ALERTS greyed the desk down to one button and showed an
empty corner: the player's "it greys out all the choices", literally.

Fix: `Game/Desk/AlertsPanel.cs` paints the model the rules built (no number decided in the painter), inside
`ObjectPlate.DrawHud` so the offline dump and Unity draw the same pixels. The panel's rect lives in `HudRules`
(`PanelX/PanelY/PanelW/PanelH`) because the CLOSE control inside it is an OBJECT, and the object and the frame
must not be two copies of one rectangle. Also fixed on the way: the card and the object layer were BOTH printing
the manual's key (two strings crossed through each other), and the answer prompt printed on the key's own row
with the manual open.

Gates: `DeskReadTests.NeverADeadEnd` walks 64 reachable desk states and fails if any draws no pressable object;
`HudTests.OverlaysSuppressTheDesk` now allows the popup its own controls and nothing else.

## BUG-111 (v130.28) -- the letter page with nothing on it

The player's contemporaneous screenshot measured out as 847 x 450 px of exactly `#f2e8d5` inside the
dark frame of the desk: **one colour edge to edge, 0.00% ink, and not even the 1 px paper-dim border the page
has always drawn.** Its original attachment path (`uploads/image-1.png`) has since been reused; the matching historical image is not preserved under a stable proof filename and the current file at that path is unrelated. That last detail is the diagnosis. A page whose glyphs failed would still show its rule and
its border; a page that is uniformly cream is a sprite wearing the fill it was created with, because the paint
never reached `SetPixels32`.

It never reached it because of the failure path itself. `Repaint` guarded `buf == null || inked == 0` by asking
**the same painter, with the same glyph source**, to print `THE PAGE COULD NOT BE PRINTED.` -- so a missing or
empty glyph source produced null twice, `SetPixels32(null)` threw inside Unity's binding, and the texture kept
its blank fill. The guard existed and could not fire.

Fix: `LetterView.FailurePage(w, h, fill, ink)` draws the sheet from numbers alone -- fill, rule, and a crossed
band -- touching no glyph, so it cannot return null. `GlyphsOnThePage` is `-1` when the page failed, because 0
is a legitimate count for a blank sheet and the two must not be the same number.

Gates: `LetterViewTests.AFailedPageIsNeverABlankSheet` measures the sheet the way the eye does -- distinct
colours and the share of the sheet in ink (19.6% now, 0.00% in his screenshot) -- and runs with no glyph source
at all, which is the state the old fallback died in.

## BUG-112 (v130.28) -- "I can't click read letter": the CRT's prompt was a power switch

The tube's card ended with `> READ LETTER` (`MonitorScreen.cs:204`). A tap anywhere on the glass called
`bootstrap.ToggleMonitor()` (`GameInputRouter:543-546`) -- the power switch. The line that told the player to
read the letter was the control that switched the tube off, and its keyboard twin is the same complaint from
the other hand: "Pressing F only makes the monitor flicker, how do I check emails?"

Fix, both halves. The prompt names a key that works (`L OR LETTER PLATE`), and a tap on a LIT tube while a
letter can still be read opens the letter; the power switch keeps `F` and takes the tap whenever the letter is
not openable, so the tube can still always be switched off. `DeskBootstrap` now exposes `MonitorLit` and
`LetterReadable` so the screen that offers the letter and the method that opens it cannot disagree.

Gates: `MonitorScreenTests.TheTubesPromptNamesAKeyThatWorks` -- the first version of it passed vacuously (it
only looked for lines beginning with `>`, which the fixed prompt no longer is), so it now finds the card's
letter line by its subject, refuses to pass if there is none, and fails on either shape: a `>` prompt naming no
key, or a letter line naming no key. Verified by putting the old string back: `FAIL glass_prompt_is_not_a_control`.

## BUG-113 (v130.28) -- "I can't click help": the flag had no painter

`DeskBootstrap.ToggleHelp` set `_helpVisible`, `GameHudObjects` carried it into the model on every frame and
`GameInputRouter` bound `H`, and **nothing read the flag to draw anything.** So HELP greyed the desk down and
showed the desk it had greyed. The `grep` that found it -- every read of `HelpVisible` -- returned three
writes and no painter.

Fix: `Game/Desk/HelpPage.cs` owns the whole surface -- two pages of ten lines, every line inside 31 columns,
each page printing its own key row last (`X DESK   A PREV  D NEXT  1/2`), painted through the same `TextPanel`
pen as the letter and the CRT. `HudRules` emits exactly one object while it is up (a `CLOSE PAGE` plate in the
LETTER plate's own rect) and returns early, so nothing behind it is pressable; `A`/`D` turn the pages; `H`/`ESC`/
`X` leave. If the painter ever inks nothing, the page says so in words rather than going blank.

Gates: `HelpPageTests` -- 5 checks against the real 480x270 buffer, the real atlas and the shipped palette:
both pages ink inside the paper, the longest line is 31 of 31 columns and every page is within 11 rows, each
page prints its own way out on its last row, HELP leaves exactly one pressable object and it is in the LETTER
plate's rect, and every full-screen state (4) has something pressable with a real action.

## BUG-111 (v130.29, third attempt) -- THE PAGE WAS NEVER PAINTED AT ALL, and the measurement was in his own screenshot

v130.28 fixed a real hole (a failure path that could fail the same way as the thing it replaced) and the page
came back blank anyway. The second screenshot measured **381,150 cream pixels and 0 ink -- byte for byte the
same page as the first.** So the theory was wrong, and the identical number was the proof: nothing about the
text had changed because the text was never the thing failing.

What the same pair of screenshots proved instead: the HELP page, sent in the same message, rendered perfectly.
Help is painted into the HUD's own texture. The letter painted into a SpriteRenderer of its own, sized
`456x246` from `LetterLayout.TextRect()`, created through `Sprite.Create(_tex, ..., 16f)` and placed by the
scene builder. On the player's machine that sprite drew its fill and none of its texture. Three rounds of
reading the letter's own code could never have found it, because the letter's own code was right.

Fix: **the letter no longer owns a renderer.** `LetterView.Paint(buffer, w, h, palette, glyphs)` fills the
buffer the HUD hands it, `HudModel.LetterPage` carries the open page, and `GameHudObjects.Paint` draws the
page and then the page's own controls over it (a page is the background; controls are painted last). One
buffer, one SetPixels32, one place a full-screen page can fail -- the path the player has confirmed works.

Gates: `LetterViewTests.TheLetterIsDrawnByTheHudAndNotByItsOwnSprite` asserts the architecture (a `Paint`
that fills a caller's buffer, returns its glyph count, and no private `Texture2D`), because the architecture
IS the fix. Any future change that gives the letter a private sprite again fails it.

## BUG-114 (v130.29) -- A DESK WITH NO BUTTON FOR THE THING THE GAME IS ABOUT

The player: *"We have no actual button to the letter? Don't forget this is a mobile game and implement mobile
necessary features."*

Two faults, both invisible on a keyboard. (1) The LETTER plate at `PlateX/PlateY` says LETTER until the page
opens, at which point the object list returned early and the plate was replaced by CLOSE FILE **in the same
rect** -- so the control that opens the letter existed only while the letter was closed, and nothing on screen
said how to open it. (2) The open letter printed `X DESK   A PREV  D NEXT`, and **A, D and X are keys.** On a
phone two of those three are words with no control under them; the page-turn gesture did not exist as a
tappable thing at all.

Fix: `HudId.PrevPage` / `HudId.NextPage`, two 32x12 pads drawn on the sheet's own bottom-right corner
(`392,240` and `428,240`) -- the one band that is clear of the prose (ends y 232), the stamps (x 6..160) and
CONTAIN (x 6..80) in every letter state. They drive the same `LetterTurn(delta)` the keys drive, so the printed
line and the pads cannot drift. PREV is drawn DEAD on sheet 1 and NEXT dead on the last sheet (grey means dead;
it never vanishes), and a press past the end is the deny cue, not silence.

A first draft put them at the page's foot and then on the spine under the flag tabs; the overlap gate and the
render each caught a draft, which is why the final numbers are the corner. A wider "always-on action bar" was
tried and **abandoned**: this game's accepted design is that a full-screen page owns its screen, and nine
existing gates said so in one run (`no object without an action, no action without an object`, the night
card's, the ending's, the debrief's). The pads belong on the page, not on top of the game.

Gates: `LetterViewTests.APhoneCanTurnAndCloseTheLetter` walks the real object list for a two-sheet letter and
asserts both pads exist, sit on the canvas, overlap nothing, are dead exactly where they cannot act, and that
something answers them (`HudRules.HasAction`).

## BUG-115 (v130.29) -- THE HANDOVER SCRIPT FAILED A CORRECT BUILD, AND THE GATE READS ITS OWN SOURCE

`gate-v130.28.log` printed `FAIL the CRT still prints the bare prompt that was the power switch (BUG-112 back)`
on a build whose CRT reads `L OR LETTER PLATE`, and 302 green tests on the same commit. The check was
`Select-String -Pattern '"> READ LETTER"'` against the whole file -- and the fix's own explanatory comment
quotes that string. **A gate that searches comments cannot tell a fix from the bug it describes.** It now
matches the code (`LineSpec( "> READ LETTER"`), so the comment is free to explain.

The lesson is not new (orders/09: a check that passes because it never ran is not a check) but the direction is:
a check that FAILS because it read a comment is just as blind, and it costs the player trust in every other
line of the log.

## BUG-116 (v130.30) -- THE HELP PAGE PRINTS "A PREV  D NEXT" AND A PHONE HAS NEITHER KEY

The help page is TWO pages. Page 1 ends `X DESK   A PREV  D NEXT  1/2`, and on the build the player holds the
only way to reach page 2 is the `A` and `D` keys. Standing order 42 has said since v130.16 that *a key is a
shortcut, never a control*, and this page was written after that order, by the same hand that added the letter's
own turn pads in v130.29 for exactly this reason. The letter got pads; its neighbour did not.

Why no gate caught it, which is the part worth keeping: `ThePageCoversTheDeskWhileItIsUp` asserted that HELP put
**exactly one** object on the screen -- CLOSE PAGE -- and it asserted it for a good reason (a press meant for the
page must never reach the applicant behind it). That assertion was true and it was the bug's cover: a page with
one control cannot grow a second one without failing a gate, so nobody added the second one. **The rule was
"only the page's own controls", and a gate that says "only one control" is a different, wrong rule that happens to
look stricter.** The gate now forbids desk ids and requires every object present to be a page control that is
pressable and answered -- which is what the standing order actually says.

Fixed: `HudId.HelpPrev/HelpNext` are drawn in the letter's own turn-pad rects (`TurnY 240`, `TurnW/H 32x12`,
`TurnPrevX 428`, `TurnNextX 392`), dead at each end and never absent; `GameHudObjects.Trigger` answers them with
`HelpPageTurn`; `HudModel.HelpPageCount` carries `HelpCopy.PageCount` into Core, because Core must not reference
the Game assembly (the compile caught the first draft trying to read `HelpCopy` from `HudRules`); and
`DeskBootstrap.HelpPageTurn` now clamps the ceiling instead of only the floor, which it never did despite the
summary above it claiming the painter would.

Gates: `HelpPageTests.EveryPrintedKeyHasAPadOnThePage` -- page 1 must draw a pressable NEXT and a dead PREV, the
last page the reverse, and every one of those pads must have an action; the letter's pads are asserted in the same
gate so the class cannot regress one page at a time. It failed three times on the way in (drawn with no action,
`HasAction` not knowing the new ids), which is the only proof that matters that it is not vacuous.

## BUG-117 (v130.30) -- A FIELD THE SCENE BUILDS AND NOTHING DRAWS THROUGH

`MonitorScreenView.monitorLayer` was a public `GameObject`, assigned once in `Initialise(controller, monitor, ...)`
and read by no line in the project. The whole-tree audit (DEAD_UI) found it; `grep` confirmed two hits, the
declaration and the assignment. It is BUG-111's shape exactly -- a thing carried around on the assumption that
something downstream consumes it -- and the assumption was never true: the glass is positioned by
`_sr.sortingOrder = monitorLayerData.sortingOrder + 1` from the shipped layout JSON. Deleted, with the argument
kept and discarded explicitly (`_ = monitor;`) so the audit stays quiet and the reason is in the file.

## BUG-118 (v130.30) -- SIX PAINTED NUMBERS THAT COULD NOT REPAINT, AND A SIGNATURE NOBODY CHECKED

`GameHudObjects.Signature` decides whether the HUD redraws at all. Eleven model fields that reach the screen were
not in it: `DayCount, SubjectCount, Hired, HireLimit, LetterAvailable, EvidenceOpen, IncidentSettled,
IncidentReceipt, LetterPageIndex, LetterPageCount, FlagCount`. The worst is `LetterPageIndex` -- added by
v130.29 and left out of the signature in the same commit, so the new NEXT pad would have changed a number no
painter read, and the page would have stood still while the pad reported the press. That is BUG-105's class for
the third time. It has now happened often enough that hand-maintaining the list is the fault, not the oversight.

Gates: `HudTests.EveryModelFieldThatChangesTheScreenRepaints` reflects over `HudModel`, keeps the fields some
non-`HudRules.cs` file actually reads, and requires each to appear as `m.<Name>` in `Signature`. First run: 11
names. Verdict on those eleven -- eight are painted and were added; `AutoAdvance` was assigned every frame and
read by nothing (deleted, with the write in `GameHudObjects`); `FlagArmed` was never assigned anywhere (deleted).
Both deletions are commented in `HudRules` so they are not "helpfully" restored.

## BUG-119 (v130.30) -- THE PAPERWORK DOC SAID "NOT YET WIRED TO INPUT" FOR FIFTEEN VERSIONS

`docs/17-paperwork-mechanic.md` and `orders/07-THE-REPO.md` both described the letter as built but **not yet
wired to input**. It has been wired since v130.5 (`L`, `X`, `1`-`5`, `A`/`S`/`C`) and touch-turned since v130.29.
The code was right and the paperwork was wrong, which is the direction that costs the most: the next round reads
the doc, believes the feature is unbuilt, and builds it again. Both corrected. The audit's DRIFT class exists to
find this and did not, because it looks for identifier-level drift and this was prose -- recorded here as a
limitation, not fixed by a gate (a doc claim cannot be machine-checked without rewriting the doc as data).


## BUG-120 (v130.31) -- THREE CONTROLS THE RULES DREW, THREE GATES BLESSED, AND NOBODY PAINTED

He could not tap NEXT on the help page. It was not on the screen.

v130.30 added `HudId.HelpPage`, `HelpPrev`, `HelpNext`, put them in `HudRules.Objects`, taught `IsLive` and
`HasAction` to answer them, and wrote a gate (`EveryPrintedKeyHasAPadOnThePage`) that walks the object list and
asserts all three are drawn, pressable exactly where the turn is legal, and answered. Every one of those
assertions passed. `GameHudObjects.Paint` painted the page with `HelpPage.Draw` and **returned**, exactly as it
had since v130.28 -- and the letter, one branch below it, had been drawing its page and then its pads since
v130.29, with a comment saying why ("controls are always the last thing painted").

**The class, stated plainly: a rules test cannot see a painter's early return.** Four rounds of gates asked
whether the RULES were right, and they were; the fault lived in the one place no test could reach -- a branch
inline in a MonoBehaviour's `Paint`.

Fixed, and made structural rather than remembered:
* `GameHudObjects.PaintPage` -- the page branch is now a public static FUNCTION, so a test can call the code the
  game runs. A branch that cannot be called cannot be tested.
* `PageSurface.Compose` (Game/Desk/PageSurface.cs) -- content first, then `ObjectPlate.DrawObjects`. There is one
  place in the game that does this, and both pages go through it.

Gate: `EveryPagePaintsItsControls` paints each page through `PaintPage` and counts pixels inside the rect of every
control the rules drew. A drawn control owns its own fill; a missing one leaves the paper there. It is the only
test in this project that would have failed on the build the player was holding.

## BUG-121 (v130.31) -- EVERY CONTROL IN THE GAME HAD TO BE SIZED BY ITS OWN WORDS

Found by a new gate, not by a screenshot. `EveryControlLabelFitsItsBand` measures each label against the plate it
is drawn in: a 5 px glyph and its 1 px advance is 6 px of type per character, so a label needs 6n + 10 px of plate
to clear its own frame by 2 px either side. Its first run: **ALERTS printed 30 px of type inside a 32 px plaque** --
a label touching its own border on both sides. That is the same fault as a reading wider than its band, and it had
survived every round because every round measured the pair its bug was about.

The plaques are 38 px now (ALERTS x 396..434, HELP x 438..476, both on the frame's 4 px margin and clear of the
play band at x 380). The flag tabs are 13 px wide and moved clear of the prose, which starts at x 20: at 18 px they
were printing 4 px into the first letter of every line, which is the smear in his screenshot.

## BUG-122 (v130.31) -- THE PAGES TOLD THE PLAYER TO USE A KEYBOARD

The letter's last row read `X DESK   A PREV  D NEXT  1/3` and the help page's read the same, on a game the player
plays on a phone, directly above pads a thumb can press. Standing order 42 has said since v130.16 that a key is a
shortcut and never a control; the copy had never been held to it.

Both now read `CLOSE   PREV   NEXT   1/2`. The gate (`PagesNameTheirPadsNotTheirKeys`) fails on `A PREV`, `D NEXT`
or `X DESK` anywhere in a page's copy -- and fails in the other direction too, if a pad is on the page that the copy
does not name. The second half is what caught the next fault before it shipped (BUG-125).

## BUG-123 (v130.31) -- "WE HAVE A 1 2 3 4 5 BUTTONS ON THE LEFT SIDE WHICH I'M WONDERING ABOUT"

He was wondering because the page never said. Five black tabs with a numeral on them, printed on top of the letter's
own prose, and not one word anywhere about what they flag. The options have carried labels since v130.5 --
"ASKING FOR MONEY / FEES" and four more -- and the page printed none of them.

Fixed without spending a row, because the page does not have one: the budget is 11 rows and every row is spoken for
(title, rule, five of prose, gap, sign-off, prompt, way out), so a five-line legend would have cost two lines of the
letter on every sheet. The PROMPT ROW names the flag the player is on instead -- `1 ASKING FOR MONEY / FEES` -- and
returns to `> FLAG WHAT IS WRONG` when he lifts off. One row, no budget, and the answer arrives at the moment he
asks the question.

## BUG-124 (v130.31) -- THE CORNER WAS TRIED, AND THE RENDER SAID NO

He said "There is no tap close page button on the top left". The button existed in the rules and was never painted
(BUG-120), so the honest fix was to give him what he looked for: CLOSE at the paper's top-left, 16,16. The render of
the LETTER with that change put the plaque straight through the letterhead -- `CLOSE FILE  LETTER  MARIA SANTOS` --
which is **the exact fault in the second screenshot he sent**, where a black plaque cuts the letter's title in half.

Measured: at 2x type the title's first row starts at y 20, a 12 px plaque at y 16 lands on it, and the page has 10 px
of spare height in its whole 11-row budget. There is no free corner. So the exit is the LEFT-MOST control on the one
control row, on every page -- the only band on a full-screen page that carries no copy in any state. He was not asking
for a corner; he was reporting an empty screen.

## BUG-125 (v130.31) -- THE COPY NAMED A PAD IN A PLACE THE PAD WAS NOT

Self-inflicted, inside the same round: with CLOSE moved to the corner, the letter's footer still printed
`CLOSE   PREV   NEXT` while drawing only two pads. The gate that names pads in copy (BUG-122) caught it in the other
direction. The footer is now built from what the row draws. Recorded because it is the round's own lesson one layer
down: **copy that promises a control is a control bug**, whether the promise names a key or a place.

## BUG-126 (v130.31) -- THE ONE UNREADABLE PAIR IN THE GAME WAS THE ONE THAT EXPLAINED WHY

The colour study, measured over EVERY pair the game prints rather than a sample: **95 pairs, worst 3.13** (REJECT
idle, `void` on `amber_3`). One pair was under the floor -- a DEAD control's words: `steel_3` (luma 0.066) on its own
`steel_0` fill (0.005) = **2.10**, and 1.79 against its own 1 px border. So the only control whose words say "not
now, and here is why" was the only text in the game a player could not read.

It is `muted` now: 4.48 on the same fill, three steps above `steel_3`, still plainly dimmer than a live pad's white
(10.77). A dead control keeps the dimmest FILL in the game and no longer keeps the dimmest words.

Why it survived three UI passes: the gate that was supposed to protect it demanded the dead pad be QUIETER than a live
one -- "grey means dead" implemented as "grey means invisible". It now enforces a contrast CAP (the dead pad may not be
louder than a live one can be) AND a 3.0 FLOOR, so legibility cannot be traded away for quietness again.

## BUG-127 (v130.32) -- THE DESK'S PADS WERE PAINTED ON THE LETTER, WHICH IS THE THIRD TIME HE SAID SO

His words: "contain, reject, and approve is still visible in the Letter tab", and, of the copy under the prose,
"unclickable text prev and next while also having an actual button".

Both sentences are the same defect: **two kinds of thing in one band**. `HudRules.Objects` added APPROVE, REJECT and
CONTAIN in letter mode on purpose ("read, flag, stamp, that is the whole gesture") and they land at y 212..264 -- the
page's prompt row and its control row -- so CONTAIN's plate printed *under* the word PREV while the two stamps covered
the bottom-left of the sheet. Above them, the page printed its own controls as a 2x row of type, `CLOSE   PREV   NEXT
1/3`, which the painter then covered with three 1x pads.

The fix is a rule, not a move: **a full-screen surface owns the screen.** No desk object may draw or accept a press
while a page is up (the help page and the night already obeyed it; the letter now does too). A page's objects are its
own controls -- CLOSE FILE, PREV, NEXT, and its flags. The stamp is one press of CLOSE FILE away, on the desk, where it
lives. And the page prints no copy of its controls at all: the copy row is deleted, `TurnRow()` returns the empty
string, and the sheet number moved onto the rule (`--------------- 1/3`).

Measured, in the render this round's harness makes: the three pads are gone from the page, and both pads of the copy
("PREV", "NEXT") exist only as plates.

## BUG-128 (v130.32) -- THE FLAG SPINE WAS STANDING ON THE PROSE, AND THE TABS HAD NO NAMES

His screenshot's first line reads `EAR [NAME].`: tab 1 is on the D. The tabs were 13x13 at x 6..18, the paper starts at
x 14 and the prose at x 20 -- so a tab was half off the sheet and its right edge touched the first letter of the line.
And they printed `1 2 3 4 5`: five unlabelled 13 px boxes, the thing he has now reported three times ("a control that
has a name prints it").

The spine is a gutter now: 24x20 tabs (a thumb, not a cursor) at x 14..38, from the first prose row, naming their own
flags -- **MON / PRE / TEM / REF / SIG** for the five shipping flags. The prose starts at canvas x 55 and wraps to 28
cells. The word table is three letters because that is what the band holds; a gate asserts every shipping flag
resolves to a complete word, so a truncation (`MON~`) fails like a digit does.

## BUG-129 (v130.32) -- THE LETTER'S PROSE WAS PAINTED IN THE MONITOR'S INK

Measured on his screenshot and then on this round's own first render: "I HAVE REVIEWED YOUR REQUIREMENTS" is pale blue
on cream. `PaperInks()` -- the paper's own palette remap, written in v130.6 -- was applied to the paper's FRAME and
never to the words: `Paint` handed `TextPanel` the HUD's glyph source, which carries the CRT palette, so every key the
page prints resolved to the monitor's near-white. The Python preview never showed it because the preview applies
`PAPER_INKS` itself; the game did not.

The painter builds its pen from the paper inks, every paint. This is the reason `PageDump` exists: a preview that
prettifies what the painter does hides exactly this class of fault.

## BUG-130 (v130.32) -- THE LETTER PAGE DID NOT SWALLOW KEYS OR PRESSES

The help page has been a mode since BUG-112. The letter had not: `A` reached the desk as APPROVE *and* means PREV on a
page, so a player turning back a sheet **stamped the applicant he had not finished reading**; a press that missed a pad
fell through to the monitor's power switch, the lamp and the applicant's hotspots. `GameInputRouter` now has the same
branch for the letter that the help page has -- A/LEFT is PREV, D/RIGHT is NEXT, 1..5 tick a flag, L/X/ESC close, and
every other key answers with the deny cue instead of doing something behind a sheet. `DispatchPointer` swallows what the
page's objects do not take, with one predicate for both pages.

The gate that could not have existed at v130.31: `PageTests.EveryPaintedPadAnswersAtItsOwnCentre` drives the router's
own `EncodePressForTest` -- its real screen->canvas->hit path, extracted rather than copied -- at the centre of every
live pad on both pages at three window shapes.

## BUG-131 (v130.32) -- THE SHEET WAS THE SCREEN

The letter was painted into the full 480x270 buffer, so the cream ran to all four edges and the desk around the page
was gone -- while `LetterLayout` said 456x246 at (12,12) and `TextRect` inset it by 8. The paint had drifted from the
layout for versions because nothing measured a frame; the control band was the last 26 px of the *screen* rather than
the sheet's bottom margin.

The page is painted at the sheet's own size and composited at the sheet's rect. `PageTests.TheSheetIsASheetNotTheScreen`
paints into a cleared buffer and asserts the painted extent IS the sheet's rect: one pixel outside and the desk is being
covered.

## BUG-132 -- the gate that could not run printed a Traceback, under a green tick

The player's v130.32 log, `==> front door room: sprites + composite`:

```
  [ok]   room sprites palette clean
SKIP: Pillow is not installed, so the sprites cannot be built here; ...
    (could not run: Traceback (most recent call last):)
```

Three faults in one block, and every one of them is in the GATE, not the game:

1. `make_menu_composite.py --check` is a pure-arithmetic geometry gate (`BUG-041` says so in its own header) and it
   still died on `ImportError` when it touched a sprite file. It reported "could not run" for a check that needs no
   pixels.
2. `Test-ArtPipeline.ps1` had a `$py | Out-Host` for the FIRST python call only. Every other check let the tool's
   stderr fall straight into the player's log, so one Python traceback printed as the last line of a passing section.
3. `make_sprite_manifest.py --verify` had no `ImportError` path at all, and `W` -- the warning function the manifest
   line calls -- **did not exist in the script**. Under `$ErrorActionPreference = 'Stop'`, that line is a terminating
   error: the art gate would have DIED on the one machine that lacks Pillow, three lines after reporting PASS.

**The rule: a gate has three outcomes, and all three must be printed in words.** PASS (green), FAIL (red, and the
exit code says so), and COULD-NOT-RUN (a SKIP line, exit 3, and the script's summary must say the run was PARTIAL).
A traceback is none of the three -- it is the gate leaking its own plumbing into the player's evidence. `exit 3` is
the contract; `SKIP()` counts itself so `ART PIPELINE OK, PARTIAL -- n check(s) could not run here` cannot be
mistaken for a full pass.

**Found while fixing it:** `art_palette.py --check` ran TWICE in a row, the identical six lines, so every log printed
the same PASS twice. That is the same class of fault from the other side -- a gate that reports more work than it did.

## BUG-133 -- the doubled palette check, and a log where "PASS" appears twice

`Test-ArtPipeline.ps1` ran the `one palette: the desk kit -> the front door materials` section twice, byte for byte,
because the block was pasted twice at some point between v120 and now. Nobody saw it because a duplicate PASS reads
like thoroughness. It is deleted; one section, one verdict.

## BUG-134 -- the letterhead `M` is not an `M` (a 5 px `M` needs all five columns)

Look at the letter's first word at 1x and the `M` of `MIRA VOSS` prints as a two-stroke `A`:

```
#...#     .....      the M in the atlas is correct (all 5 columns used, 2 rows in)
##.##     ..#..      but at 5 px the two inboard strokes land on the SAME
#.#.#     .#.#.      columns as the A's legs, and the eye resolves it as an A
#...#     .###.
```

It is not a raster fault: `M` and `A` are drawn exactly as `tools/art/make_font.py` defines them, and
`MonitorScreenRaster` composites them pixel-perfect. The defect is that **`M` and `A` share their middle rows.** A
5-wide `M` has to differ from an `A` in the one place the eye looks -- the middle -- so the inboard strokes are moved
into rows 0..1 only (a true `M` valley) and the `A` keeps its crossbar row. The gate that should exist: every pair of
uppercase glyphs must differ in at least three of their seven rows, and no glyph may be one pixel from another
(`make_font.py --check`, added this round). Consumers: the letter's letterhead, the help page's body, the CRT card,
every object plate, the walk's pages -- the whole game prints with this one atlas.

## BUG-135 -- every word on a plate was welded to the next: the pen had no gutter

`CLOSE FILE` printed `CLQSE FILE`. `FINDING THINGS` printed `FINDLNG THINGS`. The cause was one number:
every text painter in the game advanced by `glyphs.CellW` -- the glyph's WIDTH -- so at 2x each glyph touched the
one after it, and the eye merged them:

```
CLOSE   at CellW (5)    CLOSQ      the S's lower arc and the E's spine share a column
CLOSE   at Pitch (7)    CLOSE      a 2 px gutter, which is what the font was drawn for
```

**The rule: a font has a CELL (the glyph) and a PITCH (the pen's step), and they are different numbers.** The atlas
declares `cellW: 5, pad: 2`; `MonitorScreen.LetterGap` is 2. `IGlyphSource` grew a `Pitch` (defaulting to `CellW`,
so a test double behaves exactly as before), the atlas source returns `CellW + LetterGap`, and every painter steps
by it: `HelpPage`, `AlertsPanel`, `IncidentCard`, `ObjectPlate`, `ScaledGlyphs`.

**And a plate's label is not prose.** `HudRules.ControlRow.BandFor` sizes a band at 6 px per character (a 5 px glyph
and a 1 px advance), which is where `CLOSE FILE`'s 70 px comes from. A label painted at the prose pitch is 69 px of
type in a 70 px plate -- no air, its own frame touching the L. So there are TWO steps in this game and both are now
named constants that the painter and the gate both read: `ControlRow.LabelPitch` (6) for anything printed on a plate,
and `IGlyphSource.Pitch` (7) for prose on a page.

**The gates that were measuring the wrong one.** `EveryControlLabelFitsItsBand` measured `label.Length * CellW` and
passed a 69 px label inside a 70 px plate; it now measures at `LabelPitch`, which is what caught `ALERTS` at 35 px
inside its 38 px plaque (now 46). `NightCardTests.every_answer_row_prints_its_words_exactly_once` measured the drawn
box at 5 px a cell and then called the painter's own 216 px of ink "a second copy of the words"; it measures at the
painter's pitch now.

**Why this survived eleven versions:** every gate asked ABOUT the font (does every glyph exist, is the atlas
palette-clean, do the metrics load) and none asked what two adjacent glyphs LOOK like. A word is not a list of
glyphs; it is a list of glyphs with air between them, and the air is a number somebody has to own.

## BUG-136 -- the art gate died on a Pillow-less machine, and printed the traceback as its answer

The player's v130.33 log, in full, for the art gate:

```
==> menu room (front door)
    SKIP: Pillow is not installed, so the sprites cannot be built here; ...
  [ok]   room sprites palette clean
  (could not run: Traceback (most recent call last):)
```

and **nothing after it**. No font gate, no audio gate, no intro gate, no layout checks. One Art Pipeline run, one
green tick, and the suite was over -- because the gate did two wrong things at once.

**One: a tool was allowed to decide its own exit.** `scripts/Test-ArtPipeline.ps1` piped python's stderr straight
into the log (`2>&1`) and then read `$LASTEXITCODE` as if the tool had answered. So a Python crash -- a stack trace,
not a verdict -- was printed in the same grey as real output, and `check_python`'s "exit 3 = could not run here"
convention (which every other tool in `tools/` already obeys) was never consulted. A traceback is not a result.

**Two: `make_menu_composite.py` ran `LAMP_INK = lamp_ink()` at IMPORT time.** That call reads `art/kit/menu/lamp`, so
without Pillow `Image` is `None` and it died with

```
AttributeError: 'NoneType' object has no attribute 'open'      tools/art/make_menu_composite.py:169
```

before `main()`'s own Pillow guard -- added in v130.32 for exactly this reason -- could ever print its counted SKIP.
The guard was in the wrong place: it protected the function, not the model. `lamp_ink` is now built lazily
(`lamp_ink_cached()`) from `light()`, the only caller, so `--check` is pure arithmetic and needs no pixels at all.

**Three, found while proving two: `preview_intro.py --check` also required Pillow** and returned 2 with the words
"Pillow required". The intro check is `IntroScriptRules` arithmetic -- beats, lengths, wrap, the 25 s budget -- and
it was gated behind a library it does not use. It now loads the atlas JSON (which is what actually decides whether a
character can be painted) and renders nothing unless asked for a sheet.

**The fix in the gate:** `Invoke-PyGate($label, $pyArgs)` runs a tool with `2>&1`, prints every line of its output
indented in grey under the section heading, and converts *traceback + exit 1* into a counted SKIP that returns 3
(`check_python`'s contract, not a fourth outcome name). All 13 python call sites in the gate go through it, so there
is no longer a place where a tool's stderr can print as if it were its verdict. Exit 3 is summed and the gate ends
`ART PIPELINE OK, PARTIAL -- 1 check(s) could not run here and are NOT a verdict on the art`, which is a pass you
can read, not a pass that hides a hole.

**Proven, not asserted.** Under `PYTHONPATH=/tmp/nopil` (a `PIL.py` that raises `ImportError`):

| | before v130.34 | after |
|---|---|---|
| `make_menu_composite.py --check` | `Traceback ... AttributeError` exit 1 | `PASS: title, tagline, five rows, footer and six props fit ...` exit 0 |
| `preview_intro.py --check` | `Pillow required` exit 2 | `PASS: the intro script is showable: 5 beats, 15.5s, all rows fit the card` exit 0 |
| whole gate, no Pillow | died at the composite line, 1 traceback, 0 further gates | 40 `[ok]`, 0 FAIL, 1 counted SKIP, ends `ART PIPELINE OK, PARTIAL` |
| whole gate, with Pillow | `ART PIPELINE OK` | `ART PIPELINE OK` |

**The rule this round adds:** *the gate never reports a tool's crash as the tool's answer.* A tool that cannot run
says so in words and returns 3; the gate counts it, names it, and keeps going, because a check that cannot run is not
a FAIL -- and it is not a reason to stop checking everything else.

## BUG-137 -- "help me set up unity again" answered with a check, and a screenshot of the wrong page

The player's screenshot: Unity Hub > **New project**, editor `6000.3.29f1 LTS`, template **Universal 2D**,
name `HR-ZeroDay`, location `C:\Users\User\Projects\HRZeroDayTemp`, and a blue **Create project** button. His
words: *"I said, help me set up unity again"*.

Two faults, one mine and one about to become his:

1. **`Reopen-UnityProject.ps1` only CHECKED.** It read the version, looked for the editor, backed up the Hub
   list and reported -- and then told him to use Hub > Add > Add project from disk. That is a report, not a
   setup: it left the only step he asked for (get the project open again) in his hands, and it did it after a
   round in which the same sentence had already not worked once.
2. **The Hub page he was on would have produced a second, empty project.** `HRZeroDayTemp` is the throwaway
   `docs/19` uses so Unity writes a `ProjectSettings\` set to copy from. Clicking **Create project** builds an
   empty Universal 2D project outside the repo while the real one sits at `HR-ZeroDay\unity` with 370 sprites,
   79 scripts and four asmdefs. Nothing on that page says so.

**The fix:** one script that repairs and opens, and one that installs the pinned editor.
`Setup-UnityProject.ps1` writes back any generated setting that is missing or empty
(`ProjectVersion.txt`, `EditorBuildSettings.asset`, `ProjectSettings.asset`, `EditorSettings.asset`,
`Packages\manifest.json`), creates `Assets\Scenes`/`Assets\Resources`/`Assets\Art`, adds the project to
`%APPDATA%\UnityHub\projects-v1.json` **in the Hub's own shape** with a timestamped backup of that file taken
first, refuses to open anything if the pinned editor version is absent, and starts the editor with
`-logFile <repo>\unity-import.log` so a bad import leaves a file instead of a description of a progress bar.
`Install-UnityEditor.ps1` reads the version out of the project and installs exactly that one through the Hub
CLI (`--headless install --version ... --childModules`), never "the latest" -- a different editor rewrites
`ProjectVersion.txt` and silently moves the whole project.

`Reopen-UnityProject.ps1` was deleted in the same commit: two scripts that both claim to open Unity is how
one of them goes stale.

**Proven in the sandbox** against a gutted copy (settings deleted, `manifest.json` removed, a fake Hub list
with one other project): it created the two missing settings, created the missing folders, reported
`1 project(s) in the list` then `added it to the Hub list`, and on the second run reported `this project IS
in the list` instead of adding a duplicate. It stops at `[FAIL] 6000.3.29f1 is NOT installed` on a machine
without the editor, which is the correct answer and names the installer.

**The rule:** when he says "help me set it up", the deliverable is the thing running, not a description of
where to click. Only what genuinely cannot be scripted (an in-editor menu item) stays a click -- and that one
is named, in order, with what it does.

## BUG-138 -- the gate died again, and it was NOT one of the thirteen lines I converted

His v130.34 log, in full, for the art gate:

```
==> front door room: sprites + composite
    SKIP: Pillow is not installed, so the sprites cannot be built here; ...
  [ok]   room sprites palette clean
    PASS: title, tagline, five rows, footer and six props fit the 228x152 tube and the frame
  [ok]   room geometry + menu fit
    (could not run: Traceback (most recent call last):)
```

and then the browser's `Unable to create cache` lines, which are the leftover `Read-Host` in the handover
pressing Enter. **BUG-136 fixed the composite tool. It did not fix the gate.** The line that killed it was the
next one:

```powershell
$pil = (& python -c "import PIL" 2>&1 | Out-String)      # <-- line 112
if ($LASTEXITCODE -ne 0) { SKIP '...' } else { OK '...' }
```

Three things about that line, all of which had to be true at once:

1. on a machine with **no Pillow**, `import PIL` writes to *stderr*;
2. `2>&1` turns a native command's stderr into a PowerShell **ErrorRecord**;
3. the file runs under `$ErrorActionPreference = 'Stop'`, so the *next* line -- the one that would have
   printed the counted SKIP -- never ran. The script died inside its `try` block with the message swallowed,
   after `[ok] room geometry + menu fit` had already been printed. That is exactly the log he sent.

**Why BUG-136's fix did not cover it:** I converted the thirteen *tool* call sites and left a *probe* inline.
A probe is a tool. The rule is not "tools that check art go through the helper"; it is **no python call in this
script may write to stderr unwrapped.**

**The fix, in three layers:**

* the probe is now `Invoke-PyGate 'Pillow probe' @('-c', 'import PIL')`, which returns 3 and a counted SKIP;
* `Invoke-PyGate` runs the tool inside `& { $ErrorActionPreference = 'Continue'; & python @pyArgs 2>&1 }`, so
  a native command's stderr **cannot** abort the caller no matter what the file's preference is -- a gate may
  report a tool's failure, it may never be killed by one;
* a crash of any exit code (`Traceback`, `ImportError`, `FileNotFoundError`, `PermissionError`, or a thrown
  exception) becomes **one line** -- the last meaningful line of the tool's output -- plus a counted SKIP, and
  the stack is no longer printed at all. The v130.33 log's problem was not only that the gate died; it was that
  the traceback was printed in the same grey as real output, so it read like a result.

**Proven with Pillow deliberately removed** (`PYTHONPATH=/tmp/nopil`, a `PIL.py` that raises `ImportError`):

```
  (could not run here: ImportError: no pillow on this machine)
  [skip] Pillow probe could not run here (not a verdict on the commit)
  [skip] Pillow is not installed: the two gates above checked geometry and palette rules, ...
...
  PASS: the intro script is showable: 5 beats, 15.5s, all rows fit the card
ART PIPELINE OK, PARTIAL -- 2 check(s) could not run here and are NOT a verdict on the art.
```

40 `[ok]`, 0 FAIL, exit 0, and the suite **finished**. With Pillow installed: `ART PIPELINE OK`, unchanged.

## BUG-139 -- the Unity script repaired on a DRY RUN, and "asked the Hub to open it" was a claim

His log, running `Reopen-UnityProject.ps1` (the bundle's older copy):

```
  UNITY PROJECT -- back in the Hub
  CHECK ONLY: nothing will be opened or changed
  ...
  [ok]   asked the Hub to open the project -- it will appear in My Projects again
```

Three faults in one paragraph:

1. **`-NoLaunch` did not mean "change nothing".** It was consulted in exactly one place -- whether to start the
   editor -- while the repair block above it ran first. `Setup-UnityProject.ps1` inherited that shape, so the
   report he was told to read *safely* had already written files. A dry run that writes is a lie with a
   progress bar. `-NoLaunch` now returns from every section with `[ok] ... left alone` / `[warn] ... this run
   would create it`, and writes nothing.
2. **Nothing verified the editor opened.** "asked the Hub to open the project" is an opinion about a process
   that was started. Unity writes its own log to `%LOCALAPPDATA%\Unity\Editor\Editor.log`; the script now waits
   up to 90 s for that file to mention **this project path** and prints the lines that do -- or says it never
   happened. `unity-import.log` (from `-logFile`) is only written by the editor process itself, which is why
   his machine has none: **no editor process started.**
3. **It would have started a third editor while two were running.** His log: `[warn] 2 Unity process(es) are
   running`, then it launched anyway. Two editors on one project fight over `Library\` and the loser's import
   is thrown away. It now refuses, prints each process id and window title, and offers `-ForceLaunch`.

Also: the Hub list. His log says `no Hub project list yet (%APPDATA%\UnityHub\projects-v1.json)` while the Hub
plainly has one, so Hub 3 keeps it elsewhere. The script now reports **every** candidate path
(`projects-v1.json`, `projects-v2.json`, `project-list.json`, `Settings\projects-v1.json`) and writes to the one
that exists, instead of guessing once and declaring there is no list.

## BUG-140 -- the clean-up deleted the handover that was running

The dry run listed `%TEMP%\hrd-v130.34` -- the folder the running script was executing from -- as "extraction
scratch, recreated by the next paste". True and useless: deleting it mid-run is how a handover takes its own legs
out. `Clean-OldFiles.ps1` now takes `-ExcludePath` and the handover passes its own stage, so the stage is skipped
by name and the report says `(in use by this run -- ExcludePath)`.

## BUG-141 -- a check that could not run was reported as a FAILURE (his machine has no numpy)

His v130.35 log, one heading, two outcomes:

```
==> audio kit matches its manifest (9 sounds, 24 kHz mono)
    (could not run here: ModuleNotFoundError: No module named 'numpy')
  [skip] audio kit could not run here (not a verdict on the commit)
  [ok]   9 sounds published with audio import settings
...
1 ART PIPELINE CHECK(S) FAILED
```

The SKIP was correct. The `[FAIL] the audio kit is missing or stale` line was a lie: `make_audio.py` never ran,
so it cannot have found anything stale. And `1 ART PIPELINE CHECK(S) FAILED` is what he reads, so the whole run
looked broken when it was only incomplete.

**Cause.** `Invoke-PyGate` returns 3 for "could not run here" -- that part works. But six call sites still did
`if ((Invoke-PyGate ...) -ne 0) { FAIL }`, so the 3 fell through into the red branch. Only the manifest site had
the `-eq 3` guard, because that was the one I had already had to fix. `$LASTEXITCODE` itself survived at four
more places (the codepage dump, check_orders, check_ascii, and the sprite-count probe), which is the same shape
that killed the suite twice.

**Fix.** Every python call in the file goes through `Invoke-PyGate`, every call site returns early on 3
(`if ($c -eq 3) { } elseif ($c -ne 0) { FAIL }`), and the two `dotnet` calls keep their own `$LASTEXITCODE`
(the only ones left, and they are not python).

**Proven with numpy removed** (`PYTHONPATH` pointing at a `numpy.py` that raises `ImportError`):

```
==> audio kit matches its manifest (9 sounds, 24 kHz mono)
  [skip] audio kit could not run here (not a verdict on the commit)
  [ok]   9 sounds published with audio import settings
ART PIPELINE OK, PARTIAL -- 1 check(s) could not run here and are NOT a verdict on the art.
```

No `[FAIL]`, and the WAV files themselves are still checked by the next two sub-checks.

## BUG-142 -- "did it open" was answered by a command line, not by a load

The v130.35 launcher scanned `%LOCALAPPDATA%\Unity\Editor\Editor.log` for the project path. Unity echoes its own
**command line** (which contains `-projectPath C:/Users/User/HR-ZeroDay/unity`) at startup, so "a process was
started" matched and printed as "Unity has this project open". A started process and a loaded project are two
different facts.

His log, however, contains the line that settles it:

```
Content root path: C:\Users\User\HR-ZeroDay\unity\
WorkingDir: C:/Users/User/HR-ZeroDay/unity
[LAYOUT] About to save layout C:\Users\User\HR-ZeroDay\unity\UserSettings\Layouts\default-6000.dwlt
```

**The editor DID load the project.** What stopped is the editor's own window/layout step, not his files and not
the bundle. So the launcher now waits for `Content root path:` for **this** project, and if it never appears it
says `Unity has not LOADED this project` rather than claiming it did.

Two new answers for the actual complaint ("a blue bar for a bit, then it stops"):

| switch | what it does |
|---|---|
| `-TailLog` | prints the last 20 lines of Editor.log plus the last 15 error-ish lines, and launches nothing. The answer to "why did it stop", as a file he can send. |
| `-ResetLibrary` | **moves** `Library\` aside to `Library.old-<stamp>` (never deletes it) so the next open rebuilds from the assets on disk. 2.9 GB of generated cache; a rebuild is minutes and loses nothing. |

And the content check now counts what the game actually loads, by the paths `Resources.Load` asks for
(`Assets\Resources\desk_layout.json`, not `Assets\Resources\Art\Kit\desk_layout.json` -- my first version of the
check guessed wrong and reported two healthy files as missing, which is exactly the class of defect this log is
about). It also reports 79 C# files, 370 PNGs and the `.cs.meta` count, so an unimported project is visible
before anyone blames a progress bar.

## BUG-143 -- `-TailLog` hung, and my own diagnostic was the thing hanging

His second paste stopped dead after one line:

```
  [ok]   C:\Users\User\AppData\Local\Unity\Editor\Editor.log (542,719 KB, last written 30/11/2026 3:36:33 pm)
```

`542,719 KB` is **530 MB**, and `scripts/Setup-UnityProject.ps1:109` did this:

```powershell
$tail = Get-Content -LiteralPath $edLog0            # the WHOLE file, as a string array
$bad  = $tail | Select-String -Pattern 'error CS|Exception|...'   # then a scan over all of it
```

`Get-Content` on half a gigabyte materialises every line as a string in an array. On this sandbox a **16 MB**
log takes 2.2 s; 530 MB is tens of seconds of nothing on screen followed by a multi-GB allocation -- on his box,
with a nearly full disk, it simply never came back. A diagnostic that prints nothing while looking busy is the
same defect class as a false `[FAIL]`.

**Cut on a real 503 MB file** (`Get-Content` whole file, timed, killed at 240 s and again at 400 s -- never
returned):

```
log: 527,565,611 bytes (503 MB)
Get-LogTail -> 2000 lines in 38 ms
```

**Fix, three parts:**

1. `Get-LogTail` -- opens a `FileStream`, seeks to the last N KB, reads forward, splits. Cost is the window,
   not the file: **41 ms for 2000 lines out of 503 MB**. It drops the partial first line when the window
   started mid-line, drops the trailing blank so "the last 20 lines" is 20 lines, and returns nothing for a
   missing or empty file.
2. `-TailLog` now answers **first** -- before the repair pass, not after it -- and exits without touching the
   project, and it prints how long the read took:
   ```
   [ok]   ...\Editor.log (515,201 KB, last written ...)
     reading the END of it only -- nothing in this block reads the whole file
     read 2000 lines from the last 512 KB in 41 ms
   ```
   Whole run, 503 MB log: **0.57 s**.
3. The launch watcher used `Select-String -Path` on the same file 18 times. It now uses `Get-LogTail` too
   (400 lines, 256 KB window), so 18 passes over a 515 MB log cost nothing.

## BUG-144 -- four guessed Hub file names, and the Hub was right all along

Every run printed the same four lines -- `not present` -- while his Hub listed `unity` and `HRZeroDayTemp`.
The Hub was fine; my guess was wrong, three rounds in a row. A path I invent is not discovery.

**Fix.** The script now scans `%APPDATA%\UnityHub` **and** `%APPDATA%\Unity` for `*.json`, prints what is
actually there with its size, and decides what a project list is **structurally**: a map whose values are
objects carrying a `path` (`Test-HubProjectList`). A file that merely mentions the word "path"
(`secondaryInstallPath.json` -- the editor install) is labelled `mentions a path, but is not a project list
(left alone)` and is never written to. The list that already names this project wins over the others.

Proven against a synthetic Hub 3 tree:

```
  what is actually on disk (.../UnityHub) :
    .../projects-v1.json        126 B  <- project list
    .../projects/projects.json   75 B
    .../secondaryInstallPath.json 49 B  <- mentions a path, but is not a project list (left alone)
    .../Settings/preferred-editor.json 25 B
  [ok]   using the list at .../projects-v1.json
  [ok]   backed up the list: projects-v1.json.bak-20261130-080110
  [ok]   added it to the Hub list (backup kept beside it)
```

And if the scan finds nothing that is a list, it says so and tells him to use `Hub > Add > Add project from
disk` -- it does not fall back to inventing a file.

## BUG-145 -- three false greens found while proving 143/144

Each of these printed a pass for something that was not true. They were found by running the script against
a **fake** `%APPDATA%` and a **fake** project, not by reading it.

| what it said | what was true | fix |
|---|---|---|
| `[ok] Packages\manifest.json parses as JSON` | there was no `manifest.json` -- `Get-Content`'s "cannot find path" error was swallowed by the block meant to catch bad JSON | test the file exists **first**; a missing file is now `[warn] ... is MISSING -- this run would write the one this project needs` |
| `[ok] Unity LOADED this project` | the `Content root path:` line named a **different** folder | the line must name *this* project; otherwise `[warn] the editor your log shows loaded a DIFFERENT folder: ...`, printed once |
| `[ok] Unity LOADED this project` (again) | the line was from a **previous** session -- Unity appends to `Editor.log` and never clears it | the script records the log's length before launching (`$logMark`) and only reads what was appended after it (`Get-LogTail -FromOffset`) |

Also in this pass: `-TailLog` ran the repair report *first*, so a question about a hang produced a wall of
setup output before any answer; a dry run printed "writing the one this project needs" and then skipped it;
and the Hub dry-run branch said "the list is not touched" and then went on to back it up and edit it (the
`elseif ($true)` shape).

Four watcher cases, all run against the stub editor with a 515 MB `Editor.log` in place:

| stub writes | result |
|---|---|
| `Content root path:` for **this** project | `[ok] Unity LOADED this project` in ~1 s |
| `Content root path:` for **another** folder | `[warn] ... loaded a DIFFERENT folder`, once, then keeps waiting |
| nothing (only `Initializing...`) | `still waiting (15 s) ... (90 s)` every 15 s, then `[warn] Unity has not LOADED this project` |
| nothing, with a **stale** correct line in the log | same as above -- the stale line does not count |

## BUG-146 -- no `dotnet` on the box looked like broken game code

`Test-ArtPipeline.ps1` called `dotnet build` unguarded. On a host without the .NET SDK it printed a red
`The term 'dotnet' is not recognized` and the run **stopped** -- after the python gates had already passed, so
a host that cannot compile C# looked like a commit that does not compile. That is the same mistake as treating
`Invoke-PyGate` exit 3 as failure (BUG-138/141) in a different language.

**Fix.** `Get-Command dotnet` is checked first; if it is absent both C# steps report
`[skip] the C# compiler (dotnet) is not on this machine` and the suite ends in `PARTIAL`, which is what
`PARTIAL` is for.

```
no dotnet:   [skip] the C# compiler (dotnet) is not on this machine (not a verdict on the commit)   x2
             ART PIPELINE OK, PARTIAL -- 2 check(s) could not run here and are NOT a verdict on the art.
with dotnet: 41 [ok], 0 [FAIL]
             ART PIPELINE OK
```

## BUG-147 -- `Assets\Scenes\` was reported "created" every run for no reason

`[fix] created Assets\Scenes\` appeared on every run. The folder is real and needed -- `HR//0D > Build Desk
Scene` writes `Desk.unity` into it -- but the menu **creates it itself** (`HRZeroDayMenu.cs:125`). The setup
script was making an empty folder that nothing read, and the `[fix]` line made it look like the project
expected a scene. Now only `Assets\Resources\` and `Assets\Art\` are made, and the header says who makes
`Assets\Scenes\`.

## BUG-148 -- `-logFile` moved the evidence, and the watcher kept staring at the old file

His v130.37 log, twice in a row:

```
  [ok]   editor started
==> watching Unity
       still waiting (15 s) -- the log is 545,044 KB
       ... (90 s)
  [warn] Unity has not LOADED this project (no "Content root path" line for it in Editor.log)
```

While his Unity window was **open on the project** (his screenshot: `Assets` showing `Art`, `Content`,
`Resources`, `Scripts`), and his own `=== UNITY: DID IT OPEN? ===` block printed the line that proves it:

```
Content root path: C:\Users\User\HR-ZeroDay\unity\
WorkingDir: C:/Users/User/HR-ZeroDay/unity
```

Two faults in one line of the script:

1. The launcher passes `-logFile <repo>\unity-import.log`. **Unity writes that file and does not write
   `Editor.log`.** The watcher then read `Editor.log`, whose size never changed -- hence `545,044 KB` printed six
   times, identical, which is what a file nobody is writing to looks like.
2. Because `Editor.log` still ended with the **previous** session, the "did it open" block found an old
   `Content root path` and printed it as this run's answer. That is the same false green as BUG-145, one file over.

**Fix.** The watcher now reads the file the launch actually writes (`$log`, with `Editor.log` only as a
fallback), the miss message points at that file and tells him to read its last 40 lines, and the hint no longer
blames the Hub for a project that is plainly loaded.

## BUG-149 -- "it is already open" was never asked, so the script launched a second editor

His question, twice: *"do I open unity hub and open the unity editor? Or more things to do"* -- both times the
editor was already on screen. The script could not say so, so it started another one.

**Fix.** Before launching anything, it reads the tail of `Editor.log` for a `Content root path` naming **this**
project. If it is there:

```
  [ok]   this project is ALREADY loaded -- its editor wrote this, and the editor is up:
         Content root path: .../HR-ZeroDay/unity\
       Nothing to open. Go to that Unity window and use the menu: HR//0D > Setup Project.

  ALREADY OPEN -- this run opened nothing and changed nothing in the editor.
```

Proven both ways against a fake `%LOCALAPPDATA%`: with this project's line it exits `ALREADY OPEN`; with only a
**different** project's line it does not claim anything and carries on (and, with no editor installed, still
refuses to launch).

## BUG-150 -- the Hub project list is in the REGISTRY, not in `%APPDATA%`

v130.37 scanned `%APPDATA%\UnityHub` and `%APPDATA%\Unity` for JSON and found fourteen files -- caches, sentry
logs, a cli-plugin registry -- and **no project list**. On his box the Hub lists projects, so the list is not a
file there. Unity's own forum threads on Hub 3 report the project paths living in the Windows registry
(`RecentlyUsedProjectPaths*` under the Unity Hub software keys), which is why five rounds of file-name guesses
kept coming up empty.

**Fix.** The script now reads the registry as well, case-insensitively across four known key paths, and prints
every project path it finds:

- `[ok] registry: <key> holds N project path entr(ies)` and the paths themselves;
- if this project is among them: `[ok] this project IS in the Hub registry list -- the Hub knows it`;
- if not: `[warn] this project is NOT in the Hub registry list` plus the by-hand line
  `Hub > Projects > Add > Add project from disk`.

**It never writes the registry.** A wrong edit there breaks the Hub itself, and that is not a repair I can
prove from here.

## BUG-151 -- the player's black Game view: the manifest said Multiple, every .meta said Single

His report, with the editor finally open on the project:

```
[HR//0D] could not start the game: sprite not found at
Resources/Art/Kit/applicants/app_human_solid_a_192x216. Run: python tools/art/publish_to_unity.py
  at HRZeroDay.Game.DeskSceneBuilder.LoadPrimarySprite (SpriteEntry entry) ... DeskSceneBuilder.cs:227
```

`publish_to_unity.py` was not the fix -- the PNG was there, byte-identical, and so was its `.meta`. The
mismatch was inside the meta:

| what | said |
|---|---|
| `unity_sprites.json` | `"spriteMode": "Multiple"`, four rects of 192x216 (`neutral`, `breathe`, `breathe_fidget`, `blink`) |
| every `app_*.png.meta`, **28 of them** (both copies) | `spriteMode: 1`, `sprites: []` |
| `DeskSceneBuilder.LoadPrimarySprite` | `Resources.LoadAll<Sprite>(path)` and take `[0]` |

Under `Single`, Unity imports a 768x216 strip as **one** sprite with **no slices**. `LoadAll` then returns
either nothing (his error, exactly) or one whole-strip sprite. The manifest, the game and the import settings
had disagreed since the strips were first published, and nothing compared the third with the first two.

**And the built-in repair made it worse.** `HR//0D > Fix Applicant Frames` forced
`importer.spriteImportMode = SpriteImportMode.Single` on every strip, with a comment asserting that a sheet is
never sliced. So the menu item the error message tells the player to run re-applied the breakage, every time.

**Fix, in four places:**

1. `tools/art/write_unity_metas.py` writes **Multiple with the manifest's own rects** for the 14 applicant
   strips (in both copies), and `--check` now FAILS on a meta that disagrees with the manifest instead of
   demanding `Single` everywhere. The stale-meta rule is now "the meta must agree with the manifest", which is
   the only rule that cannot drift.
2. The 28 metas were rewritten: `spriteMode: 2` plus four named slices each.
3. `HRZeroDayMenu.cs` sets Multiple + `SpriteMetaData[]` from the manifest, so the in-editor repair repairs.
4. `UnityStubs.cs` gained `SpriteMetaData` and `TextureImporter.spritesheet` -- the stubs did not have them,
   which is part of why the editor menu was written the wrong way in the first place.

**New standing test** (`EveryMultipleStripIsSliceImported`), which reads the manifest and both meta copies and
compares them. Proven to bite:

```
PASS  all 14 applicant strips are Multiple with the manifest's own four rects, in both copies (28 metas)

after deliberately setting one meta back to Single:
FAIL  1 of 28 strip metas disagree with the manifest (first: app_human_solid_a_192x216.png.meta
      (imported Single -- LoadAll<Sprite> returns nothing)) ...
```

**Why every gate was green while the game was dead:** `Single` is a legal, loading, drawable sprite. Nothing
was wrong with the PNG, the manifest, the frames, the palette or the compile. Only the *agreement* was missing,
and no gate was looking for agreement.

**What the player does about it:** nothing, if he applies v130.39 and lets Unity reimport. His editor is already
open on the project; the bundle's new metas are what it imports. If he prefers the menu route, `HR//0D >
Setup Project (one click)` now sets the slices correctly, and `Fix Applicant Frames` no longer breaks them.

## BUG-152 -- "I can't hover or tap anything": the camera had no tag, and the pointer did not need it

His report, after the art finally imported:

```
The console is repeatedly spamming this and I can't hover or tap anything in the screen
There are no audio listeners in the scene. Please ensure there is always one audio listener in the scene
```

Three faults behind two sentences. This entry is the first one, and it is the reason the game has never been
clickable on his machine.

**The line, in `GameInputRouter.ToCanvas`:**

```csharp
var cam = Camera.main;
if (cam == null) { x = y = -1; return; }
```

`Camera.main` is *defined* as "the first enabled camera **tagged MainCamera**". This project creates its camera
with `new GameObject("Main Camera"); AddComponent<Camera>()` and never set the tag -- with a comment, in both
`GameBoot.cs` and the editor menu, claiming that "runtime input looks for Camera.main by component". It does
not. So `Camera.main` was `null`, every pointer position became `-1`, and every `if (px >= 0)` guard downstream
dropped every hover and every click.

**The desk still drew**, because the camera *component* was real, enabled, orthographic and pointed at the room.
That is the trap: a perfectly framed picture with a dead cursor. Nothing in the console said so -- the guards
that swallowed the input were silent by design.

**The fix has two halves, and the second half is the one that matters:**

1. `GameBoot.EnsureCamera()` (and the editor menu's scene builder) set `tag = "MainCamera"` and add the
   `AudioListener` that a camera is supposed to carry.
2. `ToCanvas` no longer looks at a camera at all. A 480x270 canvas scaled to the window is a **proportion**, and
   `HotspotHitTest.ScreenToCanvasNdc` already computes exactly that -- it is what every other pointer path in the
   same file already calls. `ToCanvas` is now a call to it. With no camera in the expression, a missing tag
   cannot eat the input again.

**Gates:**

- CoreTests `pointer_conversion_needs_no_camera` (five window shapes incl. 2560x1080 and 800x600),
  `pointer_conversion_hits_all_four_corners` (screen y is DOWN, canvas y is UP -- one sign, every hover mirrored),
  `pointer_conversion_agrees_with_the_hit_test` (81 points on a 1366x768 window, the router vs the shared maths),
  `a_centre_press_lands_in_the_middle_of_the_page`.
- Art pipeline `the pointer never depends on a camera`: no `Camera.main` in the router, and **any** file that
  creates a `Camera` must tag it `MainCamera` and add an `AudioListener`.

Negative controls, run: deleting the tag line gives `[FAIL] GameBoot.cs: creates a Camera and never tags it
MainCamera -- Camera.main will be null and the game will be unclickable (BUG-152)`; flipping `1f - screenY/h`
to `screenY/h` gives `FAIL pointer_conversion_hits_all_four_corners: screen top-left must be canvas (0, 270);
got (0, 0)`.

## BUG-153 -- `TextureImporter.spritesheet` is not "obsolete", it is a no-op

His editor, on the v130.39 fix for BUG-151:

```
Assets\Scripts\Editor\HRZeroDayMenu.cs(230,26): warning CS0618: 'TextureImporter.spritesheet' is obsolete:
'Support for accessing sprite meta data through spritesheet has been removed. Please use the
UnityEditor.U2D.Sprites.ISpriteEditorDataProvider interface instead.'
```

BUG-151's fix was right about the *finding* -- the metas said Single and the manifest said Multiple -- and wrong
about the *mechanism* on the editor side. Unity 6 keeps the `spritesheet` property so old code compiles, and
throws the value away. So v130.39's `Fix Applicant Frames` would have compiled, said "fixed import settings",
and written no slices at all. That is the same lie as BUG-151 in a new costume, and his warning caught it before
it cost a round.

**The fix:** `unity/Assets/Scripts/Editor/SpriteSlicer.cs`, which writes slices through
`ISpriteEditorDataProvider` (`SpriteDataProviderFactories`, then `SetSpriteRects`, `SetNameFileIdPairs`, `Apply`),
and **returns the number of rects that really landed** so the caller can report a shortfall instead of claiming
success. The menu now logs an error when the provider accepts fewer slices than the manifest names.

**Why it had never been written this way:** `using UnityEditor.U2D.Sprites;` failed with CS0234 because
`HRZeroDay.Editor.asmdef` did not reference the 2D Sprite package -- which was already a dependency of the
project. Two previous rounds read that compile error as "the API is not available" and hand-rolled .meta files
instead. It was one asmdef line. The reference (`Unity.2D.Sprite.Editor`) is now in the asmdef.
`tools/UnityStubs/AssetProviderStubs.cs` stubs the interface **for the compile gate only**, under
ASSEMBLY-RULES rule 2 (the asmdef reference ships in the same commit), so this code is type-checked rather than
skipped.

**Gate:** art pipeline `no removed Unity API is written through` -- `.spritesheet =` is refused anywhere except
`SpriteSlicer.cs`, and the asmdef must reference the package. Negative control: re-adding an assignment gives
`[FAIL] HRZeroDayMenu.cs: assigns .spritesheet -- removed in Unity 6, writes nothing; call SpriteSlicer.Write
instead (BUG-153)`.

## BUG-154 -- a message inside a paint prints sixty times a second

His first sentence, second half: *"The console is repeatedly spamming this."*

`MenuView.Paint` runs at up to 12 fps (the front door's tubes flicker) and, on its fallback path, contains a
`Debug.LogError`; `ScreenLight.Repaint` runs on every fade step and re-prints its bake report. A diagnostic in a
frame path is a diagnostic at frame rate -- which buries the one line that names the real fault, and a console
you cannot read is a bug you cannot report.

**The fix:** `unity/Assets/Scripts/Game/HrLog.cs` -- `Once`, `WarnOnce`, `ErrorOnce`, `WhenChanged` (logs when a
measured value differs from last time) and `Reset` (called on a new run). Every per-frame-capable message in
`MenuView`, `ScreenLight` and `GameBoot` now goes through it. The **first** occurrence is still loud and still
names the fix; the second is silent.

**Deliberately not fixed by lowering the log level:** `LogError` on the fallback path is correct -- a room that
could not be read is an error, once.

**The "no audio listeners" line** was `GameBoot` creating a camera without the listener Unity expects on one.
`EnsureCamera()` adds it. Same gate as BUG-152 (`... and every camera it builds is tagged and heard`).

## BUG-155 -- 361 of 370 metas were block-compressed on his machine

His gate log, first line of the run:

    FAIL  361 of 370 sprite metas do not pin textureCompression: 0 (first: app_human_bait_a_192x216.png.meta)

Mine said `PASS: all 195 runtime images have import settings` on the same commit.

**Why he was right and I was green.** Two separate faults, and the second is the one that cost rounds:

1. `textureCompression: 0` at the top of a TextureImporter meta is the *default*, not the setting. Unity 6
   ships a per-platform `platformSettings` list, and its `textureFormat: -1` means "automatic", which means
   **block-compressed**. A meta with no platform list is compressed no matter what the line above it says.
   Every sprite in the tree was in that state, and the light -- an exact-RGB table lookup -- was reading
   pixels that had drifted off the palette.
2. `write_unity_metas.py` had three early exits that returned "nothing to do" for anything already readable,
   and walked only the mirror and the source folders. So 87 metas were never even looked at, and `--check`
   reported PASS about a tree it had skipped.

**The fix:** `ImageMeta` now writes the platform list (`platformSettings`, serializedVersion 3,
`buildTarget: DefaultTexturePlatform`, `textureCompression: 0`) next to the top-level pin; `stale_reason`
treats a meta without that list as stale; the three fast paths now ask for it; and two trees that were never
walked (`Assets/Resources/fonts`, `art/kit/fonts`) are covered. **370 of 370** metas now pin it.

**The gate that should have caught it** is `EverySpriteMetaIsUncompressed` in `tools/CoreTests/ManifestBridgeTests.cs`.
It now requires `platformSettings`, not the word `textureCompression`. Negative control: strip the list from
`monitor_M.png.meta` and it fails with that one file named.

## BUG-156 -- a .meta with no PNG beside it

Found while fixing BUG-155: `Assets/Art/Kit/menu/` carried `glow_lamp.png.meta`, `glow_tube.png.meta` and
`glow_window.png.meta`, and those three PNGs exist only in the runtime mirror. Unity treats an orphan meta as
a deleted asset with a pending import and re-emits it forever.

The gate could not see it **because of the direction it looked**: it walked PNGs and asked for their metas, so
a meta with no PNG was invisible by construction. It now walks both ways. The writer deletes them and says so.

## BUG-157 -- 25 compile errors and a Play mode he could not enter

His screenshot: **`All compiler errors have to be fixed before you can enter playmode!`**, Console badge
**25 errors**, and the three visible console lines all describing a setup that had SUCCEEDED.

**What I could not do:** see the errors. The round shipped a screenshot with no error text in it, and I spent
this round guessing: asmdef references, C# version, package resolution, stub gaps. Two of those guesses were
wrong and are worth writing down as wrong:

- `HRZeroDay.Core.asmdef` says `noEngineReferences: true`, and 25 of 29 Core files *mention* UnityEngine. It
  looked like a perfect match for "25 errors". **It is not a bug:** every mention is in a prose comment, the
  code uses no engine type, and I verified by compiling Core alone against the stubs with **0 errors**. Fixed
  anyway (Core is compiled with the engine available, because that is honest), but it was not the cause.
- Unity 6 compiles **C# 9** and the .NET 8 SDK defaults to **C# 12**, so the gate could pass syntax Unity
  rejects. Game + Core compile clean at `LangVersion 9` too. Not the cause either -- but the gate now pins 9,
  because that mismatch is a real trap for the next round.

**What did ship, and is the most likely cause:** v130.40 added `using UnityEditor.U2D.Sprites;` to
`SpriteSlicer.cs` plus an asmdef reference to `Unity.2D.Sprite.Editor`. A package namespace in a `using` is a
hard compile dependency on *his* editor, and nothing in this repo can prove it resolves there. That is the
only new compile-unit-level change in the round, and it is the only thing that was in the Editor assembly.

**The fix:** `SpriteSlicer` now reaches the sprite data provider **by reflection** -- no `using`, no asmdef
reference, and if the types are absent it logs one line and returns 0 instead of stopping the build. The
package is not required for correctness anyway: the slices are declared in the `.meta` files, which is what
Unity imports. `AssetProviderStubs.cs` is **deleted**.

**Three gates, all new, all negative-controlled:**

- `tools/check_asmdefs.py` -- reads every `.asmdef` against the `using`s of the 83 files inside it. Bans
  `noEngineReferences: true` over engine code, UnityEditor outside an Editor-only assembly, and any `using`
  of a package namespace. Wired into `RUN-v130.40.ps1`.
- `tools/CoreTests/RepoShapeTests.cs` -- the same asmdef rule, plus "every `.cs`/`.json`/`.asmdef` under
  `Assets` has a committed `.meta`". That last one found **117** files with no meta, including every script:
  inside a generated scene a script is referenced by a GUID that only exists in its `.meta`, so a fresh clone
  was inventing new GUIDs on every machine.
- `Test-ArtPipeline.ps1` -- the BUG-153 section was demanding the *presence* of the package reference. It now
  demands its **absence**, which is the rule that keeps this from coming back.

## BUG-158 -- the report I get is a screenshot of three lines

Standing complaint, now addressed with code instead of a request. `unity/Assets/Scripts/Game/EnterPlayMode.cs`
writes `Library/HRZeroDay-runtime.txt` on every Play: Unity version, every camera with its tag, and whether
`Camera.main` / `Mouse.current` / `Keyboard.current` exist -- the three facts that decide whether a pointer can
work at all. `unity/Assets/Scripts/Editor/Diagnostics.cs` adds three menu items: **Write Diagnostics File**,
**Copy Errors to Clipboard**, and **Open Runtime Log**; and a failed compile writes
`Library/HRZeroDay-diagnostics.txt` by itself, with every console error line and every `.asmdef` in it.

A screenshot of a console can be three lines. A file cannot.

## BUG-161 -- the file I wrote to end the guessing was the one that broke his build

His console, pasted as text for the first time:

    Assets\Scripts\Editor\Diagnostics.cs(44,19): error CS0103: The name 'CompilationPipeline' does not exist
    in the current context

`Diagnostics.cs` was v130.41's answer to "I cannot see your 25 errors": a failed compile writes
`Library/HRZeroDay-diagnostics.txt` by itself. It never ran, because it never compiled -- and his HR//0D menu
shows the proof: **Write Diagnostics File, Copy Errors to Clipboard and Open Runtime Log are all absent** from
the screenshot. A tool that cannot compile cannot report its own failure.

**Two causes, and the second is the expensive one.**

1. `using UnityEditor.Compilation;` was missing. `CompilationPipeline` is not in `UnityEditor` -- it is in its
   own Unity assembly, `UnityEditor.Compilation`. One `using`, or the fully qualified name.
2. **My gate could not see the file at all.** `Diagnostics.cs` was wrapped in `#if UNITY_EDITOR`, and
   `CompileCheck.csproj` never defined that symbol. So `#if UNITY_EDITOR` was false, the entire body compiled
   to nothing, and every "Game + Editor compile: 0 Error(s)" I reported in v130.41 was a true statement about
   an **empty file**. His editor defines the symbol, compiled the real body, and found the error immediately.

That is the same class of failure as BUG-157 (a gate green because it never read the code) committed one round
after I wrote a gate about it. The lesson had to be made mechanical, twice over:

- **`CompileCheck.csproj` now defines `UNITY_EDITOR`**, so the gate compiles what his editor compiles.
- **`CompileCheckPlayer.csproj` is new**: the same sources with `UNITY_EDITOR` NOT defined and `Editor/`
  excluded -- Unity's player build. Nobody had ever compiled that target. It found a whole file's worth of code
  in `GameBoot.cs` (the non-editor branch) that no gate and no test had ever read. Both passes must be 0 errors.
- **`check_asmdefs.py` and `RepoShapeTests` now refuse `#if UNITY_EDITOR` inside `Assets/Scripts/Editor`**, and
  refuse any guard on a symbol neither pass defines. The asmdef already scopes the Editor folder; the guard
  bought nothing and hid everything. Negative controls run for both, and for the legitimate case.

**And it immediately found a second live error in the same file:** `Application.platform` did not exist in the
stub universe. His editor would have reported that one as soon as the first was fixed -- so he would have pasted
the same screenshot a second time. Both are fixed now.

## BUG-162 -- "art not imported at all" was a check that could not pass

His second console line, from the same self-check:

    [HR//0D] art not imported at all

over a Game view that was visibly drawing seven desk layers. The check was
`AssetDatabase.LoadAssetAtPath<TextureImporter>(...)`. **A TextureImporter is not an asset.** It is the import
settings object for one, reached with `AssetImporter.GetAtPath`, so `LoadAssetAtPath<TextureImporter>` returns
null whether the PNG exists or not. The player was being told to re-run an import of art that was fine.

It now asks what it meant: is the strip loadable as a `Sprite`, and is it imported as `Multiple`. Both questions
can answer "no". Gate: `every asset-existence check asks for an asset, not for an importer`, with a negative
control that puts the bad call back.

## BUG-163 -- SaveScene's return value was never read

`EditorSceneManager.SaveScene(scene, path)` returns a bool and the desk builder ignored it, so the only line the
player ever saw said *"built Assets/Scenes/Desk.unity -- 7 layers, 9 hotspots. Added to Build Settings."*
whether or not the scene reached disk. It now checks the return value **and** that the asset is really there
(`LoadAssetAtPath<SceneAsset>`), and refuses to tell him to press Play on a scene that does not exist.

## BUG-164 -- six files compiled twice in the test project

His log carried six `CS2002: Source file specified multiple times` warnings: `CalloutPlacement`, `DeskSession`,
`EvidenceLedger`, `EvidenceMap`, `HotspotHitTest`, `ToolBudget`. Each was listed individually in
`CoreTests.csproj` **and** matched the `Interaction/*.cs` glob twelve lines below. Harmless in output, but it
means the test project compiled those six files twice and the warning sat in the log unread for a round. One
glob now, no duplicates, `0` occurrences of CS2002.

## BUG-165 -- the pointer was mirrored, and my own gate was holding the mirror in place

**His report, verbatim.** *"It feels wierd hovering like everything does not match my mouse location."*
*"Hovering goes up as I go down or vice versa."* No console errors. This is the round's whole bar and it
was not met: hover and click have to land where he points.

**What it was not.** Not the camera. His runtime log settled that in one line -- `Main Camera tag=MainCamera
ortho=True size=8.4375 enabled=True`, `Camera.main` resolved, `size` exactly `270 / 2 / 16` -- and `Camera.main`
being null was BUG-152's cause, already fixed. Not the tagging, not the ortho size, not the *desk* hit test:
`FindAt` and `HotspotHitTest` both work in canvas pixels with **y up**, and `DeskSceneBuilder.PixelsToUnits`
places every sprite from the same bottom-left origin, so the room's hotspots were never mirrored. That is why
the applicants hovered plausibly while the front door did not: two different paths, one of them correct.

**What it was.** One sign, in `GameInputRouter`, applied twice.

`Mouse.current.position.ReadValue()` returns screen pixels with **(0,0) at the bottom-left, y up** -- Unity
documents it as "screen pixels from the bottom left corner, like `Input.mousePosition`", and `Input.mousePosition`
as "the bottom-left of the screen or window is at (0,0)". The file treated that value as if it were measured
**down from the top** and converted it with `1f - y / h`, then flipped the result a second time with
`ReferenceHeight - p.Y`. Two flips of one value is a mirror about canvas y = 135. Four of the five call sites
did this (the front door, `ObjectAt`, `HudCall`, `UpdateHoverOnly`, `EncodePressForTest`); only the desk's
`FindAt` was right.

**Why it survived a green board.** Two reasons, and the second is the one that matters.

1. **The front door's rows are nearly mirror-invariant.** `MenuLayout.PillTop = 92`, bands end at
   `92 + 4 * 14 = 148`, and the canvas centre is `135`. A flip about 135 maps `92..148` onto `122..178` -- it
   overlaps the real band, so rows hovered in a scrambled order and the error read as "slightly odd" instead of
   "upside down". Everything away from the centre -- the lamp, the keyboard, the four corner pads -- was
   mirrored outright. "Everything does not match my location" is exactly that mixture.
2. **The gate agreed with the code, not with the engine.** `pointer_conversion_hits_all_four_corners` asserted
   *"screen top-left is canvas (0, 270)"* and hand-fed the conversion a top-down screen y. Both wrongs
   cancelled inside the test. The engine never sends that value. A test that constructs its own input
   convention cannot fail on a convention error -- the same shape as BUG-050 and BUG-161.

**The fix.** One function, `GameInputRouter.ScreenToCanvas(screenPixels, w, h)`, fed `ReadValue()` unchanged:
a multiplication by the canvas ratio, no flip. `ScreenToCanvasTopDown` is the one explicit place the two
conventions in this game meet (the rules' rects -- `MenuLayout`, `HudObject`, the page art -- are y down from
the top; collision maths and sprite anchors are y up). All five call sites now go through them; the file
contains exactly **one** `ReferenceHeight - ` flip, and it is the intended one.

**The gate that holds it.** `pointing_at_a_row_lights_that_same_row`: take each row's drawn pill centre from
`MenuLayout`, convert it to the screen y a player would actually be pointing at **in the engine's origin**, run
it through the router's own conversion, and demand `MenuLayout.RowAt` returns that same row. Nothing is
hand-flipped anywhere in the test. `pointer_conversion_hits_all_four_corners` now asserts the engine's origin --
`(0,0)` is the **bottom**-left.

**Proof the gate can fail.** The old `1f - y / h` was put back temporarily and the suite went red in four
places:

```
FAIL pointer_conversion_hits_all_four_corners: screen (0,0) is the BOTTOM-left, so it must be
     canvas (0, 0); got (0, 270)
FAIL pointing_at_a_row_lights_that_same_row: pointing at the drawn row 0 (canvas y down 99 ->
     screen y up 684) lit row -1 instead; the pointer is mirrored about the canvas's centre line
FAIL pointer_conversion_agrees_with_the_hit_test: the router and the hit test disagree at screen (0, 0)
FAIL painted_pad_does_not_answer: help page HelpPage paints at 268,232 40x26 and a press at its centre
     hits NOTHING at 1920x1080
4 TEST(S) FAILED
```

Restored, `ALL TESTS PASSED`. Both compile passes `0 Error(s)`.

## BUG-166 -- the pointer was never told WHERE the canvas is drawn, and my page gate was asking the wrong witness

**His report, verbatim, and it named the mechanism exactly:**

> *"The menu hover is now aliogned. The background tv screens and lamp is not, cursor has to be in right side."*
> *"For the in-game, the left side of the screen the cursor is off to the right, the right side of the screen, the
> cursor is off to the left. I can't click applicants parts or I just can't find them"*
> *"I can't seem to click anything in the letters button, the same with the help. The alerts close button does work."*

"Left goes off to the right, right goes off to the left, and the middle is fine" is **not** a flip. A flip reverses
symmetrically. An error that is zero in the middle and grows with opposite signs towards the edges is a
**scale** error, and that sentence is what made this findable in one pass instead of five.

**What it was.** `DeskSceneBuilder.ConfigureCamera` fits the **whole** canvas and lets the slack fall *outside*
it -- BUG-044's "contain" rule, and it is correct, the room must never be cropped. On a window that is not
exactly 16:9 that slack is real world the canvas does not cover:

```
2000x900 window:   orthographicSize 8.4375 -> 37.5 visible world units; canvas is 30   -> 7.5 units (120 px)
                   of empty world, 60 px of it on each side
```

The renderer letterboxes. The pointer did not. `GameInputRouter` converted the mouse as a **pure proportion of
the window**, which silently assumes the canvas *fills* the window. Measured, not argued (probe at 2000x900, and
`pointing_at_a_drawn_pixel_on_a_wide_window_lands_on_it` holds it):

```
mouse px     0 | conversion says canvas    0 | actually drawn at  -60 | off by +60 px
mouse px  1000 | conversion says canvas  240 | actually drawn at  240 | off by   0 px   <- centre always right
mouse px  2000 | conversion says canvas  480 | actually drawn at  540 | off by -60 px
```

Every pointer position was stretched from the window onto the canvas, by a factor of
`240 / (bar + drawnW/2)`. That is the whole of "left goes right, right goes left".

**Why the alerts CLOSE still worked.** The stretch is an *X-scale*, so it is smallest where the canvas's centre
is drawn: a 46 px plaque centred at screen x 855 needs a 17.7 px aim instead of 23 -- a hit, since the plaque is
taller than it is wide and the vertical axis was never wrong. The page pads sit further out, are 40 px wide, and
sit on the control band: at the same window the letter's NEXT pad is stretched **28 px** sideways, more than its
own half-width. Same cause, different margin. This is why "one button works and the rest do not" was not a second
bug.

**Why my gates were green, and this is the recurring fault.** `painted_pad_does_not_answer` converted the pad's
centre to a screen point with `CanvasToScreenForTest`, then converted it back with the router -- and **both were
the same pure proportion**, so the letterbox error cancelled inside the test. This is the *identical* mistake the
corner test made in BUG-165, caught the second time. Its window list was 1920x1080, 1280x720 and 1000x700: 16:9,
16:9, and a shape where the canvas fills the width. **Every shape the gate tested was one where the bug cannot
appear.**

**When it started, honestly.** BUG-152's fix ("the conversion never needed a camera") removed `Camera.main` from
`ToCanvas` and replaced the camera maths with a proportion. Measured from the pointer's behaviour, the pure
proportion is exact **only** at 16:9. His window since then has not been 16:9, which is why the layout worked and
the aiming did not. The earlier line was `screen.x * 480 / Screen.width` too -- so the proportion was always
there; BUG-152 removed the camera *check*, and the check was the only part that had ever looked at the view.

**The fix.** `GameInputRouter.CanvasRectOnScreen(w, h)` asks Unity -- through the same camera that draws -- where
the canvas's own bottom-left corner is on screen and how big it is drawn, by projecting the canvas's two corners
with `WorldToScreenPoint`. `ScreenToCanvas` is then `(screen - rect.origin) / rect.size`, a position and a scale
and no flip. `ScreenToCanvasTopDown` is the one place the rules' y-down convention meets it, and `FindAt` -- the
last hand-rolled copy in the file -- now goes through the same function as the click path, so hover and press
cannot disagree. A 16:9 window returns the whole window and changes nothing.

**The gates that hold it, and the negative control.**

```
pointing_at_a_drawn_pixel_on_a_wide_window_lands_on_it   6 window shapes x 143 canvas pixels
the_letterbox_is_not_the_canvas                          the bars are not the page
painted_pad_does_not_answer                              now asks the CAMERA, not the conversion
```

`WorldToScreenPoint` was added to the headless stub with Unity's real arithmetic (`orthographicSize` is **half**
the visible height, times `aspect`), because a stub returning zero would have made the gate agree with the bug.
The page gate was rewritten to ask the camera where each pad is drawn -- an independent witness -- instead of
inverting the conversion it is testing.

Putting the pure proportion back fails three gates:

```
FAIL pointing_at_a_drawn_pixel_on_a_wide_window_lands_on_it: at 2000x900: canvas pixel (0, 0) is drawn at
     screen (200, 0) but the pointer conversion calls it (48.0, 0.0) -- off by 48.0 px in x.
FAIL the_letterbox_is_not_the_canvas: the rect came back as x 0.0 width 2000.0
FAIL painted_pad_does_not_answer: help page HelpPage paints at 268,232 40x26 and a press at its centre hits
     NOTHING at 1000x700
3 TEST(S) FAILED
```

Restored: `ALL TESTS PASSED`, both compile passes `0 Error(s)`.

## BUG-168 -- the lamp could be switched from the desk beside it, and my own test demanded that

**The player, v130.44:** *"the lamp in the menu can be clicked anywhere near it, not exactly in it."*

**What was actually there.** `MenuLayout.InLamp` accepted `x 420..479, y 62..193` -- the sprite's box plus 2 px of
slop. `art/kit/menu/lamp.png` is 56x132, and its INK is only `x 8..52, y 0..119`. Measured, not assumed:

```
the shade   ink x  8..52,  y   0..57     (a hollow bell: rows alternate wide / narrow)
the pole    ink x 27..28,  y  55..113    (TWO pixels wide)
the base    ink x 19..36,  y 114..119
```

`Blit` puts PNG row 0 at canvas `LampY = 62`, so the fixture on canvas is `x 430..474, y 62..181`. The old box
therefore answered on **10 px of empty desk either side** and **12 px of empty desk below the base**. A click
under the lamp switched it. He was describing the bug exactly.

**The fix.** The target is now the fixture's own three parts, measured off the PNG: shade `430..474 x 62..119`,
pole and base `441..458 x 119..181`. The pole is widened from its true 2 px to the base's 18 px so it can be
aimed at, and that widening stays inside the fixture's own outline -- `x 441..458` is the base's ink, not a guess.

**Why the test did not catch it, which is the part worth writing down.** `MenuTests.TheLampIsWhereItIsDrawn`
(v130.5, BUG-039) asserted that the four CORNERS and the middle of the sprite's 56x132 box all answer. Three of
those points are empty pixels. The test was not testing "the target is the lamp" -- it was testing "the target is
the lamp's bounding box", and it would have failed the correct fix. This is the same shape as BUG-167: when a fix
makes the old invariant false, the invariant has to be rewritten to the new truth, not deleted. It is rewritten:
five PAINTED points must answer, and three empty ones inside the same sprite box must not.

**The gates that hold it, and the negative control.**

```
tools/art/check_menu_lamp_target.py   reads lamp.png's alpha and the rects out of MenuLayout.cs
TheLampIsWhereItIsDrawn               5 painted points answer, 3 empty corners do not
```

```
PASS  the menu lamp answers on every pixel it is drawn on, and nowhere else
       ink bbox x 8..52 y 0..119 -> canvas x 430..474 y 62..181
       1366 ink pixels, 0 missed, 0 accepted pixels outside the fixture's own outline
```

Putting the bounding box back fails both:

```
FAIL: the menu lamp's target is a BOUNDING BOX, not the fixture's own parts ...
Unhandled exception: a click at (422,62) is the EMPTY top-left corner of the lamp's sprite file and it switches
the lamp -- the target is a bounding box, not the fixture (BUG-168)
```

## BUG-169 -- four of his six faults were one null: a binding made by the builder is not saved with the scene

**The player's console, v130.44:**

```
[HR//0D] the lamp is switching, but no renderer is bound to it -- the light will change and the fixture will
not. Run HR//0D > Build Desk Scene.
```

He ran `Build Desk Scene`. Nothing changed. The advice on the end of that warning was wrong, and so was the
theory that the scene was stale: `desk_layout.json` has a `lamp` layer and `DeskSceneBuilder` binds it on every
build.

**The real cause.** `Build Desk Scene` builds the scene in the editor, binds each view to the objects it just
created, and saves. Unity writes a component's fields to the `.unity` file ONLY if they are serialized. These
were plain private fields:

```csharp
private SpriteRenderer _sr;        // LampView
private SpriteRenderer _sr;        // MonitorScreenView -- the glass sprite
private Texture2D      _tex;       // MonitorScreenView -- the tube's picture
private SpriteRenderer _panel;     // DeskEvidenceOverlay
```

So the scene was saved with all four null. On Play, `Awake` ran, found no `SpriteRenderer` on the controller
object (correctly -- a controller is not the fixture by design), and watched the field stay null forever.
`DeskSceneBuilder.Bind` is only called while the scene is being BUILT; nothing called it on load.

One null explains four of the six faults he reported:

```
lamp fixture unbound          -> LampView._sr null        -> "no renderer is bound"      (BUG-169a)
monitor off                   -> MonitorScreenView._tex + _sr null -> bezel with no picture (BUG-169b)
no text after APPROVE/REJECT  -> overlay ShowCallout -> Repaint -> `if (!_ready || _panel == null) return;`
applicant parts answer with
  no callout                  -> the same `_panel` null; the click was never the problem (BUG-169c)
```

**The fix, in three shapes, all cheap.**

1. `[SerializeField]` on each, so a binding made at build time is actually saved.
2. A look-up on load, so the scene file he already has on disk heals instead of warning. `LampView` finds
   `DeskRoot/L_lamp`; `MonitorScreenView.EnsureGlass()` rebuilds the tube from the layout and the atlas the first
   time `Bind` runs; `DeskEvidenceOverlay.EnsureReady()` finds its child `Panel` on the first repaint.
3. A warning that says what is actually missing, instead of sending him to rebuild something that is fine.

`LampView.BindHalo` also adopts an existing `LampHalo` child before creating one -- a healed scene would
otherwise have painted a SECOND halo behind the same shade.

**The gate.** `tools/check_scene_bindings.py` walks every `.cs` under `unity/Assets/Scripts`, and for each
component-typed field it asks: is the only assignment to it made by a method a BUILDER calls, with a reference the
field did not create? If so the field is either `[SerializeField]` or it must re-obtain the reference in
`Awake`/`Start`/`OnEnable`. Fields the component creates itself (`new GameObject`, `AddComponent`, or a helper
that does) are exempt, because they cannot be stale.

It found `MonitorScreenView._sr` and `DeskEvidenceOverlay._panel` on its own -- two of the four -- which is the
proof that it tests the rule and not the three files I happened to look at.

**And the gate's own first version was wrong, in the way this project keeps having to correct.** It counted
`_sr = null` in `Awake` as "restores itself" and passed a `LampView` that still warned at the player. A restore
has to be a look-up (`GetComponent`, `Find`), not an assignment of null; and it has to happen on LOAD, not in any
method that happens to touch the field. Tightened, both negative controls bite:

```
without [SerializeField] and without the heal:
    unity/Assets/Scripts/Game/Desk/MonitorScreenView.cs: SpriteRenderer _sr  (only assigned in Initialise)
    unity/Assets/Scripts/Game/Interaction/DeskEvidenceOverlay.cs: SpriteRenderer _panel (only assigned in Initialise)
```

**What is still not proven.** The three page-pad faults (letter and help) do not share this cause: the pads are
emitted by `HudRules.Objects` and hit-tested against a list rebuilt every frame, and `HudClick` does run while a
page is open. The state dump now prints, for the open page, each pad's id, rect and state -- and for the applicant,
each part's canvas centre with whether the router's own round-trip reaches it. The next report answers that with a
fact instead of another theory.

## BUG-170 -- I fixed "monitor off" and made it "monitor white": the heal built a texture nobody wrote to

**The player, v130.45:** *"Lamps now works properly"* (BUG-168 and the lamp half of BUG-169, both confirmed).
*"In game monitor is now white screen."*

**This one is mine, and it is one line.** BUG-169's `EnsureGlass()` rebuilt the tube's texture and sprite on
load, then called `Repaint` -- which begins:

```csharp
private void Repaint(bool force)
{
    if (_glyphs == null || _tex == null) return;   // <-- _glyphs was still null
```

`_glyphs` is only ever built by `Initialise`, which only `Build Desk Scene` calls. So the heal produced exactly
what it was supposed to and then painted **nothing** into it. A `Texture2D` that has never been written to is
**not** black and not garbage: Unity hands back **white**. His screenshot is a pale grey rectangle where the
desk's CRT should be, and his words are literal: "monitor is now white screen".

**And the gate I wrote to prevent BUG-169 could not see it.** `_glyphs` is an `IGlyphSource` -- an interface, not
a `SpriteRenderer` -- so `check_scene_bindings.py` had no opinion about it. The gate tested the *fields it knew
to look for*, which is the same self-agreement that has hidden the last four bugs.

**The fix, in the order the tube actually needs things.**

```
EnsureGlass()  ->  BindSprite()   the renderer, the glass rect, the sprite, and the texture FILLED with the
                 |                tube's own dark tone before anybody paints into it
                 -> BuildGlyphs() the one glyph source, from the same Load() everything else uses
                 -> Repaint()     only now: something to paint with, and something to paint into
```

`_bg` was a plain private field as well -- the same BUG-169 class -- so a loaded scene got alpha 0, a
**transparent** tube. Serialized now, and `BindSprite` refuses a zero-alpha background. A fresh texture is
pre-filled with it, so even a refused repaint can never show a blank sheet again.

## BUG-171 -- the applicant never changed, because the chair was indexed by the DAY number

**The player:** *"Applicant does not shuffle on every approve and reject unless its a new day."*

```csharp
public ApplicantRecord Current { get { return PersonAt(Day); } }   // before
public ApplicantRecord Current { get { return PersonAt(CurrentIndex); } }   // after
```

`Day` is **1-based**; `CurrentIndex` is **0-based**. On day 1 the chair held `today[1]` -- the SECOND person --
and the day's first applicant was never seen at all. `Submit` advanced `CurrentIndex` on every stamp and
**nothing read it**, so all four interviews of a day were one face. On day 5 there are five people, so
`today[4]` is the last and the day "worked", which is why it looked like "it only changes with the day" rather
than "it is off by one".

**Why 330 green tests missed it -- the fifth instance of one failure mode.** `ArcTests` has a helper, and the
comment above it says:

> `// PersonAt(CurrentIndex), not Current: Submit() advances the chair`

The test was written against the CORRECT reader. The game called the broken one. So the suite proved a property
of `PersonAt` while the desk ran on `PersonAt(Day)` -- and never once called `Current`.

The helper now reads `Current`, like `DeskSession`, the HUD and the monitor do, and the new gate
`TheChairMovesOnEveryStamp` drives the real reader through a whole day for 25 seeds and requires: every name
distinct, the day's FIRST applicant interviewed first, and nobody left in the chair at the end.

```
PASS  every stamp puts a new person in the chair, and the day starts with its first applicant
one word put back:
Unhandled exception: seed 1: the first interview was Divina Jarabejo# but the day's first applicant is
Imelda Roxas# -- the chair is indexed by the DAY number, not by the person (BUG-171)
```

## BUG-172 -- the state dump was wrong in three of its own lines, and one of them accused an innocent system

The dump earned its keep (it proved the lamp bound, the panel bound, the exact pads, and `ShowingMenu True`).
But three of its lines were mine, not the game's, and one of them would have sent me chasing the wrong bug:

| Line it printed | What was actually true |
|---|---|
| `MonitorScreen MISSING` | the glass is a child of **`L_monitor`**, not of `DeskRoot`, and the dump only looked under `DeskRoot`. It asks the SCENE now (`FindFirstObjectByType`), which cannot be wrong about where a component lives. |
| `rules say 0 object(s)` next to `objects 6` | the dump fired 4 s after Play, **while the front door was up**, so there was no session behind the model it asked. It printed a disagreement that was an empty question. It now says so, and prints the live count beside it either way. |
| `hotspots ... 0 of 9 reachable`, every part at `x 112` with sizes like `1032x240` | it measured in **canvas pixels** and called `CanvasOfForTest`, which returns **world units**, then "verified" them with a round trip through the router against itself -- true at every point, including every wrong one. It now measures each part's **DRAWN** rect (the same `HotspotHitTest` call `BuildHotspots` uses) and whether that rect is inside the canvas. |

The lesson is the same one as always, pointed at my own tooling: **a diagnostic is code, and it gets gated like
code.** A dump that prints a confident wrong answer is worse than no dump, because it is read as evidence.

**Two additions so the pad question stops being a theory.** `HelpToggleCount` and `LetterToggleCount` are
incremented **before** any refusal in `ToggleHelp`/`ToggleLetter`, and the dump prints them beside the page
state, plus every reason `ToggleLetter` can decline. "The press never arrived" and "the press arrived and was
refused" are different bugs with the same symptom; those lines separate them.

**And the warnings are gone.** Every gate run used to print five `CS0108` from the stubs and six `CS0649` from
JSON DTO fields Unity fills by reflection. Both compile passes now print **0 Warning(s), 0 Error(s)** -- not for
tidiness, but because a wall of noise is how a real warning gets missed.

## BUG-173 -- the corner plates were never mis-aimed: a press was thrown away between 0.30 s and 0.45 s

**The player, five rounds running:** *"Letter and Help tab buttons still does not work."*

**Five rounds of fixes went the wrong way, and this is why.** v130.25 fixed a real bug (`down` committed, so a
press made to test a pad stamped the applicant) by introducing one rule: a press is a **down and an up on the
same object inside `TapSeconds`**. The value was 0.30. The hold bar was 0.45. Nobody checked what happened
between them, and what happened was **nothing at all**:

```
released  < 0.30 s   the tap        -> commits
held     >= 0.45 s   the hold       -> the plate arms, nothing is committed
released  0.30..0.45 NOTHING        -> no tap, no hold, a deny cue, and the player pressing again
```

150 ms of dead air, and it does not land evenly across the HUD. The plates that were reported dead are
**74x16 (LETTER)** and **46x12 (HELP)**. The pads that always worked are **74x24 (APPROVE/REJECT)** and
**74x20 (CONTAIN)**. A short plate is a plate you steady your hand before clicking, and steadying your hand
is how you land in the dead band. The bug was in the clock, not in the geometry.

**And the gates agreed with the bug.** `HoldNeverCommits` in `tools/CoreTests/DeskReadTests.cs` opened with:

```csharp
True(PointerRules.TapSeconds < PointerRules.LongPressSeconds, "a tap and a long press overlap");
```

It **demanded** a gap between the two thresholds. A gate that asks for a dead band will never find one. This
is BUG-161's shape again -- a gate green because it was asserting the defect.

**What the probe measured, before a line of the fix was written.** Headless, real `HudRules.Objects` at his own
desk state (from `image-9.png`: day 1/5, subject 1/4, HIRED 0/3, letter unread), through the router's own two
conversion functions at his own window (881x382, canvas drawn x 101.2..779.8):

```
Letter   6,26   74x16  clickable=True      hit at LETTER centre (43,34) -> Letter
Alerts   382,40 46x12  clickable=True      hit at HELP   centre (453,46) -> Help
Help     430,40 46x12  clickable=True      every desk object round trips to itself
Approve  6,240  74x24  clickable=True
Reject   86,240 74x24  clickable=True
Contain  6,212  74x20  clickable=False     (correct: nothing inspected yet)
```

And the drawing matched too, measured off his screenshot: canvas y 26 (the LETTER rect) lands at screen y 83,
and the drawn band measures 83; canvas y 240 (APPROVE) lands at 467, and the drawn band measures 467. **The
rules, the conversion and the painter were all correct and all agreed with each other.** The only thing left
was the duration.

**The fix, in three parts.**

| Part | Where | What it does |
|---|---|---|
| the dead band is gone | `PointerRules.TapSeconds = LongPressSeconds` | every release is now either a tap (commits) or a hold (arms). There is no duration in between, because the thresholds are the same number. |
| a hand is not a pixel | `PointerRules.PressSlopCanvasPx = 6` + `StayedOnTarget` | down and up must still be on the same object, but may slide 6 canvas px -- the same tolerance the hotspots already use. A drag across the desk is still a drag. |
| a swallowed press is un-swung | `GameInputRouter.DispatchPointer` | three bare `return`s dropped the release that carries the commit. The page bail (`HelpVisible || LetterOpen`) swallowed the release on the plates whose words are CLOSE FILE and CLOSE PAGE; the debounce dropped the whole call, including the un-arm. Both now do their job and still swallow what they were meant to swallow. |

**The gate, and the negative control that proves it is not decoration.** `tools/CoreTests/CornerPlateTests.cs`
presses every desk object at durations a hand actually produces (0.08 through 0.60 s) through the router's own
conversion at his window shape, and sweeps the clock in `HoldNeverCommits` to forbid the band outright.
Putting `TapSeconds = 0.30` back:

```
Unhandled exception: System.Exception: Letter: a 0.30 s press commits nothing and is drawn as nothing
-- this is BUG-173, and it is why the corner plates were reported dead five times
```

```
PASS  45 presses across 6 desk objects: every one either commits or arms, none is dropped
      (no dead band between 0.30 s and 0.45 s)
PASS  a hand that wobbles 5.4 px still presses the plate it started on; a real drag never does
PASS  LETTER 74x16 and HELP 46x12 answer at every corner of their own rect, not just the middle
PASS  every release is a tap (< 0.45 s) or a hold (>= 0.45 s), never neither
```

**THE LESSON, and it is the third time this project has paid for it:** when the same control is reported dead
three times and the geometry keeps checking out, the fault is not in the geometry. The next thing to measure is
the *clock*, and the second thing to read is the gate that blessed the behaviour.

**What is still not proven:** this build has not been played. The plates answering on his machine is the only
proof that counts, and his desktop state dump prints `asked for letter` / `asked for help` -- if those numbers
move and nothing opens, the press arrived and was refused, which is a different bug in a different file.

## BUG-174 -- the hire limit moved to three per day, and that exposed a content number nobody had checked

**The player, his words:** *"Ill change the Hired into 3 per day not for the whole game."*

The rule now lives in `ShiftController.HireLimitPerDay = 3` and is measured against `DaySyntheticHired`, which
`EndDay` resets. `SyntheticsHired` still counts the run, because the ending and the save read it. The tube now
prints **today's** budget (`GameHudObjects` reads `DaySyntheticHired`), and the warning line that said
`NEXT HIRE ENDS IT` -- a promise the new rule does not keep -- now says `3 HIRES MAX PER DAY` (19 cells of a
21-cell column).

**What fell out of the change, measured rather than assumed.** A probe over six seeds of the real generator:

```
seed 1: day1 n=4 syn=1  day2 n=4 syn=1  day3 n=5 syn=2  day4 n=5 syn=2  day5 n=5 syn=2
```

**No day ever contains three synthetics.** The day plans are `(4,1) (4,1) (5,2) (5,2) (5,2)`. So under the
new rule the per-day budget **can never be spent**, and the `DefeatedPerfectEmployee` ending is now
unreachable by hiring -- a player who approves every synthetic they are ever shown is stopped by *trust*, not
by the limit. That is not a bug in the code; it is the content and the rule disagreeing, and it is written into
the gate as an assertion (`busiestDay < HireLimitPerDay`) so the next content change flips it and says so.

**Not changed, because it is a content decision and not mine:** day sizes, the number of synthetics per day,
the five-day arc, and the human bait. Raising a day to eight applicants with three synthetics would make the
budget real. **This is the open question below**, and it is the natural companion to the pacing request.

## BUG-175 -- the pages opened and shut themselves: the pointer was read BELOW the key guards

**The player, v130.47, sixth report of the same two plates -- and the first one that named the right half:**

> *"I will do one last fix, the problem is that the Letter and the help button DOES open the tabs, but the
> problem is the buttons IN them."*

He was right, and his own state dump had already proved it in two adjacent lines:

```
asked for       letter x2   help x2
HelpVisible     False   page 0
```

**Both pages were opened twice and both were closed again by the same press.** Not refused. Flinched. Five
rounds of "the plates are dead" were really one round of "input stops when a page is up", and v130.47's clock fix
is what made the pages open far enough for the second half to become visible.

**The cause, and it is a `return`.** In `GameInputRouter.Update()` every keyboard branch ends with a bare
`return;`, and the entire mouse-press block sat BELOW them, under `if (kb != null)`. The desk branch's two
guards --

```csharp
if (game.HelpVisible) { ... return; }
if (game.LetterOpen)  { ... return; }
```

-- therefore returned on **every frame** while a page was up, *before the mouse was ever read*. So:

| What the player did | What happened |
|---|---|
| click LETTER / HELP | the pad is in the branch ABOVE those guards, so it fired, and the page opened |
| click CLOSE / PREV / NEXT on the page | the guard above returned first; the press never reached `DispatchPointer` |
| press SPACE or H | the keyboard branch still ran -- which is why the page seemed to open and instantly vanish |

A page could be opened and could never be closed, turned or flagged by the pointer. The only way out was a key.

**The fix** is a move, not a feature: the pointer block is lifted to sit **above** the key guards, so a full
screen surface owns the pointer *and* the keys on the same frame. The comment now says why, because this is the
third round lost to ordering (BUG-096, BUG-100, then this).

**Why 338 green tests missed it, and what now covers it.** Every existing gate modelled the page or the rules --
54 pads across 6 window shapes, all "answer at their own centre". None asked *whether the router reads the
pointer at all while a page is up*, because that is a property of the ORDER OF STATEMENTS in one method, not of
any value. `tools/CoreTests/PagePadTests.cs` now asserts it directly:

```
PASS  the pointer is resolved before the page's key guard (BUG-175), and the page still swallows every desk key
PASS  19 page controls across 4 sheets answer at their own centre while their page is up
PASS  every sheet of the letter and both help sheets have a pressable turn and a pressable way out
```

and the negative control, moving the block back below the guards:

```
Unhandled exception: BUG-175 IS BACK: the pointer is read AFTER the page's key guard, so while a page is open the
guard returns first and the page's CLOSE / PREV / NEXT pads never see a press.
The pointer must be resolved ABOVE the keyboard block (line 260 vs 355).
```

**Two more things this gate caught in its own first drafts**, both worth writing down because they are the
usual shape:

1. It matched its own **comment**. The documentation of BUG-175 literally contains
   `if (game.HelpVisible) { ... return; }`, and the gate searched raw text and reported the bug at the line
   where the bug is *described*. It strips comments now -- a gate a comment can trip gets deleted by the next
   round.
2. It **lied to the code**. Its first help-page model omitted `HelpPageCount`, so it defaulted to 0, so
   `HudRules.Available` correctly drew NEXT dead and the gate blamed the button. The button was right and the
   test was wrong -- the premise is part of the test. It now builds the model the way `GameHudObjects` does.

## BUG-176 -- the state dump printed a version it was not

**The player's v130.47 dump:** `version   130.45` -- from a build that was two rounds newer.

It was a hardcoded string in `RuntimeStateDump`. This is BUG-172's lesson in a new costume: **a diagnostic that
misstates its own provenance makes every line under it suspect.** It cost a day earlier in the project when I
read a v130.45 dump as evidence about v130.46 and concluded the letter counters did not exist.

There is now exactly one constant:

```csharp
public const string BuildVersion = "130.48";
```

and the gate refuses a second one anywhere in the file, in code (comments excluded -- see BUG-175's first
draft). `PASS  the state dump reads its own build number (130.48) from one constant`.

## BUG-177 -- the handover was accurate about the code and blind about the work: four of his requests had no home

**The player, 2026-11-30, after reading `docs/21-agent-handover.md`:**

> *"I have read the agent hand over file, I have noticed some missing features that I asked for you to do but
> seems to be unrecorded."*

He then named four: **the day's emails** (judge AI from human, what to click), **the after-shift walk through
floors including a database room** (floors as a measure of how far the AIs have got; permission and file-change
requests as things to allow or refuse), **the fork between interviews** (continue interviewing or step out and
investigate), and **real attacks with hinted puzzles**.

**Every one of those had been asked for in an earlier round.** None of them was in the handover. That is the
fault, and it is mine twice over:

1. The handover was written from the **state of the code** (what compiles, what is gated, what is broken), and the
   code contains none of those four things -- so a document organised by the code could not contain them either.
2. The document that *did* hold them, `docs/86-whats-owed.md`, is dated **2026-11-27**, covers eleven old
   questions, and says two of the four are "PLANNED". Its last line points at another plan (`docs/87`) as "now the
   active plan", which then went quiet. A request written in a stale file, pointing at a superseded plan, is a
   request that has been forgotten with paperwork.

**The same failure had already happened twice and I did not recognise it as a class.** The player's own
`orders/04-IMPORTANT-MEMORY.md` exists because instructions kept getting lost; `tools/check_orders.py` exists
because that folder nearly vanished; `docs/92-THE-LEDGER.md` exists because findings kept going unrecorded. Each
time the fix was a file. Each time the file was organised around **my** work rather than **his asks**, so each one
could be complete and still lose a request.

**The fix is an order of columns, not a new document type.** `docs/95-THE-ASKED-FOR-LIST.md`:

- one row per request, in **his words**, with an ID (`A01`..`A31`);
- a **state** from a fixed six-word set, so "not started" can never be written as "in progress"; and
- an **evidence** path in every row -- a file, a gate name, or the literal word `unproven`.

That last column is the one that matters. It makes a row impossible to write optimistically: `DONE` with no file
behind it is a **fail**, and `A07`..`A10` (the four he named) may not read `DONE` at all until someone edits the
gate's list deliberately.

**Gates:** `tools/check_asks.py` -- the file exists and is not gutted; every row carries a state and evidence; the
row count may rise and **never fall** (a finished request keeps its row and changes state); the four named
requests must be present and open. Wired into `orders/RUN-v130.48.ps1`, `orders/CHECKLIST.md` sections A and C, the
`orders/00-READ-FIRST.md` index, and `tools/check_orders.py` (13 files now, where the file is one of them).

**Negative controls, all three run on purpose:**

```
the file deleted          -> FAIL: docs/95-THE-ASKED-FOR-LIST.md is gone ... Four of its rows were lost from
                             the handover once already.
one row removed           -> ASK 30 rows, under the 31 floor -- rows have been removed. A finished request keeps
                             its row and changes state; it is never deleted.
A07 quietly set to DONE   -> ASK line 47 (A07): reads DONE, but it is one of the four requests that went missing.
                             If it really is finished, remove it from MUST_BE_OPEN in check_asks.py deliberately.
```

Restored, the gate prints `PASS: 31 asked-for rows intact, 25 of them still open, every row names a state and an
evidence path`.

**The rule this bug adds to the project:** a handover is written from **his list first and the code second**. If
the two disagree, the list wins -- the code is what exists, the list is what was asked for, and the gap between
them is the work.

---

## BUG-178 -- the inbox was built on the wrong surface, and the player had to point at the monitor

**Reported 2026-12-01, after playing v130.50.** His words, two sentences that are one fault:

> "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant details"

> "why does the page close when looking at another email, maybe the page itself should transition not overlap
> each other"

**What I built, and why it was wrong.** v130.50 printed the day's mail onto a **sheet** -- `InboxPage.cs`, at the
letter's own geometry, painted through `PageSurface`, laid over the desk. It passed 44 gates. Every one of them
asked whether the sheet was correct: the geometry, the wrap, the pagination, the answer pad. **Not one asked
whether the sheet should exist.** The game already has one thing that is paper (the applicant's letter) and one
thing that is a screen (the CRT, which prints the applicant's card and the shift's numbers). Mail is not the
letter, and the desk is where the player's hands are; a sheet over it hid the plate he had just pressed.

**Two symptoms, one cause.** "The page closes when looking at another email" was `InboxPage` being destroyed and
re-raised at the desk's overlay layer on every turn -- the player saw a page shut and another open. And because
`DeskBootstrap.OpenInbox` had called `Presenter.Hide()`, closing the sheet was the *only* path that brought the
applicant back, which is why the two halves of the screen could disagree at all.

**The fix is a deletion, not a move.**

| path | v130.50 | v130.51 |
|---|---|---|
| `Game/Desk/InboxPage.cs` | the sheet | **deleted, with its meta** |
| `Game/Interaction/GameHudObjects.cs` | `PaintPage` had an inbox branch | branch removed; `PaintPage` is for paper again |
| `Game/Desk/MonitorScreenView.cs` | printed the applicant | `Mail` / `ShowMail(day)` / `ShowingMail`: one tube, two cards |
| `Game/Desk/InboxGlass.cs` | -- | **new**: the mail painted into the tube's `Color32[]`, 25x11 |
| `Game/Interaction/DeskBootstrap.cs` | `Presenter.Hide()` on open | `ShowMailOnGlass` from open, close, turn, answer, new day |
| `Core/Rules/InboxRules.cs` | sheet budget `PageCols/PageRows/PageLines` | sheet budget deleted; the glass's budget is the only one |
| `Core/Rules/HudRules.cs` | one answer pad at 20, turns at 312..464 | verdicts 20/64/114 (end 160), turns 268/312/390 (end 464) |

**The pagination rule outlived its surface.** `SheetCount` was frozen once an email was answered, because
answering adds the receipt's rows and a page invented after the fact would appear behind the player. That rule
was never about paper, so it moved to the glass unchanged -- and on the real content it prints 2 or 3 pages for
all fifteen templates with no `~MORE` left over.

**The gates this bug adds, and the shape of them.** Two of the eleven new gates assert an **absence**: no file may
paint the inbox as a sheet, and `PaintPage` may not draw the mail. That is uncomfortable and correct -- the next
feature (A08, the walk) is the one that would put a page back over the desk. A third gate counts the five places
`ShowMailOnGlass` must be called. It found six, because the new-day reset was missing when I wrote it: a shift
starting after an evening of mail would open with yesterday's letterhead on the tube.

**And one self-inflicted lesson, recorded because it is the second time.** The first cut of the "no sheet" gate
scanned `GameHudObjects.cs` **with its comments included** and fired on the comment that explains why the mail is
NOT painted there. A gate that prints FAIL for a non-fault trains the player to ignore gates -- v130.49 already
paid for this once with `| A07`. Every source-scanning gate now strips comments first, and the stripper was run
against the real file before the gate shipped.

**Rules for the project, from this bug:** a surface is a design decision, not a rendering detail, and it is the
player's to make -- I built an inbox page because pages were what I had. When he names a surface, the old one is
**deleted**, not hidden, and a gate is added that fails if it comes back.

---

## BUG-179 -- "put the zip in Downloads first": an instruction that can only be got wrong

**Reported 2026-12-01, first paste of v130.51.** The console stopped at line 3:

```
put [HR-ZeroDay-bundle-v130.51.zip](http://HR-ZeroDay-bundle-v130.51.zip) in Downloads first
    + CategoryInfo : OperationStopped ... RuntimeException
```

**Two faults in one screenshot, and only one of them was his.** The `[name](http://name)` is a chat client
linkifying a filename when the player pasted my message back -- it reached PowerShell only as text inside my own
`throw` message, and it says nothing about the machine. Underneath it, `OperationStopped` is real: `Test-Path`
did not find the file.

**Why it was not in `Downloads`.** My block assumed `Downloads\HR-ZeroDay-bundle-v130.51.zip`:

* Windows 11 with OneDrive **Known Folder Move** redirects `Downloads` to `OneDrive\Downloads`;
* a browser set to ask puts the file where it was clicked, often the Desktop;
* a session-temp download stays in `%TEMP%`;
* and a console started **"Run as administrator"** has a different `$env:USERPROFILE` than the account that did
  the downloading -- `Test-Path` searches the admin's folders, the file sits in yours. That failure is identical,
  in a log, to a wrong-folder failure.

**The fix is to delete the instruction, not to repeat it more loudly.** Both scripts now **search**: every
download folder under `$env:USERPROFILE`, `$env:OneDrive`, `$env:OneDriveConsumer`, `$env:OneDriveCommercial`,
`$env:PUBLIC`, `%TEMP%`, the current directory, and every other user's `Downloads`/`Desktop` under `C:\Users`.
`HR-ZeroDay-bundle-v130.5*.zip` is matched, the **newest** wins, and the chosen path plus its sha256 are printed
before anything is touched. `$repo` is found the same way (a `HR-ZeroDay` folder with a `.git` inside, or a
`.git`+`unity` beside the current folder) and printed. If nothing is found, the failure **lists the folders it
searched**, so the next message is about the disk rather than about the instruction. `RUN-v130.51.ps1` also takes
`-Bundle <path>`, carried across the `-NoExit` re-launch through `$env:HRD_BUNDLE`, because a re-launched console
is a new process and would otherwise ignore the path given to the first one.

**Two latent defects found while fixing it, neither reported by him:**

1. The short block's commit message had lost its closing `"` on an earlier edit -- `git commit -m` would have
   swallowed the rest of the file as message text and the push would never have run.
2. `Test-Path (Join-Path $cand 'HR-ZeroDay\\.git')` contains a **literal** double backslash, because inside
   single quotes PowerShell does not unescape. It would never have matched. Now
   `Join-Path (Join-Path $cand 'HR-ZeroDay') '.git'`.

**The rule this adds:** a handover may not depend on a folder the player has to populate. Every path it needs is
either **found** or **printed**, and a failure names what it looked for and where. "Put the file here first" is
not a step; it is a chance to fail with no information.

---

## BUG-180 -- `git push` succeeded and killed the handover on its way out

**Reported 2026-12-01, second run of the v130.51 paste.** The log stops in the middle of step 4:

```
[front-end 01c96b4] v130.51: A07 -- the mail is printed on the CRT, and the sheet is deleted
 24 files changed, 1234 insertions(+), 1146 deletions(-)
 ...
git : To https://github.com/nonoyj/Human_Resources-Zero_Day.git
    + FullyQualifiedErrorId : NativeCommandError
```

**The commit landed, the deletions landed, and nothing failed.** `git push` writes its progress line
`To <url>` to **stderr**. PowerShell 5.1 wraps a native program's stderr in a `NativeCommandError`, and with
`$ErrorActionPreference = 'Stop'` set at the top of the block, that **terminates the script**. So the push
completed, `Tee-Object` had already written the red line into the log, and everything after it -- checkout,
merge, push to main, **and the whole gate run** -- never executed. A green outcome wearing red text, which is
the worst of both: the player cannot tell whether to act.

**The fix already existed and the short block did not use it.** `RUN-v130.51.ps1` has had `Git-In` since
v130.27, written for precisely this: capture the stream, read `$LASTEXITCODE`, decide on the code rather than on
PowerShell's opinion about stderr. The short `PASTE` block had copied the bare `git ... | Tee-Object` lines and
never got the helper, so the two handovers disagreed about how to call git -- and the one the player runs was
the one without the fix. Both blocks now route **every** git call through `Git` (same contract as `Git-In`), and
the gates through `Gate`, which prints a failing gate's lines and continues instead of throwing: **a gate's
output is evidence to be read, not an exception to be caught.**

**A finish script was shipped for this round** (`orders/FINISH-v130.51.ps1.md`) that re-runs only the half that
was lost -- no download, no unpack, no second commit: verify what is on disk, push, fast-forward main, prove the
sheet is gone, then run the gates into the log.

**The rule this adds:** *the two handovers must call external programs the same way.* A short paste that is a
copy of a section of the long script will drift from it; when it does, the drift is invisible until the player's
run stops halfway. Either the short block **calls** the long one, or every line they share is generated from one
place. And: **stderr is not failure.** Any `git`, `dotnet`, or `python` invocation in a handover decides success
by exit code, never by whether PowerShell printed red.

---

## BUG-181 -- I named the wrapper `Git` and then called `git` inside it. PowerShell chose the wrapper.

**Reported 2026-12-01, second finish attempt of v130.51:**

```
The script failed due to call depth overflow.
At line:5 char:5
+     $out = & git @GitArgs 2>&1 | ForEach-Object { $_.ToString() }
```

**Nothing was wrong with the machine, the repo, or git.** PowerShell resolves a command name by looking for a
**function**, an **alias**, or a cmdlet **before** it looks for a native program on the PATH. My helper was

```powershell
function Git {
    $out = & git @GitArgs 2>&1     # `git` here resolves to THIS FUNCTION, not git.exe
}
```

so `& git` called `Git`, which called `& git`, until the stack overflowed. `git.exe` was never reached once. The
error names neither the function nor the program -- it reports the line inside the wrapper and a 1-based index
(`0:Int32`) that means nothing to the reader.

**Fixed by renaming, not by explaining:** the wrapper is `Invoke-Git`, the gate wrapper is `Invoke-Gate` (approved
verbs, no collision with any program the scripts call). The same audit found `Apply-Bundle.ps1` and
`scripts/Push.ps1` carrying the identical `function Git` shape -- the class of bug had been in the repo for rounds
without ever recursing, because those paths had not been exercised on a machine where the function was defined
before the call.

**A gate was added, and it was wrong on its first run.** `tools/check_powershell_syntax.py` now scans every
`.ps1` for a function that invokes its own name. The first cut attributed "everything after the function" to that
function and printed **21 false FAILs** across 21 innocent files (`Die`, `D`, `Try-Run`, `Bad`, and so on). It was
rewritten to brace-match the function body and to look only for the two shapes that can actually recurse,
`& name` and `name.exe`. Verified both ways on scratch files: the bug exits 1 with a `SelfCall` row, the fix exits
2 (FALLBACK, no pwsh on this box) with nothing printed.

**A real second defect was found while reading that line:** in `$out = & $Body 2>&1 | ForEach-Object { ... }`,
`$LASTEXITCODE` is read after the pipeline, and PowerShell does not guarantee it still holds the native program's
code. "Usually" is how a gate run reports `[ok]` for a failing test. Both wrappers now capture the exit code
**immediately** after the native call, before anything is piped.

**The rule this adds:** *a wrapper may not be named after the program it wraps.* It is the same failure as the
earlier `| A07` and the comment-scanning gate: a check whose pass/fail is decided by something other than the
thing being checked. And the second rule, which this round earned three times: **read the line above the red one.**
`To https://` above a "failure" meant success; `& git @GitArgs` above a crash meant recursion.

---

## BUG-182 -- the loop was in the handovers, not in the repo. NINE of my last ten replies were plumbing.

**Reported 2026-12-01, third attempt at finishing v130.51.** He sent the identical `CallDepthOverflow`, on the
identical line, and then the sentence that matters more than the error: **"Check everything we are in a loop
again."**

He was right, and not about the stack.

**The round has been correct since `01c96b4`.** It is committed on `front-end`, pushed, and fresh-clone verified
twice. Not one line of game code has been wrong at any point. What failed, three times, was **the wrapper around
`git` in a script I wrote for him to paste** -- and each failure was in a different file:

| attempt | script | what died | why |
|---|---|---|---|
| 1 | `PASTE` | `put the zip in Downloads first` | assumed the download folder (BUG-179) |
| 2 | `PASTE` | `git : To https://...` then dead | native stderr treated as terminating (BUG-180) |
| 3 | `PASTE` | `CallDepthOverflow` | `function Git` calling `git` (BUG-181) |
| 4 | `FINISH` | **`CallDepthOverflow`, same line** | **my fix was never in his file** |

The fourth is the one that names the real defect: **the fix was in the workspace and not in the thing he pastes.**
The block I told him to run was printed in a chat message, and the corrected file (`orders/FINISH-v130.51.ps1.md`)
was written as a *document* -- so the thing on disk and the thing in the message could disagree, and did. A
handover that exists in two places with no gate between them is not a handover; it is two handovers, and the
player runs whichever one he copied.

**And the same class was still inside the repo:** `orders/RUN-v130.51.ps1` defined `function Git-In` -- a
`git` wrapper under a different name, i.e. the exact shape that bit the short block, sitting in the long script,
unnoticed by any gate because it happened not to collide. Renamed to `Invoke-Git` in both, 21 call sites, and
`tools/check_powershell_syntax.py` now fails on any function that invokes its own name.

**What was actually built while the plumbing failed:** nothing. Nine of the last ten replies produced no game
code. That is the cost of this bug, and it is worth writing down as plainly as the crash: *a handover defect
consumes rounds at the same rate as a game defect, and produces none of the progress.*

**The rules this adds, and they are the ones that break the loop:**

1. **The thing the player runs is a FILE, and the file is the deliverable.** A paste block printed in a message
   is a preview of that file, never a substitute, and both are generated from one source or the file is quoted
   verbatim. No more re-typing a script into chat.
2. **The first paste of a round must be read-only.** Verify, do not mutate, on the first contact: a read-only
   script cannot destroy a round, and its output says what is on disk before anything moves.
3. **Never name a wrapper after the program it calls**, and never give the short block and the long block
   different names for the same helper. The helper name is part of the interface.
4. **When he says "we are in a loop", stop shipping and audit.** The count of failed paste attempts is data:
   three in a row on wrapper code means the next reply is a smaller script, not a better one.
5. **A round is finished when the log says so, not when the code is committed.** Committed + unverified is a
   state this project has now sat in for four attempts; the ledger must say "waiting on a log", not "done".

---

## BUG-183 -- the error was real, and it was not from the script I gave him

**Reported 2026-12-01.** He ran the read-only verifier and got:

```
=== E. git, without any wrapper ===
The script failed due to call depth overflow.
At line:5 char:5
+     $out = & git @GitArgs 2>&1 | ForEach-Object { $_.ToString() }
```

**The verifier cannot produce that error, and this is provable, not arguable:**

* It defines **no functions at all** -- `grep function orders/VERIFY-v130.51.ps1` returns nothing.
* It contains **no `&`** -- `& git` cannot be written by a script that never writes `&`.
* Its **line 5** is `'unity\Assets\Scripts\Game\Desk\InboxGlass.cs',` -- the second element of an array.
* The stack trace names **line 5 char 5** and **`0:Int32`**: a function body five lines long whose parameter is
  `$GitArgs`, i.e. `function Invoke-Git { param([string] $What, [string[]] $GitArgs)` with the `param` line
  squashed. That is a helper pasted **into an interactive console**, not a file.

**So the console still had a function named `Invoke-Git` from a previous paste.** A function persists in the
session until it is cleared. When a *new* block that also defines `Invoke-Git` is pasted into that session, the
new definition replaces it -- but if the old body is what is running (a pipeline still queued, a partial paste,
or the error being reported from the earlier run), the recursion error is old text in a new log.

**Two things are true at once, and both are mine:**

1. **The session is not clean and nothing told the player that.** A handover script must either run in its own
   process (`powershell -NoProfile -File ...`), or clear its own names before defining them (`Remove-Item
   Function:\* -ErrorAction SilentlyContinue`). Neither was done. The long `RUN` script re-launches itself in a
   fresh `-NoExit` window for exactly this reason; the short blocks never did.
2. **A third copy of the old wrapper was still in the repo.** `scripts/Apply-Bundle.ps1` (605 lines, shipped in
   the bundle, distinct from the root `Apply-Bundle.ps1`) still read `function Git {`. Renamed to `Invoke-Git`,
   32 call sites. After that rename, **no script in the repo defines a git wrapper called `Git`.**

**And the diagnosis problem was solved with a gate, not a promise.** The new rule is mechanical:
**a first-contact script -- any file named `VERIFY-*`, `CHECK-*`, `REPORT-*` -- may not define a function and may
not invoke anything with `&`.** `tools/check_powershell_syntax.py` enforces it, so the next time an error appears
above such a script's output, the script is provably innocent. Verified both ways: a planted
`VERIFY-bad.ps1` with `function Invoke-Git { & git }` exits 1 with `ReadOnlyDefinesFunction`; the clean one prints
nothing.

**The rules this adds:**

1. **A function survives a paste.** Every handover either runs in a clean process or clears its own names first;
   "paste this into the console you already have open" is now a defect, not a convenience.
2. **The reporting script is provably innocent.** Read-only and wrapper-free, gated by name prefix, so an error
   above its output cannot be blamed on it -- and the reply stops guessing on the player's behalf.
3. **`--NoProfile -File` is how a script is run.** Not typed, not pasted: run. A paste is a transcript of a
   script, and a transcript can be interrupted.

---

## BUG-184 -- a comment in the .csproj made the entire gate suite unreachable

**Reported 2026-12-01, first console that actually ran `dotnet`:**

```
tools\CoreTests\CoreTests.csproj(95,104): error MSB4025: The project file could not be loaded.
An XML comment cannot contain '--', and '-' cannot be the last character.
The build failed. Fix the build errors and run again.
```

**The cause was one dash pair, four rounds old.** In v130.50 I wrote a comment explaining a duplicate-`<Compile>`
bug:

```xml
<!-- v130.50, docs/95 row A07: the inbox. The RULE file is already compiled by the Core glob above --
     listing it again is CS2002, ... -->
```

An XML comment may not contain `--`. MSBuild therefore refused to parse the file **at all**, so `dotnet run`
could not build the test project, so **no test in this repo could execute**. Meanwhile `check_ascii`,
`check_asks`, `check_asmdefs`, `check_orders`, `check_scene_bindings`, `check_powershell_syntax` and
`verify_fresh_clone` all printed PASS -- every one of them reads files, and **not one of them ever tried to LOAD
the file that lists the tests**. The suite was green and unreachable for four rounds, and the only reason it
surfaced is that the player finally ran the command I had been asking him for.

**This is the project's oldest bug class, one layer out.** Every previous instance was "the check was about the
content and never about whether the thing could be opened":
BUG-111 (the page painted into its own sprite), BUG-129 (the ink went to the frame and never to the words),
BUG-115 (a gate searched for a string its own comment quoted), BUG-181 (a function shadowed the program it
called). Now it is a *comment* in a *project file*: a thing no compiler reads, in a file no test opens.

**Fixed and gated.** `tools/check_project_files.py` (new) opens every `.csproj`, `.props`, `.targets` as XML and
every `.asmdef` as JSON, refuses the two MSB4025 shapes (a `--` inside a comment, a comment ending in `-`), and
checks that every `<Compile>` / `<None>` / `<Content>` path listed inside the repo exists on disk. Its negative
control reproduces MSBuild's own coordinates: put the dash pair back on a copy and it prints
`CoreTests.csproj:95:105 NotWellFormedXml`, against MSBuild's `(95,104)` -- one column apart, both pointing at the
same character.

**The rules this adds:**

1. **A gate that can be skipped is not a gate.** `dotnet run` is the only thing that executes the tests, and
   nothing verified that it *starts*. The gate list now begins with "do the project files load", not with "did the
   tests pass".
2. **A comment is not code, and it can still stop the build.** Anything inside `<!-- -->` in a project file is
   read by a parser that is stricter than the compiler, and by no test at all.
3. **When every gate is green and the tool will not run, the gates are the suspect.** The player said "what's
   wrong, read all logs" three times; the honest first move was to run the command myself, in any shell, before
   blaming his console for the stale function.

---

## BUG-185 -- six compile errors, and the gate that was supposed to catch them was opening the wrong thing

**Reported 2026-12-01, first successful build attempt after BUG-184:**

```
Program.cs(35,24)          CS0103  The name 'InboxRuleGates' does not exist
MonitorScreenView.cs(616)  CS0103  The name 'InboxGlass' does not exist
RuntimeStateDump.cs(198)   CS0128  A local named 'glassView' is already defined
HudRules.cs(946)           CS7036  no argument for the required parameter 'm' of HudRules.Make
GameInputRouter.cs(561)    CS1061  'Keyboard' has no 'iKey'
GameInputRouter.cs(619)    CS1061  'Keyboard' has no 'iKey'
```

Six errors, six different classes, every one of them invisible to all 25 gates in this repo:

| error | cause | fix |
|---|---|---|
| CS0103 `InboxRuleGates` | the gates live in `HRZeroDay.Core.Tests`; every other gate in the runner is `HRZeroDay.Tests`, and `Program.cs` imported only the second | `using HRZeroDay.Core.Tests;` |
| CS0103 `InboxGlass` | `MonitorScreenView` is in `HRZeroDay.Game`, the painter in `HRZeroDay.Game.Desk`; a sibling namespace is not in scope | `using HRZeroDay.Game.Desk;` |
| CS0128 `glassView` | my new local in `Dump()` shadowed one declared further down the same method | renamed to `cardView` |
| CS7036 `Make()` | the new INBOX plate passed 6 arguments to a 7-parameter helper: a whole `Make` overload missing its height, which is why the compiler message names a parameter called `m` and not the plate | `PlaqueH` supplied; all 24 `Make()` calls re-counted |
| CS1061 `Keyboard.iKey` | the game reads `I` for the inbox and the Input System stub declared every key it needed **until then** | `iKey` added; the stub says each letter is a real `Keyboard` member |

**The structural finding is not the six fixes, it is this:** `tools/check_project_files.py` -- written one hour
earlier, specifically to catch build failures -- **passed while all six were live**, and it was telling the truth.
It opens the project file as XML. A compile error is not a parse error. The gate I added to stop "the suite is
unreachable" answered the question "can MSBuild OPEN the file", which is a different question from "can the
compiler COMPILE it". That is the fifth time this project has shipped a gate that measured an adjacent thing.

**What was done about the classes, honestly:**

* **CS0128 (duplicate local)** is now checked by brace-matching each method body and comparing declared locals.
  Negative control: the exact bug put back into a copy of `RuntimeStateDump.cs` is found at line 199 (declared
  first at 108). It is a narrow check, and it says so.
* **CS7036 (arity)** is checked by counting arguments at every call to a same-file helper and comparing against its
  required parameter count. All 24 `Make()` calls now pass 7.
* **CS1061 (member on a stubbed type)** is checked by resolving `Type.Member` against the members declared in that
  class's own source. Two false positives found and understood (a multi-name `const` declaration, and a filename
  string), no real ones.
* **CS0103 (missing namespace)** was attempted and **abandoned**: a keyword-based scan reported 38 hits, of which
  zero were real (English words like "of" and "is" matched member names). Deleting a lying scanner was the correct
  outcome -- the alternative was another gate that cries wolf.

**CLOSED 2026-12-01 -- on his machine, by the compiler:**

```
patched CS0103 InboxRuleGates / CS0103 InboxGlass / CS0128 glassView (declaration, use 1, use 2)
patched CS7036 Make() height / CS1061 Keyboard.iKey
replacements applied: 7 of 6
Build succeeded.  0 Error(s)
```

Seven replacements for six errors, because `iKey` closes two of them. This is the first time in v130.51 that
anything compiled, and it took the player running `dotnet build` himself -- four handover failures, one XML comment,
and six static-check blind spots to get a single compiler verdict. Recorded as the price, not as a win.

**The rule this adds, and it is the important one:** *a gate must be able to FAIL on the bug it claims to catch.*
Every gate added this round was run against a planted copy of its own bug before it was shipped, and the scanner
that could not be made honest was deleted rather than kept. The absence of such a control is how six compile
errors sat behind a green gate. And the corollary the player paid for twice: **when the tool will not run, run it
and read the compiler** -- no static check in this repo replaces `dotnet build`.

---

## the reading line counted the wrong half of its fraction

**CLOSED 2026-12-01 -- VERIFIED ON HIS MACHINE (`ALL TESTS PASSED`).**

`InboxRules.ReadingLine` returned `Count - Unanswered`, which is the number of emails *already answered*. A fresh
day's desk therefore read **`INBOX 0/1`** -- "nothing to do" -- and the number counted *up* as the player worked
through the mail, which is the opposite of a to-do. His screenshot of the applicant card carries the evidence:
`INBOX 0/1` under a LETTER plaque, on the first second of the day.

It should have read `1/1` and counted down. `Unanswered` is already exactly that number.

**The interesting part is which side was wrong.** The shipped gate `The_reading_line_says_how_much_mail_is_left`
expected `INBOX  2/2` on a fresh day, i.e. it expected the correct behaviour, and the code did not deliver it. The
standing instinct in this repo -- "a gate's expectation can be the wrong one" -- is usually right; here it would
have led to editing the gate to bless `0/1`. The tie-breaker is not which file you are more willing to touch, it is
**which behaviour the player can act on**: "0 of 1 done" on a plate that is meant to nag you is a lie, whatever the
gate says. Fixed in the rule, gate untouched.

---

## a measurement that trusted the test double instead of the font

**CLOSED 2026-12-01 -- VERIFIED ON HIS MACHINE (`ALL TESTS PASSED`).**

`InboxGlass.Columns` measured the glass by `glyphs.Pitch`. The shipped font does not report a pitch; the *test
double* `HelpPageTests.Atlas` reports `Pitch == CellW` **on purpose**, so that BUG-135 (type welded together, no
letter gap) stays reproducible. So the gate measured 175 px / 5 px = **35 columns** while `InboxRules.GlassCols`
-- and the real font, 175 / (5 + 2) -- says **25**.

The defect was not the 25 or the 35. It was that *measurement and drawing each chose their own pitch*: `Row()` drew
at `glyphs.Pitch` and the rules wrapped at 25, so on the shipped font the wrap width and the pixel layout were two
independent numbers that happened to be maintained by hand. Now one function, `PitchOf`, derives the step from the
cell geometry, and `Columns()` and `Row()` both call it. A future change to the font's spacing moves the wrap and the
pixels together.

**Rule:** a test double may legitimately lie about the thing it is a double of. Never let a *measurement of the
shipped artefact* read a number off one.

---

## `System.Text.Json` silently ignored every field on `InboxItem`

**CLOSED 2026-12-01 -- VERIFIED ON HIS MACHINE (`ALL TESTS PASSED`).**

His run: `FAIL inbox_template_no_id  email_credential_request.json`. The file was correct -- `id`, `kind`, `from`,
`subject`, `body` all present and valid. The shipped loader accepted it. The game read it fine.

The gate did not. `InboxRulesTests` read the templates with

```csharp
System.Text.Json.JsonSerializer.Deserialize<InboxItem>(json)   // no options
```

and `System.Text.Json` **binds properties by default and ignores public fields entirely**. `InboxItem` is all public
fields -- it has to be, because Unity's `JsonUtility` skips properties and the class comment says so -- so the gate
was handed an object whose every field was `null` and correctly reported "no id" about its own reader.

Two files in this repo already carried the fix (`HotspotReachTests`, `NightCardTests` both build
`new JsonSerializerOptions { IncludeFields = true }`). This file did not, and nothing made the omission visible
because a *successful* deserialisation of an all-null object throws nothing.

**Rule:** a green-adjacent gate that reads shipped content must be run against a KNOWN-GOOD file and must be seen to
read a field out of it. `Deserialize` returning non-null is not evidence of anything.

---

## the INBOX plate was drawn across the applicant's face

**CLOSED 2026-12-01 -- VERIFIED ON HIS MACHINE (`ALL TESTS PASSED`).** From the frame gate: `Inbox intrudes on the play band (the
applicant's face)`. From the player, first: *"inbox button is in the middle"*.

The plate was placed at `x 120, y 54` in v130.50 with the reasoning "a desk object may not cross x 120". True, and
inverted: the band is `x 120..380` by `y 40..230`, so a 64 px plate *starting* at 120 is not beside the band, it is
**64 px inside it**. The comment argued for the right edge and the constant chose the wrong side of it.

Moved to the right-hand plaque column (`412, 54`, 64 x 12): under HELP, clear of the security board, clear of every
other desk object, out of the band, inside the frame. The candidate on the left spine was tried and refused by
CONTAIN at `x 6..80 y 212..232` -- it would have been drawn on the button.

**Rule:** "outside the band" is a statement about the whole rect, so it must be checked with the whole rect. Every
placement in this round was verified by computing all nine desk rects and testing intersections, not by eyeballing
the coordinates.

---

## BUG-190 -- "one live bundle" was a habit, not a fact

**CLOSED 2026-12-01.** The ledger said, for several rounds, that exactly one bundle sat on Drive because the old
one was deleted each time. It was true of the last round and false of the folder: a listing returned **46 files**,
from v130.8 to v130.51. Each round deleted *its own* predecessor and never looked at what the predecessor had left
behind, so the folder grew by one every round while every individual round was correct.

All 46 were deleted; a re-listing returns `Found 1 files` (`HR-ZeroDay-bundle-v130.52.zip`,
`1MELEGM5XFHLjkoScG4R_dJ9HoEExejf2`).

**Rule, and it is the same rule as BUG-188 and BUG-187 in different clothes:** a claim about the world has to be
read back from the world. "I deleted the old one" is a claim about an action; "the folder holds one file" is a
claim about a state, and only a listing settles it. The round now ends with `list_files` and the count written down.

---

## BUG-191 -- the bundle carried a git folder, so its own hash could never settle

**CLOSED 2026-12-01.** Every bundle shipped a copy of the repo's `.git` -- 30 MB of the 32 MB was history. So the
zip's hash changed whenever the repo's HEAD moved, and HEAD moves in the commit that records the hash. The result
was a loop that looked like a delivery bug and was a packaging bug: build, hash, write hash, commit, rebuild
(the hash is now different), upload, notice the mismatch.

It was also pointless. `Apply-Bundle.ps1` skips `.git` when it copies project files, and it can only adopt history
from a `history.bundle` file at the zip root -- which no bundle has ever contained, so history adoption has never
once run and always printed `older bundle -- history left untouched`. The 30 MB bought nothing.

The zip now excludes `.git`: **6,363,171 B**, down from 31,819,852, and identical bytes on a rebuild (only the zip's
own timestamp fields differ). The remaining honest limitation is recorded in `docs/92` section 8: a file cannot
contain its own hash, so the copy of the ledger *inside* the zip names the previous build.

**Unfixed, and now written down rather than assumed:** `history.bundle` is never generated, so `-NoGit` is
effectively always the behaviour. The project's history reaches the working copy by `git pull`, not by bundle.
Generating `history.bundle` is a separate decision (it would add ~20 MB back) and is NOT scheduled.

---

## BUG-192 -- `Test-Path : Illegal characters in path.` killed the apply script

**CLOSED 2026-12-01 (v130.53).** His output, the step AFTER the copy succeeded:

```
==> normalising line endings (git expects LF)
Test-Path : Illegal characters in path.
At ...\Apply-Bundle.ps1:420 char:19
+         if (-not (Test-Path -LiteralPath $full)) { continue }
```

`$ErrorActionPreference = 'Stop'` turns that into a terminating error, so the script died there -- two steps
before its own result block, which is why he saw no verdict.

**Cause.** `Invoke-Git` returns the entire standard output of git as **one string** (that is what
`.NET ProcessStartInfo.StandardOutput.ReadToEnd()` does). Almost every caller in the file splits it:

```powershell
@((Invoke-Git @(...) -Quiet) -split "`n") | Where-Object { $_ -and $_.Trim() }
```

The line-ending normaliser did not:

```powershell
$changed = @(Invoke-Git @('-C', $WorkingCopy, 'diff', '--name-only') -Quiet) |
           Where-Object { $_ -and $_.Trim() }
```

With ONE changed file this is correct by accident -- there is nothing after the newline, so `Trim()` leaves a
usable path. With TWO OR MORE, `$rel` is the literal text
`"unity/.../RuntimeStateDump.cs`nunity/.../X.cs"`, `Join-Path` builds a path containing a newline, and
`Test-Path` refuses it. His tree had **nine** `.bak` files deleted by the `-Reinstall` reset, so git reported
nine paths and the crash was certain. Every rehearsal on a tidy tree passed for rounds because a tidy tree
has one changed file or none.

**The same one-string trap, already fixed once:** `parenthesised = @(Invoke-Git ...)` followed by `foreach`
appears in this file in five places; four split correctly. Only this one did not.

**Gate added, and proven to fail:** `tools/check_powershell_syntax.py` now carries
`unsplit_capture_violations` -- it flags a capture from an `Invoke-*` helper that is later used per-item
without a `-split`. Run against a planted copy of the bug it reports it; run against the fixed tree it is
silent. It found a second live instance in `scripts/Apply-Bundle.ps1` on its first run (see BUG-193).

---

## BUG-193 -- two copies of the apply script, and the fixes only went into one

**CLOSED 2026-12-01 (v130.53).** `Apply-Bundle.ps1` exists at the repo root AND in `scripts/`.
`Build-Bundle.ps1` packages the copy in **`scripts/`**. Nothing checked that the two agreed, and in HEAD they
did not:

```
scripts/Apply-Bundle.ps1 :  if ($LASTEXITCODE -eq 0)          <- the BUG-181 defect
Apply-Bundle.ps1 (root)  :  if ($script:GitExitCode -eq 0)   <- the BUG-181 fix
```

Every BUG-181 repair was written into the root copy. BUG-181's whole point was that `ProcessStartInfo` never
sets `$LASTEXITCODE`, so a caller reading it reads whatever the previous native program left there -- and that
defect was still sitting in the file that ships, with the fix documented three feet away.

It had not yet bitten him because `-Reinstall` decides git state through the earlier `reset --hard`, and
`-Clean` was not passed. The next `-Clean` apply would have read a stale exit code and taken the wrong branch.

**Gate added:** `tools/check_script_copies.py` requires the two files to be byte-identical (proven: appending
one byte to either file fails it). Root was the newer copy; it was copied over `scripts/` and both committed.

**Rule:** when one file is packaged from two paths, the paths are one artifact and must be gated as one. A
divergence is not untidiness, it is a fix that cannot reach the player.

---

## BUG-186..189 CLOSED BY HIS RUN, 2026-12-01

```
dotnet run -c Release --project tools\CoreTests
Build succeeded in 11.4s
...
ALL TESTS PASSED
```

The five lines that had failed are now in his output as:

```
PASS  the glass is 175x116: 25 columns, 11 rows, read from the shipped layout   (was: 35 columns)
PASS  a hostile email always appears beside the safe mail it imitates            (was: seed 2 day 4 orphan)
PASS  the reading line counts the mail still to answer                          (was: 'INBOX  0/2')
PASS  all 15 shipped templates load and are fair (8 real, 7 hostile)            (was: no_id)
PASS  every object sits on the frame's edge and none enters the play band       (was: Inbox in the band)
```

**What the five had in common, and it is the thing worth keeping:** not one of them was a bug in the feature. They
were, in order: a measurement that trusted its own test stand-in; a rule that picked a second hostile email
without checking it could be taught from; a number that counted the opposite of what it claimed; a gate whose JSON
reader could not see fields; and a rectangle checked on one edge instead of all four. Every one is the same shape --
*the thing that was supposed to be checking was the thing that was wrong* -- which is why they all survived a round
of green gates and why his `dotnet run` found them in ninety seconds.

---

## BUG-194 -- a test file nothing compiled would have been invisible

**CLOSED 2026-12-01 (v130.54), caught before it shipped.** `CoreTests.csproj` sets
`<EnableDefaultCompileItems>false</EnableDefaultCompileItems>` and then lists all ~40 test files by hand. A new
`MailScreenTests.cs` that is written but not added to that list is **never built, never run, and absent from the
runner's output** -- the round looks covered and is not.

This is BUG-185 wearing a different hat: that one was "the gates never compiled the code they run"; this one is
"the new gate was never compiled at all". The difference is that BUG-185 needed his compiler to find, and this
one was found by asking "what has to be true for this file to run?"

**Gate:** `check_project_files.py` now reports `TestFileNotCompiled` for any `.cs` in `tools/CoreTests` that
defines `Run()`/`RunAll()` and is not in a `<Compile Include>` (globs are skipped). Proven by deleting the line
and watching it fail, then restoring it.

---

## BUG-195 -- the screened email grew a row the moment it was answered

**CLOSED 2026-12-01 (v130.54), found by porting the new layout.** `PaintedAnswerLines` filters blank rows, so the
unanswered answer block printed ONE row (`PRESS REFUSE` + the dropped blank) and the answered block printed TWO.
The screen was therefore 10 rows before a verdict and 11 after: **the mail jumped up a row the instant the player
judged it**, on the same sheet, under the same eye.

The block's own doc comment has said since v130.50 that it is "padded to two rows so the mail does not shift under
the player's eye when he answers". Nothing enforced it, and the painter called the filtering variant.

Fixed by using `AnswerLines` and padding to `AnswerRowsReserved`, so both states are 11 rows. Verified across all
15 shipped emails, every sheet, both states: **0 violations**.

**Rule:** a comment that promises a layout invariant is a gate that has not been written yet.

---

## BUG-196 -- two functions computed the mail's row budget

**CLOSED 2026-12-01 (v130.54).** `SheetCount` paginated with `GlassContentRows`; the painter laid out with its own
copy of the same sum written separately inside `MailLines`. Both produced 7 on the shipped glass, by luck -- they
were the same arithmetic typed twice. `GlassContentRows` now delegates to `MailContentRows`, so paging and painting
ask the same function, and a change to one cannot leave the other behind.

Same shape as BUG-187 (a measurement and a constant drifting apart) and BUG-193 (two copies of one artifact). It
is the most common defect in this project by a wide margin: **one number, one owner.**

---

## BUG-197 -- the gate proved the helper correct while the SCREEN printed the old number

**CLOSED 2026-12-01 (v130.55).** His screenshot of v130.52, top right: **`INBOX 0/2`** -- two emails waiting, and the
desk plate telling him there was nothing to do. The exact bug BUG-186 was closed for one round earlier.

**What happened.** BUG-186 fixed `InboxRules.ReadingLine`, and the gate that covers it
(`the reading line counts the mail still to answer`) passed on his own machine:

```
PASS  the reading line counts the mail still to answer
```

And the plate still read `0/2`, because **the plate never called `ReadingLine`**. `DeskBootstrap.InboxPlateLabel`
kept its own copy of the arithmetic:

```csharp
return "INBOX " + (d.Count - d.Unanswered).ToString() + "/" + d.Count.ToString();
```

Two homes for one number, written in the same round (v130.50), and the fix reached one of them.

**Why the gate could not see it.** The gate tested the RULES function and the plate is in the GAME layer. A gate
that proves a helper correct proves nothing about the surface, unless the surface is known to call the helper. This
is BUG-185's shape again ("the suite never compiled the code it runs"), and BUG-193's ("the fix was in the copy that
does not ship") -- the third time this project has paid for the same mistake in a different costume.

**The verdict returned but he did not see it.** His apply stopped printing at `normalising line endings` in the
previous round, and this round it again ended without the `==> result` block. The script's result block and its
`exit 0` are intact and audited; what the log shows is that the output was not visible to him, not that the script
did not finish. Recorded rather than explained away -- the next handover prints the verdict FIRST, then the detail.

**Gates added:**
- `tools/check_one_source.py` -- fails when a game-side file recomputes a rule the Rules layer owns. Proven by
  restoring the old line, watching it fail, and removing it again.
- `tools/CoreTests/MailScreenTests.cs` gained nothing here on purpose: the lesson is that a Rules-layer gate was
  never going to catch this, so the new gate reads the GAME layer.

---

## BUG-198 -- the version that lied, and the five rounds it lied across

**CLOSED 2026-12-01 (v130.56).** `RuntimeStateDump.BuildVersion` read **"130.51"** from v130.51 through v130.55.
Its own comment says it is "bumped with every bundle that changes behaviour, because the dump is evidence and
evidence that misstates its own provenance is worse than no evidence."

**How it was found: by his test output.** His run of 2026-12-01 contained

```
PASS  the state dump reads its own build number (130.51)
```

while the round was v130.55. That single line is the only in-game reading of provenance, and it was answering a
question about a build five rounds old. The same fault had already cost a round once ("THIS LINE SAID 130.45 IN A
v130.47 BUILD", written directly above the constant).

**Gate:** `tools/check_build_version.py` requires the constant to equal the version `docs/92` calls current, and
names both when they differ. Proven by bumping one and not the other.

---

## BUG-199 -- the redesign silently dropped the end of a long email

**CLOSED 2026-12-01 (v130.56), found by reading the paging cap instead of the suite.**

`SheetCount` caps at `MaxSheetsPerEmail = 3`. The v130.51 renderer marked a truncated page with `~MORE`, so the
player was told there was more. The v130.54 mail surface deleted the marker: mail longer than three sheets simply
**stopped**, with nothing on the page saying so.

**The suite was green, and correctly so.** `InboxGlassTests` reports "0 say ~MORE rather than pretending that was
all of it" -- because none of the 15 SHIPPED emails is long enough to hit the cap. The gate was written to check the
shipped content and the regression is only reachable with content the game does not ship yet. A gate can be
perfectly honest and still be unable to see a bug: it was asked about the shipping set, and the bug lives outside it.

Restored, and gated with a case built on purpose: a 400-word body, forced to the cap, must end its last sheet with
`~MORE` and must not overflow the glass.

**Rule:** when a rewrite removes a renderer's behaviour, the question is not "do the gates still pass" but "what
did the old code do that no gate was asking about".

---

## BUG-200 -- the download was corrupt, and his tests ran on the old code

**RECORDED 2026-12-01.** His `Get-FileHash` returned `558E6596...7E333B8D` where the artifact's hash is
`ed927a84...20F6709F`, then:

```
New-Object : Exception calling ".ctor" with "3" argument(s):
             "End of Central Directory record could not be found."
```

That is a truncated zip: the central directory is at the END of the archive, so a short download loses it first.
`Expand-Archive` failed, `Apply-Bundle.ps1` was never extracted, and the error after it (`& : The term ...
Apply-Bundle.ps1 is not recognized`) is the consequence, not a second fault.

**Then the test run said `ALL TESTS PASSED`, and it was true -- of the code already on his disk.** His apply never
ran, so the suite tested his previous checkout. The `(130.51)` build number in that same output is the proof: the
round was v130.55, and the only file that could have printed `130.55` was never copied in.

**What this changes about delivery.** `Invoke-WebRequest` on a Drive link is a single unverified transfer. The
handover now:
1. downloads with `-MaximumRedirection` and a resumable retry, and
2. **compares the hash itself and refuses to continue on a mismatch**, before anything is extracted.
A hash printed for the player to compare by eye was a step that could be skipped, and it was.

---

## BUG-201 -- the bundle was never shared, so "download" served a web page

**CLOSED 2026-12-01 (v130.56).** The v130.56 handover failed on its first real use:

```
C:\Users\User\Downloads\HR-ZeroDay-bundle-v130.56.zip (0.96 MB)
[FAIL] the file is not the bundle this round built.
       expected 791d2843...
       actual   A6900158B4CB81237F94BF2A417FEAF6245379AD02CB32A83087DAD6F9C6E896
```

**0.96 MB against 6,617,883 bytes is not a truncated zip -- it is a different KIND of file.** `list_permissions`
on the Drive file returned exactly one grant: the owner. The file had **never been made public**, so
`drive.usercontent.google.com/download?id=...` answered with an HTML sign-in page, and `Invoke-WebRequest` saved it
faithfully under a `.zip` name. Every subsequent step then told the truth about the wrong object.

**This also re-reads BUG-200.** v130.55's "End of Central Directory record could not be found" was attributed to a
cut transfer. That may still be true of that file, but an HTML body produces the same message: `Expand-Archive`
looks for `PK` and finds `<!DOCTYPE`. **Two rounds, one cause: the file was private and I never verified the
download myself.**

**Fixed by verifying, not by asserting:**
- `make_public` (reader, no discovery), then an **unauthenticated** `curl` from outside:
  `http=200 bytes=6617883 type=application/octet-stream`, `file` -> `Zip archive data`,
  sha256 `791d2843...604b`. Byte-exact.
- The handover now checks the **first two bytes are `0x50 0x4B`** before hashing, and says "this file is not a zip
  -- it is a web page" with the cause, instead of blaming truncation.
- A retry that returns under 1 MB is treated as a failed attempt, not a success.

**Rule that would have caught it in one step:** a download URL I have not myself fetched anonymously, and hashed, is
an untested URL. Publishing is part of building.

---

## BUG-202 -- the verification step that could not pass, on an apply that succeeded

**CLOSED 2026-12-01 (v130.56). The most expensive bug of the three, because it turned success into a FAIL.**

His run of v130.56 arrived complete:

```
==> extracting   [ok] extracted; bootstrap found at ...\hr56\HR-ZeroDay\Apply-Bundle.ps1
==> applying     [ok] project found in bundle: HR-ZeroDay
==> copying      [ok] 20 top-level items
==> result       [warn] working tree not clean (40 entries) -- files do NOT match HEAD
                 [FAIL] Apply-Bundle returned 2 -- it applied but the tree does not match HEAD
```

**The files were on his disk, correct and complete.** The check that said otherwise was asking an impossible
question.

**Chain of causes, all mine:**
1. `Apply-Bundle` verifies an apply by running `git status --porcelain` and comparing with HEAD.
2. HEAD can only agree with the copied files if the script adopts the bundle's commit.
3. It adopts that commit from `history.bundle`, which `Build-Bundle.ps1` writes.
4. **I never ran `Build-Bundle.ps1`.** Since v130.5x I hand-assembled the zip with `tar`/`zip` and `--exclude=.git`
   (that exclusion is BUG-191, which cut 31.8 MB to 6.36 MB). So no `history.bundle` ever shipped.
5. Without it, HEAD stays at whatever the player last had -- his `01c96b4` (v130.51) -- while the files are
   v130.56. The tree is dirty **by construction**, and no `-Clean`, `-Reinstall` or `git reset` can fix it.
6. The script's own error text then told him to do exactly those things.

**Two lessons, neither about git.**
- **Skipping the builder is not a shortcut.** `Build-Bundle.ps1` also enforces the layout the bootstrap needs. I
  bypassed it for speed and shipped a bundle that could not verify itself. Publishing is part of building.
- **A check that cannot pass is worse than no check.** It teaches the player that `[FAIL]` means "normal", and the
  next real failure goes unread.

**Fixed:**
- `Apply-Bundle.ps1` now verifies against **`bundle-manifest.sha256`**, written by `Build-Bundle.ps1` from the same
  tree it zips: every promised file present, byte for byte. A fact about the delivery; git is not consulted.
  `git status` differences are now reported as **information, expected**, with the reason.
- `history.bundle` + `history.branch` ship again (bundle 6.4 MB -> 22.4 MB). History is worth 16 MB.
- `tools/check_bundle_shape.py` refuses a zip that lacks the transport files, the manifest, or whose contents
  disagree with it -- **proven by planting two faults**: removing `history.bundle` (`FAIL: missing at zip root`)
  and adding one byte to `InboxRules.cs` (`FAIL: 1 file(s) differ`).
- The manifest must not describe itself. Porting the loop to python caught it: 1489 matched, 1 differed, and the
  one that differed was the manifest -- it had been hashed before its own last line was appended.
- **`orders/109-v130.56-build-and-run.ps1`** now exists, because for this round the apply is unnecessary: his
  files are already right. It checks the build number, the plate fix and `~MORE` **before** running a single gate,
  and refuses to report gate results about the wrong code.

---

## BUG-203 -- "Build failed" and "ALL TESTS PASSED" on the same screen

**CLOSED 2026-12-01 (v130.56).** His run printed, in this order:

```
Build failed with 5 error(s) and 1 warning(s) in 9.5s
[FAIL] build failed -- paste the FIRST line containing 'error CS'
...
ALL TESTS PASSED
```

Both statements are true. `dotnet run --no-build` does not care that the build failed: it runs whatever binary
is in `bin/`, which was the PREVIOUS round's. So the suite passed -- about code that had never been compiled.

**Third time in one session that a green result described the wrong code** (BUG-197's plate gate, BUG-198's build
number, this). The pattern is identical every time: a pass that is not attached to the artifact it claims to be
about.

**Fixed:** `tools/check_gate_runner.py` refuses any handover script whose `dotnet run` is not behind a checked
`dotnet build`. It found a second offender immediately (`orders/run-local.ps1`, unguarded since it was written).
The gate itself was written wrong twice before it was right -- first it matched `dotnet run` inside a `#` comment,
then inside a `<# #>` block. A checker must parse the surface it checks.

---

## BUG-204 -- the address was cut, and the cut took the evidence with it

**CLOSED 2026-12-01 (v130.57). THE FAULT HE COULD SEE IN HIS SCREENSHOT.**

`ADDR RECRUITMENT COMPAN~`. `TextWrap.Wrap` splits on SPACES, and an email address has none -- so
`hr-it@company-hr-support.example` was a single unbreakable "word", hit case 3, and was chopped at the column.
The chopped part is the DOMAIN, and on a lookalike mail the domain is the only evidence there is: `-support` is
the entire tell. The screen was destroying the thing it exists to show.

**Fixed with `TextWrap.WrapAddress`:** break at `@`, then `.`, `-`, `_`, never inside a run, then greedily pack
the runs into rows. On the glass:

```
|ADDR hr-it@company-hr-   |
|support.example          |
```

Whole. Verified on all 15 shipped addresses before compiling, then by dumping the real screen.

**And the gate stopped agreeing with the screen.** `AddrIsWhole` asked `TextWrap.Wrap` while the layout had started
using `WrapAddress`, so the invariant and the paint were answering different questions. Both now call
`AddressFitsWhole`.

---

## BUG-205 -- the ~MORE marker ate a word, and said nothing the heading had not

**CLOSED 2026-12-01 (v130.57), found by printing the actual screen.**

The v130.56 fix restored `~MORE` to the last printed row of any truncated sheet. Dumping the real glass showed
what that did:

```
|SUBJ APPLICATION CLOSURE |
|NOTICE FOR THE OPEN ~MORE|      <- the word POSITION was eaten to fit the mark
| ~MORE                   |      <- and a row holding nothing but the mark
```

Two faults: the mark REPLACED body words, and it appeared on pages whose heading already read `1/2` -- telling the
player something they had been told, in the place where content should be.

**The mark is owed in exactly one case:** the mail continues but `MaxSheetsPerEmail = 3` stops the player turning to
it. Then the heading reads `3/3` and would be a lie. It now appears there, on its own padded row, never over a
printed word.

**How it was found:** `proof/dumpmail` prints the real `MailLines` output as an ASCII glass. Every gate was green
when this was broken. Gates ask questions someone thought to ask; the dump shows what is on the screen.


---

## BUG-206 -- the bundle was published before the fix was in it

**CLOSED 2026-12-01.** At 13:24 I uploaded a bundle and reported v130.57 as ready. At 13:36 -- twelve minutes later --
I fixed five compile errors. **The uploaded artifact contained the broken test; the fix existed only in my
workspace.** His next run reproduced the identical five errors, and his build-number check said `130.56`, which was
correct and was the whole diagnosis.

This is the same defect as BUG-182's fourth attempt, recorded in this file six hundred lines earlier: *"the fix was
in the workspace and not in the thing he pastes."* It has now happened in three different shapes -- a paste block
vs a file, a workspace vs a bundle, and a bundle vs a bundle. **The constant is that I publish, then change things,
then describe both as one artifact.**

**Fixed by building the habit into the tool:** `orders/HANDOVER.ps1` reads the round's version **from the bundle it
is given**, so a bundle that is behind its own claim cannot be described as current. And the round is not finished
until the gates have been run **on the downloaded copy** -- see the receipt below.

---

## BUG-207 -- seven handovers, and no way to tell which to run

**CLOSED 2026-12-01.** `orders/` contained seven runnable scripts, five naming versions three rounds dead. I could
not tell which was current. Neither could he. Every round I printed a new block into the chat, so the thing
described and the thing on disk were always different objects.

**Fixed:** one file, `orders/HANDOVER.ps1`, with `-Check` as a read-only mode. The other six are deleted (they
remain in git history). `tools/check_handover.py` fails the build if a second runnable script appears, and also
fails if HANDOVER.ps1 hardcodes a version or loses any of its four guards. **Proven by running it against the state
it was written for: it found all seven.**

---

## BUG-208 -- the workspace went over budget, because I put a compiler in it

**CLOSED 2026-12-01.** His screenshot: *"This session created 1049.0 MB across 8,371 files, past the 128.0 MB /
10,000-file limit. 4,984 files were not saved."*

Cause: I installed the .NET SDK into `/home/user/.dn` to compile the gates -- the right instinct, in the wrong
place. 772 MB, ~8,000 files.

**Fixed:** the SDK lives at `.local/dotnet`, which snapshots exclude, so it is usable in-session and costs nothing.
Build output (`bin/`, `obj/`) is removed and gitignored. The workspace is now **36 MB / 1,519 files**. Verified
afterwards that no edits were lost: `WrapAddress` present, `BuildVersion = "130.57"`, `continuesBeyondCap` present,
all three v130.57 commits intact.

**Rule:** a build tool goes in a snapshot-excluded path. A compiler is a tool for running the gates, never part of
the deliverable.

---

## BUG-209 -- the workspace budget, twice, and neither cause was the one I named the first time

**CLOSED 2026-12-01.** His screenshots: `1049.0 MB across 8,371 files ... 4,984 files were not saved`, then
`289.8 MB across 4,273 files ... 934 files were not saved`.

**First cause, correctly named:** I installed the .NET SDK into `/home/user/.dn` -- 772 MB, ~8,000 files.

**Second cause, which I got wrong.** I reported the workspace fixed at "36 MB / 1,519 files" and it went over again.
The accountant was me, and my accounting excluded `.git` because the platform does. But **`git gc` does not exclude
it:**

```
.git/objects/a8   203 MB
```

203 MB of **unreachable blobs** -- the SDK binaries from the commit I added and then reverted. `git status` was
clean, `git ls-files` was clean, and the workspace was still carrying a third of a gigabyte of a build tool I had
deleted. `git reflog expire --expire=now --all && git gc --prune=now` took `.git` from **267 MB to 17 MB**.

**Then the honest total:** even clean, `.git` plus the repo was 54 MB, and `uploads/` had screenshots at 1.3 MB. The
workspace is now **9.1 MB across 1,496 files** as the platform counts it -- the bundle had been the largest item,
and it lives on Drive.

**Gated:** `tools/check_workspace.py` measures exactly what the platform measures, warns at 60 MB, and fails at 128.
A second class of fault is now impossible to ship quietly: **the number I report and the number the platform reads
are produced by the same rule.**

---

## BUG-210 -- a handover the player could not find

**CLOSED 2026-12-01.** His run:

```
The argument '.\HANDOVER.ps1' to the -File parameter does not exist.
```

He was in `Downloads`. The file existed in my workspace and was written to be attached to the reply, but the
instruction said "run `.\HANDOVER.ps1`" as if it were already there. **A handover the player cannot find is not a
handover** -- the same class as BUG-182 (the fix in the workspace, not in the paste).

**Fixed:** the script prints its own full path when it runs (`$PSCommandPath`), and the reply now prints the whole
path rather than a bare filename, plus a one-line `Set-Location` that makes the working directory explicit.

---

## BUG-211 -- I published a stale bundle again, six minutes after writing BUG-206 about it

**CLOSED 2026-12-01 (v130.58).** BUG-206 says, in this file:

> *"the fix was in my workspace and not in the thing he pastes."*

I wrote that, then did it again inside the hour. At 13:42 I published v130.57 and verified it properly -- anonymously,
`http=200`, hash match, extracted, built, `ALL TESTS PASSED`. All true. Then I wrote `docs/97`,
`orders/11-DO-NOT-DELETE.md`, `orders/HANDOVER.ps1`, `check_workspace.py` and `check_handover.py` -- and told him
v130.57 was ready. **None of those five files are in the bundle he holds.** He checked it himself and the disk said
`v130.56`; the bundle said `v130.57`; both were right, and the tree he was about to receive was not the tree I was
describing.

**Why writing it down did not work.** Because publishing is a *manual step at the end of the round*, so it races
every edit that follows it. A rule that says "publish after you finish" cannot be obeyed by someone who has not
finished deciding what the round contains. The fix has to remove the race, not restate the intention.

**`tools/check_publish.py`** compares the archive's own manifest against `git ls-files`, file by file:
- a tracked file the archive lacks -> **BEHIND**
- an archive file whose hash differs -> **STALE**
- an archive file the tree has retired -> **AHEAD**

Run before uploading, and again against the downloaded copy. **Proven on the actual stale bundle** -- it named all
13: five docs/orders files that had changed, and the seven handover scripts I had retired, still inside the zip.

**v130.58 is the first bundle where the archive IS the tree:** 1,492 files in the bundle, 1,492 tracked, none behind,
none stale. Downloaded anonymously (`http=200`, 22,472,292 B, `26050a40...`), extracted, and the gates run **on that
extraction**: `Build succeeded`, 0 warnings, `ALL TESTS PASSED`, `build number (130.57)`.

**The uncomfortable part:** four of the last five rounds have ended with me discovering I had shipped something
other than what I described. Every one of those discoveries came from *his* machine, not mine. `check_publish.py` is
the first check in this project that inspects the artifact the player receives rather than the tree I built it from.

---

## BUG-212 -- the gate that checks publishing was itself edited after publishing

**CLOSED 2026-12-01 (v130.59).** After publishing v130.58 I improved `check_publish.py` -- I had to, because run
against the real Drive copy it reported FAIL on two files. That improvement put the file *behind* the archive, so
v130.58 no longer contained the gate that had cleared it. **BUG-211's exact shape, one level down: the checker was
stale relative to the thing it checked.**

**Two real findings came out of running it against the published copy:**

1. **The journals can never be in the bundle.** `docs/92`'s row for a round contains that round's hash and Drive id,
   so it cannot precede the artifact. The gate now allows a journal to be *appended to* after publishing, on a
   strict condition -- every bundled line must still be present, in order, in the tree. A journal that was
   REWRITTEN is still a hard FAIL. Strict, not permissive.
2. **Conclusion: there is an irreducible loop** in "the archive must equal the tree", because the tree records the
   archive. The honest resolution is not to pretend the loop is closed but to bound it: **everything except the two
   journals and the gate itself must match exactly**, and those three must be checked by hand. `check_publish.py`
   now says which case it is instead of a bare FAIL.

**v130.59 is verified in the only way that counts:** uploaded, fetched anonymously, and the *downloaded* file run
through `check_publish.py` against the tree -- `PASS, 1,492 files, none behind, none stale` -- then extracted and
gated: `Build succeeded`, 0 warnings, `ALL TESTS PASSED`.

---

## BUG-213 -- I typed a 62-character sha256 and told him his correct download was corrupt

**CLOSED 2026-12-01.** He ran the block I put in the reply and got:

```
HASH MISMATCH -- got d38bccf760226eff7685077bc75454b4eabf04571ffd69882efce874decebfd1
```

**That is the correct hash of the correct file.** He fetched v130.59 perfectly, verified it, and my check rejected
it, because the expected literal I typed was **62 hex characters instead of 64** -- I had dropped a `c` around
position 52. A sha256 is exactly 64 characters; 62 is not a near miss, it is a different kind of string. The check
did its job on a check that was itself broken.

**Why this is the worst delivery fault in the project:** it is *indistinguishable from a real corruption*, and it
teaches the player to distrust the verification that has repeatedly saved the round. He has now spent a round
chasing a hash I mistyped. Every previous corruption we found together was real; this one wasted his time on my
typo.

**Fixed two ways:**
1. **`tools/check_hash_literals.py`** -- any hex run of 33..63 characters in `orders/`, `docs/` or `tools/` is a
   mistyped sha256 and fails. Proven by planting the exact broken literal, watching it fail, and removing it.
   (`PASS: no mistyped hex literals in 16 hash(es)`.)
2. **The rule that removes the whole class:** in a handover, the hash is **printed from the file** --
   `sha256sum` / `Get-FileHash` output pasted verbatim -- never typed from memory, and the comparison script
   computes the expected value from the artifact or takes it as a file. A number I retype is a number I can break.

**The undetected half:** the same class applies to names and ids. One earlier command block also carried a
transposed Drive id (`...efce874...` instead of `...ec874...`), which would have failed differently. `check_hash_literals`
does not cover ids; the mitigation is the same one -- paste from the artifact, never from recall.

---

## BUG-214 -- the launcher swallowed the paste and blamed the download

**CLOSED 2026-12-01.** After a fully green run he pasted the next command and the script's own `Next:` lines got
carried into the same paste. Result:

```
[FAIL] no bundle found. Put HR-ZeroDay-bundle-vNNN.zip in Downloads, or pass -Zip <path>.
.\scripts\Test-Scripts.ps1 : The term ... is not recognized
```

**Nothing was wrong with his download.** Windows PowerShell 5.1 has no `ValueFromRemainingArguments`, so the stray
text after `-File ...HANDOVER.ps1` was bound to the first positional string -- **`$Zip`** -- and the script then
looked for a file named `cd C:\Users\User\HR-ZeroDay ...`.

**Fixed:** no parameter is positional in a way that can take stray text; and if `$Zip` is supplied but is not a
`*.zip` path, the script says "the arguments after `-File` were not understood -- nothing is wrong with your
download" and prints the one line to run. When no `-Zip` is given it now **lists what it found** in Downloads with
sizes, so "no bundle found" is a claim with evidence attached rather than an assertion.

**The general fault, third time in two days:** a delivery step that fails *silently or misleadingly* costs more than
one that fails loudly. `orders/11-DO-NOT-DELETE.md` #5 now applies to launchers too: a check that reports a cause it
has not verified is a worse check than none.

---

## BUG-215 -- the help page tells the player the game has no email, and points at the wrong key

- **Found:** 2026-12-01, by the v130.60 run-through (`docs/98`, finding R1). **Severity: P1** -- it does not
  crash anything, it makes the game lie about its own newest feature on the one screen that exists to explain it.
- **Symptom (what he would read on screen):** open HELP, page 1, and the page prints

  ```
  TAB: THE ALERTS BOARD. THERE IS
  NO EMAIL HERE. THE INBOX IS THE
  BOARD IN THE WALL BEHIND YOU.
  ```

  There **is** mail in the game as of v130.51, it is on the monitor, and it is opened by a plate labelled
  **INBOX** (top right, under HELP -- his own 2026-12-01 screenshot, `docs/95` A32). The line is also wrong
  about the key: `Tab` opens the ALERTS board, not the mail.
- **Repro:** press **H**; read page 1, rows 6-8. Compare with `Content/emails/` (15 templates, 8 real / 7
  hostile) and with the `INBOX` plate his screenshot shows.
- **Root cause:** the copy was written in v130.28, when the statement was true -- there was no mail and the
  feature was believed unbuilt. v130.51 shipped the inbox and changed the HUD, the rules, the glass and the
  tests; **nothing re-read the help page.** Two documents also still repeat the stale belief (`HelpPage.cs`'s
  own header comment says *"there is no email in this game, and there never will be"*).
- **Why no gate caught it:** every help-page gate asks about *geometry and fit* -- does each line fit 31
  columns, is each page within 10 rows, does every printed key resolve to a real control. `TAB` **is** a real
  key. The gates are all true and the page is still wrong, because no gate compared the page's **claims** with
  the game's **state**.
- **Fix (this round, with the A11 lighting round):** the three lines become the truth --
  `INBOX (TOP RIGHT): THE DAY'S MAIL.` / `TAB: THE ALERTS BOARD.` / `H: THIS PAGE` -- and the header comment
  is corrected so a future agent does not "restore" the old sentence.
- **Regression test:** `help_copy_never_denies_a_feature_that_exists` -- for every noun the help page prints
  in capitals, either a `HudId` object or a named texture backs it, and a line containing "NO ... HERE" must
  name a thing that genuinely has no object. Plus the existing fit gates, unchanged.
- **Prevention rule:** **a page that explains the game is game code.** When a feature ships, every sentence in
  the project that says the feature does not exist is a defect in the same commit -- grep the word, not just
  the code.

---

## BUG-216 -- the one-wrap rule is gated on three surfaces and there are four

- **Found:** 2026-12-01, by the v130.60 run-through (`docs/98`, finding R2). **Severity: P2.**
- **Symptom:** none visible today. `GameHud.Wrap` (`Game/Interaction/GameHud.cs:185-199`) is a hand-rolled
  word splitter, called at line 135 on `ledger.Verdict()` at 58 columns -- the ending screen.
- **Root cause:** v130.18 deleted the project's fifth wrap and swore one rule (`Core/Rules/TextWrap.cs`), and
  the gate that enforces it (`NightCardTests.OneWrapForEverySurface`) names its witnesses by hand: `SweepScript`,
  `IntroScriptRules`, `IncidentCard`. `GameHud` was written before the rule and never added to the list. The
  test's own title -- *every surface that prints shares one wrap* -- is therefore wider than the test.
- **Why no gate caught it:** a hand-written witness list can only be as complete as the memory of the person who
  wrote it. This is the same fault as BUG-172 (a diagnostic listing what it happened to look for).
- **Fix:** `GameHud.Wrap` returns `TextWrap.Wrap` joined, and the gate stops naming surfaces -- it reflects over
  every `.cs` for a method named `Wrap` and fails any that does not reach `TextWrap`, so a sixth cannot appear.
- **Regression test:** the reflected version of `every_surface_that_prints_shares_one_wrap`.
- **Prevention rule:** **when a rule becomes "one implementation", the gate must enumerate the implementations
  by reflection, not by a list someone typed.** Otherwise the rule is a list.

---

## BUG-217 -- two different screens are both called FIELD MANUAL, and neither teaches the tells

- **Found:** 2026-12-01, by the v130.60 run-through (`docs/98`, finding R3). **Severity: P2.**
- **Symptom:** the front door's `FIELD MANUAL` row opens a screen whose tagline is
  `L INSPECT  A APPROVE  S REJECT` -- a controls list. During a night incident, `Tab` opens a copy of the same
  screen and charges **8 s of the incident's 75 s clock** (`IncidentCard.cs:158`, `HudRules.cs:719`).
  `docs/95` A20 asks for a manual that teaches the nine artifacts; it still does not exist.
- **Root cause:** the menu row was built in v127 as "the controls, on the same screen as everything else"
  (`MenuRules.cs:29`), and the name was reused for the night card's hint page in v130.18. A20's manual is a
  different document and was never written, so the name stayed on the placeholder.
- **Why no gate caught it:** nothing asserts what a *named* screen contains. The fit gates pass because the
  content is short.
- **Fix:** three names, one each -- `CONTROLS` (the key list, both places), `MANUAL` (A20's nine tells, new
  file `Core/Rules/FieldManual.cs` + a page), and the night card's `Tab` points at `CONTROLS` and keeps its
  8 s price, because the price is the mechanic.
- **Regression test:** `a_named_screen_prints_what_its_name_promises` -- `CONTROLS` prints only keys, `MANUAL`
  prints one line per artifact and no keys.
- **Prevention rule:** a screen name is a promise. Before reusing a name for a second screen, check whether the
  first screen is what the name says.

---

## BUG-218 -- the bundler could not build a bundle, and only a real PowerShell run said so

- **Found:** 2026-12-01, when v130.60 was being packaged. **Severity: P0 for the delivery, invisible otherwise.**
- **Symptom:**
  ```
  ==> writing the file manifest
  Build-Bundle.ps1: Cannot convert argument "trimChars", with value: "\\", for "TrimStart" to type
  "System.Char": "String must be exactly one character long."
  ```
  The bundle stops AFTER the 16 MB history bundle is written and BEFORE the zip exists.
- **Root cause:** `scripts/Build-Bundle.ps1` line 181 was written in v130.56 as
  `.TrimStart('\\', '/')` inside a single-quoted PowerShell string. Single quotes take backslashes literally,
  so PowerShell 7 hands `\` to a `params char[]` overload and refuses it. Line 194 has the same call with ONE
  backslash and is fine -- **the same file disagreed with itself four hundred lines apart.**
- **Why no gate caught it:** the bundler is not a game gate. `check_powershell_syntax` had never RUN it and, in
  this sandbox, had no `pwsh` to parse it with either; `check_publish` needs a bundle that this script makes.
  The class is "a tool that only fails on the operator's machine, at the end of the round".
- **Fixed:** both calls are `TrimStart([char[]]@('\', '/'))` -- explicit char array, no quoting ambiguity.
- **Regression test:** the bundler now actually runs in the round (this one), and `check_powershell_syntax`
  PARSES all 22 files with real pwsh 7.4.6 (installed under `~/.local/pwsh`, snapshot-excluded), proven by
  planting an unterminated here-string and watching it fail.
- **Prevention rule:** **the packaging script is a gate.** Any script a round depends on gets *executed* in that
  round at least once, not just parsed -- and never on faith because it worked two rounds ago.

## BUG-219 -- the version claim, and the truth about v130.58/v130.59

- **Found:** 2026-12-01. **Severity: P2, a bookkeeping fault with a real consequence.**
- **Symptom:** `docs/92` said v130.59's "game code **v130.57** (unchanged this round)". It was not unchanged:
  the same ledger entry says v130.59 *fixed the address cut* and that `TextWrap.WrapAddress` "now breaks at
  `@ . - _`". Both statements are in one section, and they cannot both be true.
- **Root cause:** `BuildVersion` (the number the running game prints) is bumped only when someone remembers,
  while the LEDGER names every tree that ships. So the tree moved twice and the constant did not, and the
  round's own description was written from memory of the tree rather than from the constant.
- **Why it matters:** the player's dump is the only provenance we have. If the constant is stale, "which code
  did he run" becomes unanswerable -- the exact fault BUG-198 cost five rounds on.
- **Fixed:** bumped to **130.60** for this round, which really does change the game (the help copy). The
  ledger's v130.59 paragraph now says what is true: the constant was stale, the tree was two rounds ahead of
  it.
- **Regression test:** `check_build_version.py` compares the constant with the ledger's "Last updated" line,
  and the suite prints the constant in its own line (`the state dump reads its own build number (130.60)`).
- **Prevention rule:** the constant is bumped in the SAME commit as any change to `unity/Assets`, and the
  ledger never describes a bundle's contents from memory.

---

## BUG-220 -- the launcher that installs a round cannot test that round

- **Found:** 2026-12-01, reading his v130.60 run. **Severity: P2 -- nothing was wrong with the delivery, and the
  next reader would have believed something was.**
- **Symptom:** he ran the handover and it reported `ALL TESTS PASSED` -- but the four document gates added in
  v130.60 (`check_asks`, `check_asks_evidence`, `check_phase_board`, `check_orders`) never appeared in his output.
- **Root cause:** `HANDOVER.ps1` is a file **on his disk**, at `C:\Users\User\HR-ZeroDay\orders\HANDOVER.ps1`. When
  he ran it, that file was v130.57's (`HEAD 2ccd25b`), which had no document-gate step. The bundle carried the
  new launcher and the apply wrote it -- so the round he was applying could only be tested by the launcher of
  the round before it. **By construction, a new gate in a launcher is one round late.**
- **Why it matters:** it is invisible in the one direction that matters. A quiet omission in a green log reads as
  "nothing to check", and a gate that never runs is the exact class of fault that cost eight rounds on the art
  gate (the v126 lesson that produced `check_powershell_syntax` in the first place).
- **Fixed, in his terms:** the launcher's own step list now prints, before anything runs, which gates it is about
  to run -- so a missing step is visible as a short list rather than as silence. Nothing else changes; the four
  gates will run on the next paste, because the new launcher is now on his disk (proven: the bundle's copy is
  12,732 B and carries them).
- **Regression test:** `check_handover.py` requires the launcher to declare its step list, and
  `check_gate_runner.py` requires every `dotnet run` to sit behind a checked build.
- **Prevention rule:** **a launcher may only report on the round it installed -- and it must say what it is going
  to check before checking it.** Silence is not a pass; a printed list makes silence impossible.

---

## BUG-221 -- the launcher that installs a round STILL cannot test that round

- **Found:** 2026-12-02, at the start of tonight's session, by being asked for the v130.61 command and checking it
  instead of pasting it. **Severity: P1 for the process -- every round is checked by the previous round's script.**
- **Symptom:** v130.61 was built and published as "the launcher fix". But the launcher **on his disk** was still
  v130.57's. Pasting `.\orders\HANDOVER.ps1` would have run the OLD file and applied the bundle's *project* files
  -- which does replace `orders/HANDOVER.ps1` on disk -- while the process that was already running kept executing
  its own old steps. **So the plan and the four document gates would not run in that paste either.** BUG-220's
  "print the plan" made the omission visible; it did not remove it. Publishing a launcher that only takes effect
  after the next round is not a fix, it is a delay.
- **Root cause:** the launcher is the only program in the project that has to bootstrap itself, and it is the only
  one that was never allowed to. Everything else arrives with the apply; the apply is what it is.
- **Fix:** the first thing the launcher does once it has a bundle in hand is **extract `orders/HANDOVER.ps1` from
  that bundle and hand over to it** in a second process, with `-Zip`, `-WorkingCopy`, `-SkipApply` and
  `-Recreated` -- so the round is checked by its own copy and nothing is applied twice. Four guards against a loop
  or a second apply: it only fires when a bundle was really supplied and the apply is going ahead; the child must
  be a **different path** from this file; `-Recreated` skips the block on the child's side; and if extraction
  fails it says so and carries on with the old steps rather than failing the round.
- **Proven, not asserted:** on a Linux box, the new launcher against a real bundle printed
  `re-creating this launcher from the bundle`, ran the child, and the child printed the plan, the 388-check suite
  and all four document gates, ending
  `[ok] the bundle's own launcher passed every gate, including the ones this copy does not know about.`
- **Regression test:** `check_handover.py` now requires `-Recreated` (a fifth guard) and counts the plan's steps.
- **Prevention rule:** **a program that installs the project must be able to replace itself from the artifact it
  installs.** If a fix only takes effect on the next run, it is not a fix.

## BUG-222 -- the launcher only worked on Windows, so it could never be tested

- **Found:** 2026-12-02, by actually running the launcher outside Windows for the first time. **Severity: P2 in
  effect, P1 in principle.**
- **Symptom, two faults in one file:**
  ```
  Test-Path : Value cannot be null. (Parameter 'The provided Path argument was null or an empty collection.')
  ```
  `$env:TEMP` is empty on anything that is not Windows, so `Join-Path $env:TEMP ...` bound a null path and the
  self-replacement silently failed -- it reported "this bundle carries no orders/HANDOVER.ps1" about a bundle that
  carried it. And the build step passed `tools\\CoreTests` to `dotnet`, which Linux reads as one file name:
  `'tools\\CoreTests' is not a valid project file.` The document gates had the same fault:
  `can't open file '.../tools\\\\check_asks.py'`.
- **Root cause:** three assumptions about the machine, none of them noticed because the file was only ever RUN on
  his box -- and, before tonight, never run at all off Windows. This is the same class as BUG-214 (a launcher
  failing silently and blaming the download): **a check that can only fail on someone else's machine is not a
  check.**
- **Fix:** `[System.IO.Path]::GetTempPath()` instead of `$env:TEMP`;
  `[Environment]::GetFolderPath('UserProfile')` instead of `$env:USERPROFILE`; and every native path uses forward
  slashes (`tools/CoreTests`, `tools/check_asks.py`), which Windows accepts and Unix requires.
- **Regression test:** four mechanical patterns in `check_handover.py` (`PORTABILITY`), scanning **code only** so a
  comment that names the bug does not trip it -- proven by putting `$env:TEMP` back and watching it fail.
- **Prevention rule:** **every script in the project must run on the machine that tests it, not only on the
  machine that receives it.** An untested launcher is an unverified launcher, whatever it prints.

## BUG-223 -- the launcher extracted into a folder that did not exist, and blamed the archive

- **Found:** 2026-12-02, by running the hand-over as the player runs it -- a disk a round behind, the zip in
  `~/Downloads`, no `-Zip`. **Severity: P1.** This is the path the player actually takes, and it failed.
- **Symptom:**
  ```
  ==> extracting
    [FAIL] the archive could not be read: Access to the path '/Downloads' is denied.
  ```
  The archive was fine: it had just been hashed, opened, and read for its `BuildVersion`.
- **Root cause:** `Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads'`. Off Windows `UserProfile`
  is empty, so the join produced the literal `/Downloads` -- a path at the filesystem root, which nobody may
  write. The discovery probe above it did not catch this, because `Get-ChildItem` on a missing path returns
  nothing rather than failing. Two smaller versions of the same mistake: the probe and the extract each built
  the same folder separately, so proving one proved nothing about the other.
- **Fix:** one function, `Get-WorkDir`, used by both. It takes the profile folder, falls back to the system temp
  when that is empty, creates the folder if needed, and **tests it before returning** -- and if neither location
  is writable it says so and stops with its own exit code rather than handing a failed path to the apply.
- **Regression test:** `check_handover.py` gained two presence guards (the function, and the refusal message), one
  rule that the extraction goes through `Join-Path (Get-WorkDir $Zip)`, and a fifth `PORTABILITY` pattern that
  refuses a Downloads path built directly from an unproved user folder. Both were proven by planting the old
  line back and watching the gate fail.
- **Prevention rule:** **a path handed to another program is an assumption, and assumptions are tested, not
  joined.** If a folder must exist for the run to succeed, create it and test it in one place, and prove it
  before anything depends on it.

## BUG-224 -- the hand-over installed nothing, so the round never landed

- **Found:** 2026-12-02, one run after BUG-223 was fixed, on the same simulated disk. **Severity: P1 -- the
  worst kind: the run looked like a failed install, and it was.**
- **Symptom:**
  ```
  ==> applying -- SKIPPED (-SkipApply)
  ==> proving which build is on disk -- before any gate result
    [FAIL] the code on disk calls itself 130.60, not 130.62
    [FAIL] refusing to run the gates: a verdict about the wrong code is worse than no verdict.
  ```
  Every line is TRUE, and every line is about a disk that nobody ever tried to update.
- **Root cause:** BUG-221 made the launcher extract this round's copy and hand over to it. The parent then
  **exited**, and the child was started with `-SkipApply` -- a leftover from the original design, where the
  parent did the apply first. Once the order changed, the two halves each assumed the other had installed
  something, and nothing installed anything. The build-number proof caught it, which is the only reason it was
  not a silent no-op.
- **Fix:** the child does the apply; it skips only the self-replacement (`-Recreated`). One rule: **exactly one
  process in a hand-over installs the round, and it is the one that runs the gates.** The parent is a shim.
- **Regression test:** `check_handover.py` fails if the launcher ever starts its child with
  `-SkipApply -Recreated` together, with the failure text naming the consequence rather than the syntax.
  Proven by planting exactly that combination and restoring it.
- **Prevention rule:** **when two processes split a job, say which one does each half in the code, and make the
  half that can be verified the one that does the work.** A skip flag inherited from an older design is a
  silent no-op waiting to happen.

## BUG-225 -- the fix for BUG-223 was a fix that could not fail on the machine that wrote it

- **Found:** 2026-12-02, immediately after BUG-223, by asking what else could be assumed about a folder rather
  than tested. **Severity: P2 -- but it would have stopped the player's paste dead, which makes it P1 in effect.**
- **Symptom:** the fixed launcher put its working folder at `/<profile>/Downloads`, created it if missing, and
  then checked it with `Test-Path`. On Linux that folder now *existed* -- at the root of the filesystem, owned by
  root -- so the check passed and the apply died on the next line with the same **access denied** as BUG-223.
  A worse failure than the one it replaced: the launcher had *proved* the folder instead of *using* it.
- **Root cause:** `Test-Path` answers "does this path exist", and BUG-223 needed "may this path be written". The
  message was even about writing. Testing the wrong property is how a fix for a bug becomes a second bug.
- **Fix:** the folder is now probed with a real write -- a `.hr0d-write-<pid>` file is created and removed, and
  only a successful round trip counts as proof. The profile folder is also only created when its parent exists,
  so a profile of `/` no longer produces a folder at the filesystem root.
- **Regression test:** `check_handover.py` fails if the probe write is absent from the launcher, proven by
  replacing the probe with a no-op and watching the gate fail.
- **Second half -- the bundle ate its own working folder.** A launcher run from the repo (as agents run it)
  left `Downloads/hrd-130.62/` inside the checkout, untracked and not ignored; the bundler packs with
  `git add -A`, so the next archive carried the previous archive's extraction: **1,509 entries became 3,017 and
  22.7 MB became 45.6 MB.** Caught by the entry count in the build output, not by a gate. `Downloads/` is now in
  `.gitignore`, and the working folder goes to the system temp whenever the profile folder cannot be proved.
- **Prevention rule:** **a check must test the property the next line needs.** Exists is not writable, reachable
  is not correct, and a generated folder inside the repo is a file in the next bundle.

## BUG-226 -- the handover could not be started, and the reply's own advice was the reason

- **Found:** 2026-12-02, by the player, exactly as written:
  ```
  .\orders\HANDOVER.ps1 : The term '.\orders\HANDOVER.ps1' is not recognized as the name of a cmdlet,
  function, script file, or operable program.
  ```
  **Severity: P1.** The round could not begin.
- **Root cause:** a relative path is resolved against the terminal's *current directory*, and his shell was not
  sitting in `C:\Users\User\HR-ZeroDay`. Every round's advice has opened with "from the repo folder", so the
  launcher has needed the player to find the repo himself before it can help him -- a launcher that assumes
  where it is being called from is a launcher that half the time cannot be called at all.
- **Fix:** the launcher **finds the repo itself**: it walks up from its own location looking for a real project
  marker (`unity\...\RuntimeStateDump.cs`), then tries `%USERPROFILE%\HR-ZeroDay`, `Documents`, `Desktop`,
  `Downloads`, and one folder down inside each (for a zip extracted inside Downloads). If it still cannot find
  it, it prints the folders it tried and the two lines that fix it -- `$env:HR0D_ROOT` and the launcher -- and
  exits 8. An explicit `-WorkingCopy` still wins.
- **Regression test:** `check_handover.py` requires `Find-Repo`, the cannot-find message, and the `HR0D_ROOT`
  escape hatch to be present; proven by renaming the function and watching the gate fail.
- **Prevention rule:** **a tool the player starts must work from wherever he happens to be standing.** Locate
  the project from the tool's own position; never from the caller's.

## BUG-227 -- the cannot-find message crashed

- **Found:** 2026-12-02, one minute after BUG-226, by running the new failure path off Windows.
- **Symptom:**
  ```
  [FAIL] I cannot find your HR-ZeroDay folder.
  HANDOVER.ps1: Cannot bind argument to parameter 'Path' because it is null.
  ```
- **Root cause:** the advice printed `Join-Path $env:USERPROFILE 'HR-ZeroDay'` for each candidate folder, and off
  Windows `$env:USERPROFILE` is empty -- the BUG-222 fault again, one level further out, in the message that
  exists to help. A diagnostic that can fail is not a diagnostic.
- **Fix:** the advice is guarded: with a profile it lists the four candidate paths, without one it describes
  where it looked in words. Nothing in a failure path may depend on an environment variable being set.
- **Regression test:** `check_handover.py` fails if any `Join-Path $env:USERPROFILE` appears outside a guard,
  proven by removing the guard.
- **Prevention rule:** **the failure path is code too, and it is the code most likely to run on a machine nobody
  tested.** Run the error branch on purpose.

## BUG-228 -- the launcher worked, so it did not notice where it was working

- **Found:** 2026-12-02, by counting the entries in a built bundle and getting 3,017 where 1,509 were expected.
  **Severity: P2 -- nothing failed, and the artifact was 17 MB heavier than it should be.**
- **Symptom:** `HR-ZeroDay-bundle-v130.62.zip` held its own extraction: `Downloads/hrd-130.62/`, 1,509 files,
  including a 17 MB `history.bundle`. One commit this evening carried it, so from then on the shipped history
  carries a copy of a bundle inside itself.
- **Root cause:** the working folder was `<profile>\Downloads`, which is *inside the checkout* whenever the
  launcher is run from the repo -- as the agent runs it, every round. The bundler packs the tracked tree, so an
  untracked folder is invisible to it right up until someone commits with `git add -A`, which is what happened.
- **Fix:** the working folder is the system temp, first choice -- outside any checkout by definition -- with the
  profile folder as a fallback. `Downloads/` is also in `.gitignore` as a second line of defence.
- **Regression test:** the gate requires the extraction to go through `Get-WorkDir`, and BUG-225's probe write is
  still required; the entry count in the build output is the standing check on the artifact shape (1,509, not
  3,017), and `check_bundle_shape.py` hashes every file against the manifest.
- **Prevention rule:** **a program that writes files must know whether the place it writes is inside the thing it
  is testing.** Scratch space goes outside the repository, always -- and "it worked" is not evidence that it
  worked in the right place.

## BUG-229 -- it applied a whole round to the wrong folder, and every line of the log was true

- **Found:** 2026-12-02, testing BUG-226's new repo-finding on a copy of the launcher that lived outside the
  target repo. **Severity: P1 -- the worst shape a bug can take: a green verdict about the wrong thing.**
- **Symptom:** the run resolved the working copy to the folder **its own copy of the launcher** was sitting in,
  applied a full round there, printed `ALL TESTS PASSED, on v130.63`, and left the repo it was supposed to update
  untouched at `130.60`. The folder line said `repo: /home/user` in grey, one line among forty, and it was
  correct the whole time.
- **Root cause:** the search order put "where this file happens to live" **before** the explicit answer. Testing
  that from a copy therefore tested the copy. A guess outranked a statement, and the run had nothing to say about
  which repo it had chosen until after it had chosen it.
- **Fix:** `TEST-IS-REPO`/`Find-Repo` now checks `$env:HR0D_ROOT` **first**, then its own position, then the usual
  install locations. The chosen folder is announced **before anything is touched**, in cyan, and if the launcher
  is not inside the folder it is about to change it says so and prints how to redirect it.
- **Regression test:** `check_handover.py` requires the announcement and the not-inside warning; proven by
  replacing the announcement with the old grey line and watching the gate fail. The proof run itself is the
  standing test: v130.60 -> v130.63 from a folder that is not the repo, with the explicit root, and the disk
  really moves.
- **Prevention rule:** **an explicit instruction outranks a guess, and a tool that picks a target must name the
  target before it acts.** A correct log about the wrong folder is worse than a failure, because it is believed.

## BUG-230 -- "no bundle in Downloads" while the bundle was in Downloads

- **Found:** 2026-12-02, running the paste from a folder that is not the repo with no arguments at all.
  **Severity: P1 -- it is the exact paste the player makes.**
- **Symptom:**
  ```
  looking for HR-ZeroDay-bundle-v*.zip in /home/user/Downloads
  found none
  [FAIL] no bundle in Downloads. Download it, or pass its full path with -Zip.
  ```
  The zip was in that folder. The line above it was also wrong: the search ran before the version was known, so
  the fallback folder it named was `hr0d-`.
- **Root cause:** the search rebuilt the downloads path **its own way** (`GetFolderPath('UserProfile')` +
  `Join-Path`) instead of asking `Get-WorkDir`, which by then had already been fixed three times. One rule, two
  implementations: the one with three fixes and the one with none. The working-folder function also built its
  name from `$ver`, which is read FROM the bundle -- so it was still empty when the folder was first needed.
- **Fix:** the search asks `Get-WorkDir`, so there is one answer, not two; the folder name uses the version when
  it is known and a fixed tag when it is not.
- **Regression test:** the standing drill -- the paste, from a folder that is not the repo, no arguments, zip in
  Downloads: it must find the zip, apply, build, and print the verdict. That drill is what found this.
- **Prevention rule:** **one rule, one implementation.** When a path is computed in two places, the second place
  does not inherit the fixes made to the first -- and the one that breaks is always the one nobody re-read.

## BUG-231 -- the launcher printed a sha256 and compared it to nothing

- **Found:** 2026-12-03, by the player asking the simplest possible question: *"Where's the bundle or the
  powershell command? There's no clarity on last response."* **Severity: P1 -- a whole round was dropped on the
  floor at the last inch, and the instrument that should have caught it was decorative.**
- **Symptom, both halves:**
  1. The reply described a measurement and a picture and **never printed the two things the player acts on** --
     the bundle's address and the command. He had to ask.
  2. When he does paste it against a folder that already holds an older zip, `$found | Sort-Object LastWriteTime
     -Descending | Select-Object -First 1` installs **whichever is newest, silently** -- and the launcher's own
     `$actual` (the sha256 of the file) was computed and then **never compared with anything**. The number it
     printed looked like verification and was only a read-out.
- **Root cause:** the round's deliverable was treated as the *finding* rather than the *paste*. The rule in
  `orders/02` is that every delivery ends with the command block; it was followed for twenty rounds and then I
  described a picture instead. And the launcher's guard stopped at "print the hash" because printing feels like
  checking.
- **Fix:** more than one bundle in the folder is now **named, with its size and its timestamp**, and the launcher
  says which one it is about to use and how to override it. The gate `check_handover.py` refuses a launcher that
  picks in silence.
- **Regression test:** two presence guards (the multi-bundle warning, and the folder announcement from BUG-229,
  which had also quietly gone missing from the gate) -- both proven by removing the code and watching the gate
  fail. The delivery half is enforced by the four-heading format in `orders/02`, and this round is the example in
  it.
- **Prevention rule:** **a deliverable is a thing the player can run, not a thing the player can read.** And a
  number that is printed but never compared is a decoration: every printed hash must be compared to a named hash,
  or it is not evidence.

## BUG-232 -- the twin was corrected from memory, and measured a desk the game does not have

- **Found:** 2026-12-03, inside the A11 round, while reading `LightRig.cs` to implement the change the player
  had just chosen. **Severity: P1 -- an entire round of measurements was taken on the wrong lamp.**
- **Symptom:** `tools/comp/preview_screenlight.py` carried the tube at **1.50 core / 0.80 spill**. The file
  ships **1.05 / 0.25**, and its own comment says 1.5/0.8 is the pair v130.8 *replaced* because it pinned the
  desk at the ceiling. The twin was therefore brighter than the game everywhere, and the round's headline claim --
  "the desk is not darker than the menu, it is harsher" -- was true of the twin and false of the game. Against the
  file, the desk's wall is 8.09% against the menu's 10.94% and its p50 5.72 against 6.41: the player was right.
- **Root cause:** the same class as BUG-231, one layer up. v130.64's first act was to "fix" the twin's constants,
  and the fix was typed from memory of what the rig ought to contain rather than copied from the file with the
  line quoted. A number under test must be READ, not recalled.
- **Fix:** the twin's constants are the file's values, with the commit they came from named above them; the desk
  was re-measured; the round's plan and its picture were rebuilt on the corrected numbers.
- **Regression test:** the twin still prints the lamp's per-prop report on every run, and the suite's
  `lamp ON gains N step(s)` line is the same measurement from the C# side -- two independent readings of the same
  rig, which is what would have caught this in the first place if they had been compared.
- **Prevention rule:** **a twin's constants are quoted from the file, with the line, in the same round.** If a
  constant is "remembered", the number under it is a guess wearing a decimal point.

## BUG-233 -- "disabling" the desk lamp turned the whole room black

- **Found:** 2026-12-03, reading `LightRig.ForDesk` while implementing A11. **Severity: P1 -- the room the player
  is looking at was being lit by a fixture he had switched off.**
- **Symptom:** the rig's `Glow` source -- the fill that crosses the table and reaches the far mug -- was built with
  `Level = lamp`. So with the lamp OFF the bleed that carries the lamp's light to the far end of the desk was
  still on, and with it ON the table had two sources doing one job.
- **Root cause:** the fixture has been THREE sources since v130.9 (cone, pool, bounce) and the fill was written as
  the lamp's bounce before that split, then renamed `Glow` with the lamp's level still attached. It was a
  mislabel, not a light -- and mislabels are what the word "Glow" was invented to stop.
- **Fix:** the fill is the room's (`Glow`, no lamp level) and the fixture's own three sources carry `lampOn`.
  Measured: with the lamp off the mug keeps 1 step from the room instead of the lamp's bleed.
- **Regression test:** `desk_has_lamp_too` now counts the two room fills by kind, and
  `every_light_lands_on_its_neighbours` samples the fill on the WALL it exists to light rather than on the wood.
- **Prevention rule:** a source's `Level` is a statement about which SWITCH owns it. A name that says "room" and
  a level that says "lamp" cannot both be right.

## BUG-234 -- two paintings of one object, and one of them is dead weight in every bundle

- **Found:** 2026-12-03, by A12's sweep (the player's *"fixing of the overall art ... make them consistent"*).
  **Severity: P2 -- it cannot be seen on screen, and that is what makes it expensive.** Nothing says which of the
  two drawings the player is looking at, so the next session redraws the wrong one.
- **Symptom:** the desk places **7 sprites**; the mug, keyboard, mouse and papers are painted INTO `desk_slab_M`.
  The kit then draws all four AGAIN as standalone props, at other sizes:
  `mug in the slab 26x30 / 960 ink px / 46.6 luma` against `props_coffee.png 30x38 / 456 ink px / 71.9 luma`.
  `props_junk.png` is the mess the player asked to be **removed** from the game version in `orders/04`.
- **Root cause:** props moved INTO the slab (v129, "a prop belongs in the surface's layer") and the standalone
  files they replaced were never retired, because no gate ever asked whether a shipped sprite is drawn.
- **Fix:** `art/kit/unused.json` now names **all 88** sprites that no layout row and no code path draws, each with a
  reason, and recommends **17** for deletion. **Nothing was deleted this round** -- four of the 17 may be A08's
  assets, so the deletion is the player's call.
- **Regression test:** `tools/check_ghosts.py`, in the suite and in the handover's document gates. A sprite is
  **drawn or declared**; a new unaccounted png fails by name. Proven by planting `art/kit/desk/zz_probe.png`.
- **Prevention rule:** **a sprite nobody draws is a decision nobody made.** Every file in the bundle answers "who
  draws this", in writing, or it does not ship.

## BUG-235 -- the light rig's fill was named "room" and switched by the lamp (BUG-233's twin, found by the count)

- **Found:** 2026-12-03, reading the desk console's *"6 sources"* against a rig that now builds **8**.
- **Symptom:** nothing broken -- the count is the MENU's line (`MenuLayout.Lights().Length`, 6 sources, unchanged
  and correct). But the episode is worth recording: a number in the console that is read as if it described the
  desk is a number that will one day be believed.
- **Fix:** `LightRigTests.desk_has_lamp_too` now asserts the desk's count **by kind** (two `Glow` fills, eight
  sources), so the two rooms can never be confused by a count again.
- **Prevention rule:** a console line says WHICH ROOM it is talking about.

## BUG-236 -- the rig had a light for a clock nobody draws, shining on bare wall

**Found:** v130.66, while measuring what "lit" means for the window gate. The gate flagged a 240-luma pixel at
(209,27) as "a lit pixel brighter than the window". It is not lit: it is the **painted bezel of the wall clock**,
which is part of `office_M0.png`.

- **What was wrong:** `desk_layout.json` places **seven** layers -- background, monitor, document, applicant, lamp,
  desk_slab, desk -- and **not one of them is a clock**. The room's clock is PAINTED into the background painting at
  x196..222, y12..44. The rig nevertheless carried `LightKind.Clock` at **(404, 40)** with strength **1.0**, a 54x38
  ellipse: a light source shining on empty wall 190 px to the right of a clock it could not possibly reach. Its own
  comment claimed it kept "the wall around it" a step brighter, which is exactly what it did -- to the wrong wall.
- **Fix:** strength **0.0**. The source is kept, because `LightKind.Clock` is a name the tests and the HUD look up
  (`Find(LightKind.Clock) != null`), and deleting it would break a lookup to fix a picture.
- **Gate:** `the_clock_source_lights_nothing` -- strength must stay <= 0 until somebody actually draws the clock as a
  sprite and places it in the layout.
- **Prevention rule:** **a source exists because something is DRAWN.** If no layer, sprite or code path puts a thing
  on the canvas, there is nothing for its light to land on, and the source is a lamp pointed at a wall. Before adding
  a kind, name the layer it lights.

## BUG-237 -- "copy the menu" was never a gate, and its reference had been stale since v130.11

**Found:** v130.66. The round's required proof is `python3 tools/art/make_menu_composite.py` followed by an empty
`git diff art/kit/reference/`. This round produced **18398 changed pixels**. The round's own change could not have
caused it: a HEAD render and this tree's render differ by **0 px**.

- **What was wrong:** the committed reference `art/kit/reference/menu_v119_1x.png` was last written in **v119.4**
  (commit `a60e36e`), and the painter that draws it changed after that. Bisected: rendering the tree at **v130.11**
  (`6bc4353`, "the lamp's halo is its own switchable CASF") already differs from the committed reference by 18291 px.
  So for ~55 versions the proof step compared the current painter against a picture drawn by older code, found no
  difference, and reported "the menu is byte-identical". **A stale reference cannot fail; it can only be believed.**
  It was never a gate at all -- just a paste somebody ran by eye and read optimistically.
- **Fix, in two parts:**
  1. `tools/check_menu_copy.py` -- a real gate. It renders, compares **against HEAD's blob** (not the working file,
     which the painter overwrites in place -- the first version of this gate compared a render against itself and
     would have blessed the stale reference), and names which cause is true: the painter moved this round, or the
     reference went stale in an earlier one. `--update` accepts a render, and says out loud that it must be its own
     commit.
  2. The reference was refreshed in **its own commit** (`v130.66: refresh the front door's reference...`), so the
     gate starts from a true baseline instead of a three-month-old one.
- **Wired:** `orders/HANDOVER.ps1` runs it as the **sixth** document gate, so every future log prints it.
- **Prevention rule:** **a proof that is a command somebody retypes is not a proof.** If a round's acceptance says
  "run X and see an empty diff", then X belongs in the handover with an exit code.

## BUG-238 -- the delivery printed a paste that cannot run, twice wrong

**Found:** 2026-11-25, by him, in the first line he pasted after v130.66:

    .\HANDOVER.ps1 -Zip .\HR-ZeroDay-bundle-v130.66.zip -Clean
    -> The term '.\HANDOVER.ps1' is not recognized as the name of a cmdlet...

- **What was wrong, in the reply:** `orders/HANDOVER.ps1` is **in the repo**; it is never downloaded, and it was
  never in `Downloads`. The reply said to launch it from Downloads.
- **What was wrong, in the arguments:** `HANDOVER.ps1` has **no `-Clean` parameter**. `-Clean` belongs to
  `Apply-Bundle.ps1`, which the launcher calls itself. PowerShell rejects the whole invocation on the parameter
  name, so even with the correct path that line would have failed.
- **Where the bad line came from:** `scripts/Build-Bundle.ps1` printed its closing "Apply it" block as a single
  recipe that mixed the two scripts. That text is what got copied into replies. It now prints the two
  invocations separately, says which script lives where, and records this exact error.
- **Verified, not assumed:** the launcher was run from a DIFFERENT directory with `-Zip` pointing at a
  `Downloads`-style path; it found the repo itself and reached the bundle (`the repo this run will change: ...`).
  That is the behaviour the corrected paste relies on.
- **Prevention rule:** **a delivery's paste is run, verbatim, before it is sent.** Two faults in one line -- a
  path and a parameter -- both survive a careful reading and both die in a single execution.

## BUG-239 -- my own gate failed a passing round because the machine had no Pillow

**Found:** 2026-11-25, in his log for v130.66. Every test passed (399 PASS, 0 FAIL), five of six document gates
`[ok]`, and then:

    FAIL: the menu painter did not run, so the reference was not reproduced:
    ... File ".../make_menu_composite.py", line 137, in kit
            return Image.open(...).convert('RGBA')
        AttributeError: 'NoneType' object has no attribute 'open'
    [FAIL] check_menu_copy FAILED -- a document and the tree disagree

- **What was wrong:** `check_menu_copy.py` -- the gate I added THIS ROUND to stop exactly this class of fault --
  ran the painter without asking whether the machine could draw. His Python has no Pillow.
  `make_menu_composite.py` already guards that import and degrades to `--check`, but the gate did not use the
  guard: it ran the painter unguarded, the painter fell past its own check into the drawing path, and a missing
  third-party package was reported as "a document and the tree disagree". **A MISSING TOOL IS NOT A WRONG
  DOCUMENT.**
- **How it was diagnosed:** by refusing to guess. The bundle demonstrably carried `art/kit/menu/shell.png` (1522
  entries, 1517 verified). So either numpy or PIL. Blocking PIL reproduced his traceback line for line --
  same file, same line, same truncated message -- which is what identified it.
- **Fix, in three places:**
  1. `check_menu_copy.py` has three states and never merges the last two: **MATCH** (exit 0), **MISMATCH**
     (exit 1, a real fault), **UNKNOWN** (SKIP, exit 0, with the reason and the command that fixes it). A new
     `--require` flag turns UNKNOWN into a failure for my own runs and CI.
  2. `make_menu_composite.py` says `CANNOT DRAW: Pillow is not installed` and exits **3** instead of crashing
     into a traceback that names nothing.
  3. `orders/HANDOVER.ps1` prints **UNCHECKED** over a SKIP. It used to print `[ok] the document agrees with the
     tree` for a gate that never ran -- the same lie as v130.65's console line, one layer down.
- **Prevention rule:** a gate must be able to say "I could not check this", and the run must show it as
  **UNCHECKED** -- never as green. **BUG-136 said this in v130.34. I shipped a new gate in v130.66 that had
  forgotten it**, which is why the rule is now written into the gate's own docstring rather than only here.

## BUG-241 -- the reading gate measured one row of yesterday's day, and I nearly "fixed" a line nobody draws

**Found:** 2026-11-25, in the same round that made a day fifteen people instead of five.

The top-left column has 21 cells. `DeskReadTests.ReadingsFitTheColumn` proved every reading fits -- by asking for
`SubjectCount = 5`, because five was as big as a day had ever been. The round that made it fifteen ran that gate
green and learned nothing from it. A reading gate that hand-picks the widest state it can think of is a gate that
stops working the moment the game grows past the person who wrote it.

- **What was actually wrong, in order:** nothing, then a false alarm of my own making. I measured
  `HudRules.PlateLine` across all 75 positions of a fifteen-person day and found it **22 cells from the tenth
  applicant on** -- a real overflow, in a string **the desk does not draw**. `PlateLine` has no caller in
  `unity/Assets/Scripts/Game`; the plate is painted from `DayHireLine`. I had the defect, and it was in dead code.
- **The near miss:** I had already written the "fix" -- zero-padding the subject to `S01/15` so the line stayed 21 --
  and shipped it to the suite before checking that anything printed it. Padding a dead string is exactly the class
  of change that looks like diligence and buys nothing.
- **The measurement that settles it:** `DayHireLine` in its worst reachable state is
  **`D5/5 S15/15 HIRED 3/3` = 20 cells**, and the widest line the desk can draw at all is
  **`D1/5 S10/15 HIRED 0/3` = 21 cells** -- the column, to the cell. It fits with nothing to spare, and it is not
  padded, because spending a cell to feel safer than a measurement says is not a fix.
- **Fix:** the gate walks **every (day 1-5, applicant 1-15, hired 0-3) state** instead of one chosen row, and the
  padding was reverted with the measurement written where the line is composed.
- **Prevention rule:** a budget gate enumerates the space the game can reach, never a sample of it -- and before
  "fixing" a string, find the caller that draws it. `grep` before `commit`.


## BUG-240 -- the shipped v130.68 said its own artwork was a different artwork (and nothing noticed for two rounds)

**Found:** 2026-11-25, by `scripts/Test-ArtPipeline.ps1` on this round's tree: `FAIL: manifest is out of date`. Then,
because a gate that only fails on MY machine proves nothing, the same question was asked of the commit that shipped:

    git show HEAD:art/kit/sweep/sweep_database_480x270.png | sha256sum   -> b769535cfd84c128...
    manifest@HEAD['...sweep_database']                                   -> 785a16bb195ede68.

**The PNG that shipped was `b76953...`. The manifest that shipped said `785a16...`**. Two files, one commit, no
agreement -- and it is not cosmetic: `make_sprite_manifest.py --verify` is what `publish_to_unity.py` reads to decide
which sprites are current, so a wrong hash in the manifest is a published library that disagrees with its own record.

- **What was wrong:** v130.67 re-rendered the records room and the server room (`ef6f472`) and regenerated the two
  PNGs. The manifest was not regenerated in the same commit, and no gate in that round read it. Both hashes drifted
  and both stayed drifted through v130.68.
- **Why the art itself was fine:** the bytes on disk, in `unity/Assets/Art/Kit` and in the manifest's own idea of
  which file it was describing, all matched each other. Only the sixteen hex digits were stale. **I checked which
  side was wrong before rewriting either one** -- regenerating the manifest blindly would have been just as likely
  to "fix" a real art regression by blessing it.
- **Fix:** `python tools/art/make_sprite_manifest.py` (2 lines change: the two hashes), then
  `python tools/art/publish_to_unity.py`, which had the same staleness one layer down in
  `unity/Assets/Resources/unity_sprites.json`. `--verify` now prints
  `PASS: manifest matches disk (129 sprites, 21 reference sheets)`.
- **Prevention rule:** a round that RE-RENDERS art regenerates the manifest in the same commit, and
  `Test-ArtPipeline.ps1` is run before the bundle is built, not after the player reports it. A hash that is one
  round behind is a document that is lying about a picture -- the same class as BUG-237, one file deeper.

## BUG-243 -- the dead pad explained nothing, so a working rule read as a broken button

**Found:** 2026-11-25, by him, after playing v130.69: *"I also have noticed that contain is unclickable even if I
have read the letter and check alerts"*.

- **What was wrong:** nothing in the rule. `HudRules.Available(Contain)` requires `m.EvidenceOpen`, which is
  `OpenedSurfaces > 0 || FoundCount > 0`, and the only writers are the evidence tools and the hotspots on the
  applicant. Reading the letter, opening ALERTS and answering mail all seal nothing -- deliberately, because a
  contain is a claim about a person you have to have looked at.
- **What was actually broken:** the desk had never said any of that. A grey pad with no sentence beside it is
  indistinguishable from a pad that does not work, and his report is the correct reading of the screen.
- **Fix:** `HudRules.ContainLockedLine` -- `EYES OR HANDS: CONTAIN LOCKED` -- printed in the quiet strip above the
  monitor on the row under the hire warning, ONLY while the pad is dead and no page owns the frame. Measured: 29
  cells = 145 px from x150, right edge x295, clear of the security board at x372 by 77 px.
- **The gate that matters:** `ContainTests.TheDeadPadSaysWhyItIsDead` couples the sentence to the condition in both
  directions -- owed while dead, gone the instant it is live, and silent under a letter, the mail, the help page or
  after the stamp. A sentence that outlives its condition is the same class of fault as a pad that never lights.
- **Prevention rule:** **a disabled control must say what would enable it, on the desk, in the player's own sight.**
  "Drawn grey" is a state, not an explanation.

## BUG-244 -- one gate that threw silenced the other 421, and the run printed a stack trace

**Found:** 2026-11-25, while proving this round's new floor-line gate could fail. Moving the constant from 226 to 220
made `WalkTests` throw -- and the runner printed a trace and stopped. No other gate ran.

- **What was wrong:** every suite was called bare in `Program.Main`, so the first `throw` ended the process. A gate
  that throws has already proved something is wrong; what it must not also do is hide the 400 gates that would have
  told us what is still fine.
- **Fix:** each suite runs inside `Run(...)`, which turns an exception into one `FAIL a gate threw instead of
  answering: <its own words>` line plus its location, and continues. Exit code unchanged: any FAIL is a failed run.
- **Verified:** with the floor line moved, the run prints `FAIL a gate threw...`, `FAIL at ...WalkTests.cs:line 60`,
  `3 TEST(S) FAILED`, and 410 PASS lines -- 421 gates accounted for instead of a trace.
- **Prevention rule:** **a test runner's job is a complete answer, not the first exception.** Isolation is not
  leniency: it is the difference between "something broke" and "here is everything else."

## BUG-245 -- the alert panel's headline ran out of the panel, because I counted 5 px for a 7 px letter

**Found:** 2026-11-25, in his screenshot of v130.70: `SECURITY 47 SHAK` with the panel's amber frame cutting
through the Y.

- **What was wrong:** `AlertsPanel.Cells` was `(W - PadX*2 - 4) / 5` -- five pixels per character. A 5x7 glyph is
  five pixels of INK and then a two-pixel GAP, so a character advances **7 px**: the panel holds 28 characters, not
  the 38 the arithmetic believed. Every "the line fits" number in that file was over-counting by 34%.
- **What that cost, measured:** the headline is drawn at **2x**, so its pitch is 14 px. `SECURITY 12 BREACHED` is 20
  characters = **280 px**; the panel's inner width is **198 px**. It was running 82 px out of the frame at the
  worst rating, and 70+ px at the rating he happened to be on.
- **The fix is not a smaller type.** The panel now prints the **number** at 2x (`SECURITY 47`, 154 px worst case
  over every rating 0..100) and the **band word** at 1x on the line under it, in the same warm ink. The words are
  the band rule's own -- STABLE / SHAKY / BREACHED -- so nothing new is being said, only re-laid-out.
- **The gate:** `SecurityTests.TheHeadlineFitsThePanelInPixels` walks every rating 0..100, measures the big line at
  its real 2x pitch against `AlertsPanel.InnerW`, and fails with both numbers. Proven by planting the old
  whole-line-at-2x: `FAIL ... 'SECURITY 28 BREACHED' is 280 px, and the panel's inner width is 198 px` -- his
  screenshot, reproduced by the gate.
- **Prevention rule:** **a width in characters is a width in PITCH, and a pitch is not a cell.** `Cells` now
  divides by 7 and says why. Any surface that measures in cells must divide by the same number the painter advances.

## BUG-246 -- the walk's legend promised three keys and none of them worked

**Found:** 2026-11-25, by him, in one line: *"Shift does not work, space does not work, x does not work."*

The strip printed `SPACE WALK  [S] SHIFT  [X] DESK`. Checked against the code:

| printed | what it did |
|---|---|
| `SPACE WALK` | turned a PAGE and left the walker standing -- pages, not a place |
| `[S] SHIFT` | printed nothing at all; there was no SHIFT branch |
| `[X] DESK` | printed a page cue and closed nothing. **The walk had no keyboard exit** |

- **Fix:** the legend now reads `[A][D] WALK  [UP] LIFT  [X] CLOCK OUT`, and every one of those is a branch in
  the router: A/LEFT and D/RIGHT step, W/UP/SPACE/ENTER use what is in reach, S/DOWN steps back, X/ESC clock out
  through the same `OnSweepFinished` path the last floor used. `SweepView.Advance` now follows the PLACE instead of
  the page index, so SPACE can no longer report `[WALK 3/3]` while the player has not moved.
- **The gate:** `WalkTests.TheLegendNamesKeysThatExist` reads the printed line, requires every bracketed token to be
  a key the router answers, requires an exit, and fails on the word SHIFT. Proven by restoring the old legend:
  `FAIL the legend names only 2 key(s)`.
- **Prevention rule:** **the strip is a contract, not decoration.** A key printed on screen is a test case; if it
  cannot be driven, it cannot be printed.

## BUG-247 -- the walker was a mouse in a corridor built for people

**Found:** 2026-11-25, by him: *"there is a very small person on the text above which moves left and right ... a mini
character which does not match the screen art you made for the walk routine."*

- **What was wrong:** the walker was drawn at **1x, 16x24**, on a floor whose doors are **190 px** tall. The render
  settles it: at 1x the character is 8% of a door. My own gate passed because it checked the walker against the
  PAGE, not against the room.
- **Second fault in the same place:** the floor row was **226**; the rooms' flat lit floor begins at **217**. The
  walker was standing 9 px inside the floor it was supposed to stand on.
- **Fix:** `WalkState.WalkerScale = 4` -- 64x96, hip-height against a 190 px door and taller than the 44 px desk
  slab. `FloorRow = 217`, measured from the art. The gates now measure the walker against the DOOR and the DESK,
  not against the page.
- **Prevention rule:** **a sprite's size is a fact about the room it stands in.** Any scale must be asserted
  against a measured object in that room -- a door, a desk, a person -- never against the canvas.

## BUG-248 -- "I thought the camera was the one that moves", and it was

**Found:** 2026-11-25, his reading of the design against what shipped.

- **What he expected:** a camera that follows the player through the building; buttons on a phone that move the
  view.
- **What he got:** a sprite sliding left and right across five still paintings.
- **What is actually possible, measured:** the rooms are **480 px wide and entirely on screen**. There is no wider
  corridor to pan to -- panning would scroll a static painting past itself. What a camera CAN do here, and now
  does, is **keep the walker out of the outer 96 px and slide the room under them** when they would cross it
  (`WalkState.CameraOffset`, `ScreenX`), with the caption band and key strip painted AFTER the slide so the words
  never move. In the middle of a floor the offset is exactly 0.
- **The gate:** `WalkTests.TheCameraFollowsWithoutInventingARoom` requires the walker to stay on screen across a
  whole floor walked end to end, the room never to slide past its own wall, and the offset to be zero while the
  walker is centred. Proven values: follows to **76 px** on the corridor.
- **Prevention rule:** **when the art cannot do what the idea needs, say so with a measurement and build the
  nearest honest thing** -- do not ship a smaller version of the idea and call it the idea.

## BUG-249 -- "I said it should be the player's camera that's supposed to move": the rooms were one screen wide

**Found:** 2026-11-25, his third report of the same thing, after two rounds of me answering it badly.

> *"The walk seems wrong, only a character moving left to right in the screen... I said it should be the player's
> camera that's supposed to move, not a character on the screen."*

- **What was wrong, and it was not the code:** every sweep room was **480x270** and the screen is **480x270**, so a
  whole floor fitted the screen and the camera had **0 px** of travel. v130.71 tried to satisfy the request by
  sliding that one-screen painting under a one-screen window. It was a nudge, and he could see it was a nudge.
- **What fixed it:** the floors are **960 px -- two screens** (`tools/art/make_sweep_wide.py`, which CALLS
  `make_sweep.py`'s own `Flat` painter and palette rather than inventing a second style). The screen is now a
  WINDOW: `CameraX = clamp(X - ScreenW/2, 0, RoomW - ScreenW)`. Travel on the corridor: **480 px**, both ways.
- **The property that makes it a camera and not a sprite:** while the window is free of both walls, walking moves
  **world x** and holds **screen x**. The gate counts it: **39 of 40 steps** held the walker's screen position.
- **The lift stays 480.** A lift car IS one screen wide. Pretending otherwise would be a corridor painted to look
  like a lift, and the gate asserts the car's travel is exactly 0 so nobody "fixes" it later.
- **Prevention rule:** *when the art cannot express the idea, the art is what has to change -- say so with the
  measurement instead of shipping a smaller version of the idea.* Two rounds were spent coding around a canvas
  that was simply too small.

## BUG-250 -- nobody was standing on the floor, and nothing had ever drawn anybody

**Found:** 2026-11-25, in the same message: *"There's also no ... one person standing on the floor."*

- **What was wrong:** `WalkState.BuildAnchors` placed people, lifts, stairs and fire doors on every floor, and
  `WalkAnchor.Verb` gave each one a word (TALK / WATCH / TAKE THE LIFT / GO DOWN). The strip printed that word when
  the player reached them. **Nothing drew them.** The player was told they were in reach of somebody who was not on
  the screen -- the same class of fault as a printed key that does not answer.
- **What fixed it:** `SweepPeople`, a painter that reads `WalkFloor.Anchors` and draws each one through the camera
  at **the player's own height (96 px)**, feet on row 217, with a machine's only tell a lit eye-strip.
- **Second fault caught in my own first draft:** I drew people 60 px tall next to a 96 px player -- the "mini
  character" fault again, just aimed at somebody else. The figure is now every dimension as a FRACTION of
  `WalkState.WalkerDrawH`, so `WalkerScale` moves the whole cast together and the two cannot drift apart again.
- **Prevention rule:** *a place you can talk to is a place you can see.* Any rule that gives an object a verb owes
  the painter a shape, and a gate should paint the layer and measure the ink.

## BUG-251 -- SPACE was bound both times, and silent; the strip promised a page that no longer existed

**Found:** 2026-11-25, his second report: *"Space still does not work."* The second "still" is the tell: v130.71
claimed to fix it and did not, because I diagnosed the wrong fault.

- **What was wrong:** SPACE **was** bound, in both rounds. It performs whatever is IN REACH. Standing in an empty
  corridor it correctly did nothing -- and the strip's top row read `[SPACE] WALK ON`, which promised a page turn
  that no longer existed. He did the reasonable thing: pressed it, nothing happened, reported a dead key.
- **What fixed it:** the top row names the verb **before** the press, from the rules' own vocabulary:
  `[SPACE] TALK` / `[SPACE] TAKE THE LIFT` / `[SPACE] GO DOWN`, and `NOTHING IN REACH - WALK TO SOMETHING` when
  there is nothing there. A key that is silent at the place you stand is indistinguishable from a broken key, and
  the player is the last person who should have to work out which one it is.
- **The gate that had to be rewritten:** `CheckKeyLineFollowsThePage` asserted `WALK ON` -- it was guarding the lie.
  It now fails on `WALK ON` and requires the verb.
- **Also removed:** the router cued a footstep for any unhandled key, i.e. a sound claiming the player moved when
  they had not.

## BUG-252 -- the ALERTS board could not be read from the one screen where it is the reason you are there

**Found:** 2026-11-25, in the same message: *"There's also no alerts."*

- **What was wrong:** TAB opens the ALERTS panel at the desk. On the walk, the walk swallows every key before the
  desk sees it (deliberately, v130.21, so a page turn cannot advance the day). The cost of that decision was a
  screen where the security state could not be read at all.
- **What fixed it:** `[TAB] BOARD` prints the security line and the day's alert count **on the strip**. Not a panel
  over the composed page -- a second painter over a composed page is how two coordinate spaces get invented, and
  this project has already paid for that lesson twice.
- **Prevention rule:** *if the walk takes a key away from the desk, the walk owes the player a way to see what that
  key showed.*

## BUG-253 -- the rooms were the wrong SHAPE, which is why three rounds of code could not fix them

**Found:** 2026-11-26, his instruction: *"we should op for terraria style walk instead and change the art used to
suit what our needs want because this is becoming bad and we'll get stuck here instead later on."*

- **What was wrong:** v130.70's rooms were 480x270 and the screen is 480x270 (**travel 0**); v130.72's were 960x270
  (**a letterbox** -- one screen tall, no sky, nowhere to fall). Both were the wrong ASPECT for a side-on walk.
  Terraria's own canvas is 960x540, 16:9, twice 270 -- the proportion is the mechanism, not the decoration.
- **What fixed it:** `tools/art/make_sweep_terraria.py` paints four 960x540 floors at the SAME pixel density as the
  art he approved. The shipped storey is untouched in the top 270 px; what is new is the ceiling above it and the
  undercroft of cable trays and plant below. The lift car stays 480x270 because a car is one screen.
- **Prevention rule:** *when the idea needs a different WORLD, do not spend rounds adjusting the CAMERA.* Three
  rounds went to camera arithmetic on art that could not express the idea.

## BUG-254 -- the light turned a grey wall cyan, and then eight of its colours were wrong

**Found:** 2026-11-26, by rendering the light, twice.

- **Fault 1:** the palette ladder paired keys by NAME, so the room's `panel` -> `panel2` -> `line` became a climb
  into `line`'s teal. The light painted a **cyan disc** 9,535 px across a corridor.
- **Fault 2:** the replacement ladder was retyped by hand from palette.json and **eight of seventeen values were
  wrong** -- because what the art calls "panel" is `wall_1`, and what it calls "line" is `cyan_0`.
- **Fault 3, smaller:** lifting the 1 px floor seam turned it into a bright line under the player -- a spotlight,
  not a light.
- **What fixed it:** the ladder is built from **what the art actually contains**, measured by reading the shipped
  PNGs and looking each colour up in palette.json, and it deliberately excludes the 1 px seams. A gate now requires
  every value in the ladder to exist in palette.json.
- **Prevention rules:** *a table that copies colour values will drift -- read them.* And: *render the light before
  believing it; both faults were invisible in the arithmetic and obvious in one look.*

## BUG-255 -- the caption band would have eaten the room

**Found:** 2026-11-26, while sizing the band for 960x540.

- **What was wrong:** the band could carry **20 rows**, which at 480x270 was fine (the room was a postcard) and at
  960x540 is the only thing left that can cover the view. He chose the tight option: *"5-line band, story cut to
  fit"*.
- **What fixed it:** `MaxRows 5`; the view hands the band heading + four rows and, when a page has more to say, the
  last row says so rather than running under the strip.
- **The gate, and what it taught:** my first version counted "non-black pixels below the band" and failed on the
  page's own void fill; the second proved the wrong thing. It now asserts both halves of the real property: **with
  five rows, nothing at all is painted between the band and the strip**, and a 40-row band *would* have run under
  the strip -- so the truncation has a purpose rather than a superstition.

## BUG-256 -- the bundle was delivered without its player command, and its round label lagged the code version

**Found:** 2026-11-25, by the player: *"You did not provide a powershell command, read the must read files"*.

- **What was wrong:** the reply linked the Drive archive but omitted the mandatory `orders/HANDOVER.ps1` commands. A second audit caught the zip name v130.74 while `RuntimeStateDump.BuildVersion` remained 130.73, so a player could install a bundle whose internal provenance looked stale.
- **What fixed it:** supplied the required read-only `-Check` then apply/run command, bumped `BuildVersion` to 130.74 in commit 423a9ec, rebuilt the archive, and recorded the exact size, SHA-256 and Drive link in the reply/ledger.
- **Regression checks:** `tools/check_handover.py` validates the one handover; the bundle launcher extracts its own version and refuses a failed build before gates; the release process reads `BuildVersion` from the bundle before describing it.
- **Prevention rule:** *a bundle delivery is incomplete without the exact PowerShell command from the repo's handover, and its internal build version must agree with the archive label.*

## BUG-257 -- side-view runtime backgrounds were imported as Texture2D, not Sprite

**Found:** 2026-11-25, in the player's v130.75 Unity run. The handover and all headless/document gates passed, then Unity raised `InvalidOperationException: sweep background not found at Resources/Art/Kit/sweep/sweep_desk_960x540` from `SweepView.Show`.

- **What was wrong:** the authored copy's side-view `.meta` imported as a sprite (`textureType: 8`, `spriteMode: 1`), but the `Assets/Resources` runtime copies imported as plain textures (`textureType: 0`, `spriteMode: 0`). `Resources.Load<Sprite>` therefore returned null. `write_unity_metas.py` chose `texture_meta()` for any newly created readable runtime PNG, and its readable-asset check then skipped the sprite-type mismatch. The old metadata gate proved file presence/readability but not the Unity asset type.
- **What fixed it for v130.76:** `write_unity_metas.py` now writes readable non-atlas assets as sprites and repairs stale readable sprite metas; its `--check` rejects a Resources image that is not imported as the manifest's Sprite mode. The five runtime side-view backgrounds' import metadata was regenerated. `WalkTests` now asserts sprite import settings for all five floors in both the authoring and Resources mirrors.
- **Regression evidence:** `write_unity_metas.py --check` reports all 211 runtime images have import settings; CoreTests includes `TheRuntimeSideViewFloorsAreSpriteAssets` and passes; `publish_to_unity.py --verify` confirms both byte-identical art mirrors. Unity runtime must be rechecked by the player on v130.76.
- **Prevention rule:** *a Resources PNG that is loaded with `Resources.Load<Sprite>` must be proven to have Sprite import metadata in the Resources mirror; readable is not the same as a Sprite.*

## BUG-258 -- the walker's feet floated and the action key also launched a jump

**Found:** 2026-11-25, in the player's v130.76 Unity retest. Their screenshot showed `[SPACE] INSPECT DESK`; they reported that Space made the character jump, the character floated above the floor, and they could not interact.

- **Repro:** open the after-hours walk at the desk and inspect the standing pose; press Space once while `[SPACE] INSPECT DESK` is shown.
- **Root cause (two independent defects behind the one broken start):**
  1. `WalkState.ScreenFeetRow` and the page raster use rows measured down from the top. `PlaceWalker` passed its computed centre row directly to `CanvasToWorld`, which expects y-up canvas coordinates. At spawn, the camera shows the floor at page row **202**; the intended 72 px sprite centre is top-down row **166**. Treating 166 as y-up put the drawn bottom **62 px above** the floor (the same room/page pixels).
  2. `GameInputRouter` routed Space to `SweepAct()`, while `SweepView.Update()` also treated Space as a jump press. One keypress therefore invoked the desk action and launched the player in the same frame; the visible jump obscured the interaction response. Up had the same overlapping jump/action ownership.
- **Fix written for v130.77:** `PageTransform.TopDownToWorld` flips the walker centre through the page height before `SpriteRenderer` placement. Space/Enter/Up remain ACTION; J alone is JUMP, and the strip explicitly distinguishes them. The offline walk painter was also corrected to display the zero-based floor index exactly once.
- **Regression gates:** `PageTransformTests.CheckWalkerFeetUseTopDownRows`, `PageTransformTests.CheckActionAndJumpBindingsDoNotOverlap`, `WalkTests.TheDeskIsInspectableAtTheStart`, `WalkTests.TheLegendNamesKeysThatExist`, and `TextLayoutTests.CheckWalkStripCopyRenders`. The runtime-source fix is compiled and headlessly rendered; player-side Unity retest is still required.
- **Prevention rule:** *name each coordinate space at the conversion boundary, and assign a keypress to one gameplay action only. Tests must measure the rendered base row and read the live input source, not just test the underlying rule.*


## BUG-259 -- the after-hours routine felt long, the dialogue was unreadable, and the closing corridor looked staffed

**Found:** 2026-11-25, from the player's review of the walking routine: *"The first walk from table to door seems too far"*, *"Talking to someone, text is not visible"*, *"too much npc outside"*, *"Npc design is also too light"*, and *"inrange cues ... should not have a background but rather only a glow ... with its original color."*

- **Route:** the desk fire exit was painted at x=880, its interaction anchor at x=930, and the player started at x=160. The source route was 770 px at 96 px/s. v130.180 moves the authored exit to x=800, aligns the anchor to its centre at x=834, sets the walkable edge to x=840, and raises held speed to 120 px/s. The gate now measures 674 px, 55 steps to first interaction (x=820), and 5.62 seconds at held speed. This remains a source calculation until checked in Unity.
- **Dialogue:** NPC speech used dark `ink` over the nearly black `void` bubble stock, so the text nearly disappeared. It now uses the light interface text color; the raster gate requires at least 7:1 contrast and more than 20 actual glyph pixels.
- **NPC density and value:** the corridor now gets at most two people; remaining roster members go to deeper floors where those floors exist. Procedural human figures now use the authored dark-blue suit ramp (`suit_3` body, `suit_1` detail), not pale text ink.
- **In-range cue:** the verb prompt is now drawn as original-color glyphs plus a radial per-glyph halo, with empty room pixels left untouched; there is no rectangular/opaque backing plate. The marker core stays exactly the active cue color.
- **Idle:** while grounded and not moving/interacting, the character breathes on a 2.8-second loop (scale factor 0.965-1.035); its centre is recalculated from the animated height to keep the feet at the same row. Walk and interaction poses interrupt the idle.
- **Regression gates and offline renders:** `WalkTests` checks route length/time, exact-color cue cores and non-plate glow, contrast and painted dialogue ink, two-person corridor cap/dark ramp, and idle range/feet anchoring. `proof/A47-v130.180-desk-idle-cue-offline.png` and `proof/A47-v130.180-corridor-population-offline.png` are offline outputs from the game's painter, not Unity evidence. Player-side Unity verification is still required.
- **Prevention rule:** *a cue's selected hue must survive the glow; dialogue ink must be contrasted against the surface actually behind it; and closing-shift population must be tested on the corridor floor rather than inferred from the roster size.*

## BUG-260 -- corridor people-count info log repeated on every repaint

- **Found:** 2026-11-25, in the user's v130.180 Unity Console screenshots. **Severity:** P2 (repetitive diagnostic noise; warning/error counters were zero).
- **Symptom:** the Console repeatedly printed `SweepView: floor 'corridor' has 1 thing(s) drawn on it` during the walk's repaint/update path.
- **Root cause:** `SweepView` logged a normal `SweepPeople.Draw` count inside the repaint composition path, so the same unchanged state produced the same info entry repeatedly.
- **Fix (v130.181 source):** removed the per-repaint `Debug.Log`; rendering still calls `SweepPeople.Draw`. Added `WalkTests.TheWalkDoesNotSpamPeopleCountOnRepaint` as a source regression gate.
- **Regression evidence:** CoreTests passed, including the new check; Unity-stub CompileCheck passed with 0 warnings and 0 errors; Art Pipeline passed. The user-side v130.181 HANDOVER applied commit a0dfd27 and passed CoreTests, including the regression gate; the user subsequently confirmed the Unity Play/Console check; no screenshot or Console export accompanied the confirmation.
- **Prevention rule:** *do not emit a success/count diagnostic from a per-frame or repaint path; log only on state transitions, exceptional conditions, or explicit opt-in diagnostics.*

## BUG-261 -- backward walking moved silently

- **Found:** 2026-11-25, during the P4 audio-hook regression review. **Severity:** P2 (a movement action had no expected feedback).
- **Symptom:** pressing S/DOWN moved the walker backward but played no footstep, while a successful lateral step did.
- **Root cause:** `DeskBootstrap.SweepStepBack()` discarded the boolean from `Walk.StepWalker(-1)` and never called `Cue(Sfx.Step)`.
- **Fix (v130.182 test candidate, commit `c7ed96b`):** retain the movement result and play `Sfx.Step` only when it is true. A blocked step stays silent; the input is still consumed while the sweep is active.
- **Regression test:** `WalkTests.BackwardStepsCueOnlyWhenTheWalkerMoves`; CoreTests passes with the explicit `backward walking cues one footstep only when Walk.StepWalker(-1) moves the walker` line. CompileCheck passes with 0 warnings / 0 errors. Unity Play audio has not yet been heard on this candidate.
- **Prevention rule:** *every walk direction that moves the same actor uses the same movement-gated footstep cue; rejected movement must not produce a footfall.*

## BUG-262 -- fresh-install handover deletes its own target before bundle adoption

- **Found:** 2026-11-25, in the user's v130.182 apply transcript. **Status:** corrected in v130.183 test candidate; actual Unity audio remains unverified.
- **Symptom:** the fresh test folder was created, then HANDOVER's apply failed with `fatal: ambiguous argument 'HEAD'`, `Removing ./`, and finally `fatal: cannot change to '...audio-test': No such file or directory` while fetching `history.bundle`.
- **Root cause:** HANDOVER always invokes `Apply-Bundle.ps1 -Reinstall`. The apply script's `-Reinstall` block runs `git reset --hard HEAD` and `git clean -fd` before checking that `$WorkingCopy` is itself a Git repository. In a fresh folder without `.git`, Git can discover an ancestor repository; the clean is scoped to the new target and can remove that untracked empty directory. The subsequent history adoption then targets a path that no longer exists.
- **Evidence boundary:** the user confirmed the target did not exist before apply, so this transcript does not indicate pre-existing files were overwritten there. The separate `C:\Users\User\HR-ZeroDay` checkout was not the target and must remain untouched. Do not rerun this bundle's apply path.
- **Fix (v130.183 test candidate):** `-Reinstall` now runs `reset --hard` and `clean -fd` only when `.git` exists and `git rev-parse --show-toplevel`, normalized to a full path, equals the exact working-copy root. A fresh target or invalid repository reports that reset/clean was skipped; no upward Git discovery may authorize destructive cleanup.
- **Regression evidence:** `tools/check_apply_fresh_install.py` builds a tiny real Git-bundle fixture in a temporary parent repository, applies it to a fresh nested target with `-Reinstall`, checks the folder survives and the parent HEAD stays unchanged, verifies bundle history and manifest; it also verifies a real working copy still resets locally. Output: `PASS: fresh -Reinstall under an ancestor Git repo preserves the target and parent HEAD; an existing repo still resets locally; both adopt bundle history and verify the manifest`. This test is now part of HANDOVER's Python document gates. The user-side apply and Unity audio check are still pending; do not call the candidate runtime-verified.

## BUG-263 -- voice metadata was parsed but dropped, and a 32-second clip budget could break silent fallback

- **Found:** during the DISPATCH intro takeover, before the user approved the generated five-clip audition set.
- **What was wrong:** `IntroLoader` parsed `audioSha256`, but `IntroScriptRules.Validate` created new `IntroBeat` values without copying the digest. The Unity-side validated model therefore lost the association needed to track the authored clip. Separately, the preview gate checked only the active voiced budget; a script with holds over 25 seconds could pass under 32 seconds even though missing/muted audio would fall back to those longer text holds.
- **Fix:** validation now preserves `AudioSha256`. `preview_intro.py` verifies safe Resources paths, a full SHA-256 digest, readable WAV format, per-clip timing, the 32-second voiced playback ceiling, and the independent 25-second silent-fallback ceiling. The publish script mirrors and verifies intro WAVs under `Assets/Resources/Content/intro/audio/`.
- **Regression evidence:** `IntroTests.CheckAVoicedIntroGetsMoreTime` asserts metadata survives validation. The integration probe confirmed 30.5 seconds can fit the voiced cap while correctly failing the silent fallback cap. Current five-beat content passes `preview_intro.py --check` at 21.1 seconds; CoreTests, CompileCheck, Art Pipeline, Test-Scripts, and the Resources publish verifier pass.
- **Still unverified:** Unity runtime playback and audible behavior; the backward-step footstep remains a separate runtime check. The user auditioned and approved the five DISPATCH clips; approval does not constitute Unity runtime evidence.
- **Prevention rule:** *validate optional audio as an independent enhancement, but prove the silent path against its own budget; preserve hashes when validation copies authored metadata.*

## BUG-264 -- an agent-local absolute evidence path passed locally and failed on the player's Windows repo

**Found:** 2026-11-25, in the player's v130.191 HANDOVER. Build and CoreTests passed; `check_asks_evidence` failed.

- **Symptom:** the A08 evidence row originally cited `/home/user/uploads/image-22.png`. That machine-local attachment was later archived as `proof/A08-v130.190-window-rejection.png`; the local path made the document gate environment-dependent and did not travel with the player's repo.
- **Root cause:** `check_asks_evidence.py` accepted any path that happened to exist on the machine running it. An agent-local absolute path made the gate environment-dependent and concealed a broken deliverable citation.
- **Fix (v130.192):** archive the supplied screenshot as `proof/A08-v130.190-window-rejection.png`, use that repo-relative path in the ledger and asked-for list, and make `check_asks_evidence.py` reject absolute Unix/Windows evidence paths with an explicit diagnostic.
- **Regression evidence:** `python tools/check_asks_evidence.py` passes on the corrected row; an absolute path is now always rejected, even when it exists locally. The window art/runtime appearance remains awaiting the user's post-update Unity screenshot.
- **Prevention rule:** *evidence cited by a repository document must travel with that repository; do not accept a machine-local absolute path as evidence.*


## BUG-265 -- walk population used chronology and fixed NPCs instead of actual infiltration

- **Found:** during the A08/P3 v130.193 implementation review.
- **Symptom:** the walk passed the closed day number as its corruption value, so floors/traces and any future cast logic could mistake a late clean day for deep infiltration. Figures were static even when marked as machines.
- **Root cause:** `DeskBootstrap` supplied `closedDay` to `Sweep.ForClosedDay`, `SweepScript.SummaryLine` and `SweepView.Open`; `WalkState.BuildAnchors` only placed fixed people and had no roaming clock.
- **Fix (v130.193):** pass `Session.CorruptionLevel` through sweep traces/floors and into the runtime `WalkState`. The visible cast scales with actual corruption, actual synthetic roster members get bounded patrol paths whose range and pace rise with corruption, and a patrol pauses within interaction reach. The existing whole-building two-figure maximum and contextual poses remain.
- **Regression evidence:** `WalkTests.TheRoamingCastScalesWithActualInfiltration` checks corruption 0-3, the 0/1/2 visible cast scale, AI-only roaming, bounded movement, increasing range/pace, interaction pause, source wiring and global cap. CoreTests: `ALL TESTS PASSED`; CompileCheck: 0 warnings / 0 errors; Art Pipeline, art publish verification, twin renderer, menu-copy and ask-evidence checks passed locally. Original Unity Play review is pending and is not claimed.
- **Prevention rule:** *walk depth and NPC behavior read the corruption count, never the day number; runtime visual claims remain pending until reviewed in the original Unity project.*


## BUG-266 -- P3 progress bar claimed a step that its checklist did not close

- **Found:** in the user's v130.193 HANDOVER, after the original-repo apply, build and full C# suite passed.
- **Symptom:** the document gate `check_phase_board` failed: `P3 ticks 8 of 10 steps but its bar says 9`. The v130.193 summary row had advanced the bar to 9/10 when steps 9 (Unity-visible walk review) and 10 (infiltration plus next-shift identity acceptance) remained unchecked.
- **Root cause:** I advanced the phase summary on source/headless evidence alone and did not reconcile the numbered phase checklist before packaging.
- **Fix (v130.194):** keep P3 at 8/10, explicitly record that corruption-scaled roaming is implemented/headless-gated but the Unity visibility review is pending, and keep next-shift identity separate and open. This is a documentation/version correction only; no gameplay code changes.
- **Regression evidence:** `python tools/check_phase_board.py` now requires the board fraction to match its checked steps; full HANDOVER re-run is required to verify all document gates on the user's machine. The user-side `check_menu_copy` in v130.193 was explicitly `UNCHECKED`; a prior separate agent-side pass does not change that status.
- **Prevention rule:** *never increment a phase bar from source completion alone; update it only when the numbered checklist has the same count, and keep runtime review steps open until the user supplies that evidence.*


## BUG-267 -- machine figures moved too quickly and repeated one static action

- **Found:** after the user's v130.194 original-project screenshots and report: the NPC seemed to have one pose/action, no visible motion, and moved too fast; requested tone: "creepy and slow."
- **Root cause:** `WalkState.TickRoaming` directly assigned a sinusoidal position each update at a relatively large angular rate, while `SweepPeople.Draw` rendered only the fixed `WalkFigurePose` with no temporal animation/action state.
- **Fix (v130.195):** machine figures ease toward a long-period patrol target with a hard 1.0-1.7 room-pixel/second cap and a 14-pixel-per-corruption-level range. Each has six slow contextual action beats (work/listen/look back/reach/withdraw/freeze), stepped breathing, and distinct renderer cues while retaining its room-specific huddle/repair/inspection base pose. TALK/WATCH interaction pause and the two-visible-figure whole-building cap remain.
- **Regression evidence:** `WalkTests.TheRoamingCastScalesWithActualInfiltration` now checks bounded range, per-step speed ceiling, at least four action states in a minute, action renderer wiring, interaction pause and cast cap. `dotnet run --project tools/CoreTests -c Release`: `ALL TESTS PASSED`; `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: 0 warnings / 0 errors. Original Unity Play review is still pending; static screenshots do not prove temporal animation or movement speed. The user's v130.194 `check_menu_copy` was **UNCHECKED** and is not claimed as passed.
- **Prevention rule:** *time-based character changes must feed the actual renderer and repaint path; movement must be expressed in bounded pixels/second, and each contextual action must be checked for temporal variety without weakening interaction or population limits.*


## BUG-268 -- bundle files came from v130.199 but history pointed at v130.195

- **Found:** in the user's v130.199 original-project HANDOVER transcript. The manifest-verified file copy then failed with two missing Unity source files.
- **Symptom:** after adopting `front-end` at `b4b45f8`, the installer warned that 20 project files differed from that older HEAD, swept untracked files under `unity/`, and reported `IdentityInvestigation.cs` plus its `.meta` missing. The bundle manifest itself did include both files.
- **Root cause:** a hand-assembled ZIP used the correct v130.199 project files and manifest but embedded a stale `/tmp/hr0d-history.bundle` whose `front-end` ref still pointed at `b4b45f8`. Because that commit did not track the new identity files, `Apply-Bundle.ps1` correctly classified the copied files as untracked and its Unity-leftover cleanup removed them. Structural ZIP/manifest validation did not compare the bundle's history tree with its payload.
- **Fix:** use the repository's official `scripts/Build-Bundle.ps1`, which creates a fresh history bundle from the current branch. Extend `tools/check_bundle_shape.py` to fetch the embedded branch into a temporary bare repository and compare every manifest path and SHA-256 with that Git tree before delivery.
- **Regression evidence:** the new gate passes the correctly-built bundle and prints the branch/commit/file count. A fixture that replaces only `history.bundle` with the stale b4b45f8 bundle is rejected even though all ZIP manifest hashes still pass: `history/project mismatch: project files do not match history tree`. `tools/check_apply_fresh_install.py` also passes. The user's original project is still awaiting reapply of the corrected bundle; the failed copy did not reach build or Unity verification.
- **Prevention rule:** *a bundle is not deliverable because its ZIP and manifest agree; its embedded Git ref must describe those exact files, and only the official clean-tree builder may create release bundles.*

## BUG-269 -- day-summary cards advanced before the player could read them comfortably

- **Found:** in the user's original-project review after the v130.201 HANDOVER, with the explicit feedback: "the day summary is too fast, it should be 1-2 seconds long."
- **Symptom:** each summary card used a 1.30-second timeline (0.30s fade-in + 0.70s hold + 0.30s fade-out), so the sequence moved on too quickly for the player.
- **Fix (v130.202):** set each card to exactly 2.00 seconds: 0.35s fade-in, 1.30s fully visible hold, 0.35s fade-out. Preserve the centered text, opaque-black backscreen, day-number card, sequence order and automatic advance without Continue.
- **Regression evidence:** `ArcTests.CheckTheSummaryArrivesInBeatsAndFinishes` asserts 2.00s per card and an 8.00s run for four cards, while retaining the fade-boundary and auto-advance checks. CoreTests pass; Release CompileCheck passes with 0 warnings and 0 errors. The user HANDOVER confirms original-project apply (1,747 files, clean HEAD `42d61b9`), build success and `ALL TESTS PASSED`; user-side `check_menu_copy` is UNCHECKED. The user explicitly confirmed the 2.00-second/card timing. No screenshot/clip or Console evidence was supplied.
- **Prevention rule:** *a timed summary card must remain fully visible long enough to read; assert the per-card duration numerically and keep view transitions driven by the shared timeline.*

## BUG-270 -- the reason key did not explain what each choice claimed

- **Found:** A23 research and source tracing. The input already accepted six categories on digits 1-6, but the Help page named only controls; the correct-call / unsupported-reason debrief listed evidence without directly identifying the selected reason and a concrete supporting tell.
- **Fix (v130.203):** add a third Help page with the six existing numbered reason choices and brief evidence-type descriptions. For a correct REJECT or CONTAIN with an unsupported reason, the debrief now says which reason was chosen and gives a concise wording of one actual tell. `EvidenceCategory`, `DecisionQuality`, trust arithmetic and scoring branches are unchanged; no new reason category is added.
- **Research that shaped the fix:** Hattie & Timperley (2007), https://doi.org/10.3102/003465430298487, and Shute (2008), https://doi.org/10.3102/0034654307313795, support task-specific, timely, concise feedback; Johnson & Mayer (2010), https://doi.org/10.1016/j.chb.2010.03.025, provides context-specific support for selectable on-screen reasons; Demedts et al. (2024), https://doi.org/10.1016/j.learninstruc.2024.101976, cautions that explanatory feedback should be tested rather than assumed superior. Accordingly this keeps keyboard selection and existing categories, shows the full key in Help instead of adding text entry, and keeps the debrief within the existing callout's measured character budget.
- **Regression evidence:** HelpPageTests checks the third page renders and shows all six entries; scoring tests require the selected reason and specific tell wording, verify the existing reject/contain quality/trust values, and enforce the callout text budget. CoreTests and Release CompileCheck pass. **Official versioned bundle published and anonymously hash-verified; original-project apply and Unity review remain unproven until the v130.203 handover is returned.**
- **Prevention rule:** *when the verdict is correct but the selected reason is not supported, show the chosen claim beside a specific, actually-present tell; measure the explanation against the live callout budget and keep score values as separate tested invariants.*


## BUG-271 -- the global pointer debounce could swallow a valid second-applicant click

- **Found:** during source tracing for the user's report that applicant 2's APPROVE/REJECT controls could not be clicked.
- **Symptom:** a valid pointer release within 120 ms of any previous pointer release returned before object hit dispatch, even when it landed on the active APPROVE or REJECT object. In addition, the same timestamp guard existed inside `HudClick`, which is called from `DispatchPointer` on some full-screen paths and could suppress the release that had just been accepted.
- **Root cause:** event de-duplication was implemented as a global elapsed-time lockout, not as identification of duplicate deliveries of one physical release. This provides a concrete failure path for rapid follow-up input. The exact prior applicant-two runtime incident is not proven without its session log/capture, so this is reported as a source-level cause that matches the symptom, not as the only possible cause.
- **Fix (v144):** `GameInputRouter` now suppresses only a near-identical canvas-point release delivered within two adjacent frames; `HudClick` no longer applies an elapsed-time lockout. Target geometry, release-on-same-target behavior, verdict rules, applicant progression and scoring stay unchanged.
- **Regression evidence:** `DeskReadTests` checks same-point adjacent-frame duplicate suppression and accepts a later real tap; `InputPathTests` checks the live router has no 120 ms global gate; `ControlAffordanceTests` verifies applicant 2's approve/reject targets remain enabled and hit through the shared router mapping. CoreTests/CompileCheck and offline renders are source evidence only.
- **Prevention rule:** *deduplicate a physical input event by event identity/frame/position, never by a global time window that can discard a later intentional action; diagnose a specific player session only from its own state/log.*


## BUG-272 -- the last verdict impression carried over and covered the next applicant's pad

- **Found:** in the user's v144 original-project handover and two Unity screenshots. The handover reports BuildVersion 144, successful build and `ALL TESTS PASSED`; user-side `check_menu_copy` is explicitly UNCHECKED. The screenshots show `REJECTED` still occupying the reject stamp on the displayed applicant; one image also shows a Unity status-bar `! 19` counter, whose Console entries were not supplied.
- **Source root cause:** `DecisionInputController.NextApplicant()` unlocked the decision and began the next session applicant but did not clear `LastCommittedDecision`. `GameHudObjects.BuildModel()` treated any non-null last verdict as a visible impression, and `ObjectPlate.DrawHud()` painted that word on top of the next applicant's live APPROVE/REJECT area. This made the next reject pad appear already spent. The screenshots support the stale-impression symptom; they do not by themselves prove that overlay was the only reason every pointer click failed.
- **Fix (v145):** clear `LastCommittedDecision` exactly at applicant transition, after the prior debrief has been shown. The mark remains available through the stamped applicant's debrief, then clears before fresh verdict pads are drawn. Verdict routing, action bounds, scoring and the CONTAIN evidence gate are unchanged.
- **Regression evidence:** `ControlAffordanceTests.NextApplicantClearsPriorImpressionAndRearmsVerdicts` commits a verdict through `DecisionInputController`, advances a real `DeskSession`, verifies the old decision is cleared, and hit-tests both fresh verdict centers. The painter test also checks the mark remains visible during debrief. CoreTests passed during implementation; final full v145 gates/bundle and original-project Unity/device verification remain pending.
- **Prevention rule:** *a visual verdict mark belongs to the applicant that was decided; clear it at the exact transition that unlocks the next person's controls, and test both visible feedback and post-transition hit routing.*

## BUG-274 -- stamp deactivation erased the verdict completion callback

- **Reported symptom:** after the v146 update, APPROVE/REJECT can leave the player stuck on applicant 1. The original-project Unity runtime state/log for the exact report has not yet been supplied, so this entry records the source fault and regression, not a verified runtime reproduction.
- **Root cause found in source:** `StampAnimator.Finish()` called `stampTransform.gameObject.SetActive(false)` before copying `_onComplete` into a local variable. Unity invokes `OnDisable()` synchronously when that deactivation changes active-in-hierarchy; this component's `OnDisable()` sets `_onComplete = null`. The callback that raises `DecisionInputController.Committed` and opens `DeskBootstrap`'s debrief could therefore be lost.
- **Fix (v147):** capture `_onComplete` and clear the field before deactivation; deactivate; then invoke the captured callback. `Cancel()` still clears the delegate before deactivation and does not commit.
- **Regression:** the Unity stubs now model active-to-inactive `SetActive` by synchronously invoking enabled components' `OnDisable`. A lifecycle probe confirms the callback occurred; both APPROVE and REJECT are routed through `DecisionInputController`, and the test verifies one committed/debrief callback only, with no second callback on a later update.
- **Evidence boundary:** headless regression is source evidence only. Original-project Unity Play verification is required to confirm the user's reported full flow. Keep `check_menu_copy` UNCHECKED unless the user's HANDOVER reports otherwise.
- **Prevention rule:** *when deactivation can invoke cleanup that clears a completion delegate, capture the delegate before changing active state; test the engine lifecycle edge, not just the isolated animation callback.*

## BUG-273 -- the HUD changed applicant while the verdict debrief still owned the desk

- **Found:** full v145-to-v146 trace against the player's supplied v145 apply transcript and two Unity images. The images show a stamp impression and subject 2/15 but do not show whether debrief is active, the next transition, a fresh-pad tap, or Console details; they are evidence of the displayed-mark state only, not proof of a new-pad click failure.
- **Root cause:** `ShiftController.Submit()` advances its internal `CurrentIndex` immediately when the decision commits. `DecisionInputController` intentionally keeps the desk decision locked while the just-decided applicant's debrief is shown, but `GameHudObjects.BuildModel()` sourced the subject counter/name/role from the now-advanced queue. Thus the visible header could identify the next queue subject while the portrait, debrief and locked verdict impression still belonged to the previous subject. That is a real identity/status mismatch and a plausible contributor to the report that the interaction looked stuck; it does not establish the only runtime cause.
- **Fix (v146 source):** snapshot the committed applicant and pre-submit index before `DeskSession.Stamp()` advances the queue. While locked, HUD identity/counter and stamp impression ownership use that snapshot; `NextApplicant()` clears it alongside the verdict impression, then the view follows the live queue. Runtime dump adds locked/last decision, committed/displayed/queue index, visible applicant, debrief and stamped fields. Verdict rules, scoring, geometry and CONTAIN evidence requirements remain unchanged.
- **Research that shaped the fix:** Apple HIG Feedback recommends clear, contextual status; Gestures warns that unclear unavailable states can seem frozen; Buttons calls for visible press state. Nielsen Norman Group's visibility-of-system-status heuristic emphasizes timely acknowledgement and clear current state. These informed preserving the existing local verdict receipt/press feedback and keeping the subject identity tied to the still-visible receipt, rather than adding a modal, delay, or another global debounce. References and device-scale limitation are in `docs/v146-verdict-transition-research.md`.
- **Regression evidence:** `ControlAffordanceTests` checks queue advancement at commit while displayed identity/index stay on the committed applicant, then switch to the current queue applicant on `NextApplicant()`. `PagePadTests` checks the runtime dump fields. First v146 test runs found an incorrect test expectation and a diagnostic-label assertion mismatch; both were corrected. Current CoreTests: `ALL TESTS PASSED`; CompileCheck: 0 warnings, 0 errors. Full release gates, official bundle, original-project Unity Play/device and touch checks are not yet complete.
- **Prevention rule:** *when an irreversible action advances the logical queue before a debrief releases the visible screen, expose distinct queue and display identities and keep subject labels, locks, and receipts attached to the displayed decision until the explicit transition.*

## BUG-275 -- the shift's daylight clock ran backward and opened on NIGHT

- **Found:** continuation trace of the user's v149 report: applicant 1/15 looked like night; by applicant 5/15 the room was already at a late-day/night stage. **Severity:** P1 (the room's main progression cue contradicted the applicant queue).
- **Root cause:** `Daylight.Progress(remainingSeconds, totalSeconds)` computes `1 - remaining/total`, but `DeskLightDriver.ProgressOf` passed elapsed seconds as the first argument. At shift start elapsed is 0, yielding progress 1.0 (NIGHT); near applicant 5 elapsed is about 720/2700 seconds, yielding progress around 0.733 (NIGHT). A unit test that checked only `RoomStage.SpriteIndex(0)` never exercised the live driver's conversion.
- **Fix:** pass `total - elapsed` into `Daylight.Progress`, then ease display progress with `p*p` so applicant 5/15 remains before 10:00 on the existing shared 08:40-to-midnight clock. `DeskSession` now owns a visual-only applicant countdown, uses the existing running/reading/paused rates, resets at applicant start, and `DeskBootstrap` feeds the live remaining time to `DeskLightDriver`. Expiry affects no verdict, applicant advancement, score, or penalty. A gameplay-only M0 sunrise pane and a pixel gate supplement the code correction; the approved menu window and corruption-stage assets are unchanged.
- **Regression:** `DaylightTests` drives a real 15-applicant `ShiftController`, checks applicant 1 and 5 remain morning and later progression, verifies running/reading/paused clock rates, and source-checks the bootstrap handoff. CoreTests `ALL TESTS PASSED`; CompileCheck 0 warnings/errors; Test-ArtPipeline `ART PIPELINE OK`; pane luma order 52.8 > 18.6 > 10.6 and 4,221 warm sunrise pixels.
- **Runtime baseline:** the user supplied an original-project Unity 6 Play-mode screenshot from official v149 showing applicant 5/15 and a night-like room; Console showed 0 warnings and 0 errors. This establishes the v149 baseline defect, not v150 runtime behavior. The wall clock is not legible enough to prove its time. v150 original-project import/Play remains pending.
- **Prevention rule:** *when a helper names an input `remaining`, never pass an `elapsed` accumulator directly; test the actual production conversion at start, mid-queue, and end, not just the pure stage thresholds.*


## BUG-277 -- walk controls named the button but not its result or availability

- **Found:** the user's post-v159 walk screenshot and report that the right-side buttons were unclear.
- **Symptom:** CHECK / BOARD and CLOCK / OUT were named but their effects were unstated; INTERACT was generic and faint when unavailable; the status band said `NO TARGET` / `MOVE WITH LEFT STICK` without telling the player to approach a reachable action anchor.
- **Root cause:** labels described control identity, not the result or the existing in-reach condition. Disabled INTERACT used a low-value ink on the small plate, reducing discoverability. This is a clarity finding from the supplied screenshot, not evidence the routes failed.
- **Fix (v160):** add the persistent effect key `CLOCK OUT: END WALK CHECK BOARD: READ STATUS`; replace generic idle status with `NO ACTION IN REACH` / `MOVE CLOSER TO A TARGET`; when an existing anchor is in range, name its unchanged verb and show `TAP INTERACT TO <VERB>`. Render disabled INTERACT with readable secondary text ink. No action route, reach, movement speed, timing, scoring, geometry or ownership changes.
- **Research:** Apple HIG button guidance supports clear action labels and useful consequence detail; Android guidance emphasizes discernible controls and contrast but does not permit a dp claim from a scaled canvas. Details and citations: `docs/v160-walk-control-clarity-research.md`.
- **Regression evidence:** `WalkTests.WalkTouchLabelsExplainTheirEffects` checks idle/ready wording, current walk verbs within 36 columns, and the full effect key fitting the status band; `PageTransformTests` retains the complete touch-control names. The updated offline composition is `proof/v160-walk-control-clarity-offline.png` and is not Unity evidence. Agent-side CoreTests, both stub compiles, Test-ArtPipeline, Test-Scripts, menu-copy source gate, workspace validation, and source checks passed; details and delivery status are in `docs/mobile-controls-v160-report.md`. No official ZIP or Drive upload exists yet. Original-project Unity Play and first-time-player comprehension remain open; user-side `check_menu_copy` remains UNCHECKED.
- **Prevention rule:** *a visible control should state what it does; a context action should say when it is available and what tapping it will do; disabled labels must remain readable without implying availability.*


## BUG-276 -- bare-room taps were rejected before applicant hotspot dispatch

- **Found:** 2026-11-25, after the user reported that tapping the jaw/neck or the claimed body part produced no inspection. The user later confirmed the patched body hotspot responds in Unity Play.
- **Symptom:** presses on applicant art produced no callout, even though the hotspot geometry, ledger and presenter existed.
- **Root cause:** the down/release gate compared `HudId`s obtained from `GameHudObjects.IdAt`. Applicant hotspots live in the world layer, not that HUD ID table, so both values were null on a body press. `PointerRules.IsTap(false, held)` rejected the release and `DispatchPointer` never reached `FindAt`.
- **Fix (v156):** preserve the existing same-HUD-object rule; add a separate short world tap rule requiring the release to stay outside HUD and within the established press-slop. Accepted room taps then use the existing router/hotspot/presenter path. No geometry, clue mapping, evidence, score, verdict, timer, or generation rule changes.
- **Research:** the production call-path trace supplied the diagnosis. Unity's Input System reference documents the separate per-frame press/release states used by this router: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.1/manual/Migration.html. This fix retains the current event contract and only distinguishes HUD targets from world-space targets.
- **Regression and player evidence:** `InputPathTests.WorldTapsReachApplicantHotspots` checks bare-room acceptance and rejects a HUD-ending gesture, a large drag and a hold. The user's full CoreTests run ends `ALL TESTS PASSED`; the new regression passes. The supplied Unity screenshot shows the cyan body hotspot outline and `LANYARD AND ..` callout, with 0 warnings/errors. It demonstrates a body hotspot route, not the Step 5 `skin_band` claim pairing, Android touch/scale or first-time-player comprehension.
- **Prevention rule:** *Do not use a HUD-only object ID as the universal press target. A world tap has no HudId; classify it separately, preserve drag/hold/HUD ownership guards, and test the exact routing gate used before hit resolution.*


## BUG-278 -- redundant labels crowded the walk control faces

- **Found:** source review for the screenshot-control explanation and requested HUD simplification.
- **Symptom:** joystick displayed `MOVE`; two non-action buttons displayed `CLOCK OUT` and `CHECK BOARD` even though the bottom status strip already names their effects.
- **Change (v161 candidate):** remove those three face labels, keep the existing effect key and the attached `INTERACT` nameplate. The existing paint positions, hit geometry, owner/router paths, movement/action behavior, reach, timing and scoring are unchanged.
- **Regression added:** `WalkTouchLabelsExplainTheirEffects` now asserts the removed labels stay absent, `INTERACT` remains, effect descriptions remain, and the corresponding existing layout-radius references remain present. Preview source is synchronized.
- **Evidence boundary:** offline preview layout/raster check and `git diff --check` pass; CoreTests `ALL TESTS PASSED`; Unity-stub Editor/Player builds report 0 warnings/errors. No Unity/device evidence, official source bundle, or original-project apply is claimed; the research memo only was separately uploaded to Drive.
- **Prevention rule:** *remove redundant words from controls only while a visible, persistent explanation still covers their effect; preserve a clear explicit name for the primary contextual action and test that geometry/routing stay intact.*

## BUG-279 -- page-turn motion was a horizontal reveal and two walk controls had no visible names

- **Found:** the user's post-v161 Unity screenshots show the role-skill sheet and walk HUD; the user specifically asked for a flip animation and noted the right-side button texts were missing.
- **Root cause:** `ClipboardPage.Draw` reduced the sheet to a linearly revealed width from the binding, rather than projecting a leaf rotating around the binding. `SweepView.PaintControlStrip` called `PaintRoundControl` with empty labels for CLOCK OUT and CHECK BOARD; their effects were only repeated in the status strip.
- **Fix (v162 source):** render target face below the turning leaf and project the visible leaf width with `abs(cos(pi * progress))`, reaching edge-on at midpoint, with a narrow fold shadow/highlight. Add concise plaques under the existing right-side icons: CLOCK OUT and CHECK BOARD. The 0.42-second unscaled clock, page lockout, routes, hit geometry, status effect key and INTERACT nameplate are preserved.
- **Research:** Unity Book Page Curl documents native UI page turning and explicit transition timing; a geometric page-flip analysis explains the two half-turn stages, cosine-projected width, and fold shadow. Android's accessibility guidance recommends concise, useful names for interactive controls; these visible labels address visual discoverability only and do not assert TalkBack semantics.
- **Regression/evidence:** `ClipboardTests` checks outgoing, edge-on, incoming and settled images; `WalkTests.RightSideWalkControlsPrintTheirNames` renders the live nameplate painter and counts atlas-ink pixels. Offline files are `proof/v162-clipboard-flip/` and `proof/v162-walk-labels/`. Agent-side source gates and renders are not original-project runtime evidence. The user's screenshots show only the previous static state, not motion/device behavior. Keep `check_menu_copy` UNCHECKED absent explicit user HANDOVER pass.
- **Prevention rule:** *for a page turn, test the hinge, edge-on midpoint and both settled faces rather than checking only that frames differ; for action controls, print a concise name beside the icon while preserving the existing target and route.*

## BUG-280 -- the automatic runtime dump compared desk controls while the front door owned input

- **Found:** the user's original-project v165 HANDOVER passed and the returned Editor dump showed `ShowingMenu=True`, then printed 14 desk HUD objects against zero desk-rule objects and labeled the difference a live-layer disagreement. The same capture warned that its four-second delay fired while the front door was up.
- **Root cause:** `RuntimeStateDump.Tick` spent its one automatic capture four seconds after Play without regard to the current input owner. `RuntimeStateDump.Dump` unconditionally compared the cached desk HUD object list with `HudRules.Objects`. The source call path shows `GameInputRouter.Update` returns through dedicated front-door, intro, and after-hours-walk routes before desk pointer dispatch; in those modes desk controls/hotspots are not the active input layer. The comparison was semantically invalid there, not evidence of a live mismatch.
- **Fix (v166):** count the existing unscaled four-second delay only while desk mode owns input; print the owner; label HUD entries as cached and skip desk-rule comparisons/hotspot clickability conclusions while menu/intro/walk owns input. Manual dumps remain available in any mode. Runtime output routing, gameplay, layout, hit targets and verdict rules are unchanged.
- **Regression:** `PagePadTests.RuntimeDumpWaitsForTheDeskInputOwner` exercises the four owner classifications and source-orders the modal-mode guard before the timer, and verifies the dump identifies cached controls and suspended hotspot hit-testing. CoreTests and CompileCheck results are recorded in the v166 report. This is headless/source proof, not Unity Play evidence.
- **Prevention rule:** *diagnostic comparisons must be conditioned on the same active mode/input owner as the live route; a cached object list in a modal screen is not evidence of active controls.*


## BUG-281 -- generic action controls acknowledged a tap only on release

- **Found:** v167 A16 source audit; Severity: P2 (weak action acknowledgement on touch).
- **Symptom:** page/openable controls and APPROVE/REJECT had timed press travel, but CONTAIN, incident answer rows and CONTINUE remained in their hover pose during a short pointer-down. A touch user could not see that those taps had registered until the action completed.
- **Root cause:** `ObjectPlate.DrawObjects` passed `HeldSeconds / 0.12` only to a short allow-list of controls. The general plate painter had no pointer-down visual input for the rest.
- **Fix:** pass the same clamped 120 ms progress to every enabled HUD object; shift its word/object immediately and inset the plate rim at midpoint. No hit rectangle, route, label, game rule, timer, score or owner changes.
- **Regression:** `ControlAffordanceTests.EveryActionPlateAcknowledgesPointerDownWithoutMovingItsTarget` compares idle and first-down rasters, checks paint stays inside each authored target, and verifies live HudRules -> DrawObjects routing for CONTAIN, Answer1 and CONTINUE. RenderDump proofs are in `proof/v167-control-press/`.
- **Prevention:** all enabled action objects receive the common transient press state; object-specific painters may refine appearance but cannot opt out without a documented reason/test.


## BUG-282 -- tapping the CRT opened a cover letter behind other screens

- **Found:** 2026-11-25, player Unity screenshot/report. Tapping the monitor opened the COVER LETTER, and the same route could still fire while another tab was open.
- **Root cause:** the glass pointer branch treated `MonitorLit && LetterReadable` as an implicit Letter-open action. `LetterReadable` did not include inbox/alert/clipboard/staff ownership, so the input router could stack a page over the current screen.
- **Fix in v168:** monitor glass now only toggles power when the desk owns input; with inbox open, the glass returns to the applicant card; with any other modal/popup it swallows the miss. The LETTER object is the sole path to cover-letter mode. Page/miss routing now treats inbox, alerts, clipboard, help and staff consistently.
- **Regression:** `HudRules.ResolveMonitorTap` is tested for no-glass, normal-glass, inbox return and modal swallow. In addition, the router uses this exact helper.
- **Prevention:** screen ownership is resolved before the room/monitor fallback; a monitor action must never open a second page.


## BUG-283 -- the live security rating omits human-ruin loss from the Alerts panel

- **Found:** 2026-11-25 by source inspection during the bounded mobile-polish tracker reconciliation. **Severity:** P1 (the same security value can be presented differently on two live surfaces).
- **Symptom:** after `HumanRuin` is positive, the HUD's `SecurityNow` can be lower than the headline, bar and component breakdown in the Alerts panel.
- **Repro:** in a controlled run that has a positive `Session.HumanRuin`, compare the live HUD security value with `DeskBootstrap.SecurityPanelModel().Rating` / the Alerts panel headline and breakdown. Repeat at zero ruin as a control. This is a source-level repro plan; no Unity runtime reproduction is claimed yet.
- **Root cause:** `DeskBootstrap.SecurityNow` computes `SecurityRules.Compute(trust, corruption, hires)` and subtracts `Session.HumanRuin`. `DeskBootstrap.SecurityPanelModel()` instead calls `SecurityPanel.Build(trust, corruption, hires, alerts)`, which computes the base rating without the ruin deduction. The panel breakdown therefore also accounts only for the base inputs.
- **Fix (source candidate v171):** added `SecurityRules.AfterHumanRuin` as the shared clamped finalization rule. `DeskBootstrap.SecurityNow` and `SecurityPanel.Build` now use it; the panel receives `Session.HumanRuin` and prints a separate `HUMAN RUIN -N` contribution. The three rounded base components plus that signed loss add to the final headline; bar, band and headline derive from the same final value. No loss amounts, thresholds, trust/corruption/hire rules, alert semantics or save data changed. This is a source edit only, not a verified build or runtime fix yet.
- **Regression test (source gate passed):** `SecurityTests.CheckHumanRuinIsSharedAndExplained` covers zero, positive, negative-input control and zero-floor clamping, then reconciles all component rows/headline/bar over 880 trust/corruption/hire/loss combinations. CoreTests reports `ALL TESTS PASSED`; both Editor/Player Unity-stub compile projects build with 0 warnings/errors; Art Pipeline, PowerShell parsing, publish/twin and source/document gates pass. Required next: complete clean-commit fresh-clone and official bundle/HANDOVER gates, then check saved/resumed positive-ruin state and inspect the actual Unity Alerts panel. No Unity runtime reproduction/fix is claimed yet.
- **Prevention rule:** every display of a derived score must consume the same final value, and its visible components must add to that value; test conditional penalties through every presentation surface.

## BUG-285 -- replacement WAV measurements invalidated the static mix baseline

- **Found:** 2026-11-25 during the explicitly directed Drive SFX integration. The old `AudioTests` literals described the generated WAVs, not the nine supplied replacements; those stale values would keep testing a mix the game no longer loads.
- **Measured input:** the replaced room is -17.2 dBFS RMS (old test baseline -32.1), CRT -12.3 (old -34.5), and individual cue measurements are recorded in `art/kit/audio/audio_manifest.json` and `docs/audio-app-icon-followup-2026-11-25.md`. All source WAV bytes are SHA-256-identical across Drive, staging, kit, and Unity mirror.
- **Fix candidate:** preserve the supplied files byte-for-byte. Add per-cue runtime trims and lower room/CRT runtime levels in `AudioRules`; apply per-cue gain in `GameAudio.Play`; rewrite `AudioTests` around the measured replacement RMS plus those runtime gains, asserting prior effective mix targets and exact mute behavior. No audio sample is normalized, trimmed, resampled, or otherwise processed.
- **Executed checks:** replacement pipeline completed; `tools/check_audio_dropbox.py` passes all nine source files; Unity asset publish verification and `git diff --check` pass. On the isolated v182 candidate, CoreTests reports `ALL TESTS PASSED`; Editor/Player CompileChecks build with 0 warnings/errors; Art Pipeline and Test-Scripts pass. No Unity listening/runtime check is claimed.
- **Prevention rule:** *after replacing an audio asset, mix assertions must describe the asset actually shipped and the runtime gain applied to it; never allow stale raw-file measurements to masquerade as a verified effective mix.*

## BUG-284 -- the live CRT glass covered the lower bezel

- **Reported:** the monitor in the supplied desk screenshot looked as if it "doesnt have a bottom part." The screenshot shows the live display nearly reaching the monitor's lower edge; no Unity runtime capture/log was supplied.
- **Root cause established in source:** the desk layout authors the glass at local `(20,9,175,116)` in bottom-left/y-up monitor-art pixels. `MonitorScreenView` creates a center-pivot sprite but left the child renderer at local `(0,0)`. On the 200x143 monitor art this centers the sprite at top-left `(12,13)`, instead of the authored `(20,18)`, placing it 8 px too far left and 5 px too low. That covers the lower bezel/control strip and matches the reported appearance.
- **Source fix candidate:** position the live glass renderer from the authored rect and monitor art size in both normal initialization and saved-scene reconstruction. At 16 PPU the offset is `(0.46875,-0.28125)` local units. Glass dimensions, pixel content, sorting order, input targets and monitor art are unchanged.
- **Regression/preview:** added `GlassRendererAlignsToAuthoredRect` in `MonitorScreenTests`; the offline structural composition is `art/monitor_glass_corrected_preview.png`. CoreTests could not run (`dotnet: command not found`); the render confirms layout geometry only, not Unity/runtime behavior.
- **Evidence boundary:** source cause is established and source patch written, but no official ZIP/hash/Drive copy, original-project apply, build, or Unity Play verification exists. Keep `check_menu_copy` UNCHECKED.
- **Prevention rule:** *when a generated child sprite uses a center pivot but its design rect is authored from an art edge, derive and apply the center offset; test the visible bounds against the authored rect rather than only testing the rect data.*
