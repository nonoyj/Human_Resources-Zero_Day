# 09 -- WHAT WE LEARNED: the ledger of things that must not happen twice

**What this file is.** Every bug in this project cost at least a day and, more importantly, cost the player's
trust. This is the list of what each one taught, written as a **RULE**, sorted by the symptom you would
actually see. When something breaks, read the section that matches the symptom FIRST -- four out of five times
the answer is already here, and it is here because we paid for it once already.

**How to use it.** (1) Symptom first. (2) The rule. (3) The trap in one line -- the thing that looks safe and
is not. (4) The gate that now catches it. If a new bug has no gate, the fix is not finished: add the gate, then
add the entry here.

**The three sentences that would have prevented half of this file:**
1. *A file is only a source of truth if the build reads that file.*
2. *A check that passes because it never ran is not a check.*
3. *Every number in a comment is a claim; if you did not measure it this round, it is probably stale.*

---

## A. THE BUILD WILL NOT START, OR THE SCREEN IS BLACK

| # | Symptom | The rule | The trap |
|---|---|---|---|
| A1 | `[HR//0D] could not start the game: <sprite> has no frame list in the manifest` (black Game view) | Any sprite a layer draws must have a **manifest entry with a frame list**. Regenerate `unity_sprites.json` after adding art. | The sprite exists, imports fine and shows in the Inspector -- so it looks "done". The manifest is a second file that also has to know. |
| A2 | `could not start the game: sprite ... has 1 frame` for the applicant | The applicant layer must point at a **4-cell strip**, not the single bust | Both files are 192x216 and both look right in isolation; one is an animator source and the other is a still |
| A3 | A prop is invisible in the room | A prop drawn into `backgrounds/office_M0.png` at a row the desk layer covers **does not exist**. Props that stand on the wood must be their own layer, sorted **above** the slab | Same file, same palette, same coordinates -- only the sorting order is wrong, and it is a number in a json |
| A4 | The room is black except the HUD | `GetPixels32` threw because the texture was imported with Read/Write off, and the light pass bailed | It logs a `LogWarning`, not an error; in a busy console it is invisible |
| A5 | Everything draws but the light does nothing | Check the **coordinate space first**: canvas numbers are TOP-DOWN rows; Unity's `Color32[]` is BOTTOM-UP; `desk_layout.json` anchors are **y-UP** | Three conventions in one project. Every one of them has already produced a "light on the ceiling" bug |

## B. THE LIGHT IS IN THE WRONG PLACE

| # | Symptom | The rule | The trap |
|---|---|---|---|
| B1 | The pool lights the wall, not the desk | A screen's light is projected **down onto the surface in front of it**; its centre must be below the desk's far edge and its ry short | A pool centred on the glass looks correct in isolation and is 40 px too high |
| B2 | The pool is a blob with a cyan edge | Light **steps a pixel up its own ramp**. Never blend, never multiply, never tint | Tinting looks better for about four seconds, then it stops being pixel art |
| B3 | The prop facing the light got darker | a) a shadow never covers the flank the source reaches; b) a light with no `Level`/`IsOn` is a decal | `!=` on `Color32` and "everything left of the prop" both shipped a wrong picture |
| B4 | Turning the monitor off changes nothing | Every source needs a **switch** and a test that flips it | The visual difference is subtle at 1x; only the numbers show it |
| B5 | Two lights that should be one room disagree | One list, or a gate that holds two lists together | `LightRig.ForMenu` and `MenuLayout.Lights()` are one room; the gate `menu_lights_are_one_list` exists because they drifted |
| B6 | The shadow is a dark bar up the side of a cup | See `orders/06` section 3: for a light on the **same plane**, the shadow is a flat smear at the foot | Physically the bar is "correct" for an overhead light, and this scene has none |

## C. THE SAME PERSON / THE WRONG FACE

| # | Symptom | The rule | The trap |
|---|---|---|---|
| C1 | Every applicant of an archetype looks identical | A variant is chosen **per applicant** from the run's rng and **stored on the record** | Mapping archetype -> file is the obvious implementation and makes 23 people into 6 faces; it also breaks the one rule the game has (read the tell, not the face) |
| C2 | A face is orange on one side and olive on the other | Every skin tone comes from the `skin` ramp, three **adjacent** steps, value cap 0.42 | `paper`/`warn`/`orange` were convenient names and are 35-50% brighter than any lit face |
| C3 | A face has no shading at all and every `P.ramp(...)` silently does nothing | `P.ramp(name, step)` must resolve against the **material palette**, not the legacy `painterly.RAMPS` table | `'skin_mid'` existed in a comment and in a dict nobody read; the fallback returns step 0 and nothing throws |
| C4 | Hair is a black helmet | Hair is a **ramp** (`hair_0..3`); black/brown/grey are places on it | `void`/`ink` are UI colours; using them for a material is the same bug as C2 |

