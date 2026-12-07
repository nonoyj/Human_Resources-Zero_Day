# v156 -- Applicant world-tap routing fix

## Scope

Restore touch/mouse dispatch for applicant-body hotspots when no HUD object owns the press. This is an input-routing correction only: it does not change hotspot geometry, clue/evidence rules, applicant generation, scoring, verdicts, timing, or the deferred name/impersonation idea.

## Root cause

`GameInputRouter.ObjectAt()` asks `GameHudObjects.IdAt()`, which only resolves HUD controls. On a bare applicant/body region it returns `null` on both press-down and release. The release path previously required a non-null HUD ID to satisfy `PointerRules.IsTap`, so it returned before `DispatchPointer()` could call `FindAt()` and route the applicant hotspot. The body target and evidence presenter existed; the world tap never reached them.

## Change

- Added `PointerRules.IsWorldTap`: a short release is accepted when it ends outside HUD controls and stays within the existing press-slop tolerance.
- Kept HUD presses on their existing same-object path; world presses that end on a HUD object, drift beyond tolerance, or become holds remain rejected.
- The accepted world release enters the existing `DispatchPointer -> FindAt -> HotspotInteractor -> DeskBootstrap.OnHotspot -> EvidencePresenter.Inspect` route. No second hit-test or evidence implementation was added.

## Research and implementation rationale

The primary investigation was a call-path trace of the production router, the HUD ID lookup, hotspot hit-test and existing presenter. That trace identified the missing distinction between a HUD-target tap and a bare-room/world tap. Unity's Input System reference documents mouse press and release as distinct per-frame states (`wasPressedThisFrame` / `wasReleasedThisFrame`); the fix preserves the existing down/release contract and changes only how a room press with no HUD ID is classified: [Unity Input System migration reference](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.1/manual/Migration.html). This source supports the input-event model, not the game's clue design; no gameplay/UX claims are inferred from it.

## Regression and runtime evidence

- Added `world_taps_reach_applicant_hotspots_without_hud_ids` in `InputPathTests`. It covers a bare-room tap, allowed small wobble, ending on HUD, large drag, and hold.
- The user ran the full CoreTests suite from the repository root after applying the source fix: **`ALL TESTS PASSED`**. The new world-tap test and rapid-next-action test both passed.
- The user then confirmed in Unity Play, "It now properly works." Their supplied screenshot shows a cyan applicant hotspot outline and the `LANYARD AND ..` inspection callout, demonstrating that the live body tap reaches the inspection presenter. The Console counters visible in that screenshot show 0 warnings and 0 errors (14 info logs).
- This confirms a body hotspot responds; it does **not** separately verify the Step 5 `skin_band` identification-note pairing for a synthetic applicant, nor Android-device scale/touch, first-time-player clarity, or the user-side `check_menu_copy` gate.

## Workspace verification

The v156 working tree passed the agent-side CoreTests suite (`ALL TESTS PASSED`), Unity-stub CompileCheck (`0 Warning(s), 0 Error(s)`), `Test-ArtPipeline.ps1` (`ART PIPELINE OK`), art publish verification (147 sprites, SHA-256 verified), twin-desk verification (8 layers + 9 hotspots), agent-side menu reference verification, asked-for/evidence gates, phase-board validation, PowerShell syntax parsing (22 scripts), and ASCII validation. These are repository/source checks; they do not establish that the versioned bundle has been applied to the user's original project or that Unity Play ran against the packaged v156 bundle.

## Delivery boundary

The v156 bundle carries this source fix and its regression gate. The original-project interaction was already runtime-confirmed against the patched source before packaging; applying v156 adds the official version identity and bundle history. The deferred run-level unique-name/AI-impersonation feature remains out of scope.
