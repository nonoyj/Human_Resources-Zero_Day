# v180 source candidate -- A09 schedule, STEP OUT dispatch, A10 answer rotation

**Status:** BuildVersion 180 source candidate, committed as `17782d8`, bundled and uploaded, then applied to the original Unity project per user HANDOVER. The supplied log confirms 2,007 manifest files, clean HEAD `17782d8`, build 0 warnings/errors, CoreTests `ALL TESTS PASSED`, and listed document gates passing except user-side `check_menu_copy`, explicitly **UNCHECKED**. One later user-supplied Unity screenshot now shows the STEP OUT/evidence applicant surface and `STEP OUT -15M / LEFT 465M`; it is archived at `proof/v180-original-project/v180-stepout-applicant-record-runtime-2026-11-25.png`. It is visual evidence only: no before/after timer comparison, one-use/disabled state, save/resume, full roster, incident-card, ending, device, or first-player evidence has been supplied. The v179 artifact remains historical and does not contain these v180 changes.

## Scope grouped

This compatible next slice finishes the A09 path and adds the bounded A10 position variation. A39 remains separate: the work here concerns an incident's existing night card, not `PuzzleRules.ForDay()` applicant scheduling or a newly invented daytime caller.

### A09 -- seeded applicant composition

Each day remains 15 applicants. Approved base targets are AI / HumanBait: D1 5/5, D2 7/3, D3 6/4, D4 6/5, D5 8/3. AI and HumanBait receive separate seed/day/salt hash variations in `{-1,0,+1}`; ordinary `HumanSolid` / `HumanNervous` applicants fill the exact remainder. AI counting uses only `SyntheticPolished`, `SyntheticCloned`, and `SyntheticCollusion`; `HumanBait` is never counted as AI. Existing day gates on cloned/collusion archetype availability remain.

The roster counts are computed from stable integer mixing, not by consuming the generator's `System.Random` stream. This keeps counts reproducible from the run seed/day and prevents count rolls from shifting the existing identity/tell generation stream. The run validator checks the approved ranges and, when given the run seed, the exact seeded counts. Tests cover all 200 seeds, all five days, 15-person rosters, archetype/ground-truth separation, all nine independent AI/bait variation pairs, determinism, and the existing factual/fairness invariants. Important consequence: the existing three-AI-hire/day cap and its mapped capture ending become reachable in principle because each target's minimum AI count is at least four. The cap/scoring code is not changed; execution and original-project ending behavior must be verified, not assumed.

STEP OUT is also wired from the visible `HudId.StepOut` through `GameHudObjects.Act` to `DeskBootstrap.StepOut`. A new headless action-path regression invokes that shared action table and checks the actual session budget/clue receipt mutation. It retains the approved 480-minute day / 15-minute cost, once-per-fork visible-profile clue, disabled-under-15 behavior, NEXT APPLICANT availability, and save/resume contract.

### A10 -- seeded answer-position rotation

The existing three choices are permuted from a stable run-seed/day/incident-kind hash. The HUD paints labels from the permuted plan, and the selected displayed slot maps back to that same plan. Semantic `Right`, `Half`, and `Wrong` slots are tracked explicitly, so each response retains its previous outcome, damage, trust/corruption effect, debrief and teaching copy. No choice text or pricing changes. The brief remains untimed; START ALARM still begins the existing 75-second clock, and Field Manual still costs 8 seconds to open and nothing to close.

### A39 boundary

A39's old `PuzzleRules.ForDay()` schedule is not connected by this work. No per-applicant/day puzzle caller, extra daily alarm, or invented gameplay path is added. The A10 caller remains the existing night incident surface only.

## Research basis and design effect

