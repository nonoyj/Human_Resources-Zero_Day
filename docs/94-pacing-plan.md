# 94 -- THE PACING PLAN: one system, not twelve features

You said: *"I agree with all your pacing ideas. Can we integrate them all into something creative? If possible
what more can we do?"*

Yes -- and they only work as **one system**. Twelve separate tweaks would be twelve more things to break. The
creative move is that all twelve are the *same* mechanic seen from different sides, and it already has a name
in your own fiction: **the shift**. A shift has hours, a badge, a paper trail, and a chair somebody sits in.

Pacing Steps 1-4 and 6-8 remain unimplemented. Step 4's v154 observation-route comparison is an exhaustive no-mistake upper bound, not human-fairness evidence; see `docs/pacing-step-4-report.md`. The user selected Step 5 for the next batch. v155 now adds one synthetic-only, sprite-authored cover-letter identification claim paired to a shipped body tell and current inspection hotspot; human letters remain free of that claim. The generated-run gate checks one paired claim at most, exact tell reachability through a body hotspot, and human negative controls across generated applicants. CoreTests pass; original-project apply/Unity Play are still pending. Details: `docs/pacing-step-5-report.md`. No scoring, timers, verdicts, or day lengths changed.

---

## The one sentence the whole plan hangs on

> **The interview clock does not start when the applicant sits down. It starts when you look at them.**

That single inversion is the spine. Everything below is a consequence of it.

Today the clock runs while the player stares at the chair, so *looking costs time and buys nothing*, and the
cheapest move is to stamp. Under this rule the clock is **stopped** until the player opens a surface, and then
it runs. Looking becomes the thing that starts the meter -- so the player is never punished for reading, and a
player who stamps blind is deciding on a stopwatch that never started. That is not a penalty bolted on; it is
the existing clock, read honestly.

### Why this is the right spine and not a trick

It converts the game from "beat the timer" to "spend the time you bought". The player still feels urgency --
the meter is visibly running once they engage -- but the urgency is attached to *investigating*, which is the
behaviour you want. And it gives every other idea a place to attach:

| Idea | Where it attaches to the spine |
|---|---|
| #2 stamp needs one inspection | the clock only starts on inspection, so this is the same rule stated negatively |
| #3 a cold guess costs more | the trust hit for "no clock ever started" |
| #4 evidence contradicts the letter | this is *why* the clock is worth starting |
| #9 the chair transition | the moment the clock resets to zero |
| #11 longer days | more applicants, so more chances to decide whether to start the clock |

---

## The system, in five parts

### 1. THE INTERVIEW HAS THREE PHASES, AND THE PLAYER SEES WHICH ONE

```
   APPROACH        the applicant sits. Clock stopped. Nothing is known.
     |            "the file is closed. look at something."
     v
   INTERVIEW       first surface opened. Clock running. Everything is inspectable.
     |            "the meter is yours now."
     v
   DECISION        a verdict may be stamped. Clock stopped.
                  "two roads: the stamp, or the door."
```

The stamp pads are drawn **grey** in APPROACH (the same "grey means dead" rule CONTAIN already obeys) and light
when INTERVIEW begins. This is idea #2, and it needs no new copy: the refusal sentence already exists in the
rules.

This is the single most important change for length, because it removes the speed-run **as a legal move**: you
cannot stamp randomly because the pads are not lit until you have looked at one thing. The run gets longer by
construction, not by adding a timer to fight.

### 2. THE METER IS A RESOURCE, NOT A THREAT

Once running, the clock is what it is today (180 s per applicant, reading costs a quarter rate). What changes is
that **finishing early pays**. Spending 40 s of a 180 s clock and deciding well is the skilled move; the leftover
time becomes a *day-level* budget:

- each day starts with a shared pool (say 600 s)
- an applicant's unused time returns to the pool
- the pool is spent by the nights (the incident card already costs time to open the manual)

So thoroughness on one applicant is funded by speed on another, and the player is *managing a shift* rather than
serving four separate timers. That is the difference between a quiz and a job.

### 3. EVIDENCE MUST BE ABLE TO CONTRADICT THE PAPER

This is idea #4 and it is the reason to look. Today the letter states facts and the body states facts and they
never argue. Give **one claim per applicant** a physical contradiction:

```
LETTER:   "signed on the 14th"        BODY:  the badge's own ink is a different hand
LETTER:   "ten years at Mercado Ltd"  BODY:  the lanyard is this year's issue
LETTER:   "referee: R. Salazar"       BODY:  the reference line on the tube is dulled (already modelled!)
```

The existing "dulled reference line" for contained people is *already* this mechanic. It generalises.

**One pair per applicant is enough.** Not every claim -- one. That keeps generation cheap and makes the letter
worth reading, because the letter is where the contradiction is *stated*.

### 4. THE CHAIR, AND THE DAYS THAT LEAVE MARKS

Idea #9 (the 0.4 s chair transition) is not decoration: it is the **reset of the clock**, and it is what makes
the change of person an *event*. It also fixes a real observability bug -- BUG-171 (every interview was the same
face) survived three rounds partly because the swap was instantaneous.

Idea #8 (visible accumulation): the day's sheet on the desk loses a name with every stamp, the carbon copy
stacks, the tube's row one ticks `HIRED n/3`. Accumulation is what makes a five-day run feel like a week.

