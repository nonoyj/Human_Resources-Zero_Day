# 92 -- THE LEDGER: everything finished, everything open, everything next

**What this file is.** You asked for *"a file in which you update at every end of a task... all finished parts
on the game, implemented instructions, recommendations, suggestions, fixes, to fix, phases, steps in each
phase, and to do."*

This is that file. It is written to be **read top-down by a human**, not by an agent (the agent-facing version
is `orders/05-phases.md`). It is updated **at the end of every round**, and every line says which of these it
is:

| Mark | Means |
|---|---|
| **DONE (seen)** | Built, gated, **and you looked at it and said it is right**. The only mark that closes an item. |
| **DONE (gated)** | Built and a gate proves it. Nobody has looked at it yet. |
| **BUILT, UNSEEN** | Code exists and compiles; no gate reads it and no eye has seen it. Weakest state. |
| **BROKEN** | You reported it and it is not fixed yet. |
| **FIXED (waiting on you)** | Fixed in the repo, needs one paste and one look from you to close. |
| **NEXT** | Agreed, scheduled, not started. |
| **BLOCKED** | Waiting on you: a paste, a screenshot, or a decision. |
| **NOT DECIDED** | Needs your choice before it can be scheduled. |

**Last updated:** v130.46 -- 2026-11-25.

---

## 1. WHERE WE ARE, IN ONE PARAGRAPH

Two of the six faults from v130.44 are **confirmed fixed by you**: the menu lamp answers where it is drawn, and
its fixture switches. APPROVE now prints the verdict. Then v130.45 introduced one regression and exposed one
much older bug. **The regression is mine**: the heal that gave the monitor its picture back rebuilt the tube's
texture and painted *nothing* into it -- an unwritten `Texture2D` is **white** in Unity, which is your white
screen. **The old bug is one word**: `Current` returned `PersonAt(Day)`, so the chair was indexed by the *day
number* (1-based) instead of the person (0-based). On day 1 it held `today[1]`; the day's first applicant was
never seen; and every stamp advanced a counter **nothing read**, so all four interviews of a day were one face.
It only looked like "it changes with the day" because day 5 has five people and `today[4]` happens to exist.
Both are fixed and gated. The honest headline of this round is that **330 green tests missed a one-word bug**,
because the test was written against the correct reader while the game called the broken one -- the fifth time
in three rounds that a gate asked a different question than the code answered.

## 2. WHAT YOU REPORTED THIS ROUND -- AND WHAT EACH ONE ACTUALLY WAS

