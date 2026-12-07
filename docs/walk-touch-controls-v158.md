# v158 fixed touch controls for the after-hours walk -- historical implementation note

## Decision and scope

This records the historical v158 proposal and implementation trail. The user subsequently broadened scope to touch-first controls throughout the game and explicitly removed gameplay keyboard input/live keyboard-only controls, then specified circular CLOCK OUT + INTERACT controls side-by-side on the right, no jump, and a HUD button for the existing check/board action. The v159 source implementation and current evidence are recorded in `docs/mobile-controls-v159-report.md` and `docs/mobile-controls-system-v159-proposal.md`. No walk-rule or world hit-geometry change was authorized.

## Implemented

- Added `WalkTouchLayout` in top-down 480x270 page pixels. Its room stick center is `(58,174)`, radius 36 px, horizontal travel 26 px, and the fixed row occupies y=`222..270` (48 px tall).
- Added a horizontal thumbstick visible over the lower-left room area. Drag maps to the existing left/right held movement booleans; it does not change `WalkState.WalkSpeed`, gravity, jump, floor limits, anchors or reach.
- Reflowed the bottom row: CLOCK OUT is the first target at `(4,222,108x48)`; the contextual target follows at `(116,222,160x48)`. It displays the exact `InReach.Verb` (`TALK`, `WATCH`, or other existing contextual verb), or `NO TARGET` when there is no reachable anchor. Action taps still call `SweepAct()` and therefore retain the existing rule-owned reach gate. CLOCK OUT uses `SweepClockOut()`.
- The historical v158 runtime patch kept keyboard alternatives visible (`A/D MOVE`, `J JUMP`, `UP/SPACE ACT`, `TAB BOARD`; `X` is included on CLOCK OUT) and kept old screen-left/right/center tap shortcuts. This conflicts with the user's later all-game mobile-only direction and must be replaced before calling the game touch-only.
- Corrected the walk update route so a present-but-idle keyboard device no longer returns before pointer/touch processing. Captured taps commit only on a quick release in the same control. Stick state clears on release, lost pointer, focus loss, and component disable.
- Current source now draws the fixed stick, compact circular CLOCK OUT + INTERACT pair, and CHECK HUD control, with no live keyboard hints; walk keyboard actions and jump were removed from runtime routing and CHECK calls the existing `SweepReadBoard()` action. The visible controls were reduced to 40 px CLOCK OUT, 44 px INTERACT medallion with attached 54x9 px label, 36 px CHECK, and 44 px stick; each action button retains a 48 px circular hit target. These are page pixels, not verified dp. The RPG-inspired reticle/bezel treatment uses project-style steel and amber accents rather than imported fantasy assets. This is source inspection only: no Unity compilation, editor play, or device test has verified it. Offline render: `proof/v158-touch-controls/offline-layout.png` (three pages; mockup only, not a Unity/runtime capture). It uses local 960x540/480x540 room resources; current Drive-approved art is not established. Other game screens still have keyboard input and need the broader audit/port.
- Added pure layout/routing geometry assertions in `tools/CoreTests/WalkTests.cs`.

## Evidence and gates

- `python3 tools/comp/preview_sweep.py --check` **PASS** (all three hire counts; 64 columns x 19 caption rows; art present). This is an offline page-layout gate, not a Unity rendering or touch test.
- `git diff --check` **PASS** at the time of this note.
- `tools/check_build_version.py`, `tools/check_csharp_locals.py`, `tools/check_project_files.py`, `tools/check_workspace.py`, `tools/check_asks.py`, `tools/check_asks_evidence.py`, `tools/check_phase_board.py`, `tools/check_handover.py`, `tools/check_orders.py`, `tools/comp/preview_sweep.py --check`, and `git diff --check` **PASS** after the v158 edits.
- Repository-wide `tools/check_ascii.py` was attempted and **failed on the pre-existing non-ASCII characters in `docs/p6-clarity-touch-affordance-batch.md`**. That v157 research note was not altered as part of this separate walk-control change.
- **CoreTests / Unity-stub compilation not run:** `dotnet`, `csc`, `mcs`, and `mono` are not installed in this workspace. Do not represent previous v157 test results as v158 validation.
- No Unity Editor Play, physical phone, device-scale/48 dp, safe-area, multi-touch, or first-time-player result is available. 48 px here means 48 page pixels, not a claim of 48 dp. Confirm actual dp target sizes on the device.
- User-side `check_menu_copy` remains **UNCHECKED**.

## Review notes / remaining risks

- The custom room page and its top-down hit-test share `WalkTouchLayout`, but the joystick can visually cover some lower-left room pixels. Check for overlap with authored room information in Unity Play; do not modify any world-object hit geometry without separate authorization.
- The horizontal stick is digital-speed movement after a small axis dead zone, because the existing walk rule accepts left/right booleans. It is not analog-speed movement.
- The exact contextual verb is visible only when the rule reports an in-reach anchor; otherwise the action target is visibly disabled. The existing in-world cue remains unchanged.
- The 48 px control row reduces available caption rows; offline preview says 19. Confirm critical page copy remains readable in the real font and rendered scene.
- Official v158 ZIP / upload / apply handover was not produced. `pwsh`/`powershell` remain unavailable; preserve the source and report no package or Drive link until the authorized packaging and verification route can be completed.
