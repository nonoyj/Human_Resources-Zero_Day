# v159 mobile-controls batch -- touch-first, no keyboard-required gameplay

**State:** Source candidate integrated into the original Unity repository. Headless C# suite and Unity-stub compile gates pass. This is not a Unity Editor Play/device acceptance claim and is not release approval.

## User-approved scope

- Remove gameplay keyboard routes and keyboard-only visible instructions across the active game.
- Retain existing action semantics, rules, timing, reach, hit geometry, page ownership, verdict/scoring behavior, and enabled/disabled conditions.
- Walk: side-by-side circular **CLOCK OUT** and **INTERACT** on the right; no JUMP; visible **CHECK** HUD action routes to the existing board/check action.
- Preserve the walk's existing movement speed, in-reach contextual action and world hit geometry. No phone build was requested; desktop Unity Editor Play is the next user-side validation mode.
- Current interaction remains touch/mouse pointer based. Development diagnostics may still report keyboard device presence; they do not route gameplay.

## What changed

`GameInputRouter.Update()` no longer polls keyboard input or sends keyboard-only gameplay commands. The active menu, intro, incident/ending, page, desk, and walk controls continue through their existing touch/mouse or HUD object paths. Touch pointer position is used for touch-only menu events rather than stale mouse coordinates. Intro now exposes touch-accessible Continue and Skip targets. The existing six reason choices remain on their same decision-selection actions and are touch-addressable. Clipboard photo, close and hold-to-lower targets remain available through touch-owned HUD objects; the hold animation and modal ownership are preserved. On the walk, fixed touch capture handles simultaneous independent contacts, cancellation, focus loss, pause and page transitions; the circular buttons call the existing `SweepClockOut()`, `SweepAct()` and `SweepReadBoard()` methods. The jump path and live keyboard-only walk coaching are absent. The walk's state/speed/reach/action rules are not retuned.

The project version is `159`. Walk button release now uses the existing shared `PointerRules` tap threshold (0.45 s) and canvas press slop (6 px), not a new 0.70 s / 18 px allowance; the in-reach check still comes from existing walk state. The former v158 offline layout picture is only an offline mockup; it is not Unity evidence or approved-art sign-off.

## Research basis and concrete consequences

- Unity Input System 1.11.2 Enhanced Touch documentation explains touch lifecycle/history and distinct finger IDs, and requires explicit enablement. This informed two independent captured finger records, clean handling of `Canceled` and missing contacts, and explicit Enhanced Touch enable/disable rather than sharing one ambiguous primary-touch state. Documentation: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Touch.html
- Android accessibility guidance recommends touch targets around 48 x 48 dp and separation. Here layout values are Unity canvas/page pixels, not dp, so no device-scale compliance claim is made; target-dp and safe-area measurements remain for Unity/device review. Sources: https://developer.android.com/guide/topics/ui/accessibility/apps and https://support.google.com/accessibility/android/answer/7101858?hl=en
- `orders/10-interface-standard.md` requires named actions, label fit and measured contrast and sets the project's 20 px page-space minimum. That rule informed using labeled controls, preserving the established palette/ink system and avoiding a claim that a pixel size equals a phone dp target.
- Existing project routing and modal guards were traced before removal. Rather than emulating old keys or expanding hit boxes, pointer/HUD actions now call the same game methods and preserve their guard/rule ownership. The walk CHECK control is the existing `SweepReadBoard()` action, not a new panel or mechanic.

## Validation run

- `dotnet run --project tools/CoreTests -c Release`: **ALL TESTS PASSED** (after revising stale keyboard-only assertions to test the touch-first contract and fixing the Enhanced Touch test stub shape).
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: **Build succeeded, 0 warnings, 0 errors**.
- `dotnet build tools/UnityStubs/CompileCheckPlayer.csproj -c Release -p:LangVersion=9`: **Build succeeded, 0 warnings, 0 errors**.
- `python tools/check_menu_copy.py --require`: **PASS** for the agent-side byte-identical menu references. This is not the player's `check_menu_copy`; user-side status remains **UNCHECKED**.
- `python tools/comp/preview_sweep.py --check`: **PASS**, 1/2/3 hire layouts and current room-art presence.
- `python tools/check_project_files.py`, `check_build_version.py`, `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_orders.py`, `check_handover.py`, `check_csharp_locals.py`, `check_asmdefs.py`, `check_scene_bindings.py`, `check_script_copies.py`, `check_workspace.py`: **PASS** at the point run.
- `python tools/check_ascii.py`: first surfaced a pre-existing em dash in `docs/p6-clarity-touch-affordance-batch.md`; that typography was replaced with ASCII punctuation. `Test-ArtPipeline.ps1` subsequently passed. `Test-Scripts.ps1` passed with `All scripts healthy.`
- `git diff --check`: **PASS**.

## Evidence limits / remaining work

- No Unity Editor import/Play run was executed here. Touch input, visuals, overlapping art, device safe areas, phone dp size, two-thumb feel, and first-time-player clarity remain unverified.
- User-side `check_menu_copy` remains **UNCHECKED** unless the user's HANDOVER explicitly says it passed.
- `proof/v158-touch-controls/offline-layout.png` is a mockup, not a runtime screenshot.
- No Android build, phone build, source upload or cleanup is claimed in this report; Drive delivery identity is recorded only after actual upload and metadata verification.

## User-side trigger / expected check

Apply the official v159 bundle to the original project only, run the handover checks, then open Unity Editor Play. Visit the menu/settings, intro, desk and modal pages, incident/ending, and after-hours walk. Confirm each former key action can be completed by its visible pointer/touch target, keyboard is not required, modal pages keep ownership, and the walk shows a joystick plus side-by-side circular CLOCK OUT and INTERACT with CHECK. Try CHECK and confirm the existing board/status text appears. Check the walk at reach boundaries and confirm movement speed/reach/interaction timing/meaning remain unchanged. Return the complete HANDOVER output and a post-update Unity screenshot(s)/short clip plus Console/build output; do not report phone-scale acceptance from desktop Play.
