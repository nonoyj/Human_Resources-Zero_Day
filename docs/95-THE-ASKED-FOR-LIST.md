# 95 -- THE ASKED-FOR LIST (undeletable)

**This file is the player's own list of everything he has asked for, and the state of each line. It exists
because on 2026-11-30 he found four features missing from the handover that he had already asked for in earlier
rounds: the day's emails, the after-shift walk with floors and a database room, the between-interview choice of
side work, and real attacks with hinted puzzles.**

That is the failure this file prevents: **a request that is not written down here does not exist.** Scope
documents rot (`docs/86-whats-owed.md` is from 2026-11-27 and is stale in places), memory rots, and a handover
written by the next agent will only carry what this table says.

## The rules for this file

1. **It is checked every round.** `tools/check_asks.py` fails the build if a row loses its state, if the row
   count falls, or if the file is missing. Deleting it fails the gate, not just the memory.
2. **Nothing is removed.** A delivered row keeps its row and changes state. A row that is superseded gets a note
   saying so, in place.
3. **The state column always names the evidence**: a gate name, a file, a screenshot, or the words
   **unproven**. "Done" without evidence is not a state this file accepts.
4. **The player's words are quoted**, not paraphrased, in the *What he asked for* column. His sentence is the
   acceptance criterion.
5. Every row has an **ID** (`A01`...). Talk about rows by ID in replies, commits and the bug log.

States: **DONE** (shipped + proven) -- **PARTLY** (some of it is in the game, and this file says which part) --
**BUILT-UNSEEN** (code and gates exist, the player has not exercised it) -- **DESIGNED** (a plan file exists, no
code) -- **NOT STARTED** -- **BLOCKED** (needs a decision or a dependency outside the code).

---

## THE LIST

### A. The game's own shape

| ID | What he asked for (his words) | State | Evidence / where it lives | The next concrete step |
|---|---|---|---|---|
| A01 | *"the game must be a first-person desk job"* (the original brief) | **DONE** | desk room, 9 hotspots, letter, stamp, day summary; his screenshots, `docs/21-agent-handover.md` section 3 | keep |
| A02 | A five-day run with trust, security and endings | **DONE** | `tools/CoreTests/ArcTests.cs`; 12 perfect runs reach day 5, 3 endings | endings set is A29 |
| A03 | **Hire limit 3 per day** | **BUILT-UNSEEN**, and it cannot fire | BUG-174 in `docs/90-bug-log.md`; plans are 1,1,2,2,2 synthetics so no day reaches 3 | player decision: ledger section 9, **D** recommended |
| A04 | The after-hours sweep / walk | **DONE** | `tools/CoreTests/SweepTests.cs`, `SweepScriptTests.cs`, 7 pages | extended by A08 |
| A05 | The contain verdict, the shrinking pool, evasion | **DONE** | `docs/20-the-contain-mechanic.md`, contain tests | keep |
| A06 | The night shift: six incidents, three answers each | **DONE** | `docs/22-the-night-shift.md`, `IncidentTests` | extended by A09 |

### B. The day itself -- emails, walk, side work, attacks (THE FOUR THAT WENT MISSING)