## D. THE SCRIPT DIED ON WINDOWS (OR ON A DIFFERENT MACHINE)

| # | Symptom | The rule | The trap |
|---|---|---|---|
| D1 | `python.exe : Traceback` before line one runs | **ASCII only.** PowerShell 5.1 reads a script in the ANSI codepage; one UTF-8 arrow in one comment kills the file | It is a *comment*. Comments are supposed to be harmless |
| D2 | `SyntaxError: invalid character` on a smart quote | Same rule. Curly quotes and em-dashes come from copy-pasting prose into code | The editor renders them as quotes |
| D3 | A gate passes locally and fails on the player's box | `PWSH`/`dotnet` paths differ; use the repo's scripts and check `$LASTEXITCODE` | A PowerShell pipeline returns the exit code of the LAST command, so a failed step can vanish |
| D4 | Files differ in name but not in content | A file can be UTF-8 **with BOM** on one box and without on another; byte comparison then fails for a reason nobody can see | Editors add BOMs silently |

**Gate:** `python tools/check_ascii.py` is part of `Test-ArtPipeline.ps1`.

## E. THE EDIT LANDED IN THE WRONG PLACE

| # | Symptom | The rule | The trap |
|---|---|---|---|
| E1 | A function you "added" is not there | After any scripted insert, `grep -n "^def <name>"` **and** run the file | A marker string that appears twice makes `str.replace` land in the first scope, which compiles and is wrong |
| E2 | A constant has two values | Never copy a number out of `LightRig`/`MenuLayout` into another file: **alias it** (`public const int GlassX = LightRig.TubeGlassX;`) | The copy compiles and is right on the day it is written |
| E3 | A test asserts the opposite of the build | When a fact changes, **rewrite and rename** the test; never delete it quietly | `desk_has_no_lamp` was true in v129 and false in v130 |
| E4 | A test asserts a promise nothing can keep | Assert the promise the physics allows: the keyboard takes a whole step, the forms at 237 px take a third | "the tube must floodlight the whole desk" is not a rule, it is a wish |

## F. ARTIFACTS THAT PASS A GATE BUT ARE STILL WRONG

| # | Symptom | The rule | The trap |
|---|---|---|---|
| F1 | A sheet of variants looks like a cast of masks | Look at the **contact sheet**, not just the counts. Every variant, in the real room, on one image | A palette gate checks hue and value, not whether it looks like a person |
| F2 | Brown dither on the wood reads as a stain | Only dither **between adjacent steps of the same ramp** | Any two colours can be dithered; the eye reads the difference in value |
| F3 | A radial halo around a light | Light is a field of steps, not a circle of alpha | A soft radial looks right at 3x and is obviously a gradient at 4x |
| F4 | A `pngcheck`-clean sprite that is the wrong shape | Checks prove constraint satisfaction, never intent | A sprite can be palette-conformant, alpha-clean and a completely wrong drawing |

## G. HONESTY RULES (the ones about the reply itself)

| # | The rule | Why it is here |
|---|---|---|
| G1 | **Never say "fixed" when the player has not tested it.** Say "written, gated, untested by you" | The lamp went out twice; "fixed" was true of the code and false of the room |
| G2 | Quote the command output you actually ran, this turn | A remembered number is a stale number |
| G3 | Never tell the player to re-run "Setup Project" as a fix | It has never been the cause and it costs them 40 minutes |
| G4 | Do not guess a traceback | Ask for the log file, name the path, say which lines matter |
| G5 | "What I did" is **the instructions to the player**, including the PowerShell | The headings describe the reader's actions; this was mis-read twice |
| G6 | Every reply names the phase, the phases left, the steps left in this one | A status that is not stated is a status the player has to reconstruct |

---

## When you are stuck: the order to check

