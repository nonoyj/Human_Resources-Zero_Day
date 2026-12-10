# v184 -- In-game Security guide (source candidate)

**Status:** Source edits are in the isolated `security-guide-v184` worktree. CoreTests pass in default and Demo Mode configurations; Editor and Player stub compiles pass with and without the demo symbol; the Art Pipeline, script suite, and required source/document checks pass. The status/research note itself is uploaded and verified in the approved Drive folder. The clean committed official ZIP has passed bundle-shape validation and local read-only HANDOVER preflight; the ZIP and this report are Drive-verified. Exact Drive identity and hashes are in the round handoff. Unity import/Play, Android build, and device validation remain unperformed. Do not treat source gates as runtime proof.

## User-selected scope

The user selected **In-game Security guide** as the next source bundle. Add only a read-only explanation to the existing Help / Field Manual pages. Keep scoring, thresholds, trust, corruption, synthetic-hire rules, Human Ruin, applicant decisions, incident outcomes, inbox outcomes, Demo Mode quota behavior, and production randomization unchanged. Do not resume the stopped MP-08/09/10 evidence review.

## Source-of-truth findings

Reviewed the live rules and presentation source before writing copy:

- `SecurityRules.Compute` builds a 0-100 base from 60% Trust, 30% inverse Corruption, and a 10% component that falls with synthetic hires. It anchors a healthy-or-better state at 70. `SecurityRules.AfterHumanRuin` subtracts the existing run's Human Ruin from that base and clamps at zero.
- Existing bands are STABLE at 70+, SHAKY at 40-69, and BREACHED below 40.
- Applicant rules require evidence to support a verdict; Contain is separately gated on an opened scan and supported evidence. The guide does not describe scan as sufficient proof by itself.
- Incident rules distinguish full, partial, wrong, and ignored responses. The guide points back to the visible incident log instead of inventing a universal answer.
- Inbox rules distinguish real mail from hostile mail, and apply a penalty once for an actionable missed deadline. The guide says to use visible evidence and handle actionable deadlines.

The two added pages are appended to HelpCopy: page 5 explains the rating and page 6 gives the existing evidence-led practices. Each page is bounded by the existing 31-column/10-row Field Manual raster layout. The existing page counter, close/turn controls, and HELP entry point are reused. No new control, state, save field, action path, or score rule is introduced.

## Research and design decision

1. [GOV.UK -- Writing for user interfaces](https://www.gov.uk/service-manual/design/writing-for-user-interfaces) recommends clear user language, short sentences, one idea per sentence, and beginning with only the help text justified by user need. This led to two short, purpose-labeled pages rather than a broad Security tutorial or dense prose; copy uses the game's existing terms and observable evidence.
2. [Nielsen Norman Group -- 10 Usability Heuristics Applied to Complex Applications](https://www.nngroup.com/articles/usability-heuristics-complex-applications/) recommends keeping information needed for a task visible or easily retrievable, supporting recognition rather than recall, and minimizing irrelevant content in complex workflows. This led to on-demand Help pages in the existing Field Manual, rather than adding extra controls or crowding the live desk.
3. These heuristics are design guidance, not player-comprehension evidence. No user study or in-Unity readability test has been performed for this addition.

## Change inventory

- `unity/Assets/Scripts/Game/Desk/HelpPage.cs`: append two read-only Security pages; clarify that HelpCopy is now a six-page manual.
- `unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs`: remove the stale "two pages" comment; runtime behavior is unchanged.
- `unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs`: set the provenance string to 184 for the candidate.
- `tools/UnityStubs/*.csproj`, `scripts/Test-ArtPipeline.ps1`, and `tools/check_asmdefs.py`: add explicit Editor/Player demo-symbol compile coverage so the pre-existing `HR0D_DEMO_MODE` branch is actually tested rather than failing the assembly guard. This is test-harness/gate coverage only; Demo Mode behavior and production randomization are unchanged.
- `docs/v183-demo-fast-track-validation-2026-11-25.md`: normalize its one non-ASCII dash to satisfy the repo's existing ASCII gate; no content meaning changed.
- `tools/CoreTests/HelpPageTests.cs`: update expected total page count and add assertions for rating facts and advice cues.
- `tools/CoreTests/PageTests.cs`: make its diagnostic say "every help page" because the existing test iterates all pages.

## Checks completed in this workspace

- `dotnet run --project tools/CoreTests -c Release`: `ALL TESTS PASSED`.
- `dotnet run --project tools/CoreTests -c Release -p:BuildDemoMode=true`: `ALL TESTS PASSED`.
- `CompileCheck.csproj` and `CompileCheckPlayer.csproj`, each with and without `-p:BuildDemoMode=true`: 0 warnings, 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`; it now builds the normal and demo-symbol Editor/Player variants and runs CoreTests both ways.
- `scripts/Test-Scripts.ps1`: `All scripts healthy.` PowerShell parser: 22 files passed.
- `tools/check_asmdefs.py`, `tools/check_build_version.py`, `tools/check_asks.py` (49 rows at the original v184 candidate validation; subsequent A50/A51 cleanup raised the integration list to 51), `tools/check_asks_evidence.py`, `tools/check_phase_board.py` (P6 2/8), `tools/check_orders.py` (15 files), `tools/check_workspace.py`, `tools/check_scene_bindings.py`, `tools/check_project_files.py`, `tools/check_script_copies.py`, `tools/check_apply_fresh_install.py`, ASCII, PowerShell syntax and `git diff --check`: PASS.
- Static copy/layout: every page stays within 31 columns/10 rows; all six page markers and last lines paint in the existing raster regression.

## Validation still required

The headless source gates listed above have been run and passed; the candidate is committed and official bundle build, shape validation, local read-only HANDOVER preflight, and Drive upload verification are complete. Remaining steps are original-project integration/runtime steps:

1. In the original project, run the canonical read-only HANDOVER check first with the delivered ZIP. Review the entire output before any apply; do not use a separate test project.
2. After reviewing the check output, apply through the prescribed HANDOVER workflow. After original-project apply, Unity check: on the live desk tap **HELP**, advance to pages **5/6** and **6/6**, and confirm the rating weights/bands/Human Ruin note and evidence-led advice are legible, page navigation/Close still work, and no score changes from merely opening or paging the guide. Return the full HANDOVER output plus screenshots of both Security pages and the Console warning/error counts. Those checks do not establish Android/device readiness or pass `check_menu_copy` unless HANDOVER itself says PASS.
