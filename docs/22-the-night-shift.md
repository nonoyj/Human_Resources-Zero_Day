# 22 -- THE NIGHT SHIFT: incidents, the guided puzzles, and what happens when the game is played on you

**Status:** rule + gates built (v130.17). The night is not yet on screen; `docs/22` section 8 says exactly
what is left and in what order. Spec asked for on 2026-11-30, verbatim:

> "Is it possible for us to have events where the AI tries to compromise the companies data and the player has
> to take proper response in order to mitigate it, the user is guided by the game on what to do and will give
> him puzzles to solve."
>
> "regarding the able to catch the AI if the player is sure that it is AI, I want to put consequences that will
> affect the game if the player compromised a real human."

---

## 1. What an incident is, and what it is not

An **applicant** asks *"is this a person?"*. An **incident** asks *"what is happening, and what do I do about
it?"*. It is the same skill at a different scale, and it reuses the resource the game already makes precious:
**time you would have spent verifying**. The night runs on a 75-second clock while the day's paperwork is still
on the desk, so answering the alarm costs you applicants. A player who ignores the alarm to keep reading is the
player a real attack is aimed at.

It is **not** a cutscene, a QTE, or a new screen. The alarm is one more object on the desk (`HudId.Incident`,
bottom-right, `386,236 88x26`), and the answer card is a painted panel on the CRT the game already draws text
into.

## 2. The six nights

Each one is a thing that really happens, and each has **exactly three answers**: one stops it, one contains it,
one lets it through. The tempting answer is always the wrong one.

| night | the alarm says | right | half (contains) | wrong (the tempting one) | what it teaches |
|---|---|---|---|---|---|
| **Ransomware** | `FILES ARE BEING ENCRYPTED.` | restore from the **offline** set | isolate the host | **pay the demand** | backups offline are the only ones an attacker cannot reach |
| **Password spray** | `SOMETHING IS GUESSING PASSWORDS.` | lock the sprayed accounts, raise a passphrase rule | block the one IP | **reset every account** | one long passphrase, never reused; lockout is not the enemy |
| **Phishing** | `PAYROLL WANTS NEW BANK DETAILS.` | **call the number you already had** | purge the mail | **reply and ask** | the mail is the attack; the phone call is the check |
| **USB drop** | `A DRIVE WAS LEFT AT RECEPTION.` | hand it to security | jar it, unexamined | **plug it in** | a device you found is a device someone left for you |
| **MFA fatigue** | `PUSHES: ELEVEN, NOBODY ASKED.` | deny every push and report it | ignore the prompts | **approve one** | a push nobody asked for is the attack; say so out loud |
| **Data exfil** | `FILES ARE LEAVING THE BUILDING.` | cut the outbound feed | change passwords | **restart the servers** | data leaving is quieter than data changing |

## 3. The numbers, and why they are these numbers

| answer | damage | trust | corruption |
|---|---|---|---|
| right | **0** of 60 / 45 / 35 | **+4** | 0 |
| half | **one third** | **-1** | 0 |
| wrong | **all of it** | **-6** | **+1** |
| the alarm runs out | **all of it** | **-8** | **+1** |

- **The right answer stops 100%**, never 90%. A drill in which correct still costs you teaches that correct is
  a matter of degree.
- **The half answer is the one that feels like a fix** -- block the IP, jar the drive, restart the servers. A
  third gets through and the building does not get worse. That is the difference between "wrong" and "nearly".
- **Ignoring is worse than answering badly** (-8 vs -6). A bad answer is a decision; silence is not.
- Damage is **printed** (`41 OF 60 STOPPED`), never hidden, because a puzzle with an invisible score is a
  cutscene.

## 4. The guidance (the "the user is guided by the game" part)

The player is never told *"choose option 1"*. They are given the same three things a real analyst gets:

1. **The alarm** -- one line, upper case, what the system says it sees.
2. **The detail** -- two lines from the log, containing the fact that decides it. For phishing that fact is the
   domain; for the spray it is that the accounts are *not locked yet*; for the drive it is the folder name.
3. **A hint that costs something.** `ALERTS` (`Tab`) opens the Field Manual page on the night's topic: three
   lines, plain language, and it **costs 8 seconds of the night** (one ninth of the clock). The hint is real
   guidance and it is not free, so reading it during a crisis is itself the lesson.

The Field Manual page exists from v130.17 as data (`IncidentRules.TeachingOf` and the three lines per kind):
**it is the one thing the game is allowed to say outright**, and only when asked.

## 5. Pacing -- the night is earned

```
day 1, 2                       nothing. The player cannot be punished by a system they have not met.
day 3                          first possible night.
clean run (corruption 0)       exactly ONE incident, on night 4.
corruption 1                   a night on 3, 4 and 5.
corruption 2+                  every night, and the picks get nastier.
```

