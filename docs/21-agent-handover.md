# 21 -- THE HANDOVER: everything a new agent (or a new backend model) must know to continue this project

**Status:** v130.16. Written because the player asked, on 2026-11-30:

> "we must push to the backends ai what they will have to do now and everything we did"

**How to read this.** If you are an AI model picking this project up cold: read this file top to bottom, then
read `orders/00-READ-FIRST.md`, `orders/CHECKLIST.md` and `orders/09-what-we-learned.md`. Then you may work.
This file is a *copy* of the facts -- the repo is the source of truth, and where they disagree the repo wins
and this file is wrong.

---

## 1. What this is

**Human Resources: Zero Day** (`HR//0D`). A 480x270 pixel-art game about being the last human screener at a
company staffed by synthetics. You sit at a desk; applicants arrive; some are machines; you stamp APPROVE,
REJECT, or (since v130.16) **CONTAIN**. Five days, one verdict.

| | |
|---|---|
| Repo | `https://github.com/nonoyj/Human_Resources-Zero_Day.git` |
| Working branch | **`front-end`** (`main` is only moved when the player says so) |
| Stack | Unity 6 (6000.3.29f1, URP 2D) + pure-C# core + Python generators + gate scripts |
| Canvas | 480x270, PPU 16, landscape, integer scaling only |
| Palette | 95 colours, 17 ramps, `art/kit/palette.json`; alpha is 0 or 255 |
| Player's machine | Windows, PowerShell 5.1/7, no Unity CLI, no Pillow, no pwsh 7 sometimes |

## 2. The rules of engagement (these cost the previous agent days)

1. **Read `orders/` before every reply.** The player has said *"You've forgot to read the MUST READ files and
   didn't follow structure"* twice. `00-READ-FIRST` -> `CHECKLIST` -> `02-report-format`, every time.