| ID | What he asked for (his words) | State | Evidence / where it lives | The next concrete step |
|---|---|---|---|---|
| **A07** | *"The email events where the player receives different emails through out the day in which they have to check and identify emails from AI and from an actual human, what to click and what not to click like suspicious links, what to approve and what not to approve"* | **BUILT IN v130.51, COMPILES (his `dotnet build`: 0 Errors), FIVE GATES FIXED IN v130.52 (BUG-186..189) -- STILL NOT YET PLAYED, AND ON THE CRT.** The rule is `Core/Rules/InboxRules.cs` (day selection from run seed + day, the three verdicts, the prices, the fairness invariant, pagination), the mail is printed on the MONITOR by `Game/Desk/InboxGlass.cs` via `MonitorScreenView.ShowMail` (his design: "make the monitor switch between inbox and applicant details"), the files are read by `Game/Interaction/InboxLoader.cs`, the desk plate and the three verdict pads are `HudId.Inbox*`, and the verdict is priced into `ShiftController.ApplyEmailTrust`. Still open: the day summary does not yet print `LastInboxLine` (that is A08's debrief row), and the player has not seen it. **Status goes DONE only after he reports it.** | `tools/CoreTests/InboxRulesTests.cs` (24 gates), `InboxGlassTests.cs` (11), `InboxLoaderTests.cs` (5); `content/emails/*.json` | one press per email (ALLOW / REFUSE / REPORT), the five tells readable as words on the page, every malicious email distinguishable from its twin on the day it appears -- all three are gated |
| **A08** | *"The after shift routine walk in which the player conduct inspection through out the company building on the different floors including a database room which stores all the company data. The number of floors reflect how far have the AIs have gotten into the company... The AIs may ask for permissions for rooms, for file changes, etc."* | **PARTLY.** The walk exists (desk -> corridor -> lift, one page per floor) but it **reports** traces, it does not let the player **investigate**. There is no database room, no room-permission request, no file-change request, and the floor count does not read the AIs' progress -- it reads your own desk's damage. | `unity/Assets/Scripts/Core/Rules/Sweep.cs` (the row used to name a `SweepRules.cs` that has never existed), `docs/16-after-hours-sweep.md`; the trace copy is real, see A30 | floors driven by corruption (each floor = one AI that got past you, A07/A08 joined at the hip with A03's day sizes); a **database room** page listing the records that have been altered; permission requests as a second-kind trace the player must allow or refuse |
| **A09** | *"Maybe between interviews, once an interview is finished the player may choose if they want to proceed with an interview or do side quests which like mentioned earlier, investigate"* | **NOT STARTED.** Today the day is a fixed queue of applicants with no branch. | `unity/Assets/Scripts/Core/Data/ShiftController.cs` | a fork after each stamp: NEXT APPLICANT / STEP OUT (which costs shift minutes and returns evidence). It is the natural home for A07 and A08, and it is the only one of these four that changes the day's structure -- so it goes **last** |
| **A10** | *"the players receives actual attacks on the company, and the game will give them proper hinted puzzles in which the players has to solve, it will be different kinds of mini puzzles which are Cybersecurity attack related"* | **PARTLY.** Six attacks exist as **three-answer cards** (pick the right of three: stop it / contain it / let it through). That is a choice, not a puzzle: it cannot be reasoned about, only guessed or memorised. No hinted puzzle, no working-out. | `docs/22-the-night-shift.md`, `IncidentTests` (42 paintable lines) | one puzzle family per attack kind, each **hinted in the room** (the thing you already read earlier that day): a subnet/log pair to trace for ransomware, a header + sender pair to compare for phishing, a token chain to order for MFA fatigue. Each must be solvable from information the player was shown |

### C. The look

| ID | What he asked for (his words) | State | Evidence / where it lives | The next concrete step |
|---|---|---|---|---|
| **A11** | *"The lighting feature I have asked which brings cinematic or lightsource to our games look since its too dark."* | **PARTLY -- built, and he still says too dark.** Two rigs exist and are measured (menu 5 sources, desk 5 sources, stepped light, cast shadows, `light_is_stepped_not_smooth`). The **menu** is the approved look. The **game room** has it but he calls it dark, so the balance is wrong rather than absent. He has not sent a screenshot this round. | `LightRig`, `ScreenLight`, `docs/16-light-study.md`, `docs/21-v119-glow-and-hands.md` | ask for one screenshot of the desk as it is; then raise the key and the practical **on the game room only** and gate the change by measuring whole steps, not by eye. Do not touch the menu |
| **A12** | *"the fixing of the overall art in order to make them consistent (if there are problems still after run through)"* | **PARTLY.** Palette and value separation are gated (`one palette -- 95 colours, 17 ramps`), 127 sprites palette-conformant, applicant proportions gated. **Not gated:** the same object drawn at two different sizes, two different outlines, or two different light directions in different screens | `art/kit/`, `docs/15-art-bible.md`, `ART-DIRECTION-STATE.md` | a **consistency sweep**: one sheet showing every sprite at its drawn size, then a written list of the disagreements (outline weight, light side, size). It is a review pass first, art second |

### D. Motion

| ID | What he asked for (his words) | State | Evidence / where it lives | The next concrete step |
|---|---|---|---|---|
| **A13** | *"The different animations for the app intro, for the game start intro, between day animation, the different ending animation, and all kinds of animation through out the game"* | **PARTLY.** The intro is a 5-beat text card, 15.5 s, skippable, gated paintable. The stamp has one cue. The day summary arrives in four beats. There is **no app-intro animation, no between-day animation, no ending animation**, and the day-to-day transition is a screen, not a move | `IntroView.cs`, `StampAnimator.cs`, `docs/18-today-and-animation-plan.md`, `docs/20-v118-cinematic.md` | one **motion budget** first (10 animated layers, none above 12 fps, the glow slowest, the breach rationed -- already in the art gate), then: day-to-day wipe, ending card build, stamp ink. Reduce-motion path stays honoured |
| A14 | The applicant breathes, blinks, and is animated | **DONE** | 56 animation frames, both mirrors, matches its strip; `variety_frames_are_not_copies` in `tools/CoreTests` | keep |

### E. The interface

| ID | What he asked for (his words) | State | Evidence / where it lives | The next concrete step |
|---|---|---|---|---|
| **A15** | *"the HUD UI in which I asked you to do a deep research and use that's not my neighbor in game HUD as an example of what should a UI look like. You can do research on other games as well as long as our HUD UI will be fixed and better."* | **PARTLY.** The deep study exists (`docs/19-hud-reference-study.md`, with a comparison picture and the reference's five fixed zones). The **desk page** inherited its standard: one control row, one exit, labels that fit their plates, a 3.0 contrast floor over **123** printed pairs, worst 3.13 (this row said 95 -- corrected 2026-12-01 from the suite's own line). **Not done:** the study's own zone map is not enforced on the desk, and the study has not been extended to other games | `docs/19-hud-reference-study.md`, `orders/10-interface-standard.md` | read the study against a desk screenshot and list where the desk leaves its zones. Then extend the study to two more references (a paperwork game with a page-in-hand, and a switchboard/triage game) and write the differences as numbered rules with a gate each |
| **A16** | *"a standardization of all the texts designs since it looks bad now and hardly readable at times"* | **PARTLY.** One interface standard exists, one contrast floor is gated (95 pairs, worst 3.13), and dead pads were fixed once (2.10 -> 4.48). **Not done:** the game has **two type scales** (5x7 glass, 5x7-ish page) with no named scale, and no gate on line length, tracking, or the space between a label and its plate | `orders/10-interface-standard.md`, `HudRules`, `PaintText` users | name the type scale (how many sizes there are, what each is for), then gate every printed line against it: minimum size, maximum columns, minimum gutter. One file, one table |

### F. Things he asked for earlier that are still open (kept here so they cannot be forgotten)

| ID | What he asked for | State | Where |
|---|---|---|---|
| A17 | The consent screen (telemetry needs an explicit yes) | **BUILT-UNSEEN -- CORRECTED 2026-12-01.** `docs/95` called this NOT STARTED for four rounds. It is built: `MenuRules.Consent(...)`, `MenuScreen.Consent`, `MenuView` 1114-1118, `DeskBootstrap.ApplyConsent` 1242, and the suite passes `telemetry needs an explicit yes; silence is a no; a changed notice is re-asked` plus `the consent notice is paintable, 10 lines, and says what, never, why, default, changeable`. What it has never had is his eye | `MenuRules.cs`, `MenuView.cs`, `docs/86` 2.1 -- and `docs/98` Part 1 | he opens CONSENT from the front door and says whether the 10 lines read as a promise or as legalese. That is the whole step |
| A18 | Analytics actually emitted | **NOT STARTED, and the sentence was wrong -- CORRECTED 2026-12-01.** `AnalyticsEvents.cs` **exists** (`unity/Assets/Scripts/Core/Analytics/AnalyticsEvents.cs`, 4,281 B, the full event vocabulary: app_open, consent, screen_enter, decision, email_action, hire...). What is missing is a speaker: `grep -rn AnalyticsEvents` across every `.cs` returns **zero** call sites. A vocabulary with nothing that says a word | `docs/86` 2.2, `docs/10`; `docs/98` Part 1 | one emitter behind the existing `TelemetryAllowed` gate, one event per decision. It is a small round and it must not ship before A17's screen is seen |
| A19 | Five endings, not three | **PARTLY, and the split is different from what the row said -- CORRECTED 2026-12-01.** The **copy for five endings exists**: `content/endings/ending_{hold_the_line,capture,erosion,ghost_grade,burnout}.json`, each with a title, three body paragraphs and a `couldHaveDone` line. **Nothing loads them** (`grep` for those ids in `.cs` returns no reader). `RunOutcome` has 7 values but `GameHud.OutcomeCopy` prints **three** and falls back to `FILE CLOSED` | `content/endings/`, `GameHud.cs:176-182`, `docs/98` Part 1 | a reader for `content/endings/` and a map from `RunOutcome` to ending id. The writing is done; this is a loader, not a writing round |
| A20 | The Field Manual (teaches the 9 artifacts in game) | **NOT STARTED** | `docs/86` section 2.4 |
| A21 | The clipboard with pages of the applicant's file | **PARTLY** (the inspect panel stands in for it) | `docs/16-the-later-list.md` 0a |
| A22 | Suspicious **links** in applications as their own tell family | **NOT STARTED**, needs a fairness rule first | `docs/86` section 3.2 |
| A23 | The reason list is too short -- a right call is not explained | **NOT STARTED**, writing not code | `docs/86` section 2.6 |
| A24 | Fire an employee | **NOT STARTED** (decided in for v1) | `docs/86` section 2.8 |
| A25 | Player cosmetics (name, bodies, outfits, hair, skin) | **NOT STARTED** (save schema has room) | `docs/86` section 2.9 |
| A26 | Accessibility: reduce motion, colour-blind check | **PARTLY** (spec'd, M-5) | `docs/82-replenish-phase.md` |
| A27 | Strings externalised for translation (EN first, then FIL/CEB) | **NOT STARTED** | `docs/86` section 2.10 |
| A28 | Android build + QA matrix + store assets | **NOT STARTED** (P6, 3/8) | `orders/05-phases.md` |
| A29 | The endings set finished | **PARTLY** (3 built, 5 specified) | `docs/86` section 2.3 |
| A30 | The after-hours traces' 7 placeholder strings | **DONE (mis-stated for four rounds) -- CORRECTED 2026-12-01.** The four trace templates in `Core/Rules/Sweep.cs:38-56` are finished copy, one per corruption level, and `WithCause` appends the name of the person who caused it. The `(Person 0)` that looked like a placeholder in a green test line is the **test fixture's own name**, asserted to prove the name reaches the line. Nothing placeholder ships | `Core/Rules/Sweep.cs`, `tools/CoreTests/SweepTests.cs:85-93`, `docs/98` Part 1 | none. What A08 still needs is a *room to walk*, not better strings |
| A31 | The pacing plan integrated (12 ideas as one system) | **DESIGNED** -- `docs/94-pacing-plan.md`, nothing built | `docs/94-pacing-plan.md` |
| A32 | *"make it like a real email screen but above all it works"* | **DONE -- SHIPPED AND GREEN ON HIS MACHINE, 2026-12-01.** The desk plate was still printing `INBOX 0/2` after v130.52 fixed the count -- it kept its own copy of the arithmetic (BUG-197), now gated by `tools/check_one_source.py`. The plate's POSITION is confirmed by his Screenshot of 2026-12-01 (top right, under HELP). The mail now has a title rule and a RANK on every row, painted in four distinct inks where it used to be one -- sender, address, subject and body no longer read as a ribbon. The full mail-client HEADER BLOCK was designed, ported and MEASURED and then refused: it cut the address's domain tail (where the tell lives) and paged a 12-line email in six sheets. **His 2026-12-01 screenshots, read plainly:** the four inks DO read as distinct on the tube, `~MORE` shows, `ANSWER ALLOWED` and its receipt render, and the plate sits where he wanted. Two faults he can see: (a) `ADDR RECRUITMENT COMPAN~` -- the address is CUT at 25 columns, and the tell lives in the domain TAIL, so this is a correctness fault, not a cosmetic one; (b) the plate printed `INBOX 0/2`. v130.56 fixed (b). **v130.57 fixed (a):** `TextWrap.Wrap` never breaks on spaces for an address -- so the address was one unbreakable word and got cut. `TextWrap.WrapAddress` now breaks at `@ . - _` and packs the runs, so `hr-it@company-hr-support.example` prints whole over two rows and the `-support` tell is readable. All 15 shipped addresses verified whole. Also fixed: the `~MORE` mark was eating a word of the subject and now appears only at the 3-sheet cap. Found by printing the real screen (`proof/dumpmail`), not by a gate -- every gate was green while it was broken. **His run of v130.59 confirms it end to end:** `1492 file(s) match the bundle's manifest exactly`, `history adopted: main at 2ccd25b`, `the code on disk calls itself 130.57`, `ALL TESTS PASSED` -- including `all 15 shipped addresses print whole`, `exactly 11 rows, no row over 25 columns`, and `the ladder maps to 3 distinct inks`. Only the desk plate's number now needs his eye. | `docs/96-email-screen.md`, `Core/Rules/InboxRules.MailLines` + `Game/Desk/InboxGlass.InkFor` | he has to SEE it: the four inks on the tube at 1x. If they do not read as distinct, the next step is a wider glass (the real fix -- 25 columns is the constraint, not the layout), which moves the monitor rect and is its own round |
| A34 | *"Deep research about problems since you have been making a lot of errors, re read each and every single files we have"* | **DONE (v130.57).** `docs/97-why-this-keeps-happening.md`. Measured, not asserted: of the last 60 commits, **12 touched game code and 48 did not**; seven of his nine features are untouched. Four mechanisms named -- the deliverable regenerated by hand each round, the fix landing in the workspace instead of the bundle, verification of my copy instead of his download, and gates detached from the artefact they describe -- and four changes, three of them now gates. The workspace warning he photographed is BUG-208, caused by me installing a 772 MB compiler into the project directory. | `docs/97-why-this-keeps-happening.md`, `orders/HANDOVER.ps1`, `tools/check_handover.py` | the study is only worth anything if the seven untouched features start moving; the next round is lighting and art consistency, not another delivery fix |
| A35 | *"write something on our must not delete files in order to avoid further mistakes and we can go for a smoother run on our sessions, its been bug fixing and recovering nowadays rather than making progress"* | **DONE (v130.57).** `orders/11-DO-NOT-DELETE.md` -- three tiers: what can never be deleted (the asked-for list, the bug log, the ledger, the standing orders, the one handover, the 15 email templates), what reopens a closed bug if removed (six entries, each naming the bug id), and what must never enter the workspace again (an SDK: 772 MB / ~8,000 files; loose git blobs: 203 MB; bin/obj; the bundle zip; screenshots). It is gated, not asserted -- `tools/check_orders.py` fails if the file is truncated or gutted, proven by truncating it. Paired with `tools/check_workspace.py`, which measures exactly what the platform measures and fails at the budget instead of reporting a number I computed myself. | `orders/11-DO-NOT-DELETE.md`, `tools/check_workspace.py`, `tools/check_orders.py` | the list only helps if the next round reads it before any deletion; that is why section 5 is a procedure (grep the dependents, ask the gate, prefer retiring to deleting) rather than a reminder |
| A36 | *"check every single one and check what we will implement in the future ... prepare everything so that we can be smoother with our runs"* -- the 2026-12-01 run-through | **DONE (v130.60).** `docs/98-THE-RUN-THROUGH.md`: all 35 rows re-verified against the tree (7 closed, 6 mis-stated and corrected in place, 22 open), all 20 python gates executed and quoted, the suite executed (`387 PASS, 0 FAIL`), and four defects found that no gate was asking about -- **BUG-215** (the help page tells the player the game has no email and points at the wrong key), **BUG-216** (a fourth hand-rolled wrap while the "one wrap" gate names three surfaces), **BUG-217** (two screens are both called FIELD MANUAL and neither teaches the tells), and R4 (`ScreenLight.Part.originalColor` is captured, never restored). | `docs/98-THE-RUN-THROUGH.md`, `docs/90` BUG-215..217, `proof/A11-two-rooms.png` | the plan in Part 4: `HANDOVER.ps1 -Proof` so a look-round never ships a bundle; `pwsh` in the sandbox so the 22 PowerShell files are PARSED not balanced; four new gates (help copy, reflected wrap, countable board, done-means-seen) |
| A37 | *"since its too dark"* -- the lighting, MEASURED at last | **PARTLY -- now measured, and the row's plan was wrong.** `docs/95` said A11 needed *"one screenshot of the desk as it is"*. It does not: the offline twin renders the game's own light rule, so the desk can be measured without Unity. **The desk is NOT darker than the approved menu**: mean 10.9% against 9.9%, p75 15.4% against 11.2%, p90 25.7% against 20.7%. It is **harsher**: its bottom quartile is 1.9% against the menu's 3.2%, the floor band (rows 231..269) is **5.1%**, and the light pass moves the props by only +1/+1/+2/+2 steps. So "raise the key" would have made it wrong. | `art/preview/desk-before-light.png`, `art/preview/light-tube-on.png`, `art/kit/reference/menu_v119_1x.png`, `tools/comp/preview_screenlight.py`; `docs/98` Part 2 | three changes, each with the number it must move: a room-glow source on the DESK rig, `roomLevel` actually derived from the daylight stop, and no raise of `MaxLift` (the desk already out-peaks the menu). See `docs/98` Part 2 |
| A33 | *"clean up our workspace"* | **PARTLY (v130.52/53), standing.** The 46 stale bundles are gone and the folder holds one file, but each round still leaves the previous zip in the workspace root and the two copies of the apply script had silently diverged (BUG-193). | One live bundle on Drive (older revs deleted as each new one lands); no stray zips outside the bundle; the proof scripts moved out of an ad-hoc scratch directory to `tools/proofs/`. | Re-check each round: `ls *.zip` should show one, and the Drive must hold exactly the rev the ledger names |

---

## The order I would build the four missing ones in, and why

The four he named are not four features. They are one loop seen from four sides, and the cheapest correct order
is **not** the order he listed them in:

1. **A07, the inbox** -- because the emails are already written and the tells are already specced; only the screen
   is missing. It is the shortest path from "never shown" to "played".
2. **A08, the walk with floors and the database room** -- it reuses the inbox's own tells as evidence, and it
   finally makes the floor count mean something (each floor = one AI that got past you). It also needs A03's
   decision, because the number of floors is the number of people you hired.
3. **A10, the hinted puzzles** -- it upgrades the six night cards from *guess one of three* to *work it out*. The
   hints come from things the player already read that day, which is why it follows A07/A08 and not the reverse.
4. **A09, the fork between interviews** -- last, because it is the only one that changes the day's structure. Built
   first, it would make the other three arrive into a shape that is still moving.

**A11 (light balance), A12 (art consistency), A15/A16 (HUD + type scale) and A13 (motion) are independent of that
loop** and can be interleaved -- A11 first if he sends one screenshot of the desk as it looks today, because it is
the smallest change with the largest visible return.

---

## What this file deliberately does not do

- It does not price anything in rounds. Pricing lives in `docs/92-THE-LEDGER.md` and `orders/05-phases.md`.
- It does not decide content. A03's day sizes and A22's link tell are his calls.
- It does not record bugs. `docs/90-bug-log.md` does, and the next free number is **BUG-218**.
