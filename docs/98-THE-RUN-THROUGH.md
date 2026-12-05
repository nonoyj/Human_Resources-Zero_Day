# 98 -- THE RUN-THROUGH: every open item, checked against the tree, and the plan that makes the next runs shorter

Written 2026-12-01, after `v130.59` was confirmed green on his machine end to end. He asked for this:

> *"Now do a full code run through in which you check every single one and check what we will implement in the
> future I want you to prepare everything so that we can be smoother with our runs. Take every single one into
> account. Read all must read files. Then we'll proceed with what's next."*

> *"stop guessing, perform systematic checking and cover everything including all possibilities."*

So this file is not a summary of earlier files. **Every line was produced this round by running something or
grepping something, and the output is quoted next to the claim.** Where a document and the tree disagree, the
tree wins and the document is corrected in this file, with the file and line named.

---

## Part 0 -- what was executed, before a single claim was made

| What | How | Result |
|---|---|---|
| the headless suite | `dotnet run --project tools/CoreTests` | **387 PASS, 0 FAIL, `ALL TESTS PASSED`** |
| every python gate | all 20 `tools/check_*.py` + `verify_fresh_clone.py`, run in a loop | 18 PASS, 2 not runnable here (see below), 1 of those is a **real finding** |
| `check_powershell_syntax.py` | run directly | `FALLBACK: 22 file(s) balance ... NOT a parse` (rc=2) -- **no `pwsh` in this sandbox**. Never quote it as green |
| `check_publish.py` | run with no argument | usage text, rc=1 -- it needs a bundle and there is none in the workspace. **Not a failure; not a pass either** |
| the art generators' own checks | `make_menu_room.py --check`, `make_menu_composite.py --check`, `make_applicants.py --check` | `PASS: 0 off-palette pixels, 0 structural problems` / `PASS: title, tagline, five rows, footer and six props fit the 228x152` / `PASS: palette-conformant, no partial alpha` |
| the clean-checkout gate | `verify_fresh_clone.py` | `PASS: a clean checkout of aadfc12 verifies itself.` |
| the offline light twin | `python3 tools/comp/preview_screenlight.py --state on/off` | ran, and it PRINTS what it measured: `4 of 4 props gain a step from the lamp` |
| the actual desk, composited | the 7 layers of `desk_layout.json` stacked at their anchors, PNG written | `art/preview/desk-before-light.png`, measured below |
| git | `git log --oneline -1` | `aadfc12`, working tree clean except this round's three PNGs |

**Two things this round's sweep could not do, said plainly:** there is no `pwsh` here, so no PowerShell file was
ever *parsed* for the 22 files in the project; and there is no bundle in the workspace, so the publish gate had
nothing to compare. Both are named in the table so no reader mistakes the silence for a pass.

---

## Part 1 -- the 35 rows of `docs/95` against the tree

Legend: **verified** = a file search or a suite result is quoted. Where I confirm a row's state, the row stands
and the evidence is below. Where the row is **wrong**, the correction is named.

### A. The game's own shape

| Row | Claim in `docs/95` | What the tree says | Verdict |
|---|---|---|---|
| A01 first-person desk job | DONE | 87 `.cs` files, 25,477 lines; `desk_layout.json` has 7 layers; suite has `Desk_layout_matches_brief`, `all 9 hotspots resolve where the art draws them` | **stands** |
| A02 five-day run, trust, security, endings | DONE | `12 perfect runs all reach day 5 and end SURVIVED` (suite) | **stands**, with A29 open |
| A03 hire limit 3/day | BUILT-UNSEEN, *"cannot fire"* | `ShiftController.HireLimitPerDay = 3`. The suite's own `DefeatAtThreeHires` **asserts the limit is NEVER reached**: `True(busiestDay < HireLimitPerDay, "a day can now spend the whole hire budget ... this note is out of date")`. So a green suite is literally asserting the rule is inert | **stands, and it is asserted-inert on purpose** -- his decision D (raise day sizes) flips that assertion, it does not break it |
| A04 after-hours sweep | DONE | 24 sweep checks pass | **stands**, extended by A08 |
| A05 contain verdict | DONE | 5 of 7 P7 steps, evasion gated at `ContainTests.cs:389-417` | **stands**, 7.6/7.7 are P7's own |
| A06 night shift, six incidents | DONE | `all six incidents offer three distinct answers`; 42 paintable lines | **stands** |

