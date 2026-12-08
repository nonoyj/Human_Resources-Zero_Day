# 89 -- DECIDED: the player's six answers, and the two summary films

**Received 2026-11-29.** The player answered the six decisions in `docs/88` and added one item nobody had
written down: the day-summary and the ending film. This page records the answers as *the spec*, so no round
can quietly re-litigate them.

---

## 1. The six answers, and what each one changes

| # | Question from `docs/88` | The answer | What it unlocks |
|---|---|---|---|
| 1 | Face-tap / ID compare | **"I agree"** | v131's clipboard: ID beside the face, tap the face to mark a difference |
| 2 | Applicants per day | **6** | the shift's clock budget, the number of day-night stages, and the walk's length |
| 3 | What a face-tap costs | **Not a validation. It is a CONFIRMATION:** the player taps the part they think differs and the game answers honestly -- "that part is not the same" or "that part matches". No budget, no cost. | a new, free verb. It never counts as proof on its own; it is the game agreeing or disagreeing with the player's eye. |
| 4 | The intro | **"Spend the art + voice clips by us"** -- an animated backstory, voiced | art (frames) + 8-10 clips; ADR-011's 32 s voiced cap is the budget |
| 5 | The menu button | **Full pause menu**: Settings, Manual, Quit / back to the front door | a new screen + a HUD object + `MenuRules` rows |
| 6 | Which round first | **Proceed** -- v131 as proposed (clipboard + ID + notes) | the round order in `docs/88` #5 stands |

### 1b. v172 in-run menu semantics (user-approved clarification)

The full pause menu above is available from the live desk. Its rows are Resume, Save Now, Field Manual, Settings, Save & Front Door, and Surrender Shift. **Save & Front Door persists the run and returns to the existing front door; it does not quit the application.** Surrender requires a second confirmation and ends through the existing trust-collapse defeat presentation without a new penalty or changes to trust, score, hires, or applicant progress. Preserve existing autosave. Escape opens the menu only at an eligible idle desk, backs out of nested pause pages, and closes at the pause root. Implementation/status: `docs/v172-in-run-menu-and-surrender.md`; user-side `check_menu_copy` remains UNCHECKED unless their HANDOVER reports PASS.

### 1a. The consequence of "6" that must be designed in the same round

Six applicants means the day is **6 x 180 s = 18 minutes**. That changes three systems at once:

- **the clock budget** (`ShiftClock.SecondsPerApplicant`) -- either 18 minutes a day, or 120 s each. **My
  recommendation: 120 s each = 12 minutes a day**, because a screener who has six people to see does not get
  the same time per person.
- **the day-night stages**: with 6 applicants the light has to move through morning -> noon -> evening -> night
  at applicants 1-2 / 3-4 / 5 / 6. `Daylight` has three stops; it needs a fourth, and the trigger must be the
  APPLICANT INDEX, not the shift clock (BUG-054, below).
- **the content**: `day_01.json` has 4 applicants. Six a day for five days is **30 written applicants**, not 20.

## 2. BUG-054: day/night was never driven by the applicant

The player asked for "first applicant of the day = morning, middle = noon, last = night, then clock out".
`DeskLightDriver.ProgressOf` computes progress from `CurrentIndex * per + elapsed-in-current`, i.e. it is
linear in TIME. The light therefore drifts mid-interview, which is why nobody could see a stage change: the
shift clock advances 1/4 speed and the room's tint is a slow multiply.

**The spec, decided:** the stage is a function of the APPLICANT INDEX, not the clock.

```
stage(applicantIndex, count):
  0.00 .. 0.25  -> MORNING   (applicants 1-2 of 6)
  0.25 .. 0.50  -> NOON      (3-4)
  0.50 .. 0.80  -> EVENING   (5)
  0.80 .. 1.00  -> NIGHT     (6), then the clock-out screen
```