The same rule the after-hours sweep already obeys: the building can only hurt you with something you have been
shown. The night choice is **seeded** (`ForNight(day, seed, corruption)`), so a run is reproducible and a gate
can prove it: `nothing before night 3, exactly one incident in a clean five-day run`.

## 6. The consequences of containing a real person (the second ask)

v130.16 already charged **-10 trust** at the stamp, a fifth alert kind at **severity 4**, and overrode the
ending. The player has now asked for consequences that **affect the game**, not only the score. So the run
carries three, all derived from `RunLedger.PeopleContained` (a save cannot drift from them):

| where it bites | size | how the player feels it |
|---|---|---|
| **trust, at the day's close** | **-6 per person** | the day summary's trust number is lower than the day's stamps earned; the line says why |
| **references** | **-4 per person** | `ReferenceCall` (1/day, the best tool in the game) answers less often -- the staff stop vouching for people |
| **the floor** | **-1 per person**, fed into the security figure | the HUD's own pips drop, so the punishment is visible every frame, not only at the ending |
| **the ending** | already | a run with one contained person can never read `FIVE CLEAN DAYS` |

**They do not decay.** A perfect day afterwards does not refund them: `a perfect following day refunded part of
the cost` is a gate, and it is the point -- this is the game's only permanent mark.

## 7. Where it lives

| thing | file | state |
|---|---|---|
| the rule (timing, six plans, three answers, damage, copy) | `Core/Rules/IncidentRules.cs` | **built, 7 gates** |
| the run's trust + corruption from a night | `ShiftController.ApplyIncidentTrust`, `IncidentCorruption` | **built** |
| the alarm object | `HudRules.HudId.Incident`, `AlarmX/Y/W/H`, `HudModel.IncidentOpen` | **built** (pointer + `Y`) |
| the entry point | `DeskBootstrap.BeginNight(day)`, `AnswerIncident(response)`, `IncidentPlan` | **built** |
| the human-cost ledger | `RunLedger.TrustRuin / RelationshipRuin / FloorPenalty / RuinLine()` | **built, 2 gates** |
| the security figure | `DeskBootstrap.SecurityNow` subtracts `Session.HumanRuin` | **built** |
| the answer card (paint) | `Core/Rules/IncidentCard.cs` + a `MonitorScreen` draw | **next** |
| the alarm fire | `DeskBootstrap.Continue()` when a day closes, before the sweep | **next** |
| the 75 s clock and the `Tab` hint cost | `DeskBootstrap` + `ShiftClock` | **next** |
| save/resume of the run's human cost | `SaveData.peopleContained` | **next** |

## 8. What is left, in order (P8 on the board)

1. **P8.1 the answer card** -- three painted rows on the desk, `1/2/3` or a tap; `IncidentCard.Layout()` returns
   the rects, and the gate asserts every row is inside the glass and every label is paintable.
2. **P8.2 fire the alarm** -- `Continue()` calls `BeginNight(closedDay)` before the sweep, and the night's
   outcome lands on the day summary as one line plus the teaching line.
3. **P8.3 the clock and the hint** -- 75 s, the `Tab` page costs 8 s, the alarm running out is
   `IncidentResponse.None` (already a fully specified outcome).
4. **P8.4 the consequence, made visible** -- the day summary prints `RuinLine()`, and `ReferenceCall` consults
   `RelationshipRuin` so the reference line actually answers less.
5. **P8.5 save/resume** -- `peopleContained` and `incidentCorruption` into `SaveData`, with a round-trip gate.

Nothing in P8 needs new art: the card is the monitor's own atlas, the alarm is a plate the HUD already knows how
to draw, and the sounds are the four the desk already owns (`Key`, `Page`, `Deny`, `Phone`).

---

## 9. What v130.18 shipped (the night, on screen)