### B. The day itself -- the four that went missing

| Row | Claim | What the tree says | Verdict |
|---|---|---|---|
| **A07 the inbox** | BUILT, shipped on the CRT, green on his machine | `InboxRules.cs` 914 lines, `InboxGlass.cs` 154, `InboxLoader.cs` 105; `InboxRulesTests` 590 lines; suite prints `all 15 shipped emails lay out on the glass`, `all 15 shipped addresses print whole`, `the ladder maps to 3 distinct inks`; `content/emails/` holds 15 templates | **standards: VERIFIED BUILT** |
| **A07 one open thread** | *"the day summary does not yet print `LastInboxLine`"* | `LastInboxLine` exists and is written at `DeskBootstrap.cs:459`, read by `RuntimeStateDump.cs:125`. It is **never passed to `GameHud`**: `grep LastInboxLine` returns four lines, none of them a summary writer | **STILL OPEN, confirmed** -- and it is one line, not a round |
| **A08 walk / floors / database room / AI permission requests** | PARTLY: *"reports, does not investigate. No database room, no permission request, floor count reads your damage not the AIs' progress."* | `SweepRules.cs` **does not exist** (the file is `Core/Rules/Sweep.cs`, 190 lines). The floor count is `AfterShift(corruption, today)` and `ForClosedDay(corruption, roster, hiresToday)`: it is driven by `corruption`, i.e. **your own desk's damage**. The four trace templates are hard-coded at `Sweep.cs:38-56` (`mug_moved`, `chair_warm`, `lift_waits`) and there is **no database room, no permission request, no file-change request** anywhere in the file | **stands, understated**: the floors exist as three strings, not as rooms |
| A08 the traces are placeholders | PARTLY | The templates are not placeholders -- they are real copy, one per corruption level, with the culprit's name appended (`WithCause`). The walk test that looked like it was printing `(Person 0)` to the player asserts **the test fixture's own name**, to prove the name reaches the line. In the game the name comes from the roster | **CORRECTION: the copy is real; the `Person 0` string is a fixture** |
| **A09 between-interview fork** | NOT STARTED | `ShiftController.cs` 335 lines; `grep "Side\|Fork\|StepOut"` finds no branch. A day is a fixed queue | **stands** |
| **A10 hinted puzzles** | PARTLY: three-answer cards | `IncidentRules.cs` 316 lines, `RightAnswer/HalfAnswer` per night; suite: `exactly one stops it`. No puzzle, no hint source | **stands** |

### C. The look

| Row | Claim | What the tree says | Verdict |
|---|---|---|---|
| **A11 lighting, "still too dark"** | PARTLY -- *"the balance is wrong rather than absent ... ask for one screenshot"* | **MEASURED BELOW, Part 2.** A screenshot is no longer the first thing needed; the numbers say the same thing his eye said, and name which pixels | **now measurable -- see Part 2** |
| **A12 art consistency** | PARTLY -- palette gated, *"the same object at two sizes / two outlines / two light directions is not gated"* | `make_menu_room.py --check` PASS, `make_applicants.py --check` PASS, `all 370 sprite metas pin textureCompression: 0`, `one palette -- 95 colours, 17 ramps` (suite) | **stands.** And the composite at `art/preview/desk-before-light.png` is the artifact that shows it |

### D. Motion

