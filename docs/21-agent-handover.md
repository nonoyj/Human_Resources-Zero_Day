# 21 -- THE HANDOVER: everything a new agent (or a new backend model) must know to continue this project

**Status:** v130.24. Written because the player asked, on 2026-11-30:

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
| Working branch | **`front-end`**; `main` is moved ONLY on the player's explicit request, by fast-forward, through `scripts/Merge-To-Main.ps1` (v130.24: the player asked, so `main` now equals `front-end`) |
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
| **CONTAIN verdict** | `ScoringService.EvaluateContain`, `HudRules.HudId.Contain` | 6 gates, section 4 below |
| **The night shift (rule)** | `Core/Rules/IncidentRules.cs` | 7 gates: six nights, three answers, one right |
| **The cost of containing a person** | `RunLedger.TrustRuin / RelationshipRuin / FloorPenalty` | 2 gates; permanent, no refund |
| **The night, on screen** | `Game/Desk/IncidentCard.cs`, `HudId.Answer1..3` + `Hint` | 6 gates: card off the glass, three rows, labels, copy, clock, manual |
| **One wrap** | `Core/Rules/TextWrap.cs` | 2 gates; five old wraps deleted |
| **Applicant variety** | `Appearances.Pick` | `the_cast_wears_more_than_one_outfit` |

**238 -> 268 tests**, all passing.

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

## 4b. What v130.17 added (docs/22)

| Claim | Measured |
|---|---|
| every night is a puzzle with one answer | 6 nights, 3 distinct answers each: exactly one stops it, one contains it, one lets it through |
| the right answer stops everything | 0 damage, +4 trust, no corruption, on all six |
| the half answer is the one that feels like a fix | one third through, -1 trust, no corruption |
| ignoring the alarm is the worst move | **-8** against a wrong answer's **-6**, full damage, +1 corruption |
| the night is earned | nothing before night 3; a clean run gets exactly one (night 4); a corrupt floor gets every night |
| a contained person costs the game, not just the score | trust **-6**, references **-4**, floor **-1** per person, permanent, and the HUD's pips move |
| every line is drawable | 42 lines walked through the atlas's character set |

Files: `IncidentRules.cs` (new), `IncidentTests.cs` (new, 7 gates), `ContainTests.cs` (+2),
`RunLedger.cs` (ruin), `ShiftController.cs` (people contained, incident corruption, contain accounting),
`HudRules.cs` (`HudId.Incident`, alarm rect, 3 colour keys), `DeskBootstrap.cs` (`BeginNight`, `AnswerIncident`,
`SecurityNow` -floor), `DeskSession.cs` (`HumanRuin`, `ApplyIncident`), `HudTests.cs` (fixtures + `Y`).

## 4c. What v130.19 added (the four things the player could not do)

The player ran v130.18 and reported four faults, all on one screen. They were shipped as one round because
they share one cause: **a gate that measured the rect and not the verb.**

| Bug | What he saw | Root cause | The rule now |
|---|---|---|---|
| BUG-095 | NEW RUN on day 4/5 and over the card; pressing it darkens the monitor and nothing happens | `ShowEnding` was a property of the RUN, blind to what was open; `Continue()` had no ending case | `HudRules.EndingNow(...)` is the one rule; `Continue()` -> `Restart()`; `Restart()` clears the night |
| BUG-096 | no row on the card answered; the ALARM plaque did nothing | the router's desk branch ran first; `Act` had no `default:` | the night owns keyboard+pointer first; `HudRules.HasAction` lists every live object; the plaque is painted, not built |
| BUG-097 | "text is not very readable" (0.08 ink gap against a 0.30 bar) | the ink gate measured four surfaces and the card was not one of them; the card printed on the room | a framed panel with a `panel` page; `paper`/`warn`/`white` ink; the ink gate lists all five pairs |
| BUG-098 | the name ran across the LETTER tab | the greeting was two `DrawReading` calls with no chip and no wrap | a 112 px greeting chip, copy wrapped by `TextWrap`, measured per name |

Files: `HudRules.cs` (card geometry + `EndingNow` + `HasAction` + `GreetLines`), `IncidentCard.cs` (the painter:
frame, page, 2x type, 26 px rows, the plaque), `ObjectPlate.cs` (`DrawChip`, readings off during a night),
`DeskBootstrap.cs` (`ShowEnding`, `Continue`, `Restart`, `DenyCue`), `GameInputRouter.cs` (`HudClick`, the night
branch), `GameHudObjects.cs` (`Act` default), `NightCardTests.cs` (+3 gates), `LightingTests.cs` (+5 pairs),
`tools/comp/preview_night.py` (frame + page + 2x), `tools/comp/preview_hud.py` (the greeting chip).

## 4d. BUG-099 -- the handover is code, so the handover is gated (v130.20)

v130.19 shipped `orders/RUN-v130.19.ps1` with its header comment unclosed. The player's console refused the file
at line one and the round did not run. Two gates were green: the syntax gate globbed `scripts/` and the repo
root (never `orders/`), and the bundle build checked the file's NAME but not its CONTENTS.

