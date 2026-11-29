# 20 -- THE CONTAIN MECHANIC, and the teaching layer

**Status:** spec, v130.15. Not implemented. This is the design the player asked for on 2026-11-29:

> "there is an option where the player could actually capture if the applicant is actually an AI, which is
> different from simply rejecting the application. If the player manages to capture the AI, it would decrease
> the amount of AI that applies for the work. Which means that we'll increase the difficulty of the game."

Every piece below names the **existing** system it plugs into. This game does not get a second scoring path,
a second tool budget, or a second alert enum. Where a name is new, the file it lives in is named.

---

## 1. The gap this closes

Today `APPROVE` and `REJECT` are the only two outcomes, so:

* "this application is weak" and "this person is a machine" are **the same click**;
* finding a tell pays `+4` trust and nothing else -- the evidence loop has no teeth;
* P2's oldest open item is *"the reason list is still short"*. This is the reason list.

The contain mechanic makes the evidence loop **structurally** different from a guess.

## 2. The three verdicts

| pad | means | needs | pays | costs |
|---|---|---|---|---|
| **APPROVE** | hire | nothing | trust, security | a synthetic gets in |
| **REJECT** | not this person | nothing | small | a human goes home; no information |
| **CONTAIN** | *this is a synthetic and I can prove it* | **a tell you actually found**, by id | big trust, one synthetic removed from the run, security up | one `MetadataScan` charge -- and if you are wrong, the worst result in the game |

**CONTAIN is not a third flavour of reject.** It is gated on evidence you hold:

```
CanContain(applicant) == applicant.TellsFound.Count > 0
```

Tap it with no tell found and the pad is **grey and refuses**, exactly like the existing
"grey means dead" rule (`HudRules` + the `grey_means_dead` gate). That single gate is the whole
lesson: *you may not call something a machine because it feels wrong.*

## 3. Why it costs the scan charge

`ToolBudget` already exists, is tested (`tool_budget_is_2_2_1`), and its own header says the point:

> "a tool MUST be able to say VALID for an AI"

Reusing it means:

* `MetadataScan` is the forensic tool -- 2 charges a day. **CONTAIN spends one.**
* So containment competes with verification. Catch a synthetic today and you have one scan left for the
  next three applicants. That is the tension, and it costs zero new systems.
* No new budget, no new counter, no new save field beyond what `ToolBudget` already persists
  (`save_resume_keeps_tool_budget_day` already covers it).

## 4. The reward the player asked for: the pool shrinks

`SyntheticCount` is per-day and fixed at generation. Add one derived field to the **run** (not the day):

```
RunLedger.SyntheticsRemaining   // generated pool minus successful contains
```

When a contain lands, the applicant is removed from **every later day's** pool, and the day's
`synthetic quota` is filled from the human pool instead. Consequences, all three deliberate:

1. **The arc gets easier**, which is the reward the player described.
2. **It also gets harder to earn** -- see section 5.
3. **It cannot be farmed**: you have two scans a day, so at most two contains a day, and only if you
   found a real tell.

## 5. The difficulty: the synthetics adapt. This is the mechanic.

After every successful contain the *adversary* learns. One integer on the run:

```
RunLedger.EvasionLevel   // 0..3
```

| level | what the synthetics do | what the player must do |
|---|---|---|
| 0 | the tell is **in the pixels** (blend seam, asymmetric light, mismatched earring) | look |
| 1 | the tell is **in the file** (re-encoded twice, creation date after the interview date) | scan |
| 2 | the tell is a **contradiction** (the referee number belongs to a different floor) | cross-reference |
| 3 | a **counterfeit tell**: a human arrives carrying one artifact that looks synthetic | *not* act on a single signal |