| What you said | What it actually was | State |
|---|---|---|
| *"The console is repeatedly spamming this"* | Two separate faults. **BUG-154:** a `Debug.LogError` inside `MenuView.Paint` (12 fps) and a re-printed bake report in `ScreenLight.Repaint`. Now `HrLog` -- first occurrence loud, the rest silent. **BUG-152** below is the *other* half of that same console. | **FIXED (waiting on you)** |
| *"I can't hover or tap anything in the screen"* | **BUG-152.** `GameInputRouter.ToCanvas` began `var cam = Camera.main; if (cam == null) return -1;`. `Camera.main` means *the camera tagged `MainCamera`*, and this project never set the tag. Every pointer position became `-1` and every click was silently dropped. The room still drew, because the camera component itself was fine. | **FIXED (waiting on you)** |
| *"There are no audio listeners in the scene"* | **BUG-154** (second half). The camera was created with `AddComponent<Camera>()` and no `AudioListener`. Added in `GameBoot.EnsureCamera()`; gated so any future camera must be tagged **and** heard. | **FIXED (waiting on you)** |
| **`FAIL 361 of 370 sprite metas do not pin textureCompression: 0`** (your gate log) | **BUG-155.** `textureCompression: 0` at the top of a meta is the *default*, not the setting -- Unity 6 obeys a per-platform `platformSettings` list, and without one every sprite is block-compressed. Three early exits in `write_unity_metas.py` were also skipping 87 metas outright, so my `--check` reported PASS about files it had never read. Now **370 of 370** metas pin it, the gate asks for the platform list, and the two trees that were never walked are walked. | **FIXED** |
| **`All compiler errors have to be fixed before you can enter playmode!` -- 25 errors** | **BUG-157.** I could not read your errors (the screenshot showed a successful setup), so I found the only compile-unit change in the round: v130.40 put `using UnityEditor.U2D.Sprites;` in the Editor assembly plus an asmdef reference to `Unity.2D.Sprite.Editor`. A package namespace in a `using` is a hard dependency on *your* editor. The slicer now reaches it **by reflection**; no `using`, no asmdef reference, and if the types are missing it logs one line instead of stopping your build. Two other hypotheses (a `noEngineReferences` mismatch, Unity's C# 9 vs the SDK's C# 12) were tested and **were not the cause** -- said plainly rather than quietly dropped. | **FIXED (unconfirmed without your error text -- `Write Diagnostics File` settles it)** |
| **`Diagnostics.cs(44,19): error CS0103: CompilationPipeline does not exist`** (pasted as text) | **BUG-161.** Two faults, both mine. (a) `CompilationPipeline` lives in `UnityEditor.Compilation`, not `UnityEditor` -- one missing `using`. (b) The file was wrapped in `#if UNITY_EDITOR`, which my gate did not define, so **the gate compiled an empty file and passed it**. Fixed: fully qualified type, no guard, `UNITY_EDITOR` defined in the gate, a **new player-build compile pass**, and a rule that refuses a guard inside `Editor/`. | **FIXED** |
| **`[HR//0D] art not imported at all`** (pasted as text) | **BUG-162.** The check asked `LoadAssetAtPath<TextureImporter>` -- an importer is NOT an asset, so it always returned null and told you to re-import art that was fine. It now asks whether the strip loads as a `Sprite` and is imported `Multiple`, which can answer both ways. | **FIXED** |
| Six `CS2002: Source file ... specified multiple times` warnings | **BUG-164.** Six files listed individually *and* by a glob in the test project; each compiled twice. Harmless in output, unread for a round. | **FIXED** |
| The `CS0618` warnings on `TextureImporter.spritesheet` | **BUG-153, and you caught a real one.** Unity 6 *removed* that property and keeps it only so old code compiles -- writing it does nothing. Last round's fix would have compiled, said "fixed", and sliced nothing. Now written through `ISpriteEditorDataProvider` in the new `SpriteSlicer.cs`, with a gate that refuses `.spritesheet =` anywhere. | **FIXED (waiting on you)** |
| *"the left side of the screen the cursor is off to the right, the right side of the screen, the cursor is off to the left"* / *"The background tv screens and lamp is not"* / *"I can't seem to click anything in the letters button, the same with the help. The alerts close button does work."* | **BUG-166.** The camera letterboxes the canvas; the conversion used the whole window as the canvas (`mouse_x / width * 480`). Measured at 2000x900: the canvas is drawn 60 px in from each edge, so the conversion is off by +60 px at the left, 0 in the middle, -60 at the right. `FindAt` -- hover and press for the applicants' parts -- was the last hand-rolled copy and is now routed through the same function. ALERTS' CLOSE survived because the sideways stretch is gentlest at the canvas centre and that plaque is 46 px wide. The page gate could not see any of it: it converted a pad to a screen point and back through **the same proportion**, and all three of its windows were 16:9 or wider-than-canvas. Now `CanvasRectOnScreen` asks the camera, the page gate asks the **camera** as an independent witness, and 6 window shapes are tested including 2000x900 and 2560x1080. | **FIXED (waiting on your aim)** |
| *"It feels wierd hovering like everything does not match my mouse location"* / *"Hovering goes up as I go down or vice versa"* | **BUG-165.** `ReadValue()` gives screen px with (0,0) at the **bottom-left, y up** -- the same origin as the canvas. `GameInputRouter` treated it as y-down and flipped it **twice** (`1f - y/h`, then `ReferenceHeight - p.Y`): a mirror about canvas y = 135. Four of five call sites did it; only the desk's hotspot path was y-up and correct. Hidden by the front door's rows living at y 92..148, almost mirror-invariant about 135 -- so rows hovered *scrambled* rather than reversed, while the lamp, keyboard and corner pads mirrored outright. Now one function (`ScreenToCanvas`, fed `ReadValue()` unchanged) plus one explicit `ScreenToCanvasTopDown`; exactly one `ReferenceHeight -` flip remains in the file. New gate `pointing_at_a_row_lights_that_same_row` goes red in four places when the old line is restored. | **FIXED (waiting on your hover)** |
| *"URP Global Settings Asset has been created for you"* | Benign. Unity 6 creates it on first open of any URP project. Nothing to fix; do not delete it. | **NOT A BUG** |
| *"the lamp in the menu can be clicked anywhere near it, not exactly in it"* | **BUG-168, measured.** `MenuLayout.InLamp` took the sprite's 56x132 box plus 2 px. The PNG's ink is `x 8..52, y 0..119`, and `Blit` puts PNG row 0 at canvas y 62 -- so the target reached **10 px of empty desk either side and 12 px below the base**. Now three rects measured off the ink (shade / pole / base); the pole is widened from its true 2 px to the base's own 18 px so it can be aimed at. A new gate reads the PNG's alpha and `MenuLayout`'s rects and refuses both a miss and an over-reach. | **FIXED (waiting on your tap)** |
| *"the lamp is switching, but no renderer is bound to it ... Run HR//0D > Build Desk Scene"* | **BUG-169.** You ran it and nothing changed, because the scene was never the problem. `_sr` was a plain private field, so the scene was **saved with null in it**, and the only thing that ever set it (`DeskSceneBuilder.Bind`) runs while the scene is being BUILT. Plain `[SerializeField]` + a look-up on load, and the warning now names what is actually missing. | **FIXED (waiting on your Play)** |
| *"the monitor is off"* | **BUG-169b**, the same null. The glass sprite, `_tex` and `_glass` are all created in `Initialise`, which only the builder calls -- so a loaded scene drew a lit bezel with no picture in it. `MonitorScreenView.EnsureGlass()` rebuilds the tube on the first `Bind` after load. | **FIXED (waiting on your eyes)** |
| *"no text after APPROVE/REJECT"*, *"applicant hotspots dead"* | **BUG-169c**, the same null again. `DeskEvidenceOverlay.Repaint` begins `if (!_ready || _panel == null) return;` and `_panel` was set only by `Initialise`, from the builder. The click was **never** the problem: the verdict and the body-part callout both paint into that panel. `EnsureReady()` relinks it on the first paint. | **FIXED (needs your Play to confirm)** |
| *"the pads inside LETTER / HELP do not respond"* | **NOT THE SAME CAUSE, and not yet proven.** The pads come from `HudRules.Objects` and are hit-tested against a list rebuilt every `Update`; `HudClick` does run while a page is open. The state dump now prints each pad's id, rect and state for the open page (and, for the applicant, each part's canvas centre with whether the router's own round-trip reaches it). **This one needs your dump, not another theory.** | **BROKEN (waiting on your state file)** |
| *"In game monitor is now white screen"* | **BUG-170, mine, and one line.** v130.45's heal rebuilt the tube texture and sprite, then called `Repaint`, which begins `if (_glyphs == null || _tex == null) return;`. `_glyphs` is built only by `Initialise`, which only `Build Desk Scene` calls -- so the heal made an empty texture and painted nothing into it. An unwritten `Texture2D` is **white**. My own BUG-169 gate could not see it (`_glyphs` is an interface, not a renderer). Order is now sprite -> glyphs -> paint, `_bg` is serialized (it was another plain-field null, so a loaded scene had a transparent tube), and every new texture is pre-filled so a refused repaint still cannot show a blank sheet. | **FIXED (waiting on your Play)** |
| *"Applicant does not shuffle on every approve and reject unless its a new day"* | **BUG-171, one word, and the worst bug found so far.** `Current` returned `PersonAt(Day)`; `Day` is 1-based and the roster is 0-based, so day 1 held `today[1]` -- the second person -- and the day's first applicant was never seen. All four interviews of a day were one face. `ArcTests` had the comment *"PersonAt(CurrentIndex), not Current"*: the test used the correct reader while the game called the broken one, and nothing called `Current`. Now `PersonAt(CurrentIndex)`, the helper reads `Current`, and `TheChairMovesOnEveryStamp` walks a whole day for 25 seeds. | **FIXED (waiting on your CONTINUE)** |
| `MonitorScreen MISSING`, `rules say 0`, `0 of 9 hotspots` **in the dump you sent** | **BUG-172 -- my dump was wrong in three of its own lines.** It looked for the glass under `DeskRoot` (it is a child of `L_monitor`), asked `HudRules` with no run behind the model (the dump fires 4 s in, at the front door), and measured hotspots in canvas px against a world-unit function, then "verified" them with the router's conversion against itself. Corrected -- and the hotspot measurement now uses the **drawn** rect. A diagnostic is code and gets gated like code. | **FIXED** |
| *"Still can't check the applicants faces ... a clipboard where if we click the applicants ID"* | **Understood, and deliberately not started.** It is a feature with rules behind it (which artifacts are evidence, what the letter carries, what a mismatch is worth), not a repair. I am not adding a system while the three screens under it are still being repaired. It goes top of the next round once the monitor, the shuffle and the two pages are confirmed on your machine. | **NOT STARTED (your call)** |

---

## 3. THE BLOCKER CHAIN -- WHY THIS TOOK FOUR ROUNDS

Worth reading once, because it is the reason every round felt like it fixed nothing. Each item hid the next:

| # | Blocker | Found in | What it looked like from your side |
|---|---|---|---|
| 1 | `Fix Applicant Frames` forced `Single` import on the applicant strips | BUG-151 / v130.39 | "sprite not found" -- the error told you to run the very menu that broke it |
| 2 | All 28 `.meta` files said `Single` while the manifest said `Multiple` | BUG-151 / v130.39 | identical: black Game view, "sprite not found" |
| 3 | The editor-side slice write used a removed API, so it was a no-op | BUG-153 / v130.40 | green compile, four warnings, still no slices |
| 4 | **No `MainCamera` tag -- the pointer never mapped to the canvas** | **BUG-152 / v130.40** | **the room draws, and nothing responds** |

**The lesson, now in `orders/09-what-we-learned.md`:** *a screen that draws proves the renderer works and
nothing else.* Every one of these four had a green gate at the time.

---

## 4. FIXES IN THIS ROUND (v130.46), WITH THE PROOF

| Fix | Files | Proof |
|---|---|---|
| **The applicant changes on every stamp** (BUG-171) | `Core/Data/ShiftController.cs`, `tools/CoreTests/ArcTests.cs` | `TheChairMovesOnEveryStamp`: a whole day, 25 seeds, every name distinct, the day's FIRST applicant first, nobody left in the chair. One word put back: `seed 1: the first interview was Divina Jarabejo# but the day's first applicant is Imelda Roxas#` |
| **The monitor paints its card again** (BUG-170) | `Desk/MonitorScreenView.cs` | `EnsureGlass` is now `BindSprite()` -> `BuildGlyphs()` -> `Repaint()`, in that order. `_bg` serialized; a new texture is pre-filled with the dead-tube tone, so an unwritten texture can never reach the screen again |
| **The dump stops lying** (BUG-172) | `Interaction/RuntimeStateDump.cs` | glass looked up from the scene, the rules asked with the live count printed beside them, hotspots measured by their DRAWN rect and canvas containment |
| **A press is now countable** | `Interaction/DeskBootstrap.cs`, `RuntimeStateDump.cs` | `LetterToggleCount` / `HelpToggleCount` increment **before** any refusal, and the dump prints them with the six guards that can stop the letter -- so "never arrived" and "arrived and refused" stop looking identical |
| **Zero warnings** | `tools/UnityStubs/UnityStubs.cs`, `IntroLoader.cs`, `MonitorScreenView.cs` | five `CS0108` and six `CS0649` a run, all stated (declared shadowing, JSON DTO fields). Both compile passes: **0 Warning(s), 0 Error(s)** |

**Round gates:** CoreTests **ALL TESTS PASSED** (331 PASS lines); CompileCheck **editor 0 Error(s) 0 Warning(s)**;
CompileCheck **player 0 Error(s) 0 Warning(s)**; ArtPipeline **43 [ok], 0 FAIL**; `check_scene_bindings` PASS;
`check_menu_lamp_target` PASS; Test-Scripts **All scripts healthy**; ASCII PASS; orders PASS 12; PowerShell PASS 24.

---

## 5. THE PHASES -- WHAT IS FINISHED IN EACH

Eight phases, and there have only ever been eight. `[##........]` is 2 of 10 steps.

| # | Phase | Bar | State | What is actually left |
|---|---|---|---|---|
| **P1** | **Vertical slice** -- desk, applicant, CRT, letter, stamp, day summary | `[########..]` 8/10 | **DONE (gated)** except two steps | step 8 audio hooks; step 9 Android build; **step 10 "the room is the menu's room" is done** |
| **P2** | **The loops** -- 5-day run, scoring, reasons, trust, corruption | `[#########.]` 9/10 | **DONE (gated)** | the reason list under the stamp is short (3 reasons where the design wants 6) |
| **P3** | **The after-hours sweep** -- walk, traces, pages, key strip | `[##########]` 10/10 | **DONE (gated) v97** | nothing |
| **P4** | **Save, resume, audio, endings, intro** | `[########..]` 8/10 | **DONE (gated)** | the spoken intro waits on a voice actor (BE2 / ADR-009) |
| **P5** | **Replenish** -- art sweep, look, animation feel | `[##########]` 8/8 | **DONE (seen)** -- you approved the menu | nothing, but the *game room* inherits it (done v130) |
| **P6** | **Ship** -- Android build, QA matrix, store assets | `[###.......]` 3/8 | **started v119.6** | QA on 3 shapes, signing, store assets, consent screen, Field Manual, 2 more endings |
| **P7** | **The contain loop** -- third verdict, shrinking pool, evasion ramp | `[#####.....]` 5/7 | **DONE (gated) v130.16** | the desk it lives on only became clickable this round |
| **P8** | **The night shift** -- incidents, guided puzzles, cost of containing | `[#########.]` 9/10 | **DONE (gated) v130.23** | the night's own alarm bed; 12 of 13 teaching lines unreachable in a clean run |

**About 60 % of the build is behind us. What is left is breadth (ship, audio, content), not new mechanics.**

---

## 6. WHAT IS BUILT, IN PLAIN LANGUAGE

Read this as "what will be on screen when you press Play". Everything here is gated; the ones marked *(unseen)*
have never been looked at by a human.

**The front door** *(unseen -- this is what you are about to see)*
- A dark office: a wall of six live CRT readouts cycling cybersecurity chatter, a window with city lights, a
  server cabinet, a desk, a warm lamp.
- Five rows on the main monitor: CONTINUE (only with a save) / NEW SHIFT / SETTINGS / CONSENT / CREDITS.
- The lamp (**K** or click), the monitor stack (**M**), the main tube (**T**) each switch, and switching one
  changes the light on the objects around it -- measured in steps of the palette's own ramps, not blended.
- A five-beat intro card after START: 5 beats, 15.5 s, skippable.
- Consent is a real screen with a real save field behind it; silence is a no.

**The desk** *(unseen)*
- 480x270, one pixel = one pixel, 7 layers, a person sitting across from you breathing in 4 frames.
- 9 clickable artifacts on the body and the desk, each with a corner-bracket outline that lights on hover.
- A CRT card on the monitor: day, name, trust bar, and the prompt that names the key.
- The letter: a real 456x246 sheet, 28 columns by 11 rows, paginated, with five named flag tabs
  (MON PRE TEM REF SIG), PREV / NEXT / CLOSE FILE on one control band.
- The help page: two pages, "FINDING THINGS", closing on its own pad.
- Three verdict pads: APPROVE / REJECT / CONTAIN (contain is drawn dead until you have opened a surface).
- A shift clock 08:40 -> 00:00 that only advances with progress, and stops behind any full-screen page.
- The room darkens day -> dusk -> night as the shift goes on, in stepped ramps.

**The day**
- 4/4/5/5/5 applicants over five days; 3 hires of a synthetic ends the run.
- A stamp, a receipt, a day summary in four ordered beats.
- The after-hours walk: one page per floor, traces that name the person you actually passed.
- A night incident from day 3 (six written incidents, three answers each, one of which is right).
- Three endings, costed in numbers, and a fifth-day arc that cannot run a sixth day.

**Systems**
- Seeded generation: 200 seeds of invariants, same seed = same run, no duplicate identities.
- Save / resume at any day boundary, with a checksum that detects tampering.
- Security rating: 5-cell bar before it is a number, 60/30/10 weights, bands at 70 and 40.
- 9 sounds, 7 cues, each >= 6 dB over the bed, mute exactly 0.0.
- Colour: one palette, 95 colours, 17 ramps, every printed pair above a 3.0 luma floor.

---

## 7. WHAT IS OWED BY YOU (nothing can close these without you)

| What | Why it needs you | What to do |
|---|---|---|
| **Look at the monitor** | BUG-170 was my regression. The source proves the order is right now; only your screen proves the card is back. | Press Play. The tube should show the day, the name and the trust bar -- not a pale sheet. |
| **Press CONTINUE and watch the face** | BUG-171 is proven by a gate that walks a full day for 25 seeds, but the gate uses the same reader your desk uses -- your eyes are the independent witness. | Approve a real applicant, press CONTINUE, check the next face is a different person. |
| **Press L once, then the state file** | The page pads are the one fault this round did **not** explain, and I refused to invent a fifth theory for it. | Press **L**, then `HR//0D > Write Runtime State File (while playing)`. Send the file: `asked for letter xN` + `LetterOpen` + the guard line settle it in one read. |
| **A decision on the clipboard** | You described the ID/clipboard design. It is a feature, not a fix, and it needs your yes before it displaces a repair round. | Say "do the clipboard next" and it goes top of v130.47. |

## 8. MY RECOMMENDATIONS, IN ORDER (smallest first)

1. **Do not add a feature until you have played one full day.** The game has 325 green tests and has never been
   played. Every round spent on new systems is a round the pointer could still be dead.
2. **The letter and help pages need eyes before anything else.** They are painted by one producer, checked by
   twelve gates, and unseen. If they are wrong, they are wrong in a way no gate can see.
3. **Then the clip board (v131) and the six-applicant day (v132)** -- those are the two design decisions already
   written down in `docs/89-decided.md`, and they are P1/P2 mechanics, not polish.
4. **Delete the four old zips from this workspace each round.** Hygiene order holds: one round's files live here.
5. **Do not chase the URP Global Settings message.** It is Unity 6 behaving normally.
6. **Keep the Editor open.** Each paste reimports 370 PNGs; a closed editor means the next open reimports them all
   again and you will think it hung.

---

## 9. WHAT IS DELIBERATELY *NOT* BEING DONE

So you can see the shape of the thing and complain about the right omission:

- **No backend.** It is a local single-player game. `docs/09` exists but is parked.
- **No landscape/portrait switch.** 480x270 landscape only (ADR-005).
- **No real-time shadows.** Light is stepped integer ramps on purpose; a blended shadow would stop it being pixel art.
- **No face customisation, no LFS, no Google Docs handoffs.**
- **No seventh phase.** If someone adds one, that is a defect.

---

## 10. HOW THIS FILE STAYS TRUE

At the end of every round I will, in this order:

1. Run the gates. If any is red, this file says **BROKEN** and the round is not over.
2. Move everything that closed into section 4 with its proof, and delete it from section 7.
3. Re-print the phase board with new bars -- never remove a phase, never add one.
4. Add a line to section 2 for **every sentence you sent me**, with what it actually was.
5. Anything still marked **DONE (gated)** goes up on the list of things you have never looked at; that list is
   the debt, and it only shrinks when you send a screenshot.

---

## CHANGE LOG OF THIS FILE

| Round | What changed here |
|---|---|
| v130.40 | Created. BUG-152/153/154 added; the blocker chain written out; 322 CoreTests; P1 step 10 closed. |
| v130.42 | **BUG-161**: the diagnostics file he asked for was itself a compile error, and the gate had been blind to it (`#if UNITY_EDITOR`). Compiles both targets now, editor and player. **BUG-162** the self-check that could not pass. **BUG-163** unread `SaveScene` result. **BUG-164** six files compiled twice. |
| v130.46 | **BUG-170** (mine: the white monitor -- a heal that built a texture and painted nothing into it). **BUG-171** the applicant never changed: `Current` indexed the roster by the 1-based DAY number. **BUG-172** my own state dump was wrong in three of its lines. Zero warnings on both compile passes. |
| v130.45 | **BUG-168** the menu lamp's target measured off the PNG's ink instead of its bounding box. **BUG-169** a builder's binding is not saved with the scene -- one null, four of his six faults (lamp fixture, monitor picture, verdict text, callout text). Two new gates, both negative-controlled, both installed in `Test-ArtPipeline`. Three BOM-less scripts fixed; `Test-Scripts` is now clean. |
| v130.41 | His two reports answered: **BUG-155** (370/370 metas now pin an uncompressed platform override), **BUG-157** (the package `using` that blocked Play mode is gone; the slicer is reflection-only), **BUG-156** (orphan metas), **BUG-158** (the diagnostics file). Three new gates, all negative-controlled. 325 CoreTests. |
