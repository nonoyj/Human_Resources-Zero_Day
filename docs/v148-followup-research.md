# v148 source follow-up research: debrief imprint lifetime and authored endings

## Scope and evidence boundary

v148 groups two bounded, source-compatible items: (1) the reported APPROVE/REJECT word impression outliving its debrief Continue transition, and (2) A19's already-authored ending documents being unused by the live ending screen. It does not alter verdict/scoring/reason semantics, next-applicant routing, ending-trigger rules, or add the unimplemented game-over causes. Evidence in this note is source inspection, headless tests, and compile checks; no new Unity Editor, device, or player-run evidence is claimed.

## 1. Debrief stamp-impression lifetime

### Trace

`GameHudObjects.BuildModel()` sourced `StampImpressionVisible` solely from `DecisionInputController.LastCommittedDecision`. The controller retained that decision until `NextApplicant()`. `DeskBootstrap.Continue()` can leave a debrief for a walk or timed day-summary path before `NextApplicant()` runs, so the impression's stored lifetime was longer than the authored model comment ("during debrief"). The sample Unity screenshot shows the impression correctly present *during* the rejected debrief with CONTINUE; it does not show the frame after CONTINUE.

### Change

The debrief's Continue path now calls `DecisionInputController.ClearCommittedImpression()` immediately after debrief dismissal. This clears only the APPROVED/REJECTED indication; it deliberately preserves the committed applicant snapshot and decision lock until the ordinary `NextApplicant()` transition. Therefore the now-working applicant advance, the visible debrief subject, and verdict safety are not bypassed. Existing next-applicant cleanup remains in place as a second lifecycle boundary.

### Regression

`NextApplicantClearsPriorImpressionAndRearmsVerdicts` now models both transitions: while debrief is active the impression and old displayed applicant remain; dismissing debrief clears only the impression while retaining the lock and displayed identity; `NextApplicant()` then unlocks and exposes clean, reachable pads. The test is in `tools/CoreTests/ControlAffordanceTests.cs`.

## 2. A19: load the written ending content

### Source and runtime findings

`content/endings/` already has five JSON files, mirrored under `unity/Assets/Resources/Content/endings/`. `GameHud.OutcomeCopy()` previously hard-coded three one-line outcomes and had no reader for the authored title/body/reflection fields. The current `ShiftController` has three coded outcomes with matching authored tags (`Survived`, `DefeatedPerfectEmployee`, `DefeatedGhostQuota`) plus three legacy enum values with no trigger logic. Important reachability correction: the hire-limit branch is coded, but A03's current daily roster plans contain only 1,1,2,2,2 synthetics, so `DefeatedPerfectEmployee` cannot presently be reached in normal play. Thus only survival and trust defeat are currently playable; the capture narrative is mapped but dormant unless A03's content plan changes. The authored data tags explicitly support `win`, `defeat_capture`, and `defeat_trust`; the remaining two authored types are `defeat_distractor` and `defeat_quit`.

### Implementation choice

`EndingLoader` uses the existing content convention: typed `Resources.Load<TextAsset>` from an extension-free `Content/endings/<id>` path, then `JsonUtility` deserialization. IDs are allow-listed, documents are validated and cached, and missing/malformed data logs once before the existing compact copy fallback. The typed Resources path and no-extension rule follow Unity's documented API. `GameHud` now renders title, all authored body paragraphs and the "COULD HAVE DONE" reflection using the existing shared word-wrap and ending panel; `{trust}`, `{corruption}`, `{caught}`, `{total}`, and `{wrongful}` tokens are filled from the live run/ledger. An explicit map connects the three coded outcomes to the matching authored ending tags. Only `Survived` and `DefeatedGhostQuota` are currently reachable under normal generated rosters; `DefeatedPerfectEmployee` is a coded-but-unreachable branch because of A03's current plan. The three additional legacy enum values remain deliberately unmapped: `ending_ghost_grade` and `ending_burnout` are loadable by allow-listed IDs but need an agreed/implemented run cause before activation.

### Regression

`EndingContentTests` validates all five documents, byte-identical source/Resources copies, outcome mapping, refusal of arbitrary resource paths, token expansion, and non-mapping of unsupported outcomes. The Unity runtime loader/presentation compiles in `CompileCheck`; its live Resources lookup still needs original-project Unity verification.

## Research sources

- Unity 6 `Resources.Load` API: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/resources/load — `Resources.Load<T>` returns null for a missing/wrong type; paths are relative to a Resources folder and must omit file extensions. This led to typed `TextAsset` loading, a known-ID allow-list, null-safe fallback, and extension-free lookup.
- Unity 6 Resources system manual: https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/assets-managing-runtime/assets-resources-system/loading-resourcesat-runtime — Resources are bundled into the player; appropriate for a small static built-in content set, but not intended as a remote patching system and missing string paths need explicit tracking. These ending documents are five small built-in files and the content pipeline already publishes them to Resources, so this round uses the existing arrangement rather than adding another delivery system; the runtime cache and content mirror gate keep lookup bounded and observable.
- Project-specific evidence: `docs/90-bug-log.md` BUG-274/v147 trace; `DecisionInputController`, `DeskBootstrap.Continue`, `GameHudObjects.BuildModel`, `GameHud.OutcomeCopy`, `ShiftController.CheckDefeat`; current five ending JSONs and `docs/95-THE-ASKED-FOR-LIST.md` A19. These establish the lifecycle and existing mappings; external research does not determine game semantics.

## Verification status (agent-side source gates)

- `dotnet run --project tools/CoreTests -c Release`: `ALL TESTS PASSED`, including the new lifecycle and content tests.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: Build succeeded, 0 warnings, 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`; `scripts/Test-Scripts.ps1`: `All scripts healthy.`
- `python tools/verify_fresh_clone.py`: `PASS` on committed source `a2e8d0f` (1,823 files; import settings, assets, pages and inspect panel all verified).
- `publish_to_unity.py --verify`, `twin_desk.py --verify`, `write_unity_metas.py --check`, asks/evidence/phase/orders/build-version/workspace/project-file/C#-locals, PowerShell parser, fresh-install regression and agent-side `check_menu_copy.py --require` all passed.
- The player-side `check_menu_copy` remains **UNCHECKED**; these agent-side checks do not change the user's HANDOVER status.
- Official bundle shape and read-only `HANDOVER.ps1 -Check` passed for the v148 candidate; final artifact identity is reported separately in the visible delivery receipt.
- Unity Editor Play, original-project build/HANDOVER, on-device scale/touch, actual Resources import and ending narrative layout remain unverified pending the player's original project. Source/headless evidence is not runtime evidence.
