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
