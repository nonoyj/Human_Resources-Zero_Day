# v179 -- A09 + A10 source candidate

**Status:** implemented in the working tree; local source gates pass; not committed, officially bundled, uploaded, applied, or verified in Unity/runtime/device. BuildVersion is 179. The user approved an untimed evidence brief before each incident.

## What changed

### A10 -- evidence-before-alarm puzzle flow

- Each of the six incident kinds has a short, visible company record shown on the incident surface *before* the alarm clock starts: recovery drill register, identity sign-in log, payroll change policy, security desk procedure, authentication prompt log, or network egress log.
- The pre-alarm screen names that source, shows the clue and one relevant plain-language glossary entry, and offers a touchable `START ALARM` action. The brief is untimed; it does not consume the existing 75-second response window.
- After `START ALARM`, the familiar alarm card shows its incident detail, a family-specific reasoning question, existing three response rows, and the existing Field Manual. Answer order, `IncidentRules` outcomes/pricing/damage, and the 8-second manual cost were not changed.
- The previously unused `PuzzleRules` six-family content now provides player-facing evidence/question copy. Existing scheduling/glossary code is not treated as proof that this surface was shipped.
- `RuntimeStateDump` reports whether the incident is open, whether the brief is still showing, whether it is settled, and the remaining seconds. BuildVersion is 179.

### A09 -- selected existing source candidate retained

- 480 minutes per day; one 15-minute STEP OUT per eligible between-interview fork; one clue from the current applicant's visible factual profile only.
- STEP OUT is disabled when fewer than 15 minutes remain; NEXT APPLICANT remains available.
- Remaining minutes, fork/applicant state, and claimed evidence persist through save/resume.

## Research basis and limits

The user-selected design adds a concise pre-alarm clue surface so the player has actually seen the evidence before being asked to infer a response. The clue statements are authored in-world company records; CISA material informed the response lesson and terminology, not the fictional facts in those records.

- CISA, *Phishing Guidance: Stopping the Attack Cycle at Phase One*: suspicious messages should be identified/reported; guidance discusses push-notification fatigue and phishing-resistant MFA. https://www.cisa.gov/sites/default/files/2025-03/Phishing%20Guidance%20-%20Stopping%20the%20Attack%20Cycle%20at%20Phase%20One%20508.pdf
- CISA, *#StopRansomware Guide*: offline encrypted backups and tested recovery are recommended. https://www.cisa.gov/stopransomware/ransomware-guide
- CISA/FBI, *Cybersecurity Incident & Vulnerability Response Playbooks*: investigation should use relevant logs and preserve evidence. https://www.cisa.gov/sites/default/files/2024-08/Federal_Government_Cybersecurity_Incident_and_Vulnerability_Response_Playbooks_508C.pdf

These sources do not validate the game's fictional records or establish Unity runtime visibility. They do not replace player-side comprehension testing.

## Verification run in the Arena workspace

- `dotnet run --project tools/CoreTests/CoreTests.csproj`: **PASS -- ALL TESTS PASSED**, including A09 `SideWorkTests` and new A10 checks for all six clues/questions/glossary entries, copy fit, the single pre-alarm action, and absence of live answers/clock during the brief.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -v:q`: **PASS -- 0 warnings, 0 errors**.
- `dotnet build tools/UnityStubs/CompileCheckPlayer.csproj -v:q`: **PASS -- 0 warnings, 0 errors**.
- PowerShell parser: **PASS -- 22 `.ps1` files**.
- `check_phase_board.py`, `check_asks.py`, `check_asks_evidence.py`, `check_orders.py`, `check_handover.py`, `check_build_version.py`, and `git diff --check`: **PASS** (after the ledger/build number was aligned).
- The missing .NET SDK and PowerShell were installed in the **Arena sandbox only** (.NET SDK 8.0.428, PowerShell 7.7.1). Nothing was installed on or run on the user's PC.
- After commit `cada38b`, `verify_fresh_clone.py` passed on the clean v179 commit. `Test-ArtPipeline.ps1` ended `ART PIPELINE OK`; publish/hash and twin-desk checks passed; PowerShell syntax parsed 22 files; project XML, script copies, source ownership, ASCII, workspace, and fresh-install checks passed. `check_menu_copy` automation was intentionally not treated as the user's original-project check; the required user-side state remains **UNCHECKED**.

## Acceptance checklist for the eventual official bundle

1. Start a run and close a day that produces an incident (day 3+ / seeded incident; a skill-triggered DataExfil is also valid). After any owed walk has finished, verify the pre-alarm card appears first.
2. Confirm the source label, clue, glossary term/meaning, and `START ALARM` target are visible. Wait several seconds: the incident timer must remain at 1:15 until the start action.
3. Tap `START ALARM`. Verify the alarm/detail/question and three familiar answers appear. The existing manual still costs 8 seconds to open and closes free.
4. Exercise all six incident kinds (by controlled seeds/fixtures), confirm clues/questions/glossary are relevant and printable, and answer each. Existing outcome, damage and trust numbers must match the pre-v179 rules exactly.
5. For A09, complete an interview with a remaining queue; test STEP OUT's 15-minute deduction, one clue from public profile only, once-per-fork behavior, 0-14-minute disabled state while NEXT remains usable, and save/resume during open/used forks.
6. Return the full HANDOVER output, Unity Game-view screenshots/capture for the brief and active card, and the `HRZeroDay-state.txt` or Console line showing `version 179` and incident brief/clock state. `check_menu_copy` stays **UNCHECKED** unless the user-side HANDOVER explicitly passes.

## Delivery and runtime evidence

This report records source implementation and source-level gates; it is not itself proof of Unity runtime, original-project apply, Android device behavior, or player comprehension. The official versioned ZIP, Drive link, hash, and delivery verification are recorded separately in the round ledger and the handover response. The official apply commands are not safe to run until a verified official bundle is delivered:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1 -Check
powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1
```