Now: `tools/check_powershell_syntax.py` globs `**/*.ps1` (24 files), and `scripts/Build-Bundle.ps1` extracts the
archive it just wrote and parses every `.ps1` inside it with the real PowerShell parser, refusing to deliver a
bundle that cannot run. Both were proved by breaking the file on purpose.

## 4e. BUG-100 -- two full-screen screens at once (v130.21)

The night was raised when the day closed and the walk was opened over it (walk order 180, HUD order 70), so the
player saw the walk and the alarm owned nothing; and the walk only answered SPACE/ENTER, so every other key fell
through to a desk hidden behind it. "Nothing happens when I press any of the keys."

Now: the night is **owed** at day close and **raised** in `OnSweepFinished`; `HudRules.NightMayBegin` /
`WalkMayOpen` are the exclusivity rule; the router asks the night, then the walk, then the desk, for keys AND
pointer; the walk answers every key it sees. Gate: `no_two_full_screen_screens_are_ever_up_together`.

## 4f. BUG-101 -- the ending was unreadable text (v130.22)

A run ends the moment three synthetics have been hired, which can be the night a day closes. The player hit that
on night 4 and reported "clicking next plays the game intro and goes back to day 1" -- because the ending printed
numbers with no sentence, and because `Restart()` replaced the whole `SaveData`, discarding `profile.introSeen`,
the consent decision and both volumes. Now `HudRules.EndingVerdict` says what happened in one line above the
numbers (driven by `ShiftController.EndedByHiringLimit/EndedByTrust/EndedBySurvival`), and `Restart()` carries the
profile over. Gates: `the_ending_says_the_run_is_over_and_why`, `a_new_run_keeps_the_player_and_resets_the_run`.

## 4g. BUG-102 -- one painter, one scale, one press (v130.23)

The night's card painted each answer row twice -- `ObjectPlate.Draw` at 1x in `white`, then `IncidentCard.Draw`
at 2x in `void` on top, centred 42-47 px apart -- and the same three rows lived in two lists (the hit-test list
and the card's). The player: "texts looks scrambled and nothing can be clicked". Fixed by `HudObject.LabelScale`
(the one label painter centres and scales from it), `HudObject.Flat` (the manual key is type, not a plate) and
`IncidentCard.DrawFrame` (ONE function paints the whole night frame, called by `GameHudObjects.Paint` and by the
gate -- the game and the test cannot paint in different orders again).

His second sentence, "clicking anywhere ... brings me back to next day button which goes to day 5", was a state
bug: `AnswerIncident` closed the card AND opened the day summary, so the next press advanced the day. Answering
now only settles the night; the card becomes a receipt (`ALARM ANSWERED` + what it cost + how to go on);
`DismissIncidentReceipt` is the only thing that opens the summary, and the clock stops on the answer.

**Evidence is now a render through the game's painter**: `tools/UnityStubs/RenderDump.cs hudnight` and
`hudnightreceipt` write `art/preview/night-live.png` and `night-receipt.png`. `tools/comp/preview_night.py` is a
second implementation and is no longer evidence.

## 4h. BUG-103 -- the desk never named the limit; the card never named its keys (v130.24)

The player: "on day 4 I have to choose reject on all of the ai or it will bring me back to day 1 ... is clicking
space bar or idk if there are other keys". Measured with `tools/Probe`: refusing everyone gives trust 62 -> 24 ->
0 and `DefeatedGhostQuota` on day 3 (seed 1), because a wrongful reject is -8 and a missed quota -6. It was a
defeat, not a restart -- and nothing on the desk printed the number that ends a run. `HudRules.HireLine` now does
(`HIRED 2/3` / `HIRED 3/3 - RUN ENDS AT THE NEXT HIRE`, on the plate every frame). `HudRules.HintLabel` names both
keys on the alarm; the receipt names every way out and says TAB is spent.

## 5. What is NOT built (do not claim otherwise)

0. **v130.19 HAS NOT BEEN SEEN IN PLAY MODE.** The card is a full-screen panel now, its ink is measured, its
   rows are gated to answer the mouse, and the ending is gated to appear only at the end of a run -- but the
   player's screenshot is still the only verdict on whether it reads as an alarm. Everything below about the
   night's placement (the band between the head and the CRT) is v130.18 history: the card covers the desk now.
0b. **The night HAS NOT BEEN SEEN IN PLAY MODE.** Everything in P8.5-P8.9 is built and gated -- the card, the
   clock, the manual, the firing, the summary, the save, the reference line -- and an offline render
   (`tools/comp/preview_night.py`) shows it landing in the band between the applicant's head and the CRT. But the
   player has never seen it run, and their screenshot is the only verdict. Do not call it verified.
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

0. **The player's screenshot of the night.** P8.5-P8.9 are built; what is missing is the eye that says whether
   the card reads as an alarm or as another paper on the desk. If it reads wrong, it is a placement and ink
   change inside `HudRules.CardX/Y/W/H` and `IncidentCard.Draw`, and every gate follows automatically because the
   gate reads those same numbers.
   Next after that: **P7.6 `EvasionLevel`** biasing tell selection, and **P7.7 `Teachings.cs`**.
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