| Step | Built | Gate |
|---|---|---|
| P8.5 | `Game/Desk/IncidentCard.cs` -- card, clock, copy, three rows, the manual line | `the_night_card_covers_neither_the_glass_nor_the_person`, `three_rows_three_answers_and_one_key_each`, `every_answer_label_fits_its_row_and_is_paintable`, `every_nights_copy_fits_the_card` |
| P8.6 | `DeskBootstrap.Continue()` raises the night when the day closes, before the walk; the night owns the screen; the summary prints debrief + teaching + `RuinLine()` | `the_clock_only_reads_zero_when_it_is_out` (the clock's half), the day-summary line |
| P8.7 | the 75 s clock runs on unscaled time; `Tab` spends 8 s on the manual and is refused when it cannot pay | `the_manual_costs_time_to_open_and_nothing_to_close` |
| P8.8 | `EvidenceLedger.ReferenceIsSilent` -- the reference line rings out for 1 in 6 (or 2 in 6) applicants on a ruined floor, deterministically | `a_contained_person_dulls_the_reference_line` |
| P8.9 | `SaveData.peopleContained` + `incidentCorruption`, restored by `ShiftController.FromSave` | `save_round_trip_keeps_contained_people` |
| BUG-093 | the debrief panel is placed by `IncidentCard.DebriefPanelRect` -- the same function the gate measures -- and hangs at x 258 y-up, in the band between the applicant's head and the CRT's bezel | `the_debrief_card_no_longer_reaches_the_glass` |
| H32 | `Core/Rules/TextWrap.cs`: one wrap for the monitor, the walk, the intro, the letter, the card and the callout. Never cuts a word | `every_surface_that_prints_shares_one_wrap`, `wrapping_never_splits_a_word` |

### Two things the render changed, which the gates did not

1. **The card was in the wrong place twice.** The first draft put it in the left column (x 4..118), which the HUD
   tests call empty. The offline render showed why that is not the same as empty: the applicant's frame is
   192 px wide at anchor 16 and **his head's ink starts at x 75**, so the card covered half his face. The second
   draft moved to 152..256, which is the band the composition actually leaves.
2. **The label fit was a lie.** `AnswerLabel` cut the words to the row's cells and then prefixed "1 ", one cell
   over the edge, so `RESTORE OFFLINE SET` printed as `RESTORE OFFLINE SE~`. The labels are now written to fit
   the row with the number in front, and the gate asserts the fitted label, not the raw one.

### What the night looks like (measured, `tools/comp/preview_night.py`)

```
card (152, 42, 256, 222)                     18872 px, 14.4% of the page
card vs the glass   clear                    the glass is 276..451 x 93..209
card vs the head    clear                    the head's ink is 75..149 x 11..102
the ALARM plaque stays at 386,236            unchanged from v130.17
```

---

## 10. What v130.19 shipped (the four things the player could not do)

His words, in the order they arrived: *"What card do you mean? I can't move to another night because finishing
night one ends on being stuck on the new run button if you approve everyone which does not work. But next day
button does work."* / *"I reached night 4 and alarm poped out. Text is not very readable. I can't click any of
the buttons on the card. I can click new run button which turns off monitor and nothing happens."*

Four bugs, one screen. All four were the same class of mistake the last two rounds kept making: **a gate that
measured the rect and not the verb.**

| Bug | What it looked like | Why it happened | The rule now |
|---|---|---|---|
| BUG-095 | NEW RUN drawn on day 4/5, and over the card; pressing it darkens the monitor and nothing happens | `ShowEnding` was `Session.Finished && !_showingDebrief` -- a property of the RUN, blind to what was on screen; and the button was wired to nothing | `HudRules.EndingNow(runFinished, debriefOpen, daySummaryOpen, nightOpen)` is the ONE rule, asked by the bootstrap and by the gate; `Continue()` treats NEW RUN as a real action (`Restart()`), and `Restart()` clears the night |
| BUG-096 | none of the card's rows answered; the ALARM plaque looked pressable and did nothing | the router's desk branch ran before any question about the night, and `GameHudObjects.Act` had no `default:` -- an unhandled id was silently swallowed | the night owns the keyboard and pointer FIRST in the router (1/2/3, TAB, SPACE, and a deny cue for everything else); `HudRules.HasAction` lists every object that does something, and a gate walks the card |
| BUG-097 | grey-on-black; "text is not very readable" | the card printed `paper_2` ink (luma 0.081) straight onto the room's `void` (0.001) -- a 0.08 gap -- and the 0.30 ink gate did not measure the card | the card is a framed panel with a `panel` page; `paper` ink (0.814) and a `warn` clock (0.678) on it; the ink gate now lists all five of the card's own pairs |
| BUG-098 | "ENRIQUE GALLARDO / SYSTEMS ADMINISTRATOR" ran across the LETTER tab | the greeting was two `DrawReading` calls with no chip and no wrap: printed on the room, with no edge to respect | a 112 px greeting chip, its copy wrapped by `Core/Rules/TextWrap`, and a gate that measures the widest line against the chip for every name in the roster |

### The card, screen by screen

The night is now a **full-screen panel** (460x250 in a 480x270 page), which is what a 02:14 alarm should have
been from the start: the chair is empty, the monitor is dark, and nothing on the desk is being worked.

```
frame   10,10  460x250      `warn` on the top/left, `amber_2` on the far side, 3 px
page    14,14  452x242      `panel` -- the surface every glyph in the card is measured against
clock   20,20  ALARM 1:15   `warn`, 2x
alarm   50,..  the one line the night is about      `paper`, 1x, wrapped to 86 cells
log    60,..   what happened, up to four lines      `paper`, 1x
key     20,106 TAB: FIELD MANUAL -8S                `warn`, on its own hairline
rows    20,122 / 154 / 186   446x26 each            `white` on `steel_1`, number and label at 2x
plaque 370,226 ALARM                                `void` on `warn` -- a light, not a button
arrow   20,226 CONTINUE                             drawn once the night is answered
```

`ALARM 1:15` is the night's clock counting the 75 seconds (docs/22 section 3), not a time of day.

### v130.24 -- the card names its keys, and the desk names the limit

The player asked two questions and the honest answer to the first is "that was not a restart, that was death by
trust": refusing every applicant costs -8 per person and -6 per missed quota, and at trust 0 the run ends and the
ending takes the screen. What was missing was the number that ends it -- three hires -- which the desk now prints.
Second: the card's keys. `TAB: FIELD MANUAL -8S - KEYS 1 2 3 ANSWER` on the alarm, `PRESS SPACE, ENTER OR A CLICK
TO GO ON. TAB IS SPENT.` on the receipt. docs/90 BUG-103.

### v130.23 -- one painter, one scale, one press

The night's card printed every answer twice (a 1x plate label and a 2x one on top of it, centred 42-47 px apart)
and the answer itself closed the card *and* opened the day's summary, so the next press -- any press -- advanced
the day. The player read it as "texts looks scrambled and nothing can be clicked" and "clicking anywhere takes me
to day 5"; both were true. The card now paints through one function (`IncidentCard.DrawFrame`) that the game and
the gate share, a settled night becomes a RECEIPT that waits to be read, and the card prints
`PRESS 1, 2 OR 3 - OR TAP A ROW.` Gates in docs/90 BUG-102.

### v130.22 -- the ending finally says it is an ending

A run can end on the night a day closes (`CheckDefeat` fires at three synthetics hired), and that is what the
player's fourth night was: an ending, not a night. It read as nothing because the ending printed only numbers and
one button, and because NEW RUN replaced the whole save -- profile included -- so the click after it replayed the
intro. The ending now opens with `SHIFT OVER` and a sentence naming the reason, and a new run keeps the player.
Gates: `the_ending_says_the_run_is_over_and_why`, `a_new_run_keeps_the_player_and_resets_the_run`.

### v130.21 -- the night waits for the receipt

The player reached his fourth night and found the walk on screen with every key dead. The night had been raised
on the frame the day closed and the walk was opened over it (orders 70 vs 180), so the alarm was live underneath a
receipt. The night is now **owed** when the day closes and **raised** by `OnSweepFinished` -- after the walk, before
the summary. `HudRules.NightMayBegin` / `WalkMayOpen` are the rule, `no_two_full_screen_screens_are_ever_up_together`
is the gate, and the router now asks the night, then the walk, then the desk, on keys and pointer alike.

### And it shipped twice, because the handover could not run

The first delivery (v130.19) was a bundle whose archive was correct and whose `RUN` script had an unclosed header
comment. PowerShell refused it at line one. The game code was fine; the thing that installs it was not, and it
was the one file no gate had ever opened. See `docs/90` BUG-099. **v130.20 is the same round, re-issued**, with
the parse check moved into the bundle build so the artefact a player runs is the artefact that was verified.

### Why this round's gates are different

Every one of the four is a **verb**, not a rect:

- `every_control_on_the_night_card_answers_the_player` -- drawn, inside the page, live, laid out in 1-2-3 order.
- `the_night_and_the_ending_never_own_the_screen_together` -- all sixteen combinations of finished/debrief/
  summary/night, plus the exact frame the player screenshotted.
- `the_greeting_stays_inside_its_own_chip` -- the widest wrapped line against the chip's width, for every name.
- `EverySurfaceInkClearsItsOwnFill` now includes the card's body, clock, answer row, plaque and the greeting chip.

---

## 11. Off the workspace

The last few rounds' source images now live on the Drive folder in `HR-ZeroDay-archive-sources.zip`
(3,687,202 bytes, sha256 45693022001841d2a4b219c064a295f09c3b0f1d7cb8ad33d4ff787934b76b4d):

| Folder | What it held | Why it went |
|---|---|---|
| `uploads/` | the player's own v130.x screenshots: the CONTAIN pad, the DEBRIEF card over the CRT (BUG-093), the read-out card | the bug is closed and the conclusions are in this file and `docs/90` |
| `image-search/` | the five That's Not My Neighbor stills from the HUD study | the study is written up in `docs/19`, `orders/06` and `orders/08` |

Nothing in either folder is referenced by the build. `art/kit` -- the game's own art -- is untouched and still
regenerates byte-identically, which is what `ART PIPELINE OK` and `verify_fresh_clone` prove each round.

