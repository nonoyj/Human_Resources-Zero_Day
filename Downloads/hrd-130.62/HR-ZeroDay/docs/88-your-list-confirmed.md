# 88 -- YOUR LIST, CONFIRMED: what is built, what is half-built, what is not started

**Written 2026-11-29 for the v130.7 round.** You asked: "Confirm if this is right the additions we are
processing or will be making that is still missing." So every line of your list is checked against the files,
not against memory, and each one gets one of four words:

| Word | Means |
|---|---|
| **BUILT** | in the game and covered by a gate. If you have not seen it, that is a "seen" problem, not a build problem. |
| **PARTLY** | the data or the rules exist; the screen/art/wiring does not. |
| **PLANNED** | specified and scheduled in `16-later-list` / `87-team-updates-plan`, not started. |
| **NOT STARTED** | your idea is good, but nothing in the repo knows about it yet, including no spec line. |

`docs/86-whats-owed.md` is the full backlog and `docs/87-team-updates-plan.md` is the round-by-round plan.
This page is the answer to *this* list, and it is the page to correct me on.

---

## 1. Your list, item by item

| # | Your item | Today | Where it lives / what is missing |
|---|---|---|---|
| 1 | **Opening intro with the backstory** | **PARTLY.** A skippable five-beat story card ships (`content/intro/intro_01.json`, 5 beats, 15.5 s, DISPATCH voice in text). It is *text on a card*, not animation: no intro frames exist. The spoken version is capped at 32 s (ADR-011) and waits for clips. | `IntroScriptRules.cs`, `IntroTests`; art owed = `16-later-list 2.3`, `82 A-7` |
| 2 | **HUD notes whenever evidence is found** | **PARTLY.** A finding produces an `EvidenceNote` and the presenter shows a callout at the object. There is no notes list that stays on screen. | `Game/Interaction/EvidenceLedger.cs`, `EvidencePresenter.cs` |
| 3 | **Evidence counter** | **PARTLY.** `FoundCount` exists (tells found, repeats de-duplicated) but **no counter is drawn**: the HUD owns exactly 10 clickable ids and evidence is not one of them. | `EvidenceLedger.cs`; HUD ids in `Core/Rules/HudRules.cs` |
| 4 | **Notes that write every evidence or info found** | **PLANNED.** Data exists, the page does not. | `87 A5 / B3`, round v111/v114 |
| 5 | **Lighting update** | **BUILT** (this round, gated): multiple sources, distance falloff, cast-side shadows, the lamp, the wall clock. **Not yet seen on your machine** -- that is what v130.7's console line is for. | `Core/Rules/LightRig.cs`, `Game/Desk/ScreenLight.cs` |
| 6 | **Day -> night as the applicant progresses** (first = morning, middle = noon, last = night, then clock out) | **NOT STARTED as you describe it -- and this is the most important correction on this page.** `Daylight` exists with three stops (08:40 / 16:20 / 00:00), but it is driven by the **180 s shift clock**, not by *which applicant* is in the chair. Same data, different trigger. The three room paintings do not exist yet either. | `Core/Rules/Daylight.cs`, `RoomLighting.cs`; paintings owed |
| 7 | **Walk: floor level with AIs scattered, how many = how much has breached** | **NOT STARTED.** The walk is 45 s of three pages of traces (`sweep_lift`, `sweep_corridor` art exists). No people on any floor. | `Core/Rules/Sweep.cs`; `87 C3`, round v119 |
| 8 | **Walk: interactions with NPCs** | **NOT STARTED.** | `87 C1`, round v116/v117 |
| 9 | **NPCs unnamed, identified later at clock-in through events** | **NOT STARTED**, and it depends on #10 existing first. | `87 C2`, round v120 |
| 10 | **Trap emails (AI vs human), difficulty and consequences** | **CONTENT IS WRITTEN, NO SCREEN.** 15 emails exist: 5 attacks (credential request, grant access, lookalike IT, wrong thread, unexpected attachment) and 10 legitimate. Nothing displays them, no rules score them. | `content/emails/*.json`; `87` round v115 |
| 11 | **Access requests: rooms, passwords, database entry/changes** | **PARTLY, same 3 emails.** `email_credential_request`, `email_grant_access`, `email_lookalike_it` are exactly this. No screen, no consequence rules. | `content/emails/` |
| 12 | **Room colour changes with the amount of breach** | **PARTLY.** Two wear overlays (`fx/wear_a`, `fx/wear_b`) and a runtime tint exist for corruption 1..3; the three painted rooms are locked out by decision. What is missing is the binder that actually spawns the overlays: `WearOverlayBinder.cs` was specified and never written. | `16-later-list 1.1` |
| 13 | **Stamp animation + a real stamp-mark art** | **PARTLY.** The stamp works and sounds right; it lands instantly. `fx/` holds only 3 files (no press, no ink burst, no hire flash), and the APPROVE/REJECT pads are HUD rectangles with text, not stamp art. | `82 A-6`, `82 M-3` |
| 14 | **Conversation with the applicant to get information** | **NOT STARTED.** Nothing in the repo can ask a question. | `87 B1`, round v112 |
| 15 | **Validations limited per day** | **BUILT.** `ToolBudget` = 2 / 2 / 1 uses per day, reset on day change, tested. What is missing is anything that *shows* the remaining uses on screen. | `Game/Interaction/ToolBudget.cs`, `EvidenceMap.MaxUsesPerDay` |
| 16 | **More applicants per day** | **PARTLY, and worse than you think: only `day_01.json` exists** (4 applicants, 1 synthetic). Days 2-5 have no content file at all. | `content/days/`; `16-later-list 4.2` |
| 17 | **Clickable clipboard with the application form and the applicant's info** | **PARTLY.** `desk/props_clipboard.png` is drawn on the desk, and the paperwork data exists. There is no page behind it. | `art/kit/desk/props_clipboard.png` |
| 18 | **Emails displayed/received during interviews, live on the monitor** | **NOT STARTED.** Depends on #10. | `87` round v115 |
| 19 | **ALERTS shows how company security is measured** | **BUILT.** `SecurityRules`: 0-100, start 70, STABLE / SHAKY / BREACHED, four alert kinds, each alert carries a delta and a reason; the ALERTS plaque opens the panel. | `Core/Rules/SecurityRating.cs`, `SecurityPanel.cs` |
| 20 | **Company security percentage** | **BUILT** (same formula). Whether it is drawn *as a percentage* on the glass is the open half. | `HudRules.BandWord / BoardLine` |
| 21 | **A better HUD (research-backed)** | **PARTLY.** 10 clickable objects, safe-area and gutter enforced by tests; there has been no study-and-redesign pass. | `HudRules.cs`, `HudTests` |
| 22 | **Drop face-clicking; a clipboard with the ID; ID zoom beside the face; tapping the face = "I spotted a difference"** | **NOT STARTED, and it is a mechanic change, not a layout change.** Today `EvidenceMap` and `EvidencePresenter` inspect objects and zoom the *artifact*; there is no ID-vs-face comparison and no "mark a difference" verb. | needs a spec line before code |
| 23 | **Menu button** | **PARTLY.** The front door exists (ESC returns to it) and `icons/pause.png` + `icons/gear.png` are in the kit, but there is no MENU button object on the desk HUD. | `HudRules.cs` has no menu id |