and the room's tint CROSSFADES over the first 20 s of the interview, so the player sees it changing while the
applicant talks instead of getting a hard cut between two people. The wall clock reads the same progress, so
the hands and the sky never disagree (that was `light_falls_off_with_distance`'s cousin, v130).

## 3. The two summary films (the player's addition)

> "the ending animation summary that summarizes what happened to the company what the decisions costed and end,
> different endings for different results. Also about the Day summary before clocking in that says what
> happened on the day before after the new employees started working different for different results (How many
> ai got in or if safe)"

Two films, one model. Both are **derived**, never authored per-run: the same run always tells the same story
(`docs/87` #4, Phase 4).

### 3a. The overnight report -- before clocking in, day 2 onward

| Field | Source | Example line |
|---|---|---|
| what the company got | `DayResult.Approved` / `SyntheticsHired` | "Six new hires started on the fourth floor." |
| who they were | `SyntheticsHired` (0..6) | "Two of them never blink at the same rate twice." |
| what it cost | `SecurityRating` delta, `Trust` delta | "Security fell from 70 to 62. Trust held at 40." |
| what is different in the building | `CorruptionLevel` 0..3 | "A door on the fifth floor is now open." |
| what today is | day index, roster size | "Six more applicants. One of them is a repeat." |

**Four variants per day** -- quota met / quota missed / synthetic hired / clean -- chosen by the run, with a
neutral fallback when a variant is missing (so a missing clip can never stall a day).

### 3b. The ending film -- after the fifth day

| Ending | Trigger (as built) | What the film says |
|---|---|---|
| **CLEAN** | 0 synthetics hired, security >= `StableAt` | the building agrees with itself quietly: nobody was replaced |
| **UNDERSTAFFED** | quota missed on 2+ days | the floor is short of people and the work is done anyway |
| **COMPROMISED** | 1-2 synthetics hired | a face on the floor is a face you approved |
| **BREACHED** | 3+ synthetics hired | the lobby light is on and there is no one at the desk |
| **REPLACED** | trust <= 0 before day 5 | the desk is clean, the chair is empty, the shift continues |

Each ending: 3-4 still frames + 3 beats of narration (target 30 s, max 35 s, per `docs/87` #3) + one line that
states the COST in numbers the player made ("You approved 14. Nine of them were hired twice.").

## 4. What this does to the round order

| Round | Content | Decisions it consumes |
|---|---|---|
| **v130.8** | the lamp (BUG-051/052/053), the handover (BUG-050) | -- |
| **v131** | clipboard: application form, ID, face beside the ID, tap-the-face confirmation | #1, #3 |
| **v132** | six applicants a day + the overnight report (3a) | #2 |
| **v133** | day -> night by applicant index (BUG-054) + room colour per breach | #2 |
| **v134** | inbox: the 15 written emails, legit vs attack, consequences | -- |
| **v135** | the walk becomes a place: floors, people, hidden names | -- |
| **v136** | stamp art + press animation, HUD pass, the pause menu | #5 |
| **v137** | the animated, voiced intro | #4 |
| **v138** | the ending film (3b) | -- |

## 5. What is still unanswered

1. **120 s or 180 s per applicant at six a day?** (I recommend 120 s. It changes `ShiftClock`, the clock label
   and every gate that reads `SecondsPerApplicant`.)
2. **Who writes the 30 applicants?** Days 2-5 have no file at all today; six a day needs 30 records with
   archetypes, tells and paperwork.
3. **The agent that worked the desk before you** -- is the previous officer's absence a thread that pays off in
   the ending film, or is DISPATCH's intro line just atmosphere?

---

## 5. v130.9 -- the lamp, settled by measurement (not by taste)

**Received 2026-11-29, the player's fourth report of one sentence:** "the lamp still is not hitting the objects
and only its background." Two findings, both from his own console, both recorded in `docs/90` as BUG-087.

1. **A prop is not a surface.** `the lamp's light lands on N of them` was counting the surfaces the bake owns
   (`L_background, L_monitor, L_document, L_lamp, L_desk_slab`) and grew in lockstep with the tube, because the
   tube is what bakes them. The sentence was true and the number was answering a different question.
2. **One ellipse cannot be both a wall glow and a desk light.** It sat at the fixture's foot on the wall side
   `(444,180)` with a 100 px reach, so it began at x 344; the mug (x 21..46) and the forms (x 96..158) were
   outside it in every configuration.

**The decided shape of the fixture (rule, not a one-off tune):** a desk lamp is three sources -- **cone** painted
on the wall behind the shade, **pool** on the wood where the shade points, **bounce** crossing the table to the
far objects -- and ONE switch drives all three. Landed steps with the tube on: coffee +1, forms +1, keyboard +2,
mouse +2. With the tube off the lamp is +2 at the mouse and +1 at the coffee, so the distance survives the
3-step ceiling.

**The rule this adds to every future light:** a gate must be written in the nouns the player uses (objects) at
the pixels those objects are drawn on, and a difference measured with another light on must be measured again
with it off, or the clamp to `Levels = 3` will report two different lights as equal.
