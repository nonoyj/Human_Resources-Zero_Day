# v183 Android demo fast-track: source validation report

Date: 2026-11-25 (Asia/Shanghai)

## Delivery mode and scope

**SOURCE-ONLY CANDIDATE -- NOT AN APK OR RELEASE.** The protected candidate is a Git worktree on branch `demo-v183-candidate`, based on verified v182 commit `12b3cc91205b70ccd7f8ef86a96fc92c9c942b4c` / BuildVersion 182. The active dirty checkout `/home/user/HR-ZeroDay-work` remains at BuildVersion 181 and its existing changes were not edited. Candidate BuildVersion is 183. The user has now instructed delivery of the official source ZIP and PowerShell HANDOVER; that is an integration handoff to the original repo, not proof of Android build/runtime validation or release approval.

Implemented in the protected candidate:

1. `RunStartPolicy` adds opt-in deterministic Demo Mode seed `182001`. `DeskBootstrap` applies it only to a new run/restart when `deterministicDemoMode` is true; saved runs keep their saved seed. Without `HR0D_DEMO_MODE`, the default is false and production/configured seed behavior is unchanged.
2. The exact five-day applicant-type order is documented in `docs/demo-fixed-schedule-v183.md` and regression-locked by `DEMO_seed_182001_matches_documented_order`. Existing AI and HumanBait quota variation, human remainder, applicant generation, and seeded shuffle are retained.
3. A new run clears the run-scoped intro-seen flag so the existing skippable intro plays on every new run. Consent, audio, and tutorial profile choices are retained. A save resume is not reset.
4. Existing ending routes are unchanged. Source review confirms three already defined and reachable endings: survival (`ending_hold_the_line`), third AI hire in a day (`ending_capture`), and trust defeat (`ending_erosion`). The third-hire route is reachable because each day has at least four AI applicants while the existing limit is three per day. `ending_ghost_grade` and `ending_burnout` remain unmapped; no trigger was invented. This corrects an earlier planning note that had mistakenly called the hire-limit case unreachable.
5. BuildVersion and the ledger are set to 183. A-list rows were retained; `check_menu_copy` remains **UNCHECKED**. P6 remains 2/8; no platform milestone was ticked.

No new intro animation, ending animation, UI, or applicant-generation behavior beyond the opt-in seed was added.

## Source validation results

- Baseline v182 CoreTests before edits: `ALL TESTS PASSED`.
- `dotnet run --project tools/CoreTests`: `ALL TESTS PASSED` both without the demo scripting symbol and with `-p:DefineConstants=HR0D_DEMO_MODE`, including seed, intro/profile-preservation, and five-day order regressions.
- `dotnet build tools/UnityStubs/CompileCheck.csproj` and `CompileCheckPlayer.csproj`: 0 warnings, 0 errors, both with and without `HR0D_DEMO_MODE`.
- `pwsh -NoProfile -File scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`.
- `pwsh -NoProfile -File scripts/Test-Scripts.ps1`: `All scripts healthy.`
- `python3 tools/check_build_version.py`, `check_ascii.py`, `check_asks.py`, `check_phase_board.py`, `check_asks_evidence.py`, `check_orders.py`, `check_workspace.py`, `python3 tools/write_asset_metas.py --check`, and `git diff --check`: PASS after tracker edits. The A-list retains all 48 rows; P6 remains 2/8; the workspace gate reports 22.9 MB / 2,025 files within budget.
- `tools/check_bundle_shape.py`: SKIP because no bundle was built.

One initial post-change test run failed only because the new Unity C# source file lacked its required stable `.meta`; `python3 tools/write_asset_metas.py` created it, and subsequent complete CoreTests runs passed with and without the demo symbol.

## Android and Unity gate: BLOCKED / NOT RUN

- No Unity Editor/Player, `adb`, or `apksigner` executable is available in this environment.
- `unity/Assets/Scenes/` contains no scene and `EditorBuildSettings.asset` has `m_Scenes: []`. The project menu can generate the desk scene in Unity, but that Editor step was not run.
- ProjectSettings name Android package `com.nonoyj.hrzeroday`, minimum API 24, target API 35, and `AndroidTargetArchitectures: 1`; these are source settings only.
- `HR0D_DEMO_MODE` is not enabled in ProjectSettings. No APK, signing configuration, install, launch, device run, touch/safe-area review, or full demo-run evidence exists.
- Do not describe the source gates as Unity, Android, or device validation. Store readiness is also unverified.

## Required next validation / HANDOVER

The official project-source ZIP is intended for integration into the original repository at `C:\\Users\\User\\HR-ZeroDay`, after its read-only HANDOVER preflight is reviewed. It is not a separate test project and does not itself make a deployable Android demo.

1. Run the read-only `orders/HANDOVER.ps1 -Check` command against the downloaded ZIP and send the complete check log before applying. The bundle's HANDOVER is read-only in this mode.
2. After reviewing that preflight, apply through the official HANDOVER command to the original repository; it makes a verified pre-apply snapshot before replacing files/history, then builds and runs source/document gates. Preserve that snapshot.
3. In Unity, run `HR//0D > Setup Project (one click)` to generate/add the desk scene, then confirm the Android build scene list is populated.
4. For the demo Player only, add `HR0D_DEMO_MODE` in Android Player Settings > Scripting Define Symbols; verify Demo Mode is active. Keep production builds without the symbol.
5. Build the Android APK, install and launch it on the target device. Start a new run and verify the exact applicant sequence/counts in `docs/demo-fixed-schedule-v183.md`; exit and resume a save to confirm seed/order and intro state persist; start a fresh run to confirm the skippable intro reappears while consent/audio settings remain.
6. Exercise only the three existing ending routes; do not route to `ghost_grade` or `burnout` by guessing. Return the full apply HANDOVER output, APK build log, device/model/API, and screenshots/video. Unity source gates do not establish these runtime outcomes.
7. Keep `check_menu_copy` **UNCHECKED** unless the user's HANDOVER explicitly reports PASS.

Until Unity scene setup, Android APK build/signing, installation, launch, full-run review, and device evidence exist, this source candidate is not a finished/deployable Android demo. The ZIP, if delivered, is an official source-project integration bundle only.
