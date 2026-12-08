# 83 -- PHASE TRACKER

> **Current-state warning (mobile-polish continuation):** this page is a historical six-phase snapshot and conflicts with the standing eight-phase board in `orders/05-phases.md`. For current phase status use `orders/05-phases.md`; for active request state use `docs/95-THE-ASKED-FOR-LIST.md` and the user's latest HANDOVER. Current source/work evidence and open MP-01..MP-09 items are in `docs/mobile-polish-batch-map-research.md`. The user selected MP-08; v171 BUG-283 code is an uncompiled source candidate documented in `docs/v171-security-rating-parity.md`. Do not copy this page's v166/v167 state forward as current.

**One page that answers "where are we, what is left, how close is the end".** Updated 2026-12-08.
`.\scripts\Where-Am-I.ps1` prints the live state; this page is the plan that state sits in.

Read the bar like this: `[##........]` -- done / total, so a glance says how much of the phase is behind us.

---

## The whole project, in six phases

| # | Phase | Bar | State |
|---|---|---|---|
| P1 | **Vertical slice** -- desk art, applicant, CRT, letter, stamp, day summary | `[########..]` 8/10 | playable end to end |
| P2 | **The loops** -- 5-day run, scoring, reasons, trust, corruption | `[#########.]` 9/10 | **five-day arc + three endings, tested end to end (v101)**; the reason list is still short |
| P3 | **The after-hours sweep** -- walk, traces, pages, key strip | `[##########]` 10/10 | **done in v97** (`docs/90` BUG-057) |
| P4 | **Save, resume, audio, endings, intro** | `[########..]` 8/10 | save + resume + endings + intro slot + **the room and 7 cues (v105)**; the spoken intro waits on BE2 |
| P5 | **Replenish** -- art sweep, look, animation feel (`docs/82`) | `[##########]` 8/8 | **COMPLETE in v119.7 -- front door locked in v118-v119.4**: layered room, glow layer, defined floor and wall, grounded table, pointer interactivity, and a room the game can actually READ (BUG-082) with the selection reading as lit rather than disabled. Last item landed in v119.7: the day summary arrives in four ordered beats (`RunLedger.SummaryBeatsShown`), skipping on input |
| P6 | **Ship** -- Android build, QA matrix, store assets | `[##........]` 2/8 | **Current P6 QA:** v166 is applied to the original project: user HANDOVER confirms 1,931 manifest-exact files, clean HEAD `c0e69dd`, BuildVersion 166, successful build and ALL TESTS PASSED; `check_menu_copy` remains UNCHECKED. The returned 1920x1080 / 120-DPI dump is Unity Editor/PC only. Its automatic capture happened while the front door owned input and emitted a misleading desk HUD/rules mismatch. v166 defers that one-shot capture until desk input, labels the active input owner, and suppresses desk HUD/hotspot clickability conclusions in menu/intro/walk modes. Physical device QA, Android build/signing, store assets, consent screen, Field Manual completion and endings remain open. See `docs/v166-context-aware-runtime-diagnostics.md`. v167 source adds uniform 120 ms press acknowledgement to remaining generic HUD actions (CONTAIN, incident answers, Continue), retaining every action and hit bound; see `docs/v167-action-press-feedback.md`. Original-project apply/Unity review and all final P6 validation remain open. |

**The honest headline: the game is playable and correct; it is not yet finished and not yet pretty.**
Roughly 55 % of the work is behind us, and the remaining 45 % is mostly *breadth* (audio, intro,
ship) rather than new mechanics.

---

## What phase are we in *this week*

**P1 -> P2, with P3 CLOSED.** Concretely, in order:

1. [x] the desk boots and plays in an empty scene
2. [x] 9 hotspots that look clickable and respond where they are drawn
3. [x] the read-out, the letter, the stamp, the day summary
4. [x] the after-hours walk with copy on its own band
5. [x] **the walk's page placement is correct** -- closed in **v97** (BUG-057): the composed page is what
   draws, its copy is laid out by Core's own rows, and the walk is no longer tinted by the daylight
6. [ ] the stamp + reason loop is the teaching mechanism (it stamps, but the reason list is short)
7. [x] **a 5-day run with an ending** -- v101
8. [ ] audio hooks
9. [ ] Android build
10. -> then P5 replenish, one scheduled pass, everything cosmetic at once

**Next three rounds, by subject (not by date):**

| Round | Subject | Ends with |
|---|---|---|
| v99 | **the tools hold**: Where-Am-I survives every repo state it reports on | seven states, seven passes, in the gate |
| v98 | **the walk reads**: the strip is painted once, in one space, and a fresh install stays clean | the walk's key strip is the right way up, and `Where-Am-I` says *clean* |
| v97 | **the walk draws** -- one page texture, Core's rows, no tint, a bracket instead of a panel | you press SPACE and the page changes |
| v101 | **the five-day arc**: the run has a through-line, and three endings read the whole run | you can start on day 1 and finish on a verdict |
| v102 | **the intro slot**, and an install that cleans up after Unity | **confirmed on screen by the player, 2026-11-27** |
| v103 | **an installer that can deliver its own fixes** | **confirmed: 143 strays swept, one apply, clean** |
| v104 | **the install command a human can read** | three plain commands replace one .NET one-liner |
| v105 (this one) | **the room and its cues**: 9 generated sounds, two beds, 7 cues wired to the desk | it sounds like an office at night |
| v106 | **phone-shaped smoke test** (no new features) | the letter, the walk band and the HUD at 20:9 |
| v107 | **the spoken intro**, when BE2's clips land (ADR-009) | DISPATCH says the five beats out loud |

---

## What is NOT in any phase (so it stops being asked)

- Google Docs handoffs, Git LFS, portrait orientation, a server backend for v1, real-time shadows on the
  desk, player face customisation -- all recorded as deliberately absent in `docs/16-the-later-list.md` #6.

## What waits for you, and blocking nobody

- **A-1 faces**: bigger portrait for the letter page (your answer: **A**). This is a P5 item; nothing else
  depends on it, so it does not hold up v91/v92.
- Ending copy (5 endings) and the 12 day-events belong to the content owner; the code for both exists.

---

## How to tell me to slow down or speed up

- **"Where are we?"** -> I open this page and say the bar, the phase, and the next three rounds.
- **"Park it."** -> the item goes to `docs/90-bug-log.md` PARKED FOR REPLENISH with an id, and P5 is where
  it gets fixed. Nothing parked is forgotten; nothing parked blocks a playtest.
- **"Fix it now."** -> it jumps the queue and the bar for the current phase moves.
