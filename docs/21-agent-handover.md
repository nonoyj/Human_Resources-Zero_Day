# 21 -- AGENT HANDOVER: HR//0D (historical baseline; current continuation linked below)

**Current continuation note (updated after user HANDOVER):** v181 implements A48's approved applicant interview and the user-supplied PowerShell output confirms application to the original project: 2,016 manifest-matched files, clean HEAD `c026bbd`, BuildVersion 181, successful build, and CoreTests `ALL TESTS PASSED`. Document gates passed except user-side `check_menu_copy`, explicitly **UNCHECKED**. The dedicated desk INTERVIEW action uses only clipboard-front-visible `Employer` and `YearsExperience`; the reply is labeled APPLICANT STATEMENT. Hidden truth/archetype/tells/distractors, unverified `EmployerFounded`, letter classifications, after-hours speech, and A39 remain excluded. No Unity Play screenshots/device evidence were supplied; exact next checks and requested filenames are in `docs/v181-handover-review.md`. The handover reports a verified pre-apply snapshot at `C:\Users\User\HR-ZeroDay.preapply-20261209-221201-111` (483 local files plus `.git`).

**Read this file, then `docs/95-THE-ASKED-FOR-LIST.md`.** This document contains substantial historical handover
material and must not be treated as a live build/install report merely because an old section says "current".
The A-list is the authoritative user-request ledger; the latest user HANDOVER is the authority for what is on the
player's machine. On 2026-11-30 he found four requests missing from a handover (BUG-177); preserve each request
and evidence path rather than summarizing it away.

**It is written so a new agent, or a new model on the same repo, can pick the work up without repeating six
rounds of mistakes.** It is deliberately blunt about what is broken, because the failures
in this project have all been *confident wrong answers*, never silence.

- Repo: `https://github.com/nonoyj/Human_Resources-Zero_Day` (player: nonoyj)
- Engine: Unity 6 (6000.3.29f1), C# 9, URP 2D, new Input System only
- Player is on Windows, PowerShell 5.1, plays in a **881x382** editor Game view (letterboxed canvas)
- The player is the sole reviewer. His words are the acceptance criteria.

---

## Current continuation -- v171 BUG-283 parity source candidate (not installed build)

The user selected **Security-rating parity (recommended)**. Workspace repository is `main` at observed base commit `cae2486`; local source/docs now have uncommitted v171 candidate edits. `RuntimeStateDump.BuildVersion` is set to 171, but there is no committed v171 build or ZIP. `SecurityRules.AfterHumanRuin` is shared by HUD and Alerts-model routes, and Alerts adds a signed HumanRuin component row. Regression source covers 880 combinations. **Not executed:** `dotnet` and `pwsh` are unavailable; no C# suite/compile, official bundle build, original-project apply, or Unity Play review. Do not infer the player's installed build or claim the defect fixed in-game. The previous docs remain staged; Git author identity is invalid and was not changed. Report/research: `docs/v171-security-rating-parity.md`; extend the active map `docs/mobile-polish-batch-map-research.md` and A16 row in `docs/95`, do not fork another backlog. The sparse recording and unmeasured device latency caveats remain. User-side `check_menu_copy` stays UNCHECKED.

The prior bounded issue map remains in `docs/mobile-polish-batch-map-research.md`; it records MP-01..MP-09, source/research, acceptance proposals and evidence limits. Android launch is user-reported; orientation remains unverified. Credits must preserve exact wording/names in `orders/04`. This is a source patch awaiting tooling and gates, not applied/runtime verification.

## Historical continuation state -- v160 walk-control clarity (do not treat as current)

The player applied v159 to the original Windows project and reported all listed handover tests passed; `check_menu_copy` remains explicitly UNCHECKED. Their supplied walk screenshot shows right-side CHECK BOARD / CLOCK OUT / INTERACT controls, but the user says their purpose is unclear. v160 source now adds a status-strip effect key mapping CLOCK OUT to END WALK and CHECK BOARD to READ STATUS, clearer contextual status when there is or is not an in-reach action, and a readable disabled INTERACT label. No action method, movement speed, reach, timing, rule, scoring, target geometry, or page ownership changes. See `docs/v160-walk-control-clarity-research.md`. The user must apply v160 to the original project and inspect in desktop Unity Play; no Unity/device or first-time-player acceptance is established here.