Level 3 is the one that teaches the real thing, and it is also the reason the player will feel the
difficulty rise exactly when they are winning. **Never** raise difficulty by adding HP or taking away time;
raise it by adding ambiguity. (That is `orders/06`'s rule and it happens to be correct game design.)

## 6. The failure that teaches the most: a contained human

Wrongful rejection already costs `-3`. A **wrongful contain** must be the loudest thing in the game:

* trust `-10`, and `SecurityRating.AlertKind` gains one member:

```
HumanContained   // fifth AlertKind. "You flagged a person as a machine."
```

* the after-hours walk gets its ugliest page: *"The badge in the corridor has a name on it. You put it there."*
* the ending screen counts them (`RunLedger.HumansContained`), and a run with even one can never reach the
  best ending.

This is the honesty of the whole feature. Automated detection has false positives, and in this fiction a
false positive is a person. If the mechanic only ever rewarded the player it would be teaching the opposite
of cybersecurity.

## 7. Where it lives (files, not intentions)

| thing | file | change |
|---|---|---|
| the third pad | `Core/Rules/HudRules.cs` | `HudId.Contain`; placed next to APPROVE/REJECT at `StampY`, reusing `StampW/StampH`; **grey until a tell is found** |
| the verdict | `Core/Rules/ScoringService.cs` | `Verdict.Contain`; `Evaluate` gains the branch; `IsReasonSupported` reused so a contain needs a `SyntheticMedia` / `DocInconsistency` / `Impersonation` reason |
| the pool | `Core/Rules/RunLedger.cs` | `SyntheticsRemaining`, `HumansContained`, `EvasionLevel` |
| the charge | `Game/Interaction/ToolBudget.cs` | **no change** -- `TryUse(ToolKind.MetadataScan, day)` |
| the alert | `Core/Rules/SecurityRating.cs` | `AlertKind.HumanContained` + its copy in the switch at line 206 |
| the ramp | `Core/Data/` generator | `EvasionLevel` biases which tell kinds are generated |
| the teaching line | `Core/Data/` new `Teachings.cs` | one string per (tell family, verdict); printed on the day summary |

Nothing else. No new scene, no new screen, no new art pass for v1: the pad is a plate the HUD already knows
how to draw.

## 8. The teaching layer -- what the game actually teaches

Each row is a mechanic the game has (or is now getting) and the real concept behind it. The player learns
the mechanic by playing and the concept by the debrief line; the debrief is a string table, not a lecture.

| mechanic in the game | what it teaches | the one-line debrief |
|---|---|---|
| tells in the pixels (blend seam, lighting asymmetry) | deepfake artifacts live at boundaries, not in faces | "Look at the seam, not the eyes." |
| tells in the file (re-encode, bad timestamp) | provenance is metadata; it can be forged and it can be missing | "The file remembers, until someone cleans it." |
| contradiction tells (referee on the wrong floor) | cross-referencing beats inspection | "Two true facts that cannot both be true." |
| the reference call (1/day) | out-of-band verification is the highest-value habit there is | "Confirm on a channel the sender did not choose." |
| trap emails (urgency, authority, money, template) | phishing's four pressure moves | "Urgency is the attack, not the situation." |
| access requests for rooms/passwords | pretexting and privilege | "Anyone can ask. Ask what they gain." |
| the tool budget (2/2/1) | verification is finite; spend it where the risk is | "You cannot check everything. Choose." |
| a tool that says VALID on an AI | detection tools fail, and a green check is not truth | "A pass from a scanner is not a pass from you." |
| wrongful contain (-10, counted forever) | false positives in automated detection land on people | "The classifier was wrong. A person paid." |
| the evasion ramp (0..3) | adversarial adaptation -- the attack changes after you win | "They learn from what caught them." |
| corruption spreading (L0 -> L2) | lateral movement after one bad hire | "One door open is the whole floor." |
| the after-hours walk | incident response and the post-mortem | "The shift ends. The damage does not." |
| the ledger / day summary | audit trails are how you find what you missed | "You cannot fix what you did not record." |
| the consent screen (already built) | notice, choice, default, changeability | "If it is not opt-in, it is not consent." |

That table *is* the cybersecurity curriculum. It needs no new art and no new scene: every row already has a
mechanical home.

## 9. Six more things that would make it more entertaining

Ordered by (fun per unit of work). All reuse what exists.

1. **The applicant reacts to your cursor.** Resting the pointer on CONTAIN makes the synthetic's 4-frame idle
   **stutter** -- one frame repeats twice. Humans never stutter. It is a tell that appears only while you are
   already suspicious, it costs one branch in the animator, and it is the single most memorable thing on this
   list. (It also teaches a real lesson: probing a system changes its behaviour.)
2. **The phone answers with the wrong voice.** `ReferenceCall` exists (1/day). Sometimes the person who
   answers says the applicant is *already inside*. That is a clone, and the pad you must press is CONTAIN --
   but your evidence is now a voice, not a pixel. Highest drama per line of dialogue.
3. **Contained synthetics come back at night.** The after-hours walk already escalates 1..3. A contained
   synthetic should appear as a **resealed** trace -- it did not get in through the door, so it came in
   another way. This is the "lateral movement" lesson made physical, and it makes containment feel like
   *containment* rather than *deletion*.
4. **One contain per shift, at first.** `MaxUsesPerDay(MetadataScan) = 2` is already a decision; making the
   first playthrough show only **one** contain charge for the first three days turns the pad into a held
   breath. Day 4 unlocks the second. (A flag on `RunLedger`, no new system.)
5. **The queue is visible.** The right rail (from the HUD study, item 6) becomes a stack of badges waiting
   outside. When you contain one, its badge is **taken off the stack and placed face down on your desk**.
   The player sees the pool shrink with their own eyes. That is the reward, drawn.
6. **The ending reads your false positives first.** Before the score, before the verdict: the count of humans
   you contained, and their names. Cheap, and it is the only way this mechanic earns the word "cybersecurity"
   rather than "monster hunting".

## 10. What NOT to do

* **Do not make CONTAIN a fourth button on the same row.** Three pads at `StampY` already fit; four does not,
  and the third one is about *evidence*, which is a different kind of decision.
* **Do not let the scan give a verdict.** `MetadataScan` returns facts ("re-encoded twice"), never "this is
  an AI". The moment a tool asserts identity, the game teaches the wrong thing.
* **Do not gate the reward on a score threshold.** The reward is a smaller pool. Score is already
  `SecurityRating`'s job and the HUD study asked it to be quieter, not louder.
* **Do not let EVASION reset between days.** It is a run property; that is what makes it a ratchet.

---

## 11. The step list -- where this sits in the build

Phase board is in `orders/05-phases.md`. This work opens **P7**.

### P7 -- THE CONTAIN LOOP (`[..........]` 0/7)

| # | Step | Files | Gate |
|---|---|---|---|
| 7.1 | `Verdict.Contain` + `Evaluate` branch + reason re-use | `ScoringService.cs` | `contain_needs_a_tell`, `contain_pays_more_than_reject` |
| 7.2 | `CanContain` gate + the grey pad | `HudRules.cs` | `a_contain_pad_without_a_tell_refuses_the_click` |
| 7.3 | the scan charge | `ToolBudget` (no change) | `a_contain_spends_a_scan` |
| 7.4 | `RunLedger.SyntheticsRemaining` + the pool shrinking | `RunLedger.cs` | `a_contained_synthetic_never_applies_again` |
| 7.5 | `AlertKind.HumanContained` + `-10` + ending count | `SecurityRating.cs` | `a_wrongful_contain_is_the_loudest_result` |
| 7.6 | `EvasionLevel` 0..3 driving tell generation | generator | `evasion_rises_only_on_a_successful_contain`, `level_3_can_produce_a_counterfeit_tell` |
| 7.7 | the teaching string table + day-summary line | new `Teachings.cs` | `every_tell_family_has_a_debrief_line` |

**7.1-7.3 are one round.** They are the smallest thing that is *playable*: a third pad that refuses without
evidence, spends a scan, and pays more than a reject. Everything after that is the reward and the ramp.

### Before P7's first round (still owed, and cheaper than 7.1)

1. the player's `gate-v130.13.log` -- the 1 ERROR in his status bar is still unseen
2. **P1: audio hooks, Android build** -- untouched by any of this
3. the flag rail from the HUD study (`docs/19`, item 1) -- one sprite job, and it is what makes room for a
   third pad visually