2. **The four headings, spelled exactly:** `What I did` (= instructions FOR THE PLAYER, including the
   PowerShell block) / `What you did` (= the player's words) / `What to expect` / `What's next`.
3. **Every reply names the phase**: current phase, phases left, what is left in this one (`orders/05`).
4. **The verdict that matters is the player's eye on a Play-mode screenshot**, never a green gate.
5. **No claim of "works" without a render or an executed check**, and quote the output.
6. **Copy the menu's art by CALLING its functions** (`make_menu_room.*`), never by drawing a similar thing.
7. **Never guess.** Measure, then say the number.
8. **Root cause over patches.** Nine rounds were spent tuning a light whose actual fault was texture
   compression (BUG-092, `orders/09` H27).
9. **Nothing merges to `main` until the player says so.** Only `front-end` moves.
10. **Bundle zips:** `Build-Bundle.ps1 -Version 130.16` -- no `v` prefix, `[string]` not `[int]`.

## 3. What is BUILT (with the gate that proves it)

Everything below is on `front-end` and green on the player's own machine (`gate-v130.15.log`).

| Mechanic | Where | Gate |
|---|---|---|
| Desk, 9 hotspots | `Game/Interaction/HotspotHitTest.cs` | `all 9 hotspots resolve where the art draws them` |
| CRT card on the glass | `Game/Desk/MonitorScreen*.cs` | `glass grid is 25x11 characters` |
| Letter + 5 flags + scoring | `Game/Desk/LetterView.cs` | `a right flag pays (+4 trust), a wrong one costs (-6)` |
| Stamps, reasons, trust | `Core/Rules/ScoringService.cs` | `Scoring_correct_reject_right_reason` |
| Shift clock (180 s, reads at 1/4 speed) | `Core/Data/ShiftClock.cs` | `4 s of wall time costs 1 s of shift time` |
| 5-day arc, 3 endings, save/resume | `Core/Data/ShiftController.cs` | `twelve perfect runs all reach day 5` |
| Security rating + 5 alert kinds | `Core/Rules/SecurityRating.cs` | `five alert kinds, ... a contained person loudest` |
| After-hours sweep | `Core/Rules/Sweep.cs`, `SweepScript.cs` | `one trace per synthetic hired: 1/2/3` |
| Day -> dusk -> night | `Core/Rules/Daylight.cs` | `rooms go L0 day -> L1 dusk -> L2 night` |
| Several lights + cast shadows | `Core/Rules/LightRig.cs` | `the lamp lands a whole step on every prop at the pixel it is drawn` |
| Wall clock | `Core/Rules/RoomClock.cs` | `clock_hands_fit_the_face` |
| **CONTAIN verdict** | `ScoringService.EvaluateContain`, `HudRules.HudId.Contain` | 6 new gates, section 4 below |
| **Applicant variety** | `Appearances.Pick` | `the_cast_wears_more_than_one_outfit` |

**238 -> 248 tests**, all passing.

## 4. What v130.16 added, in numbers

| Claim | Measured |
|---|---|
| a contain needs evidence | the pad is `Disabled` and `Hit()` returns null until a surface is opened |
| a contain pays more than a reject | **+6 vs +4** trust |
| a blind contain is refused by rule | **-4**, and it does not count as a contain even when the guess was right |
| containing a person is the worst result | **-10** trust, alert severity **4**, and it replaces the best ending line |
| it costs a scan | out of the existing 2/day `MetadataScan` budget; the other two tools are untouched |
| the pool shrinks | 3 contains leave 9 of 12 |
| the ramp is a ratchet | counts successful contains only, never falls, caps at 3 |

Files touched: `Enums.cs` (`Decision.Contain`), `ScoringService.cs` (`EvaluateContain`),
`SecurityRating.cs` (`AlertKind.HumanContained`, severity 4, -10), `RunLedger.cs` (`Contained`,
`PeopleContained`, `EvasionLevel`, `PeopleContainedLine`, verdict override), `HudRules.cs` (`HudId.Contain`,
`ContainX/Y/W/H`, `HudModel.EvidenceOpen`, colours `synth` / `synthdim` / `signal`), `DeskBootstrap.cs`
(`Contain()`, `EvidenceOpen`), `DecisionInputController.cs` (`Contain()`), `GameHudObjects.cs` (action +
model), `tools/CoreTests/ContainTests.cs` (new, 6 gates), `SecurityTests.cs` (4 -> 5 kinds).

## 5. What is NOT built (do not claim otherwise)

1. **P7 step 7.6's generator half.** `EvasionLevel` is derived and gated, but `ApplicantGenerator` does not
   read it yet. Level 3 cannot produce a counterfeit tell today. This is the next code step.
2. **P7 step 7.7.** No `Teachings.cs`, so the day summary prints no debrief line yet.
3. **P1: audio hooks, Android build.** The oldest untouched items, now three rounds old.
4. **`main` has never been moved.** `main` == `b468bd6`; `front-end` is ahead of it by 30+ commits.
5. **Day -> dusk -> night paints.** The rule exists; the three background paintings do not.
6. **The consent screen, the Field Manual, store assets, the QA matrix.** P6.
7. **`menu/clock.png` is not blitted by `BuildRoom()`.** Named in `orders/05` so it is not lost.
8. **The 1 ERROR in the player's Unity status bar** has never been seen. Only his log can show it.

## 6. What to do next, in order

1. **P7.6, the generator half.** `EvasionLevel >= 1` biases tell selection toward file/metadata tells;
   `>= 2` toward contradiction tells; `>= 3` may attach ONE artifact of a category that contradicts the
   applicant's truth to a HUMAN. Narrow `I5_humans_never_carry_hard_tells` to `level < 3` **in writing** and
   add `level_3_can_produce_a_counterfeit_tell`. Do not loosen the invariant silently -- it is the game's
   central promise that a human is never a trap before level 3.
2. **P7.7, the debrief table.** `Core/Data/Teachings.cs`: one line per (tell family, verdict), printed on the
   day summary. The 13 rows are already written in `docs/20` section 8 -- use them verbatim.
3. **The HUD study's order list** (`docs/19` section 4): flag tabs as a wall card index first; it is what
   makes visual room for the third pad, which now exists.
4. **P1: audio hooks and the Android build.** They have waited long enough.
5. Then P6: QA matrix, signing, store assets, consent screen, Field Manual, the two missing endings.

## 7. Traps that have already bitten (read `orders/09` for the full list)

* `textureCompression: 0` must be in every sprite `.meta` or Unity block-compresses the dither and the light
  silently skips those pixels (**BUG-092**, nine rounds).
* `desk_layout.json` anchors are **y-UP from the BOTTOM**; canvas rows are **top-down**; `Color32[]` is
  **bottom-up**. Three conventions, every one already produced a bug.
* `Dictionary.ContainsKey(null)` throws; `Check(...)` does not exist in `ManifestBridgeTests.RunAll()`.
* The build reads `Assets/Resources/...`, not `Assets/Art/...`; both copies of every `.meta` must agree.
* `PASTE-vNNN.ps1` must keep `$want = ''` (the two-variant rule, BUG-049); the build enforces it.
* A gate that cannot run must **SKIP, not fail**; the player's box has no Pillow and often no pwsh 7.
* Colour keys that do not exist in `palette.json` paint **magenta**, one warning per frame. There are 9 keys;
  `signal_1` is NOT one of them (the ramp is `signal` / `signaldim`).