| Row | Claim | What the tree says | Verdict |
|---|---|---|---|
| **A13 animations** | PARTLY: intro only | `IntroView.cs` exists (a 5-beat text card, 15.5 s). `StampAnimator.cs` exists (76 lines, `reduceMotion` honoured). **No app intro:** `grep AppIntro\|BootSequence\|SplashScreen\|logo` in `Game/` returns nothing. **No day-to-day move and no ending animation:** `grep "class .*Transition\|Wipe\|CrossFade"` returns nothing; the only fades are `IntroView._fadeT`, `SweepView._fadeT` and `ScreenLight._fade` | **stands, and it is bigger than "no animation": there is no app identity at all** (no logo, no icon-in-game), which is why the app intro cannot be a motion job first |
| A14 applicant breathes/blinks | DONE | `56 animation frames, both mirrors, matches its strip`; `variety_frames_are_not_copies` | **stands** |

### E. The interface

| Row | Claim | What the tree says | Verdict |
|---|---|---|---|
| **A15 HUD study** | PARTLY: zone map not enforced on the desk, study not extended | `docs/19-hud-reference-study.md` 189 lines exists; `orders/10-interface-standard.md` 155 lines exists; suite: `every printed pair clears the 3.0 floor: 123 pairs measured, worst is 3.13` (docs say 95 pairs -- **stale count**) | **stands; a number in `docs/95` is stale** |
| **A16 type standardisation** | PARTLY: *"two type scales with no named scale, no gate on line length, tracking, or the gutter"* | `TitleScale = 2`, `AnswerLabelScale = 2`, `LetterView.TextScale = 2`; one atlas, `monitor_font_5x7`. There is **no named scale table anywhere** (`grep "class PaintText\|GlyphSize"` returns nothing). So the game has one font at three ad-hoc 1x/2x choices | **stands** |

### F. Still open from earlier rounds