## 1. WHAT THE GAME IS, IN ONE PARAGRAPH

A first-person desk job. You are a compliance officer at **NORTHSTAR LOGISTICS**. Applicants sit in front of you.
You read their cover letter, inspect nine parts of their body on the desk, flag what is wrong, and stamp
**APPROVE** or **REJECT** -- some of them are synthetics. At night, security incidents ask you to pick one of
three answers. The run is five days; trust and a security rating decay. It is a game about *looking carefully at
a person before deciding*, and every UI decision in it is subordinate to that.

Everything is drawn in a 480x270 canvas at 16 px/unit and integer-scaled into the window. There is no scene
file: the desk is **built from code** (`DeskRuntimeScene.BuildGameplay`), which is why nulls and binding bugs
are so common here.

---

## 2. THE TEN RULES THIS PROJECT RUNS ON (each paid for by a bug)

1. **A screen that draws proves the renderer works and nothing else.** (BUG-152: the room drew and nothing
   responded.)
2. **A diagnostic is code. It gets gated like code, and a confident wrong answer is worse than none.**
   (BUG-172, BUG-176.)
3. **A gate must not supply the conversion the code expects.** Ask an independent witness -- the camera, the
   file, the player. (BUG-050, BUG-161, BUG-166.)
4. **If a test's premise is unverified, the test is worthless.** Make the test call the game's own reader.
   (BUG-171: `ArcTests` read `PersonAt(CurrentIndex)` while the game read `PersonAt(Day)`.)
5. **When a fix makes an old invariant false, rewrite the invariant -- do not delete the test.** (BUG-168,
   BUG-173.)
6. **A fix that makes one thing work must not make another thing blank.** (BUG-170: fixing "monitor off"
   produced "monitor white".)
7. **Nothing may be blamed on a step the player did not run.** (Six rounds of "the buttons are dead".)
8. **Ordering is a bug class in this codebase.** Three separate defects were a `return` placed above the code
   that mattered (BUG-096, BUG-100, **BUG-175**).
9. **Never add a feature that adds a failure mode.** The player has asked for this explicitly.
10. **Report in his terms:** proven / assumed / what to send back. No invented logs, no "should work".

---

## 3. WHAT IS *FINISHED* (and how it is proven)

| Area | State | Proof |
|---|---|---|
| Desk room, light rig, lamp, monitor, clock, props | **DONE (seen by player)** | his screenshots; `ArtPipeline` light gates |
| Front door / menu, its four lights, its lamp target | **DONE (seen)** | BUG-168 closed by a pixel gate + his confirmation |
| CRT glass card on the monitor | **DONE (seen)** | `image-9.png`: name, role, ID, trust bar all print |
| The applicant changes on every stamp | **DONE (gated)** | BUG-171; `TheChairMovesOnEveryStamp`, 25 seeds |
| Nine body hotspots + callout | **DONE (gated + seen)** | every part inside the canvas, all 9 reachable |
| APPROVE / REJECT receipt text | **DONE (seen)** | his screenshot |
| Letter page: layout, flags, pagination | **DONE (gated)** | `PageTests`, `LetterViewTests`, 24 letters x 72 pages |
| Help page | **DONE (gated)** | `HelpPageTests`, both sheets paint ink |
| The night card, six incidents, three answers each | **DONE (gated)** | `IncidentTests`, 42 lines paintable |
| After-hours sweep | **DONE (gated)** | `SweepTests`, `SweepScriptTests` |
| Save / resume | **DONE (gated)** | `SaveResumeTests`, 6 tests |
| The corner plates open the pages | **DONE (seen)** | his dump: `asked for letter x2 help x2`, and his screenshots of both pages open |
| **The pads INSIDE a page** | **DONE (seen by player, 2026-11-30)** | BUG-175; his words: *"The buttons in the letter and help tabs now works properly"* |
| Hire limit per day (his rule change) | **BUILT, UNSEEN** | BUG-174; see section 5 -- the limit cannot fire |
| Zero warnings on both compile passes | **DONE** | `0 Warning(s), 0 Error(s)` x2 |

**Test count: 338 PASS, ALL TESTS PASSED.** Both compile passes clean. ArtPipeline OK PARTIAL (the Pillow and
numpy checks skip on his machine and on mine -- that is expected and is NOT a pass).