1. **Is the file I edited the file the build reads?** (`Resources/` copies are generated; `art/kit` is source)
2. **Did the check actually run?** (`$LASTEXITCODE`, a printed count, a non-empty log line)
3. **Is the number measured this round?** (render it, or print it)
4. **Is it a coordinate-space bug?** (top-down vs bottom-up vs y-up -- the three conventions)
5. **Is it a second copy of a number?** (alias it, don't copy it)
6. **Did the change land where I think?** (`grep -n`, then run the file)
7. **Is it ASCII?** (the Windows parse gate)
8. **Would a contact sheet show it?** (if yes, make the sheet)

---

## H. v130.1 -- the four the player found in one screenshot (the newest, so read these first)

### H1. TWO GENERATORS, ONE FILENAME (BUG-032)
- **What the player saw:** "Applicant's art seems to have reverted back to the older version."
- **What happened:** `tools/art/make_applicants.py` (old, waist-up with fists on a drawn desk) and
  `tools/art/make_applicant_M.py` (the v127 approved bust) both wrote
  `art/kit/applicants/app_<key>_192x216.png`. In v130 I ran the OLD one to add skin variety to the palette,
  and it overwrote every approved applicant. Every gate stayed green: both painters are palette-clean and
  both produce a valid 4-cell strip.
- **RULE: a file that can be written by two generators has no owner.** When a second generator appears for
  the same output, one of them is retired in the same commit (`make_applicants.py` now refuses to paint and
  prints the survivor's name), and the survivor owns the WHOLE table of what exists.
- **RULE: when the player says "it reverted", believe the words and `git log -p` the binary.** In this repo
  `git log --oneline -- <sprite>` names the commit that changed it; the size and the bbox name the culprit.

### H2. A VARIANT TABLE IS NOT VARIETY (BUG-033)
- **What the player saw:** fourteen "variants" that were one person in fourteen hats.
- **What happened:** the identity table keyed tone to a PLACE on one ramp, and four of the five tones
  collapsed into the same steps -- so every family shared a complexion. Skin variety needs more than one
  ramp (`skin` and `skin2`), and every identity axis (hair colour, style, glasses, beard, tone) has to be
  varied ACROSS the fourteen, not stored per variant and forgotten.
- **RULE: look at the contact sheet, not at the count.** `make_applicant_M.py --contact-sheet` renders all
  fourteen side by side; a count passing is not a cast passing (orders/09 F1).

### H3. FOUR IDENTICAL FRAMES IS A BROKEN MECHANIC (the blink)
- **What happened:** v127 wrote one drawing into all four cells, so the idle did nothing -- and `no_blink`
  (a synthetic that never blinks) stopped being observable at all.
- **RULE: an animation is the only place some mechanics live.** If the four frames are byte-identical the
  test can see it, and there is a gate for it now (`variety_frames_are_not_copies`). Breathing, a blink and
  a fidget are three DIFFERENT drawings, not one picture with a one-pixel nudge.

### H4. A VIEW MAY NOT DEREFERENCE A COMPONENT IT DID NOT CREATE (BUG-031)
- **What the player saw:** `could not start the game: There is no 'SpriteRenderer' attached to the "Lamp"
  game object` -- a black desk instead of the game.
- **What happened:** `LampView.Awake()` did `GetComponent<SpriteRenderer>()`, and the lamp controller was
  added to a GameObject that had no renderer (the fixture was a separate layer). `AddComponent<>` throws only
  for a missing SCRIPT; a missing component is a null, and a null in `Awake` is an exception inside `Start`
  -- which is why the whole desk never built.
- **RULE: a controller is handed what it needs. If it cannot have it, it says so once and does nothing.**
  Use `TryGetComponent`, never a bare `GetComponent` in `Awake`, and `Bind(renderer)` for anything that is
  created by someone else.

### H5. A BUILDER THAT CAN RUN TWICE MUST CLEAN UP FIRST (the three applicants)
- **What the player saw:** three identical applicants side by side in the Game view.
- **What happened:** `Build` only removed a stale `DeskRoot` when it was given a parent. `GameBoot` passes
  `null`, so each Play added a desk next to the previous one -- and the previous one came from the scene
  `HR//0D > Build Desk Scene` had saved.
- **RULE: "build" means "the world contains exactly one of these when I am done".** Find and destroy the
  old root first, in the builder itself, so the editor menu and Play mode cannot disagree.

### H6. A VERSION IS A TAG, NOT A NUMBER (BUG-034)
- **What the player saw:** the block died with `the term '...RUN-v130.1.ps1' is not recognized`, and the
  sha256 printed at the top was the PREVIOUS build's.
- **What happened:** `Build-Bundle.ps1` typed its version as `[int]`, so `-Version 130.1` bound as **130**: the
  new bundle was written to the OLD file name. The player downloaded it, the name matched the name I quoted,
  and the only thing that could tell the difference was the content. My block then looked for a script that
  was not in that zip and produced a filesystem error instead of a sentence.
- **RULE: anything that names a delivery is a STRING.** A version, a tag, a build id -- never an int that a
  binder can round.
- **RULE: the bundle verifies ITS OWN contents before it applies anything.** `Build-Bundle.ps1` now refuses to
  produce a zip that lacks `RUN-v<version>.ps1`, and the handover block opens the zip, looks for its own
  script, and stops with one sentence ("this is not the v130.2 bundle; the file in Downloads is older")
  instead of a stack trace. **A download that is silently the wrong build is the most expensive kind of bug
  there is, because every other conclusion you draw from it is wrong too.**
- **RULE: versioned file names.** `HR-ZeroDay-bundle-v130.2.zip`, never a reused `v130`. Two rounds in a row
  were spent on a stale zip that Windows happily kept under the same name.

### H7. A SCRIPT MUST SAY HOW IT ENDED (BUG-035)
- The player's v130.2 apply worked: `HEAD 7229d9b`, 252 commits, `working tree clean -- files match HEAD
  exactly`. Then the block printed `[FAIL] Apply-Bundle returned 1`.
- **Cause:** `Apply-Bundle.ps1` never set an exit code on the success path, so `$LASTEXITCODE` was whatever
  the last `git` call happened to leave. The caller read that as failure.
- **RULE: every script exits with a value it chose.** `0` applied / `2` applied-but-the-tree-does-not-match-
  HEAD / `1` did not apply. A caller must be able to branch on it, and the number must agree with the
  `[ok]`/`[warn]` lines printed two inches above it. **A message that contradicts its own output is worse
  than no message** -- it teaches the player to distrust both.

### H8. A GATE THAT NEEDS A TOOL MUST SKIP, NOT FAIL (BUG-036)
- `Test-Scripts.ps1` shelled out to `pwsh` (PowerShell 7). The player's machine has only the PowerShell 5.1
  that ships with Windows, so a healthy repo produced `FAIL  Where-Am-I does not survive every repository
  state` -- a red line that says "your scripts are broken" when the truth is "you do not have a second
  PowerShell installed".
- **RULE: locate the tool, fall back to an equivalent, and only then skip -- loudly, in one sentence.** A
  gate that cannot run must never look like a gate that ran and failed. Sixteen PASS lines followed by one
  fake FAIL is the most expensive kind of red.

### H9. TWO COPIES OF A SCRIPT IS ONE COPY THAT IS STALE
- The repo-root `Apply-Bundle.ps1` (the launcher that ships to Downloads) had drifted from
  `scripts/Apply-Bundle.ps1`: 30,010 bytes vs 35,586. `Test-Scripts.ps1` had been catching it -- and saying
  nothing else was wrong -- for several rounds, and I had read it as noise. The player's apply had to print
  `this copy of the installer was out of date -- it updated itself and re-ran`.
- **RULE: a generated copy is checked by the gate that ships it.** `tools/check_powershell_syntax.py` now
  fails when the two files differ, so the drift is caught on my side before a bundle exists, not on his side
  in the middle of an install.

### H10. A PER-FRAME EXCEPTION IS A STATE YOU DID NOT ALLOW (BUG-038)
- The player's console: `ArgumentOutOfRangeException` 486 times, all from
  `ShiftController.get_Current`. `_days[Day][CurrentIndex]` -- and the frame after the last stamp,
  `CurrentIndex == Count`.
- **The bug is not the missing bounds check.** It is that the game spends real time in "nobody is in the
  chair" -- debrief, day summary, ending, a menu over a dead run -- and the reader had no word for it.
  Every CALLER already null-checked; only the reader disagreed with them.
- **RULE: if the game can be in a state, the model must be able to say so.** `null` here is not a
  defensive check, it is the word for a real state. And write the 14 tests that were reading `Current`
  after `Submit` against the same rule -- a test that needs a stale reader to pass is not a test.

### H11. CONTRAST IS MEASURED, NOT EYEBALLED (BUG-039, BUG-040)
- Two reports in one round: a **magenta Continue pad** and **"texts are hardly visible"**. Both were colour
  keys nobody had checked against the palette:
  `cyan_3`/`cyan_4` did not exist (the ramp stopped at 2), and a stamp pad's label was `void` (luma 0.03)
  on `cyan_1` (0.35) -- a 0.03 gap on the one surface the player looks at most.
- **RULE: every string that names a colour is a lookup that can fail, so it is TESTED.** One test walks the
  three fill tables and asserts the key exists; another asserts a >= 0.30 luma gap between a label and the
  fill it sits on, for every (object, state) pair. `Disabled` is exempt on purpose: grey means dead.
- **RULE: a shadow that only appears next to its own ink is not a shadow.** Over a dark room, a 5x7 glyph
  needs a dark CELL under it, not an outline.

### H12. "CENTRED" IS A COORDINATE (the wall clock)
- The clock was at x 388 with a note saying it was "clear of the tube's top edge". The monitor is mounted
  on that same wall and its body runs 268..454: the clock was behind it. Being clear of an edge in one
  axis says nothing about being visible.
- **RULE: a thing the player must read has a test that reads its position from BOTH files that own it**
  (the painter's constants and the view's), asserts they agree, and asserts the space in front of it is
  empty. `the_clock_is_not_under_the_monitor`.

### H13. A KEY THE PLAYER ASKED FOR IS A FEATURE, NOT A DISCOVERY
- The player asked "How to turn on the monitor." The brief from v130 said the monitor must light the desk
  *when turned on*; the tube's state was entirely automatic, so the one switchable light had no switch.
- **RULE: if the brief says the player turns something on, there is an input that turns it on, and it is in
  the same place as the object** (a tap on the glass) as well as on a key.

### H14. A FILE THAT EXISTS IS NOT A FILE THAT IS CURRENT (the old applicant)
- The player, twice: "the applicant is only a one person now, but its the old art". The frame extractor cut
  each animation frame ONLY IF THE FILE WAS MISSING. Fifty-six frames existed, so fifty-six were skipped,
  on every run, for weeks -- while the gate printed "all animation frames exist in both mirrors". The game
  draws those frame files, never the strips, so the person on his screen was a version we had replaced six
  rounds ago, and every appearance/variety test we owned was testing the strips instead.
- **RULE: a generator that skips work because the OUTPUT exists must compare CONTENT.** "Present" is not a
  state worth asserting, and a suite that only asserts presence keeps saying PASS after the product is wrong.

### H15. A CONTROL WITH NO ACKNOWLEDGEMENT IS A DEAD CONTROL
- The player: "nothing pops out when the lamp is clicked". The click DID work: the room rebuilt and the warm
  pool went out. He could not see it, because the only change was a slightly lighter room and a 56x132 sprite.
  A switch whose whole visible effect is the thing it switched is invisible when the switched thing is small.
- **RULE: every prop click emits something the player can see from where the pointer was** -- a flare, a
  movement, a change of state drawn large. "It works" and "it looks like it works" are one requirement.

### H16. A LIGHT UNDER ONE RAMP STEP IS NOT A LIGHT
- Three sources in the game room were measured this round: the lamp at 0.4 steps, the clock at 0.3, the lamp's
  pool at 0.5 (16 % of pixels lifted, dithered). The renderer FLOORS the integer part of the light and dithered
  the remainder, so a source under 1.0 shows, at most, one pixel in thirty-two. The player's sentence -- "make
  everything that produces light actually make it visible that it produce light" -- was, literally, arithmetic
  he could not see.
- **RULE: every light in a rig is at least ONE whole step on the object it exists to light, and the gate asks
  that object, not the source's own centre.** `every_light_lands_on_its_neighbours`.

### H17. TWO LISTS OF ONE SCREEN WILL DISAGREE, AND THE PLAYER WILL PRESS THE ONE HE CAN SEE
- The front door painted its rows from `MenuScreenText.Root` and acted on them from `MenuRules.Root`. On a
  first-run profile (no CONTINUE) the painter still drew five rows: index 1 was NEW SHIFT on the glass and
  FIELD MANUAL to the game. The player's report -- "Clicking new run does not do anything" -- was exact.
- **RULE: a screen with two row models has a test that walks BOTH and compares label, action and order.** If
  the paint can drift from the action, it drifts in the state nobody booted.

### H18. A LIT TEXTURE IS NOT A LIT SCREEN
- Four rounds of "the objects do not change" were spent tuning the strength of a light whose maths was already
  moving 57 % of the desk's pixels. The bake was fine; the PICTURE was never drawn. `Sprite.Create` returns a
  sprite, not a promise: anything that later assigns `renderer.sprite` orphans it, and a `Texture2D` has no way
  to know it is no longer visible. Write into the texture, keep the renderer, and re-attach.
- The corollary is the gate: a bake must say WHO it landed on. `[HR//0D] the lamp's light baked 4 surface(s):
  KeyBoard, Forms, Cup, Desk` is worth more than any assertion, because the player can read it and I cannot.

### H19. MEASURE THE COMPLAINT IN THE PLAYER'S GEOMETRY, NOT MINE
- "The main monitor must light the surrounding objects." I had put the tube's source in the middle of the
  glass -- the intuitive place, and 98 px up the wall from everything it was supposed to illuminate. A light's
  source belongs where the light LANDS. Re-centring it on the desk moved the keyboard from 0.00 to +1.96 ramp
  steps, and no amount of brightness would have fixed a source in the wrong place.
- So the gate is written in his sentence: with the tube ON each object on the menu's desk must gain at least
  one whole ramp step FROM THE TUBE ALONE, and lose it when the tube switches off.

### H20. ONE PRESS MUST BE ONE EVENT, FROM WHICKEVER OF THE TWO SYSTEMS DELIVERS IT
- The K key felt random for a round because the router was reached twice per click -- legacy `Input.mousePresent`
  and the Input System both deliver. Debouncing inside a toggle handler is a patch; the guard belongs at the
  router's front door, so every switch built later inherits it.

### H24. A HASH IS ONLY A CHECK WHEN IT IS INSIDE THE THING IT DESCRIBES -- AND A PASTE THAT CLOSES ITS WINDOW HAS NO RESULT
- Two rounds shipped a `$want` hash that could never pass, because a zip cannot contain its own hash and
  re-stamping the loose copy changed the zip again. The answer is not "check it by eye" but the placeholder
  trick: write 64 zeros, hash the archive, replace the zeros. Both strings are 64 characters, so the
  archive's bytes are still the bytes that were hashed -- and the build READS THE STAMP BACK OUT to prove it.
- And the player pasted a block that worked and then closed the window it ran in: "The powershell automatically
  closes after pasting this command." Work belongs in a window started with `-NoExit`, and the RUN script
  holds itself open with a `Read-Host` so a crash cannot take the log with it. Evidence you cannot read is
  not evidence.

### H25. A LIGHT THAT CANNOT REACH THE OBJECT IS NOT DIM, IT IS ABSENT -- AND A CEILING HIDES THE SECOND LIGHT
- The lamp "did nothing" for four rounds. Measured at last, in ramp steps gained at the pixel each prop is
  drawn on: mouse +1.14, wood +1.71, **mug +0.00, forms +0.00, keyboard +0.00**. The pool was 100 px wide
  around a fixture at x 444, so it started at x 344 and three of the four objects the player was told to watch
  were outside it. No brightness would ever have fixed that.
- The other half was an invisible ceiling: `LightAt` floors at 3 steps, and the tube alone put the wood at 2.9.
  Every pixel that had already pinned could not record the lamp switching, so the SECOND practical was being
  drowned by the first. Whenever a room's total sits near the ceiling, a switch in it cannot be seen.
- Measure a light at the object, never at its own centre, and leave headroom under the ceiling for every
  switch the room carries.

### H26. A GLOW HAS NO COLOUR OF ITS OWN IF YOU MULTIPLY IT BY WHITE
- The lamp's halo was built palette-correct out of `amber_4/3/2` and then drawn with `color = white` under a
  0.90 -> 1.00 scale ramp: washed out, and moving so little that it read as "a small brightening in the
  middle". The player's words were "it still covers its background instead of being a light". Anchor an
  emitter's glow at the MOUTH the light leaves from, keep the steps in the texture, and make the switch a
  switch.

### H27. COUNT THE NOUNS THE PLAYER NAMES, AND MEASURE A LIGHT WITH THE OTHER LIGHT OFF
- Four rounds of "the lamp lights only its background" survived because the read-out answered a different
  question: `the lamp's light lands on N of them` counted BAKED SURFACES, and the tube bakes them, so the
  number grew when he pressed T and named nothing he could see. A prop is painted INTO the slab; it is not a
  surface. The gate and the console line must both speak in objects, at the pixel each object is drawn on.
- And with `Levels = 3`, a difference measured while another light is on can be eaten by the clamp: the mouse
  read +1.7 and the mug +0.9 -- two very different lights -- and both printed "2", so `light_falls_off_with_
  distance` called the lamp a wash while the light had a real distance. Switch the other light off before
  comparing two ends, then switch it back on to check the switch is still visible.
- A preview that has only ONE light in it can never show a bug about which light is on. `preview_screenlight.py`
  took a single `--state`; it now takes `--tube` and `--lamp`, and renders lamp-OFF over lamp-ON so the
  difference is the picture.

### H28. A LEDGER OF BUGS IS NOT A DESIGN AUTHORITY -- AND A FEATURE SPEC IS NOT A DELIVERY
- The player said, twice now: *"You've forgot to read the MUST READ files and didn't follow structure."* Both
  times the cause was the same: I read the parts of `orders/` that related to the thing in front of me (the
  bug log, the art rules) and skipped `00-READ-FIRST` -> `CHECKLIST` -> `02-report-format`. The ledger tells
  you how not to repeat a mistake; it does not tell you what shape a reply has.
- The checklist is cheap and it is the only thing that keeps the four headings and the paste block present.
  Walk it before writing, not after.
- And the corollary for NEW work: a design spec is a file in `docs/`, and it is not delivered until the two
  files that govern every future round -- `orders/05-phases.md` and `orders/04-IMPORTANT-MEMORY.md` -- name it.
  A spec nobody's checklist points at is a note to myself.

### H29. A GATE THAT COUNTS THE WRONG THING IS A LIE WITH A GREEN TICK -- AND AN INVARIANT WITH A NUMBER IN IT IS A DECISION
- v130.16 added a fifth `AlertKind`, and `CheckAlertsAreTheFourDecidedKinds` failed immediately with
  "there are 5 alert kinds, not the four agreed". That is the gate working: the count was asserted rather than
  derived, so adding a kind had to be a DECISION with a reason, not a side effect of a new switch case.
- The same file then had `a.Severity >= 1 && a.Severity <= 3`, which is the kind of range that gets widened
  by whoever is in a hurry. It was widened, in the same commit, and the next line asserts the new ceiling
  ("containing a person is not the loudest alert in the game"). **When you widen a bound, add the assertion
  that the new extreme is reachable and is the extreme** -- otherwise the next change has no ceiling at all.
- And the corollary from the mechanic itself: the grey pad and the scoring rule both refuse a blind contain,
  because a control that refuses and a rule that refuses are two promises, and only one of them can be tested
  headlessly. Build both, then test the one that cannot be seen.

### H30. ONE BUNDLE, ONE READ-ME, ONE HANDOVER PAIR -- IN THE WORKSPACE
- By v130.16 the workspace held six rounds of `RUN-v1xx.ps1` / `PASTE-v1xx.ps1`, three bundles, three read-mes
  and a stale `README-drive.txt` from v130.9 whose "how to apply" pointed at a version four rounds old. Every
  one of them was a document that could be opened by mistake and followed.
- The player's instruction: *"remove old unnecessary files or transfer important ones on the drive"*. Drive is
  the archive and it has ids; the workspace holds only what we are working on. Before a build, `ls *.zip` and
  `ls orders/*.ps1` should each return this round's files and nothing else.
- A stale handover is worse than a missing one: a missing script is obviously missing, and a v130.9 script
  with a v130.16 bundle in Downloads will happily apply the wrong tree.

### H31. A NEW OBJECT HIDES IN A TEST SUITE THAT NEVER PUTS IT IN A LIVE STATE
- The CONTAIN pad passed `every clickable object has a key` on its first run, and that gate had not tested it
  at all: `States()` never set `EvidenceOpen`, so the pad was grey in every state the coverage loops walked,
  and `if (!o.Clickable) continue;` skipped it every time. A green tick, honestly earned, about nothing.
- The fix is a STATE, not an assertion: three new entries in `States()` (evidence open / hovered / armed) put
  the pad in front of every existing coverage gate at once, and `ActionFor` gained `C`. It failed immediately
  -- a real keyboard gap, since `GameInputRouter` had no `cKey` handler.
- So: when you add an object, the first question is not "does it work" but **"which existing gate would have
  caught it if it did not"**, and if the answer is "none, because it is never live in the fixtures", the
  fixture is the bug. Add the state before adding the test.