### 5. FOUR LONGER DAYS, NOT FIVE SHORT ONES

Idea #11, and it is the content side of the same coin. Days of **4, 4, 5, 5, 5** are a lot of screens. Days of
**7, 7, 8, 8** with **1, 2, 3, 3** synthetics:

- the per-day hire budget of 3 becomes **reachable** (section 9 of the ledger -- today it cannot fire at all)
- each day is substantial enough that the shared time pool means something
- the arc is four nights instead of five, so a run is shorter in *screens* and longer in *minutes*
- more applicants per day is the cheapest possible way to make the player decide "do I even start the clock"

I have **not** changed these numbers. They are your call, and they are one table in `RunGenerator.Days`.

---

## What more we can do -- three things nobody has proposed yet

### A. THE APPLICANT IS WATCHING YOU BACK

The simplest version of "more reasons to inspect" that costs almost nothing: **the applicant reacts to being
examined.** Not a scripted tell -- a *behavioural* one, driven by their hidden truth:

- a synthetic, examined three times, starts **answering questions you did not ask** ("I can start Monday")
- a nervous human, examined twice, **looks at the door**
- a human bait, examined once, **holds still** in a way a person does not

None of these is a tell by itself, and none is written down. They are pressure. A player who inspects more sees
more of this, which is a reward that is not a number. `docs/08-behaviour-model.md` already exists; this uses it.

### B. THE QUESTION YOU CAN ASK

Right now the player only *looks*. Give them **three questions per applicant** (one about the letter, one about
the badge, one about the reference), and exactly one of the three is the one the applicant cannot answer well.
Asking costs time from the meter; not asking is free and costs you information.

This is the single biggest addition available, because it turns inspection from a *reading* activity into a
*social* one, and it is the only mechanic on this list that could not be replaced by a better tooltip. It also
gives the letter's flags something to point at: a flag is what you *think*, a question is what you *test*.

It is also the most expensive: it needs writing (three questions x five days x archetypes), a UI row, and a
voice. It is a v132 feature, not a patch.

### C. THE ENDING YOU EARNED, NOT THE ONE YOU COIN-FLIPPED

The sweep already writes a page per wrong hire. Extend it to a **shift report** that the player signs, listing
every applicant they passed and what the building later found -- the ones they got right and the ones they did
not. That is the payoff for a longer day: not a bigger number, a *document*. Your fiction already has the
paper: `SweepScript` prints the receipts.

---

## The order I would build it, and the gate for each

Each step is shippable alone, and each has a test that can fail:

| # | Step | Gate that proves it |
|---|---|---|
| 1 | APPROVE / REJECT / CONTAIN dead until one surface is opened | `Available(Approve)` is false on a fresh applicant, and the pad is drawn grey |
| 2 | The clock does not start until the first inspection | one test that runs a day with zero inspections and asserts the clock never moved, and one that opens a surface and asserts it did |
| 3 | A cold guess costs more trust than a reasoned mistake | two identical wrong verdicts, two different deltas, from `ScoringService` |
| 4 | **The anti-speed-run bot**: compare random stamping with investigation under matched seeds | The original v153 oracle gate passed agent-side and on the user's original-project HANDOVER. v154 adds a test-only policy through the live applicant-hotspot observation route: evidence policy 57,508/68,634 correct, random 16,443/32,753; on common per-seed prefixes, evidence policy better 1,000, random 0, ties 0; survivals 477 vs 1, and evidence found on 4,199 applicants. This exhaustively inspects all hotspots without human error; it is still an upper bound, not player-fairness evidence. No gameplay rules changed; `docs/pacing-step-4-report.md` records both models and limitations. v154 original-project HANDOVER remains pending. |
| 5 | One contradiction per applicant | v155 source implementation: each generated synthetic gets exactly one authored identification-note claim, matched to its generated body tell and current body-part inspection hotspot; non-synthetic applicants (including bait) get none. `PacingStep5Tests` checks 2,000 generated synthetics, all 7 sprite profiles, 5,740 honest-human letters against their record facts, 760 human-bait negative controls, same-seed determinism, and that the claim tell resolves only at its paired hotspot. CoreTests pass; original-project HANDOVER/Unity Play remain pending. See `docs/pacing-step-5-report.md`. |
| 6 | The chair transition | the swap is an event; the clock resets on it |
| 7 | Four longer days | the per-day hire limit can actually fire (the ledger's section 9 flips) |
| 8 | The question (#B) | the third question is the one that cannot be answered well, per archetype |

**Step 4 is the one I would build first**, before any of the mechanics, because it is the measuring stick for
all of them. It is also the only item on this list that would have caught the *reason* the game could be
speed-run, rather than the symptom.

---

## What this costs, honestly

- Steps 1-3 are **one round** and are small: one predicate, one timer condition, one scoring branch.
- Step 4 is **one round** and is pure test code.
- Steps 5-7 are **two rounds** and touch generation, which is the riskiest code in the project (it is the only
  place where a change can make a previously-fair applicant unfair).
- Step 8 is a **feature round** with writing in it, and should not share a round with anything else.

**Not in this plan, deliberately:** the clipboard/ID inspection you described earlier. It is a good idea and it
competes for the same screen space as the letter. It should be decided *after* step 4, because if the numbers
say looking is already worth it, the clipboard is polish; if they do not, the clipboard is not the fix.