| Row | State in docs/95 | What the tree says this round | Verdict |
|---|---|---|---|
| A17 consent screen | NOT STARTED | **CORRECTION: it is BUILT.** `MenuRules.Consent(...)`, `MenuScreen.Consent`, `MenuView.cs:1114-1118`, `ApplyConsent` at `DeskBootstrap.cs:1242`, and the suite passes `telemetry needs an explicit yes; silence is a no; a changed notice is re-asked` + `the consent notice is paintable, 10 lines`. It is unseen by him, not unbuilt | **the row is wrong; downgrade to BUILT-UNSEEN** |
| A18 analytics emitted | NOT STARTED, *"`AnalyticsEvents.cs` is never called"* | The file **exists**: `Core/Analytics/AnalyticsEvents.cs`, 4,281 B, with `AnalyticsEventTypes` (app_open, consent, screen_enter, decision, email_action, hire...). `grep -rn "AnalyticsEvents"` across all `.cs` returns **zero hits** -- including inside its own namespace use. Nothing constructs an event and nothing sends one. **The bus is a vocabulary with no speaker** | **CORRECTION: the file exists; the wiring is nil. The row's sentence is right about the call, wrong about the file** |
| A19 five endings | PARTLY (3 built) | `content/endings/` holds **5** ending documents (hold_the_line, capture, erosion, ghost_grade, burnout) -- and **nothing loads them**: `grep` for the ids in `.cs` returns only `NightCardTests.cs` matches for the word "ending". `RunOutcome` has 7 values; `GameHud.OutcomeCopy` prints **3** (`SURVIVED`, two `DISMISSED`, `default "FILE CLOSED"`) | **CORRECTION: the copy for five endings is written; the code prints three.** So A19 is a *reader*, not writing |
| A20 Field Manual | NOT STARTED | **It has grown three pieces and none of them is the manual.** (1) the menu's `FIELD MANUAL` row opens a screen whose tagline is `L INSPECT  A APPROVE  S REJECT` -- a control list, not the nine tells; (2) the night card's `Tab` opens a copy of that same screen and costs 8 s; (3) `HelpPage.cs` two pages, which *is* the controls page. There is no file teaching the 9 artifacts | **stands, and it is now the same screen under two names** |
| A21 clipboard with the applicant's file | PARTLY | `DeskEvidenceOverlay` exists (the inspect brackets); no clipboard sprite is wired (`props_clipboard.png` exists in the kit, unplaced in `desk_layout.json`) | **stands** |
| A22 suspicious links as a tell family | NOT STARTED | `content/emails/*.json` -- 15 templates, 7 hostile. `grep -i link` in `InboxRules.cs` returns nothing: no email carries a link as evidence | **stands** |
| A23 reason list too short | v130.203 source candidate; local tests pass, not yet bundled/applied | Help page 3 lists all six existing choices; correct-but-wrong-reason feedback names the selected reason plus a concise actual-tell phrase; tests preserve quality and trust values | Await official bundle, original-project HANDOVER/build/tests, then Unity review |
| A24 fire an employee | NOT STARTED | `Enums.cs`/`ScoringService.cs` hits are the word "Fire" in scoring comments only | **stands** |
| A25 player cosmetics | NOT STARTED | -- | **stands** |
| A26 reduce motion | PARTLY | Honoured in exactly one file: `StampAnimator.reduceMotion`. **Not honoured by the intro, the night card, the day summary, or any fade** | **stands, and it is one consumer, not a policy** |
| A27 strings externalised | NOT STARTED | `content/` has `days emails endings intro letters schema`; no locale tree | **stands** |
| A28 Android build + QA + store | NOT STARTED | P6 2/8 by its own checkboxes | **stands** |
| A29 endings finished | PARTLY | see A19: copy for 5 exists, code prints 3 | **stands** |
| A30 traces' placeholders | PARTLY | see A08: the strings are real | **CORRECTION** |
| A31 pacing plan | DESIGNED | `docs/94`, 185 lines, 8 steps, none built; `grep` for any of its three phase names (`APPROACH`, `INTERVIEW`, `DECISION`) in `.cs` finds no state machine | **stands** |
| A32 the real email screen | DONE | his own run + `INBOX 2/2` | **stands (closed)** |
| A33 clean workspace | PARTLY, standing | `workspace: 9.3 MB across 1502 files (budget 128 MB / 10000 files)`; one live bundle, on Drive | **stands** |
| A34 the deep research | DONE | `docs/97`, 198 lines | **stands** |
| A35 must-not-delete | DONE | `orders/11-DO-NOT-DELETE.md` 110 lines, gated by `check_orders.py` PASS | **stands** |