---

## 4. WHAT IS *BROKEN* OR UNFINISHED -- the honest list

| # | Item | Severity | Where to start |
|---|---|---|---|
| 1 | **Four features he asked for in earlier rounds were never recorded and are not built:** the day's emails (A07), the walk with floors and a database room (A08), the fork between interviews (A09), and attacks as hinted puzzles rather than three-way guesses (A10). Content for A07 exists (15 email templates, validated); nothing reads it. | **THE WORK** | `docs/95-THE-ASKED-FOR-LIST.md`, rows A07-A10, with the build order at the bottom of that file |
| 2 | **The per-day hire limit cannot fire.** No day contains 3 synthetics (plans 1,1,2,2,2). `DefeatedPerfectEmployee` is unreachable by hiring. | high | `docs/92-THE-LEDGER.md` section 9; options A-D, D recommended. It is a content decision. |
| 3 | **Printing legibility** -- long-standing: no `^` / `<-` in names, no `TIOO` for `T100`. He has not re-reported it since v130.46 and `image-12.png` shows `T00`/`T100` printing correctly, so this is **probably** closed but is NOT confirmed. | medium | check `MonitorScreen` truncation with a >21-char name, and the `~` marker |
| 4 | The clipboard / ID inspection he described | feature | not scheduled; competes with the letter for screen space |
| 5 | `GameBoot.EnsureCamera` tags only a camera it creates (noted, not fixed) | low | it has not bitten because the built camera is always created |
| 6 | Pillow / numpy gates skip on his machine | accepted | he will not install them; the gates say SKIP and that is the design |
| 7 | The Hub project list is not written on his account | cosmetic | not a game bug; documented in the run log |

---

## 5. EVERYTHING THE PLAYER HAS ASKED FOR AND IS STILL OPEN

In his words, with the state of each:

1. *"I need to push and merge to main on our repo."* -- **done**: `RUN-v130.47.ps1` pushed `front-end` then
   fast-forwarded `main`. Both at `d3713f9`. The v130.48 script does the same again.
2. *"Include everything lacking, to do, everything unfixed, everything that has been fixed."* -- this file and
   `docs/92-THE-LEDGER.md`.
3. *"Do it so that the other AI could fully understand the situation."* -- this file.
4. *"I agree with all your pacing ideas. Can we integrate them all into something creative?"* --
   `docs/94-pacing-plan.md`: **the system is "the clock starts when you look"**, and the twelve ideas are its
   consequences. Not built; it is the design pass.
5. *"What more can we do?"* -- three new proposals in section "What more we can do" of that file: the applicant
   watching you back, the three questions, and the signed shift report.
6. *"the Letter and the help button DOES open the tabs, but the problem is the buttons IN them"* -- **BUG-175,
   fixed v130.48, and he confirmed it on 2026-11-30.**
7. *"I have noticed some missing features that I asked for you to do but seems to be unrecorded"* -- BUG-177.
   Answered by `docs/95-THE-ASKED-FOR-LIST.md`: 31 rows, his words, a state and an evidence path each, gated by
   `tools/check_asks.py` so a deleted row fails the build. **That file is now the acceptance list; this one is
   the map of the code.**

---

## 6. THE ARCHITECTURE, IN THE ORDER IT BITES

```
Core/         pure C#, no UnityEngine. ALL rules live here and are testable headlessly.
  Rules/      HudRules (geometry + states + Hit), PointerRules, MenuRules, HudModel, ...
  Data/       ShiftController (the day loop), RunGenerator, DeskSession, Paperwork, SaveData
Game/         Unity only. Draws and routes input. Holds NO rules.
  Interaction/GameInputRouter  <-- THE FILE THAT HAS CAUSED THREE BUGS. Ordering lives here.
               DeskBootstrap     <-- the god object; every binding bug starts here
               GameHudObjects    <-- paints AND hit-tests the clickable layer
               RuntimeStateDump  <-- the player's diagnostic; MUST print its own BuildVersion
  Desk/       painters: ObjectPlate, LetterView, HelpPage, MonitorScreenView, IncidentCard
tools/CoreTests/        the headless suite (338 PASS). Runs with `dotnet run --project tools/CoreTests`
tools/UnityStubs/       engine stubs + the two compile passes (editor and PLAYER)
scripts/                PowerShell: Build-Bundle, Test-ArtPipeline, Test-Scripts, Apply-Bundle, ...
```

