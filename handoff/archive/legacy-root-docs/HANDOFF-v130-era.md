# HR//0D -- working state

> **Historical handoff warning:** this file is a v130.29-era snapshot, not the current installed-project state. Use `docs/95-THE-ASKED-FOR-LIST.md` for requested work, `orders/05-phases.md` for the standing eight-phase plan, and `docs/mobile-polish-batch-map-research.md` for current mobile-polish evidence. Reconcile runtime/apply status only against the latest user HANDOVER; never assume the code/build described below is current.

**One page. If you read only one file, read this one.** Updated 2026-11-25 (bundle **v130.29**,
`main` = `front-end` = this round's commit).

> **Three files outrank this one:**
> `AGENTS.md` -- the rules an AI agent must follow (gates, the replace rule, the contracts, the work queues).
> `docs/80-COMMAND-BOOK.md` -- **every command, verbatim** (bundle, push, Unity, gates, art pipeline).
> `docs/90-bug-log.md` -- every failure and its *class*. If your bug is not in there, add it.

## Current v156 handoff note (2026-11-25)

The current source extends v155 with the world-tap dispatch fix. User CoreTests reports `ALL TESTS PASSED` and the Unity Play screenshot confirms an applicant body hotspot callout. The v156 report names the source trace, test and evidence limits. BuildVersion is 156; the v156 official bundle is being prepared from this source. This does not verify the Step 5 skin-band claim, Android-device scale/touch, or the user-side `check_menu_copy` gate.

---

## What this is

*Human Resources: Zero Day* -- you are an HR screener on a deadline, interview applicants, and decide who
is a person and who is a synthetic. 480x270, Unity 6, painterly pixel art. **It ships on a phone.**

- Repo root: `C:\users\user\HR-ZeroDay` - Unity project: `unity\`
- **From here on: `git pull` / `git push`. Bundles are only for a machine with no clone.**

---

## Current state

**v130.29 is the build to play.** The player reported (v130.28's build):

| his words | bug | what was wrong | what it does now |
|---|---|---|---|
| (the blank cream page, second screenshot -- 381,150 px, 0 ink, identical to the first) | BUG-111 | the letter painted into its own `SpriteRenderer`; the help page on the same screen, painted into the HUD's texture, was perfect | `LetterView.Paint` fills the HUD's buffer; the letter owns no texture and no sprite; a gate fails if it ever gets one back |
| "We have no actual button to the letter? Don't forget this is a mobile game" | BUG-114 | the LETTER plate became CLOSE FILE in the same rect the moment the page opened, and the page's way out named three KEYS | NEXT and PREV pads on the sheet's bottom-right corner (392,240 / 428,240), dead-and-grey where they cannot act; one `LetterTurn(delta)` behind both pads and keys |
| the log's red line on a green build | BUG-115 | the handover script searched for a string the fix's own comment quotes | it matches the code, not the comment |

---

## What this is

*Human Resources: Zero Day* -- you are an HR screener on a deadline, interview applicants, and decide who
is a person and who is a synthetic. 480x270, Unity 6, painterly pixel art. Windows.

- Repo root: `C:\users\user\HR-ZeroDay` - Unity project: `unity\` - Remote: pushed, `main` at `93ab085`
  (v130.28)
- **From here on: `git pull` / `git push`. Bundles are only for a machine with no clone.**

---

## Current state

**v130.28 is the build to play.** It fixes three presses that did not do what they said, all of them the
player's own words:

| his words | bug | what was wrong | what it does now |
|---|---|---|---|
| "I can't click read letter" | BUG-111 | the letter page's failure path asked the same glyph painter, with the same missing glyphs, to print its own error; it returned null and the texture was never written, so the sheet stayed blank cream | `LetterView.FailurePage` draws the failure from numbers -- fill, rule, crossed band -- touching no glyph, and the page reports -1, not 0 |
| "Pressing F only makes the monitor flicker" + the CRT printing `> READ LETTER` | BUG-112 | the tube's prompt read as a button, and a tap on the glass ran `ToggleMonitor` -- the power switch | the prompt reads `L OR LETTER PLATE`, and a tap on a lit tube with a readable letter opens the letter; F and the tap still switch the tube when there is nothing to read |
| "I can't click help" | BUG-113 | `HelpVisible` was written by three call sites and read by no painter: HELP greyed the desk and showed the desk | `Game/Desk/HelpPage.cs`: two sheets, 31 cols x 11 rows at 2x, each ending in its own key row, owning the screen while up; `H`/`ESC`/`X` leave, `A`/`D` turn |

---

## What this is

*Human Resources: Zero Day* -- you are an HR screener on a deadline, interview applicants, and decide who
is a person and who is a synthetic. 480x270, Unity 6, painterly pixel art. Windows.

- Repo root: `C:\users\user\HR-ZeroDay` - Unity project: `unity\` - Remote: pushed, `main` at `65acf92`
  (v130.27)
- **From here on: `git pull` / `git push`. Bundles are only for a machine with no clone.**

---

## Current state

**v130.27 is the build to play.** It fixes the two faults behind "Clicking the Letter fills the screen with
white with no way out": the page was rasterised at the CRT's 1x scale onto a full-screen texture (5 px glyphs =
a pale wash) and it printed no key for leaving it. The letter now prints at 2x -- 14 px cells, 20 px lines,
31 columns, 11 rows -- through the same `TextPanel` painter everything else uses, and its last row reads
`X OR ESC: BACK TO THE DESK` (or `X DESK  A PREV  D NEXT  1/3` when it has sheets). BUG-109, BUG-110,
`docs/90-bug-log.md`.

**(Historical, v125.1.)** v125 was tested on the machine and reported four real failures, all fixed
here: the art gate did not PARSE (a `try` I left unclosed in `Test-ArtPipeline.ps1`), the tube could not read
the room (Read/Write was off on the backgrounds), the tube's light was baked into the wrong renderer, and the
lamp's pool was centred on the FLOOR. The palette's alias table is now APPLIED to the art, not just written
down. See `docs/89-v120-room-and-hud-spec.md` #9.

**The v120 look is in**: one palette (the desk's kit colours are aliases onto the front door's ramps), a
wide window with an empty centre opening that the applicant stands inside, a lamp that lights the desk
instead of the wall, and a tube that is genuinely ON -- it lights the desk, the props and their shadows.
**Playable.** Press Play in an empty scene and `GameBoot` builds the desk. Interview -> read the letter on
the CRT -> inspect artifacts -> stamp -> day summary -> after-hours sweep.

| Gate | Command | Status |
|---|---|---|
| Headless tests (**293**) | `dotnet run --project tools\CoreTests` | pass |
| **One palette** (v120) | `python tools\art\art_palette.py --check` | `PASS: one palette -- 74 colours` |
| Art + stub + layout gate | `.\scripts\Test-ArtPipeline.ps1` | OK |
| Script health | `.\scripts\Test-Scripts.ps1` | healthy |
| **Unity will compile** | `dotnet build tools\UnityStubs\CompileCheck.csproj` | succeeded |
| **The COMMIT works** | `python tools\verify_fresh_clone.py` | PASS |

**Pushing.** `Apply-Bundle.ps1` rebuilds `.git` from `history.bundle` (fresh `git init`, refs moved by hand --
that is what stopped BUG-021), so a bundle-installed copy has **no upstream**. `git pull`/`git push` then
stop with *"The current branch main has no upstream branch"*. Fix it once per copy, and let the script do
the ordering:

```powershell
.\scripts\Push.ps1                       # fetches, checks it is a fast-forward, pushes, sets upstream
.\scripts\Push.ps1 -Message "fix: ..."   # commit everything first, then the same
```

**Order matters: push first, update from a bundle second.** `Apply-Bundle ... -Clean` replaces `main`
with the bundle's history, so a push after an update needs a force -- and the script refuses to ever force.
It also refuses for real divergence and tells you to `git pull --no-rebase`.

**Unity does not have to be closed.** Replay after an update = **Stop, then Play**. Editing in Play mode and
expecting the change to stay is the mistake; Unity throws Play-mode edits away, which is what makes the
relaunch feel necessary. `HR//0D > Open Game (play)` opens/boots the scene without a click, and
`HR//0D > Reload Art Kit (open editor)` re-publishes art under a running editor.

The last one is the one that matters most: it exports `HEAD` with `git archive` into a temp folder and runs
every other check **inside it**. Six boot failures in one day were all the same shape -- a check that read my
working directory while you ran the commit. It must be green **after** committing, and before any bundle.

---

## The five things that have cost the most time (all fixed, all guarded)

1. **A stub that lied.** `sortingOrder` was added to the `TextMesh` stub to silence an error. The gate went
   green; the editor went to Safe Mode. Rule: `tools/UnityStubs/ASSEMBLY-RULES.md`. **Never add a member to
   a stub to make the gate pass.** A guard now fails the gate if `sortingOrder` reappears on `TextMesh`.
2. **Package namespaces in engine stubs.** `UnityEngine.EventSystems` in `UnityStubs.cs` -> CS0234 -> Safe
   Mode. Package stubs live in `InputSystemStubs.cs`, compiled only by `tools/`, never by Unity.
3. **The menu ritual.** You do not need `HR//0D` to play. Press Play. The menu is for when art PNGs changed.
4. **Closing Unity to apply a bundle.** No longer needed; the `.git` swap retries instead of failing.
5. **My commands being wrong.** The zip is in `Downloads`; `Open-Game.ps1` ships *inside* the bundle so it
   cannot be run before the apply. `docs/BUNDLE-WORKFLOW.md` now has the two commands, in order, plus a
   symptom -> cause -> fix table.
6. **Shipping a bundle without the art the game reads.** `.gitignore` excluded
   `unity/Assets/Resources/Art/` as "derived", but `Resources.Load` cannot see outside a `Resources`
   folder -- so every bundle was missing the 85 files the game actually loads. It is committed now and the
   gate enforces it. **Before any "just press Play", ask what the runtime reads and whether that file is
   in the thing being shipped.**

---

## Art direction, in force

Painterly busts for the whole game; the flat neon look is **only** the after-hours sweep. Palette locked --
no new colours. Full state, including **everything already tried and failed**, is
`docs/ART-DIRECTION-STATE.md`. Read it before changing the face.

Cast: 7 humans + 7 synthetics, three women per side. Frame 192x216, 4 frames, never resize.

---

## Layout of the things you will actually open

| Path | What it is |
|---|---|
| `unity/Assets/Scripts/Core/` | pure C# rules: shift, scoring, sweep, paperwork, tell catalog |
| `unity/Assets/Scripts/Game/` | Unity layer: desk scene, input, HUD, interaction |
| `tools/art/make_applicants.py` | the applicant generator (v10) |
| `tools/art/painterly.py` | ramps + painter used by everything |
| `tools/art/make_sweep.py` | the flat sweep floors |
| `tools/art/check_proportions.py` | the structural gate that catches floating heads |
| `tools/CoreTests/` | 96 headless tests |
| `tools/UnityStubs/ASSEMBLY-RULES.md` | **read before touching a stub** |
| `docs/15-art-bible.md` | palette + style law |
| `docs/90-bug-log.md` | every failure and its cause, BUG-001...043 |
| `docs/BUNDLE-WORKFLOW.md` | how to take an update |

---

## What is next, in order

1. **The sweep scene.** Art exists (`art/kit/sweep/`), the rule exists (`Core/Rules/Sweep.cs`, tested),
   nothing spawns them. This is the next playable chunk.
2. **Faces at 3x.** Waiting on the player's verdict after playing v10. The likely fix is a larger dedicated
   portrait for the letter page; the desk keeps the bust.
3. **Sweep copy.** The 7 trace strings are BE2 placeholders.

---

## Handover -- 2026-11-27, the point where work stops for a while

**Where `main` is:** `46d9206`, `v106` bundle built, all five client gates green and the backend's 22
contract tests green in the same tree. Nothing is half-applied and no work is stashed.

**What is finished.** P1 8/10 - P2 9/10 - **P3 10/10** - P4 8/10 (save, resume, endings, intro slot, the
room and its cues) - P5 0/8 - P6 0/8. Roughly **57 %**, and the finished parts are the parts that make the
game a game.

**What is deliberately not started.** Faces and overall look (P5), the Android build and QA matrix (P6),
DISPATCH's spoken intro (v107 -- needs BE2's clips, decision already made in ADR-009).

**What the next session should do first.** `docs/85-rest-stop.md` names the exact restart order, so a
fresh agent or a tired human does not have to reconstruct it.

**What the team can act on now, independently of us:**
- backend: its work queue is in `backend/README.md` and `AGENTS.md` #5 (storage -> rate limits -> ops -> purge
  -> deploy -> soak -> OpenAPI).
- content: `content/intro/intro_01.json` is a placeholder with a shape; the words are theirs
  (`handoff/2026-11-27_agent-to-BE2_intro-slot-ready.md`).
- art/audio: `python tools\art\replace_assets.py --list`, then drop files into `tools/art/incoming/`.
  Replacements are pinned, so a generator run will not revert their work.