- Microsoft documents that an explicit `System.Random` seed can replay a sequence but warns that sequences may differ across .NET versions. That supports using a small, explicitly implemented stable integer mixer for the new roster-count decisions and keeping those decisions isolated from the existing RNG stream; this is not a claim that the whole game's prior generator has cross-version replay guarantees. [Microsoft Learn: Random Class (System)](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-random)
- Experimental studies of multiple-choice assessments report small and context-dependent answer-position effects, with no universal single-position advantage. That supports rotating the existing semantic answers rather than teaching a fixed slot; it does not justify changing the choices, response economics, or claiming improved learning without player evidence. [PMC study](https://pmc.ncbi.nlm.nih.gov/articles/PMC10470158/)
- CISA incident-response guidance supports using relevant logs, preserving evidence, verifying suspicious requests through trusted channels, and tested/offline recovery. It informed the source-backed incident brief's framing; it does not validate the fictional records, answer key, or player comprehension. Sources retained from v179: [CISA Phishing Guidance](https://www.cisa.gov/sites/default/files/2025-03/Phishing%20Guidance%20-%20Stopping%20the%20Attack%20Cycle%20at%20Phase%20One%20508.pdf), [CISA #StopRansomware Guide](https://www.cisa.gov/stopransomware/ransomware-guide), and [CISA/FBI Incident & Vulnerability Response Playbooks](https://www.cisa.gov/sites/default/files/2024-08/Federal_Government_Cybersecurity_Incident_and_Vulnerability_Response_Playbooks_508C.pdf).

## Changed paths

- `unity/Assets/Scripts/Core/Data/RunGenerator.cs`
- `unity/Assets/Scripts/Core/Data/RunValidator.cs`
- `unity/Assets/Scripts/Core/Data/SaveData.cs` (A09 persisted state)
- `unity/Assets/Scripts/Core/Rules/HudRules.cs`, `PuzzleRules.cs`, `IncidentRules.cs`
- `unity/Assets/Scripts/Game/Desk/IncidentCard.cs`
- `unity/Assets/Scripts/Game/Interaction/DeskSession.cs`
- `unity/Assets/Scripts/Core/Data/ShiftController.cs`
- `unity/Assets/Scripts/Core/Rules/IncidentRules.cs`
- `unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs`
- `unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs`
- `unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs` (BuildVersion 180)
- `unity/Assets/Scripts/Tests/GeneratorInvariantTests.cs`
- `tools/CoreTests/CoreTests.csproj`, `ArcTests.cs`, `IncidentTests.cs`, `NightCardTests.cs`, `PuzzleTests.cs`, `SideWorkTests.cs`, `StaffTests.cs`, `Program.cs`

## Verification state and limits

The sandbox-only toolchain was found under `/home/user/.cache/hr0d-tools` (outside PATH): .NET SDK 8.0.428 and PowerShell 7.7.1. `dotnet run --project tools/CoreTests/CoreTests.csproj -c Release` passed **ALL TESTS PASSED**, including A09 composition, actual STEP OUT dispatch/session mutation, A10 semantic position rotation, and the controlled v180 three-AI-hire test. Editor and Player Unity-stub builds passed with 0 warnings / 0 errors; PowerShell parsed all 22 scripts. The full `scripts/Test-ArtPipeline.ps1` ended `ART PIPELINE OK`.

The user's original-project HANDOVER then confirmed apply of all 2,007 manifest files at clean HEAD `17782d8` (713 commits), BuildVersion 180, .NET build 0 warnings/errors, and CoreTests `ALL TESTS PASSED`. Its document gates pass except `check_menu_copy`, explicitly **UNCHECKED**. A later screenshot visually shows the STEP OUT/evidence applicant surface, a profile record, and `STEP OUT -15M / LEFT 465M`; it does not prove the time delta, once-only rule, disabled-at-0-14 behavior, or save/resume. Roster counts, other incident-card ordering, the third-AI ending, device acceptance, and first-player comprehension remain unverified. A39 stays separate.

Additional source/document gates pass: `check_ascii.py`, `check_build_version.py`, `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_orders.py`, `check_handover.py`, `check_csharp_locals.py`, `check_project_files.py`, `check_workspace.py`, `git diff --check`, `check_ghosts.py`, `check_one_source.py`, `tools/art/publish_to_unity.py --verify` (147 sprites/data files), `tools/comp/twin_desk.py --verify` (8 layers, 9 hotspots), `check_gate_runner.py`, `check_script_copies.py`, `check_hash_literals.py`, `check_asmdefs.py`, and `check_scene_bindings.py`. `verify_fresh_clone.py` passes at commit `17782d8`. Official `Build-Bundle.ps1 -Version 180` produced a 60,745,040-byte archive; `check_bundle_shape.py` confirms 2,007 manifest entries and history at `17782d8`; `check_publish.py` confirms archive/tree parity; read-only `orders/HANDOVER.ps1 -Check` confirms v180 and the expected SHA-256. The archive and report were uploaded and metadata-verified; the local ZIP duplicate was removed. The Drive artifact details are in `docs/v180-delivery-receipt-2026-11-25.md` on Drive.

The user confirmed the original Windows repo root `C:/Users/User/HR-ZeroDay`, local branch `main`, and HEAD `17782d8`. A push sent objects but GitHub rejected the ref update with GH007 because the unpublished commit author/committer email `<YOUR_GITHUB_NOREPLY_ADDRESS>` is private; no push/upstream was established. The safe fix is to set this repo's local email to the account's GitHub noreply address, amend only the unpublished commit metadata, verify with `git show`, then push. Keep privacy enabled, do not configure globally, and do not force-push. Read-only `git ls-remote` currently shows remote `main` at `d61f01d`, the parent of `17782d8`. Preserve the confirmed pre-apply snapshot `C:\\Users\\User\\HR-ZeroDay.preapply-20261209-211207-233` (483 local files plus `.git`).

## Remaining original-project runtime acceptance (v180 applied; one STEP OUT visual capture supplied)

1. Start two fresh runs with the same seed; dump the five day rosters. Confirm each is 15 and each day's AI/HumanBait counts exactly match the same-seed schedule; repeat with a different seed and confirm only the approved +/-1 ranges, with ordinary humans filling the remainder. Do not infer AI from `GroundTruth` alone--check the three approved AI archetypes separately from `HumanBait`.
2. Finish an interview while another applicant remains. On the debrief, tap the physical STEP OUT object. Confirm one 15-minute deduction and one current-applicant visible-profile clue; press it again and confirm no second spend. With 0-14 minutes, confirm STEP OUT is visibly disabled while NEXT APPLICANT still advances. Save/resume during an open/used fork and confirm minutes, applicant index, clue and claim state persist.
3. In a controlled run, approve exactly three applicants whose archetypes are one of the three AI archetypes on the same day. Confirm the existing 3-hire cap/capture ending triggers on the third AI hire; ordinary humans and HumanBait must not increment that AI-hire count. Do not use a wrongful HumanBait verdict to create the test condition.
4. Trigger each incident family in controlled seeded runs. Confirm the existing three response labels appear in seed-determined order; answer each semantic choice in its displayed slot and verify the same response-specific outcome/damage/trust/corruption/debrief as before. Confirm the brief stays untimed until START ALARM; then the clock begins at 1:15. Open Field Manual once and confirm its existing 8-second cost, then close free.
5. Return the full v180 HANDOVER log, screenshots of the debrief fork and each incident card/order, plus the runtime state dump. Report `check_menu_copy` exactly as the user's HANDOVER reports it; do not claim device or first-player proof from Editor captures.