### The canvas conventions (two of them, both correct -- do not "fix" one)
- **Collision / layout anchors / `PixelsToUnits`: y UP from the bottom.**
- **Every authored rect the rules consult (HudObjects, menu rows, page art): y DOWN from the top.**
- The single meeting point is `GameInputRouter.ScreenToCanvasTopDown`. Anything reaching `Contains` / `RowAt` /
  `InGlass` wants that one.

### How a press actually travels (learn this before touching input)
```
Update()
  -> ShowingMenu / ShowingIntro branches (they read the pointer themselves, then return)
  -> IncidentOpen / ShowEnding branch
  -> ShowingSweep branch
  -> **THE POINTER BLOCK**  (down arms, up commits; must stay ABOVE the key guards -- BUG-175)
  -> if (kb != null) { HelpVisible guard | LetterOpen guard | desk keys }   <- these `return;`
  -> DispatchPointer: HUD objects first, then page swallow, then monitor, then lamp, then hotspots
```

---

## 7. HOW TO WORK ON IT (the loop that has actually shipped)

```bash
# gates (all of them; a green console is not a pass on its own)
dotnet run --project tools/CoreTests -c Release          # must print ALL TESTS PASSED
dotnet build tools/UnityStubs/CompileCheck.csproj -c Release -p:LangVersion=9        # 0 Warning 0 Error
dotnet build tools/UnityStubs/CompileCheckPlayer.csproj -c Release -p:LangVersion=9  # 0 Warning 0 Error
pwsh -NoProfile -File scripts/Test-ArtPipeline.ps1       # ART PIPELINE OK, PARTIAL is normal
python3 tools/check_ascii.py                             # PowerShell 5.1 will not parse non-ASCII
python3 tools/check_orders.py                            # 13 files, incl. docs/95
python3 tools/check_asks.py                              # his asked-for list intact, every row has a state
python3 tools/check_powershell_syntax.py                 # 24 files parsed
python3 tools/check_scene_bindings.py
python3 tools/check_asmdefs.py

# ship
git add -A && git commit -m "v130.XX: ..."
pwsh -NoProfile -File scripts/Build-Bundle.ps1 -Version 130.XX    # refuses a DIRTY tree
# one Drive upload per reply. Delete the previous round's zip from the workspace.
```

**Tooling notes that cost time to learn:**
- `orders/*.ps1` need a **UTF-8 BOM** or PowerShell 5.1 on Windows mis-reads them.
- `check_ascii.py` rejects `->` arrows written as `\u2192`; use `->`.
- The sandbox cannot push to GitHub. The player's paste does the push.
- `Build-Bundle` will not run on a dirty tree, and never re-run it after an upload.
- In the sandbox, .NET and pwsh live in `~/.cache/tools/` and are **not** persisted between turns; reinstall.
- `dotnet` is not on PATH by default: `DOTNET_CLI_HOME=/tmp/dnhome ~/.cache/tools/dotnet/dotnet`.

---

## 8. THE MISTAKES A NEW AGENT WILL BE TEMPTED TO MAKE

1. **"The plate geometry must be wrong."** Six rounds. It was never the geometry. Measure the *clock*, the
   *ordering*, and the *premise* of the gate before you touch a coordinate.
2. **"I'll add a test that calls the function the way I think it is called."** Ask the game's own reader, or
   the gate will bless a bug (BUG-171, BUG-166, BUG-161).
3. **"The player's dump contradicts my theory, so he must be on an old build."** Once, yes (v130.45 stamp). Every
   other time the dump was right and I was wrong. Check `BuildVersion` -- which is exactly why it now exists.