---

## 2. The three things on your list that are further along than you think

1. **Security rating and alerts (#19, #20) are done and tested** -- 0-100, four alert kinds with deltas. They are
   not "to build", they are "to look at".
2. **Per-day validation limits (#15) are done and tested** -- 2 / 2 / 1, reset each day. The screen that shows
   the remaining count is the missing part.
3. **Email content for #10 and #11 is already written** -- 15 emails, attacks and legitimate, in the project.

## 3. The three things that are further behind than you think

1. **There is one day of content.** Days 2-5 do not exist as files, so "more applicants per day" and the
   five-day arc both stop at `day_01.json`.
2. **Nothing in the game can talk.** No questions, no answers, no NPCs -- #14, #8, #9 are all the same
   missing system (a conversation).
3. **The stamp is a rectangle with a word in it.** #13 needs art, not code, and there are only 3 `fx` files.

---

## 4. What I suggest adding, and why these and not others

| # | Suggestion | Why it is worth a round |
|---|---|---|
| S1 | **The Field Manual** (the in-game legend of the 9 tells) | Every mechanic on your list above *adds a tell*. Without the manual the player is guessing, and a tell they cannot name feels unfair. Layout and logic exist; it needs pages and copy. |
| S2 | **The consent screen** | `profile.consentGiven` is in the save and **nothing ever sets it**. The research mandate is a commitment in the docs; a field nobody asks about is not consent. Small, and it unblocks telemetry. |
| S3 | **Analytics actually emitting** | `AnalyticsEvents.cs` exists and nothing calls it. One event per decision, no PII. Without it the 5-day balance can never be tuned with data, only by opinion. |
| S4 | **The reason list, finished** | P2's last point. A player can be right and still not be told why clearly. It is writing, not code, and it is the cheapest fairness win in the game. |
| S5 | **Reduce-motion + a colour-blind check that cannot remove a tell** | Required for a mobile ship, and it is cheapest now while there are 10 HUD objects rather than 30. A tell that only exists as a colour is not a tell. |
| S6 | **A day-summary "what happened to the company" film** | The summary is text today. Your day-night and room-colour ideas only *mean* something if the day ends with a shot of what changed. |

## 5. The order I propose (one round each, smallest first)

| Round | Content | Your items |
|---|---|---|
| **v130.8** | the console fix (see below) + this page | -- |
| **v131** | clipboard page: application form, ID, face, and "mark a difference" | #17, #22, #2, #3, #4 |
| **v132** | inbox: the 15 emails appear, legit vs attack, a consequence | #10, #11, #18, #9 (first half) |
| **v133** | day -> night driven by the applicant index, plus the room's colour per breach | #6, #12 |
| **v134** | the walk becomes a place: floors, people, a conversation | #7, #8, #9 |
| **v135** | stamp art + press animation, HUD pass, menu button | #13, #21, #23 |
| **v136** | conversation with the applicant (the question bank) | #14 |
| **v137** | more applicants per day + days 2-5 written | #16 |
| **then** | intro film, Field Manual, consent, analytics, reasons, a11y | #1, S1-S6 |

## 6. The decisions I need from you (they block the rounds above)

1. **#6 day/night:** driven by *which applicant* is in the chair (first = morning, last = night), or keep it on
   the shift clock and let the stage change between applicants? The first needs 3 applicants a day to work at
   all -- today day 1 has 4.
2. **#16 applicants per day:** 4 / 5 / 6 / 8? This sets the shift length, the clock budget and the day-night
   stages. It is one number and it changes three systems.
3. **#22 the face/ID compare:** when the player taps the face, is that a *note* ("a difference I think I see",
   costs nothing, never proof) or an *evidence point* (costs one of the limited validations)? This decides
   whether the mechanic is fair or a trap.
4. **#1 intro:** keep the five-beat DISPATCH card, or spend the art + 8-10 voice clips on an animated backstory?
5. **#23 menu button:** pause menu with Settings / Consent / Manual / Quit, or just "back to the front door"?
6. **Which round first:** I propose v131 (clipboard + ID + notes) because it is the screen you touch on every
   single applicant.
