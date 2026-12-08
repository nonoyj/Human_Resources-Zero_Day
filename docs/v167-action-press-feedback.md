# v167 -- Shared press acknowledgement for remaining HUD actions

**Status:** implemented in source; CoreTests and CompileCheck are run in this workspace. The generated rasters are offline stub/render evidence only. The original-project apply, Unity Play review, device-scale/touch acceptance, and user-side `check_menu_copy` remain unverified.

## Scope

The chosen A16 batch was an audit of menu, incident, CONTAIN, and Continue affordances. The root menu already has an explicit idle/focus/two-tap-arm distinction (per `MenuView.ArmOrConfirm` and the existing menu gates), so its action model and row layout were left alone. The remaining shared HUD gap was concrete: `DrawObjects` supplied its timed 120 ms press progress only to page/openable controls and APPROVE/REJECT stamps. Standard action plates such as CONTAIN, incident answers, and CONTINUE therefore remained in hover styling until release.

## Implementation

`ObjectPlate.DrawObjects` now sends a pressed object's bounded 0..1 progress over the existing 120 ms window to every enabled HUD object. Generic plates and flat action labels immediately seat their word/object one raster pixel on pointer-down, then inset the plate rim one more pixel at the animation midpoint. The effect applies uniformly to CONTAIN, incident answer rows, CONTINUE/NEW RUN, and other generic controls; the existing page/openable/stamp-specific painters continue to use the same progress path.

No rules, route, labels, hit rectangles, timers, scoring, ownership, controls, or menu row geometry changed. No change is made to the user's final-stage APK/Editor/device validation deferral.

## Research-to-design basis

The A16 source audit in `docs/A16-controls-affordance-research.md` records the direct reference review and design decisions:

- Nielsen Norman Group's [Beyond Blue Links](https://www.nngroup.com/articles/clickable-elements/) supports consistent visible signifiers and keeping noninteractive readings visually distinct.
- Game Accessibility Guidelines' [clear indication of interactive elements](https://gameaccessibilityguidelines.com/give-a-clear-indication-that-interactive-elements-are-interactive/) says not to make touch discovery depend on hover.
- Nielsen Norman Group's [Visibility of System Status](https://www.nngroup.com/articles/visibility-system-status/) supports immediate acknowledgement that input registered.
- Xbox Accessibility Guideline [113, UI Focus Handling](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/113) supports distinguishable focus/interaction states using more than a subtle glow.

Those findings informed a small, redundant tactile change rather than another icon or extra copy: immediate label/object travel plus the existing edge/fill treatment, with the current label and action unchanged. The menu's already-distinct touch arm remains unchanged.

## Evidence and checks

- `tools/CoreTests/ControlAffordanceTests.cs`: raster differences for CONTAIN, CONTINUE and an incident answer on first pointer-down; verifies no painted pixels escape their authored target; verifies live `HudRules.Objects` -> `DrawObjects` routing for all three.
- Offline 480x270 renders: `proof/v167-control-press/hudcontainpress.png`, `hudnightpress.png`, `hudcontinuepress.png`. These use the game's painter through `RenderDump`; they are not Unity Editor or Android evidence.
- `dotnet run --project tools/CoreTests -c Release`: `ALL TESTS PASSED`.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: passed, 0 warnings / 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`; all 147 sprites and 21 reference sheets are consistent.
- `scripts/Test-Scripts.ps1`: `All scripts healthy.`
- `publish_to_unity.py --verify`, `twin_desk.py --verify`, `check_menu_copy.py`, `check_ghosts.py`, `check_apply_fresh_install.py`, `check_handover.py`, `check_powershell_syntax.py`, C# locals/project-file/asks/asks-evidence/phase/order/workspace checks: all passed. The menu-copy result is the source regeneration gate only; it does not change the user's original-project `check_menu_copy` status, which remains UNCHECKED.
- RenderDump emitted pre-existing NuGet advisories for SixLabors.ImageSharp 3.1.5 (NU1902/NU1903); the renderer completed and wrote all three images. This did not affect the CoreTests or CompileCheck results.

## Next

Apply the official v167 bundle to the existing original project only after the read-only HANDOVER preflight is reviewed. The user deferred Editor smoke test, APK build, and RMX2170 device QA until all implementation batches are complete. Keep `check_menu_copy` **UNCHECKED** unless the user's own HANDOVER explicitly establishes a pass.