4. **"Let me just add this one feature while I'm in here."** He has said no to this. Twice.
5. **"The gate is green, so it works."** A gate can assert the defect (BUG-173's `TapSeconds < LongPressSeconds`).
6. **"He has not mentioned it lately, so it must be done."** Four of his requests were in that state on
   2026-11-30 and none of them existed. Read `docs/95` before planning anything, and move a row's state the
   day its evidence exists, not the day it is claimed.

---

## 9. PHASE BOARD (see `docs/92-THE-LEDGER.md` section 5 for the full table)

- P1-P8 core mechanics: **90-100% done and gated.**
- **Now: stabilisation.** Nothing new until the player has played one full day end to end without a dead
  control. That is the only thing between this project and the pacing work.
- Next, in order: the pacing plan step 1-4 (`docs/94-pacing-plan.md`), the content decision in ledger section 9, then
  four longer days.

### v130.50 -- A07 IS BUILT, THE INBOX EXISTS

The first of the four features the player found missing on 2026-11-30 is now in the game, not in a plan:

| piece | file | what it decides |
|---|---|---|
| the rule | `Core/Rules/InboxRules.cs` | which emails a day carries (run seed + day, deterministic), the three verdicts, the prices, the fairness invariant, pagination, and `PageLines` -- the ONE definition of what the page says |
| the page | `Game/Desk/InboxGlass.cs` | **v130.51**: the mail on the CRT's 175x116 glass (25 cols x 11 rows), through `MonitorScreenView.ShowMail`. `InboxPage.cs` -- the full-screen sheet of v130.50 -- is deleted, on the player's instruction |
| the files | `Game/Interaction/InboxLoader.cs` | the fifteen `content/emails/*.json`, mirrored in Resources; every refusal named |
| the HUD | `HudRules` | `HudId.Inbox*` (appended), the desk plate, the page's four pads, the reading line |
| the money | `ShiftController.ApplyEmailTrust` | trust + a separate `EmailBreaches` count, through the same door a stamp uses |

**The lesson this round paid for, twice**, and both were caught by gates rather than by the player:

1. One pad labelled with the *expected* answer is not a decision. It shipped that way for one draft. Three pads.
2. Recomputing the sheet count AFTER an answer moved three real emails from two sheets to three -- a sheet the
   player had never seen, holding the last paragraph of mail he had already dealt with. The sheet count is now
   settled while the email is unanswered and never grows; answering clips the tail and prints `~MORE`.

**And the gate that lied**: v130.49's spot-check searched for `| A07` in a table whose rows are written
`| **A07** |`, so it printed four FAILs against a correct file. Run every table-grepping check against the real
table before it ships.

### v130.51 -- THE MAIL IS ON THE SCREEN, BECAUSE HE SAID SO

Two reports, one decision, and it was his:

> "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant details"

> "why does the page close when looking at another email, maybe the page itself should transition not overlap
> each other"

The first version put the mail on a sheet in front of the desk. That is a second paper metaphor in a game whose
only other pages are things that ARE on paper (the letter, the help page, the night card) -- and the CRT, which
already prints the applicant's card, is the surface the player was looking at when he asked. So:

* **`MonitorScreenView.Mail`** is the switch. Null = the applicant's card, exactly as before. Set = the day's
  mail. One tube, two cards, never both; the desk stays a desk underneath and the presenter is no longer hidden.
* **`InboxGlass`** paints it: heading, FROM/ADDR/SUBJ, body wrapped to 25 columns, answer block at the bottom.
* **The sheet is deleted**, not hidden: `InboxPage.cs` is gone, `PaintPage` has no inbox branch, and a gate
  asserts both absences, because the next feature is the one that would put it back.
* **The overlap he reported was real**: the v130.50 row put PREV/NEXT at 312..464 and the single answer pad at
  20..90 with CLOSE at 268..308. It did not overlap -- but the three verdicts he now needs DO, so the row is
  **verdicts left from 20 (ALLOW 40, REFUSE 46, REPORT 46, ending 160), screen controls right from 268**. A gate
  measures both groups at both answer states and fails if they touch.
* **The pagination rule survived its surface.** Pages are computed from the glass's budget (7 rows of mail, 2 of
  answer block, 11 rows total), still frozen at answer time so a receipt cannot create a page the player has never
  seen. Every one of the fifteen shipped emails fits 2 or 3 pages with no `~MORE`; the gates say so by number.

---

## 10. WHAT TO SAY TO THE PLAYER

He is not a QA department and he has been patient through six rounds of the same report. Be short, be specific,
and never spend his time on a claim you cannot back with a file or a number. When he sends a dump, read
`BuildVersion` first. When he says a button does not work, believe him and start measuring the plumbing --
he has been right every time.