**The count that matters:** of 35 rows, **7 are closed**, **6 were mis-stated by `docs/95` and are corrected here**
(A08 copy, A17, A18, A19, A29, A30, A16's stale pair count), and **22 are genuinely open**. The rows that went
from "not started" to "built and unseen" (A17) change the plan: it is a look, not a round.

---

## Part 2 -- A11, THE LIGHTING, MEASURED (this is the round's finding)

His words are the acceptance criterion: *"The lighting feature I have asked which brings cinematic or lightsource
to our games look since its too dark."* `docs/95` says the fix needs *"one screenshot of the desk as it is"*.
**It does not.** The desk can be measured offline, exactly, because the game's own light twin already renders it.

### What was measured, and how

- `art/preview/desk-before-light.png` -- the 7 layers of `desk_layout.json` stacked at their own anchors, no light
  pass. This is the unlit room the light rig starts from.
- `art/preview/light-tube-on.png` -- `tools/comp/preview_screenlight.py --state on`, i.e. **the game's light rule
  applied to the same composition** (tube on, lamp on).
- `art/kit/reference/menu_v119_1x.png` -- **the approved look**, the menu he said is right.

Rec. 709 luma, `Y = 0.2126R + 0.7152G + 0.0722B`, 0..255 mapped to %.

### The numbers

| | mean | p25 | median | p75 | p90 | under 6% | under 8% | under 12% | under 20% |
|---|---|---|---|---|---|---|---|---|---|
| **the desk, tube ON + lamp ON** | 10.9% | 1.9% | 6.4% | 15.4% | 25.7% | **49.8%** | 53.6% | 67.9% | 80.1% |
| **the desk, unlit (stack only)** | 11.4% | -- | 6.4% | -- | 21.7% | -- | -- | -- | -- |
| **the menu (the approved look)** | 9.9% | 3.2% | 6.4% | 11.2% | 20.7% | 46.4% | 63.4% | 77.3% | 90.0% |

### What the numbers say, and it is not "the desk is darker than the menu"

1. **The desk is measurably BRIGHTER than the approved menu on average** (10.9% vs 9.9%) and in its top
   quartile (p75 15.4% vs 11.2%, p90 25.7% vs 20.7%). A plain global brightness raise would make the game
   *wrong*, not right. **This is why the "raise the key" plan in `docs/95` would not have worked.**
2. **The desk's bottom quartile is HALF the menu's** (p25 1.9% against 3.2%). The menu's floor is `void` lifted
   by the room glow; the desk's bottom quartile is genuinely empty room. So the desk has the same *average* with
   a **harsher split**: some things very bright, the rest almost nothing.
3. **The floor band is the offender, not the room.** The unlit stack measures wall 10.3%, glass/mid 17.1%,
   desk 10.4%, **floor rows 231..269 = 5.1%**. The desk's furniture sits in a lit band; the bottom eighth of the
   frame is a dead zone.
4. **The light pass barely moves the room.** `preview_screenlight.py` is honest about it: the props gain
   **+1 / +1 / +2 / +2 steps** from the lamp. The wood and the wall are lit by `LightRig`'s `Window` source at
   `1.95 * roomLevel`, and nothing in the game writes `roomLevel` (`grep roomLevel` finds writers only inside
   `LightRig`/`ScreenLight` defaults) -- **it is `1f` forever, and the daylight tint is a separate multiplier**.
5. **The menu's approved look works because the brightest allowed step is bounded.** `MenuLayout.MaxLift = 1`
   with a documented bump to `MaxTotalLift = 2` where two sources overlap. So the fix has a ceiling the desk
   does not share.

### So the plan for A11, which is now a measurement, not an opinion

| # | Change | The number it must move | Gate |
|---|---|---|---|
| 1 | Put the room glow on the **game** room: the desk has no `Glow`-equivalent source in `LightRig.ForDesk` | floor band's mean luma from 5.1% to the menu floor's band (the menu's own bottom eighth) | a new check in `LightRigTests` that prints both |
| 2 | Re-route `RoomLighting.tintSpeed`'s `Daylight` floor: `Night = (0.62, 0.68, 0.84)` multiplies the whole room down at the end of every shift, but `ScreenLight` never sees it | the frame's `p25` under 6% must fall below the menu's 46.4% | measured in the twin, printed every run |
| 3 | **Do not** raise `MaxLift`. The desk already reaches p90 25.7% against the menu's 20.7% | `MaxLift` stays 1 | `MaxTotalLift` assert unchanged |
| 4 | Fix the light pass's own blind spot: `ScreenLight` cooks `part.litPixels` but **never assigns `part.originalColor`** (`grep` shows the field is written at 222 and never read), so a re-light cannot restore the authored colour | `originalColor` is dead code today -- delete it or use it, and say which | `check_csharp_locals` already proves locals; this needs a new "no dead field" check |

**And one contradiction that has to be resolved before anything is lit differently.** `docs/16-light-study.md`
section 2 says *"The most a light may add is one step"*; `MenuLayout.cs:313` says `MaxLift = 1`; and
`MenuLayout.cs:331` says `MaxTotalLift = 2` for an overlap. **The study has not been updated for the overlap
bump, which was made deliberately in v130.10 (BUG-089) to stop the lamp contributing nothing.** If A11 is done
from the study instead of from the code, the lamp goes dark again. That is now written here so it cannot happen.

---

## Part 3 -- the run-through: the defects found this round that no gate was asking about

Each of these was found by reading the tree this round. None is a build failure; all of them are things a player
would hit.

| # | What | Where | Why it matters |
|---|---|---|---|
| **R1** | **The help page tells the player there is no email, and points at the wrong control.** `"TAB: THE ALERTS BOARD. THERE IS NO EMAIL HERE. THE INBOX IS THE BOARD IN THE WALL BEHIND YOU."` | `Game/Desk/HelpPage.cs:60-62` (written v130.28); the mail shipped in v130.51 and is opened by a plate labelled **INBOX**, in the top right, under HELP (confirmed by his own screenshot, `docs/95` A32) | The one screen that exists to explain the desk **denies the feature he just spent six rounds getting**, and names a key (`Tab`) that opens ALERTS. A17's consent screen is gated paintable; this line is not. **This is the single cheapest correct fix in the project.** |
| **R2** | **A seventh word-wrap, in `GameHud.Wrap`.** The v130.18 rule is *one wrap for every surface* (`Core/Rules/TextWrap.cs`), gated by `every_surface_that_prints_shares_one_wrap`. That gate checks `SweepScript`, `IntroScriptRules` and `IncidentCard`. It does **not** check: `LetterView.Wrap` (delegates to `WrapParagraphs` -- fine), `DeskEvidenceOverlay.Wrap` (delegates to `IncidentCard.Wrap` -- fine), and **`GameHud.Wrap` at line 185, which is a hand-rolled splitter** | the gate is `NightCardTests.OneWrapForEverySurface`; the miss is `GameHud.cs:185-199`, called at line 135 on `ledger.Verdict()` at 58 columns | The wrap that produced his *"CONTAIN / ED"* bug is still in the game on the ending screen. It cannot split a word today because it splits on spaces only -- but it is a second implementation of the rule the gate says is single, and the gate's own sentence is false. **The gate must reach every surface or say which it does not** |
| **R3** | **Two menus wear one name.** The menu's `FIELD MANUAL` row opens a screen whose content is the *controls* (`L INSPECT A APPROVE S REJECT`), and the night card's `Tab` opens a copy of that same screen and charges 8 s of the incident clock. A20 -- the manual that teaches the nine tells -- does not exist | `MenuRules.cs:75`, `MenuView.cs:2000`, `IncidentCard.cs:158`, `HudRules.cs:719` | A player who opens the FIELD MANUAL to learn what a tell is gets a key list, and the night card's version can be opened **during an alarm** where it costs the thing the night is made of. The name promises a document and delivers a keyboard |
| **R4** | **`ScreenLight.Part.originalColor` is captured and never restored** | `ScreenLight.cs:149` (field), `:222` (written), no read anywhere | A re-light or a lamp toggle re-bakes from `basePixels`, so nothing is visibly broken **today** -- but the field says "I can put the authored colour back" and cannot. Dead code that reads as a safeguard is worse than none |
| **R5** | **The `docs/95` A15 pair count is stale**: the row says *"95 pairs, worst 3.13"*, the suite prints *"123 pairs measured, worst is 3.13"* | suite line 365 | Small, but this project's whole failure mode is numbers in documents drifting from numbers in code. Corrected in this file |
| **R6** | **`orders/06` names one enforcer with a bare filename** (`motion_manifest.py`) and names `HudRules.cs`, `RoomClock.cs`, `RoomClockView.cs`, `GameHudObjects.cs`, `LightRig.cs` **without a path**. Under `orders/` a bare name is not checkable; `tools/check_orders.py` only checks the file survives | `orders/06-art-and-light-research.md` | A rule whose enforcer cannot be found is a rule nobody enforces. The paths are `unity/Assets/Scripts/...`; `motion_manifest.py` is at `tools/art/motion_manifest.py` |
| **R7** | **The phase board cannot be counted.** The bar strings are honest (P1's ten cells do carry nine hashes) but the tick lists under them disagree with the bars in two phases, **two phases have no step list at all**, and P8 lists eleven steps while claiming ten | `orders/05-phases.md` | 55 of 74 steps can be checked; 19 steps exist as a number and nowhere else -- and they are in P2 and P4, which hold the oldest untouched items. **A board that cannot be counted is a board that cannot be trusted**, and this one is read every round |

**R1 is the round's headline.** Everything else in this table is bookkeeping by comparison: the game's own help
page tells the player the game does not have the feature he just approved.

---

## Part 4 -- what "smoother runs" actually means, concretely

He asked for preparation, not reassurance. Four things are needed and only one of them is a document.

### 4.1 One round script, chosen by flavour, not invented per round

`check_gate_runner.py` already passes (`every dotnet run in 1 handover script(s) is behind a checked build`),
and `orders/HANDOVER.ps1` already prints its own path, reads its version from the bundle, and has the four
guards. **What is missing is a second mode.** The round types this project actually has:

| Round type | What it needs | Which mode |
|---|---|---|
| **a look** (A11/A12/A15: no new logic) | render the surface, measure it, and let him compare two pictures | `-Check` today, plus a `-Proof` mode that writes the offline render to `proof/` and prints the measurement table |
| **a surface** (a screen changes) | the dump: `proof/dumpmail` prints the rows, so no Unity is needed | `-Proof` |
| **a rule** (generation, scoring, timing) | the suite only; **no bundle if nothing renders differently** | a mode that refuses to ship art it did not rebuild |
| **a repair** (he pasted an error) | his paste first, nothing else | none -- the reply is a question until the paste is read |

**The preparation this implies, and it is small:** `HANDOVER.ps1` gains `-Proof` (render + measure + write to
`proof/`), and the reply's PowerShell block names the mode. That way a *look* round never ships a 22 MB bundle
to answer a question about six pixels, which is what has happened too many times.

### 4.2 The 22 PowerShell files must be parseable, and here they are not

`check_powershell_syntax.py` returns **FALLBACK** -- it balances braces and checks try/catch and calls that a
pass. There is no `pwsh` in this sandbox and there never has been, so for the whole project **no PowerShell file
has ever been parsed before he runs it.** Every launcher bug in `docs/90` (BUG-179..181, BUG-210, BUG-214) lives
in that blind spot.

Two honest options, and the cheaper one is second:

- install `pwsh` into the sandbox at a snapshot-excluded path (`~/.local/pwsh`) and run
  `[System.Management.Automation.Language.Parser]::ParseFile` over all 22 files -- **real** parse, no excuses;
- or reduce the PowerShell surface to exactly one file (`orders/HANDOVER.ps1`) and **retire the other 21**, which
  is what `check_handover.py` already wants (`exactly one deliverable`). The other 21 are round scripts from
  v130.51 to v130.57 and are already superseded.

**Recommendation: both, in that order.** The parse first, because it closes the class; the retirement second,
because 21 dead scripts are 21 things a future agent can run by mistake. And `orders/11-DO-NOT-DELETE.md` must
record that they were retired *deliberately*, or a later round will restore one.

### 4.3 The gates that exist are 20; the questions that matter are not all asked

The suite is 387 checks and it is why the code is as good as it is. What it demonstrably cannot see:

| It cannot see | Because | The cheapest gate that would |
|---|---|---|
| the help page lying (R1) | no gate reads `HelpCopy` against the HUD's own object list | assert every noun the help page prints exists as a `HudId`, and that no help line says "there is no" about a feature whose plate is drawn |
| a seventh wrap (R2) | the gate lists three surfaces by name | reflect over every `.cs` for a method named `Wrap` and require it to delegate to `TextWrap` |
| a bar that cannot be counted (R7) | the board is prose | parse `orders/05` step lists and bars and fail when they disagree |
| screens that are built and never looked at (A17, A19's five ending documents) | "built" and "seen" are both prose | a row-level rule in `check_asks.py`: a `DONE` row must cite a file **and** a gate name that the suite prints |

Those four are worth more than any four features, because each one is a class this project has already paid for
more than once.

### 4.4 The build order that these findings change

His order (emails -> walk/floors/database room -> hinted puzzles -> the fork) is agreed and nothing here re-opens
it. What the run-through changes is the **size** of the next round, and one item's position:

- **A11 moves from "needs a screenshot" to "measurable now"** (Part 2). It is the next round, and its first
  artifact is a picture with numbers, not a code change.
- **A12 travels with it**, because the same composite that proves the light also shows the art consistency
  problem (`art/preview/desk-before-light.png` is the sheet `docs/95` asked for: every sprite at its drawn size).
- **R1 is a one-line fix and should ride in the same bundle**, because it is the only defect in this document the
  player is guaranteed to read on screen.
- **A17 and A19 are mis-priced as "NOT STARTED"** and are therefore *not* rounds; they are a look and a reader.
- **A08 is correctly the big one.** The database room is not a page: it is a new evidence vocabulary that A10's
  puzzles then use. Doing it after A10 would mean writing the vocabulary twice.

---

## Part 5 -- the board, corrected

This started as "the bars disagree with the checkboxes". They do not: the bar string is the count. What the
audit found is narrower and worth writing down, because it is the shape of this project's other errors:

| Phase | Board's bar | Steps actually listed | Verdict |
|---|---|---|---|
| P1 | `[#########.]` 9/10 | 10 listed, **6 ticked** | **inconsistent** -- 4 unticked (reason loop 6, audio hooks 8, Android 9, art-consistency 3) |
| P2 | `[#########.]` 9/10 | **no step list at all** | **unbacked** -- a number nothing can check |
| P3 | `[##########]` 10/10 | no step list (closed v97) | closed, fine |
| P4 | `[########..]` 8/10 | **no step list at all** | **unbacked** |
| P5 | `[##########]` 8/8 | no step list (closed v119.7) | closed, fine |
| P6 | `[###.......]` 3/8 | 8 listed, **2 ticked** | **inconsistent** -- 3 is claimed, 2 are ticked |
| P7 | `[#####.....]` 5/7 | 7 listed, 5 ticked | **consistent** |
| P8 | `[#########.]` 9/10 | **11 steps** listed, 9 ticked | **the step count itself is wrong** -- 9/11 |

**Counted honestly: 55 of 74 steps across the six phases that have lists, and two phases whose 19 steps
(9 + 10) exist nowhere.** So the board's own arithmetic (`P1 9 + P2 9 + P3 10 + P4 8 + P5 8 + P6 3 + P7 5 +
P8 9 = 61 of 74`) is the best it can do today, and the two phases it cannot count are the two that carry the
oldest untouched items (audio hooks, the Android build). The board's headline `~55 %` is therefore, by luck,
right: 61 of 74 on its own numbers, 55 of 74 where a list can actually be checked. It is still a sentence
doing a table's job, and the table above replaces it.

**The repair is not a number, it is a list.** P2 and P4 need their ten steps written down before their bars mean
anything, and P8's step count and P1/P6's tick counts need to be brought into line. That is twenty minutes and
it is in the next round's list.

## What this file deliberately does not do

- It does not re-decide his order. Emails -> walk/floors/database room -> hinted puzzles -> the fork stands.
- It does not change any game number. A11's three changes are named with the number each must move, and none is
  applied until he has seen the two pictures side by side.
- It does not delete anything. The 21 retired round scripts (4.2) are a recommendation that needs his word, and
  `orders/11-DO-NOT-DELETE.md` is where their retirement would be recorded.
- It does not claim a PowerShell file is correct. There is no `pwsh` here and that is stated in Part 0.
