# 93 -- MAKING THE SHIFT LONGER, AND WHY RANDOM STAMPING SHOULD LOSE

You asked for ideas, not code: *"I want your suggestions also on how to make the game play time longer and not
simply allow the user to speed run by stamping randomly, maybe add animations right and more things which makes
them want to inspect the applicants more?"*

This file is the answer. Nothing here is built. Each idea says **what it costs**, **what it changes** and **how
you would know it worked**, because the last five rounds proved ideas without a way to test them are just
opinions with a commit hash.

---

## First: name the actual problem

A speed-run is not a player being lazy. It is the game telling them that **looking costs more than it pays**.
Right now, for every applicant:

| The player's options | What it costs | What it pays |
|---|---|---|
| Stamp immediately | ~0.5 s | a decision that is right ~50% of the time, and the game lets you continue |
| Read the letter | ~20 s | flags whose score reaches the debrief, never the stamp |
| Inspect nine body parts | ~30 s | evidence into the letter -- which they have usually already closed |

The second and third rows pay in **paperwork**, not in **the decision**. That is the whole problem: the cheapest
strategy and the rewarded strategy are the same strategy, because nothing that reading gives you can stop a
bad stamp. Fix that and the speed-run stops being rational.

---

## Tier 1 -- cheap, and they attack the incentive directly

**1. A stamp you cannot take back, on a clock that only starts when you look.**
The interview clock is currently running for everybody. Make it start **on the first inspection**. A player who
stamps cold is judged on nothing and loses trust; a player who looks gets time *because they looked*. This
inverts the current incentive in one move, and it is the single idea I would build first.

- *Cost:* small. The clock already exists and already stops for the night.
- *Test:* a bot that stamps randomly must end every run worse than a bot that reads everything. Today it does
  not; that is measurable now and it is the honest baseline.

**2. Refuse the stamp until one thing has been looked at.**
CONTAIN already works this way -- grey until you have inspected. APPROVE and REJECT do not. Making all three
obey it is one predicate, and the refusal line already exists in the rules. Grey means dead is a rule the game
has stated since Rule 4; this is the same rule applied to the two pads that matter most.

- *Cost:* one line in `HudRules.Available`, plus the refusal copy.
- *Test:* `Available(Approve)` false on a fresh applicant; the pad is drawn grey and refuses.

**3. Make the cold stamp pay *worse* than the wrong reasoned stamp.**
Right now a guess and a mistake cost the same. A guess should cost **more**: no evidence open means no reason
recorded, and the debrief already knows how to say "you did not look". Trust already moves in steps; this is a
bigger step, applied only when nothing was inspected.

- *Cost:* one branch in `ScoringService`.
- *Test:* same wrong decision, two trust deltas, one for "looked" and one for "guessed".

---

## Tier 2 -- the reason to inspect, which is the real ask

**4. Evidence must be able to CONTRADICT the letter, not just decorate it.**
This is the big one. Today the letter states facts and the body parts state facts and they never argue. Give a
forged document one tell that only the face shows (a signature on the page that does not match the hand that
signs the badge) and the inspection stops being optional. One contradictory pair per applicant is enough.

- *Cost:* medium. It is generation work in `Paperwork` plus a table of tells, not new UI.
- *Test:* for every generated applicant, at least one letter claim is contradicted by exactly one inspectable
  part -- and the negative control is that the applicant whose letter is honest has no such pair.

**5. Two things worth seeing per person, and a callout that says why it matters.**
The callout currently names the part. It should name the **claim**: not "HANDS", but "HANDS -- the badge hand
is the left, the letter is signed with the right". That is the difference between inspecting and *seeing*.

**6. Let the letter be read while stamping.**
You ruled "one read, then commit", and that is right for re-deciding. But today the pads are gone from the page
(BUG-127) and the letter is read, closed, and remembered. A middle path: the letter **closes itself** at the
moment of the stamp only if it was open for longer than a few seconds. That keeps the weight of one read and
removes the memory tax that makes reading feel like homework.

---

## Tier 3 -- animations, which is what you actually asked for

You said "maybe add animations right". Agreed, and the cheapest ones are the ones that carry information rather
than decorate it. In order of value per pixel:

**7. The applicant reacts.** Already partly there -- a tell plays on inspection. The valuable version is a tell
that plays when the player **nears** the truth: they blink when the badge is examined, they look away when the
letter is opened. This is authored per tell and it is the single most game-feeling change on the list.

**8. The stamp has weight, and the desk shows the cost.** The stamp animation exists. What it does not do is
leave a mark: a carbon copy, a tick on the day's sheet, the day's row going from four names to three. Visible
accumulation is what makes a run feel like a shift instead of a series of screens.

**9. The chair transition.** A person leaves, a person arrives. Right now the swap is honest and instant, which
is why the BUG-171 face-repetition took three rounds to notice. A 0.4 s settle -- the chair rocks, the new
applicant sits -- makes the change **the event** rather than a state flip. It also makes a speed-run feel
physically slower without changing a single rule.

**10. Sound before pixels.** A stamp thud, a paper turn, a chair creak, a tube hum that changes with the hour.
Audio is the cheapest way to make time feel spent and the game already has seven published cues with a manifest
gate.

---

## Tier 4 -- the shape of the day (the content question in section 9 of the ledger)

**11. More people per day, fewer days.** Five days of four-to-five is a lot of screens to speed through. Four
days of seven, with three synthetics on the last two, makes every day substantial and makes the per-day hire
budget **real** instead of decorative. This is the same decision as section 9 option C, and it is the one that
costs the most design work and buys the most.

**12. A day that cannot end early.** The quota is three approvals; a player can reach it and then coast. If the
day only closes when the roster is exhausted, "coasting" becomes "keeping working", and the speed-run has a
floor imposed by the content rather than by a timer.

---

## What I would build, in order

1. **#2** (stamp refuses until something is looked at) -- one line, and it makes #1 meaningful.
2. **#1** (the clock starts when you look) -- inverts the incentive at the cost of a timer.
3. **#3** (a cold guess costs more than a reasoned mistake) -- the scoring half of #2.
4. **#9** (the chair transition) -- the animation you asked for, and it fixes a real observability bug.
5. **#4** (evidence contradicts the letter) -- the reason to inspect, and the biggest single change.
6. **#11** (four longer days) -- only after you have played a day and felt what the pace is.

**The one measurement to keep:** a bot that stamps randomly must do **worse** than a bot that reads everything,
on every seed. I can write that bot and that gate in one round. Until it exists, "the game rewards looking" is a
claim, not a fact -- and this project has paid four times for exactly that kind of claim.
