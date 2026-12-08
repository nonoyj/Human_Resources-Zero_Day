# P6 screen-shape, safe-area and touch QA -- v162 applied baseline

**Status:** The user's HANDOVER confirms v162 is applied to the original `C:\Users\User\HR-ZeroDay` project: 1,926 files match the bundle manifest, HEAD is `f86bdf8` on `main`, BuildVersion is 162, the tree is clean, the build has 0 warnings/errors, and CoreTests report `ALL TESTS PASSED`. Document gates passed except `check_menu_copy`, which was explicitly **UNCHECKED**. No Unity Play clip or physical-device evidence was included in that HANDOVER. Treat source/test success separately from runtime and device proof.

**User's selected batch and current evidence:** P6 screen-shape / safe-area / touch QA. The user supplied Editor Game-view captures for 16:9, 20:9 and 4:3, then confirmed that the in-scope target profiles and interactions work without clipping, including 2000x900. The user accepted the observed 4:3 clipping as a non-target limitation (no 4:3 phone in scope). This is user-reported Editor evidence, not physical-device proof. The user then delegated the next implementation choice to research. v163 adds read-only runtime display diagnostics only; it does not change camera fitting, gameplay layout, or hit geometry. Physical `Screen.safeArea`, DPI and on-device touch measurements remain open.

## Automated baseline already present

The v162 HANDOVER ran the suite containing `p6_reference_viewport_profiles_round_trip`, `hit_test_safe_area_and_overlap`, canvas/pointer conversion corner tests, and the new clipboard-flip / walk-label rendered-pixel regressions. Those are logical/source tests; they do not emulate Unity Play, a physical cutout, device density, or real touch accuracy.

## Aspect-ratio profiles

The user reports an RMX2170 with Android 12, physical display 1080x2400 portrait (2400x1080 landscape), and density 480 dpi. API level was not specified. The user will start with Unity Editor Game view. This profile helps choose the aspect ratio, but does not provide physical safe-area or touch evidence.

On a full 2400x1080 landscape window, a 16:9 480x270 canvas would contain-fit to 1920x1080 at x=240..2160, leaving theoretical 240 px side bars on each side (80 dp at 480 dpi). This assumes the full display is available; actual `Screen.safeArea`, cutout and gesture exclusions are not measured by Editor Game view.

Use Unity Editor Game view in landscape for the initial visual pass. These exact resolutions preserve the 480x270 design canvas and centered contain mapping:

| Profile | Test window | Ratio | Expected canvas rectangle (bottom-left origin) |
|---|---:|---:|---:|
| 16:9 | 1920x1080 | 16:9 | `(0, 0, 1920, 1080)` |
| 20:9 | 2000x900 | 20:9 | `(200, 0, 1600, 900)` |
| 4:3 | 1600x1200 | 4:3 | `(0, 150, 1600, 900)` |

For each profile, capture the full Unity Game view at native scale. Inspect clipping and overlap on the clipboard sheet, its turn/close controls, CLOCK OUT, CHECK BOARD, INTERACT, status strip, and existing walk controls. Try the action target center and near its edges, then an outside point. Record misses, accidental neighboring actions, clipped text, or controls touching the letterbox.

## Safe-area and real-touch run

A Game-view aspect ratio is not a device safe-area test. For actual safe-area and touch findings, record the device/emulator model, OS/API level, physical resolution, `Screen.dpi`, `Screen.safeArea` rectangle, and cutout/gesture-bar locations. Measure interactive targets in Android dp on the device; logical 480x270 pixels are not dp. Do not report a safe-area or dp pass if the values/screenshots were not collected.

Check the applied clipboard turn forward/backward and close action, CLOCK OUT and CHECK BOARD action routing, and unchanged INTERACT behavior. For both labeled circles, capture at least one successful press and any observed overlap or near-edge miss. Do not change the current hit geometry during this QA pass; log concrete measurements for a separately approved fix if a target is too small or obscured.

## Evidence to return

1. Three Game-view screenshots (16:9, 20:9 and 4:3), each labeled with its test resolution.
2. A short Play-mode clip of a clipboard turn forward and backward, plus a walk-HUD view showing the labels.
3. If a device/emulator is available: model, OS/API, resolution, DPI, safe-area rectangle, and screenshots showing cutout/gesture regions.
4. A compact result table for each profile: canvas visible, labels/text readable, each named control responds, no accidental adjacent action, and any clipping/overlap. Mark unavailable device checks **NOT RUN**.
5. The full v162 HANDOVER log is already supplied; do not repeat v162 apply/build/tests. Keep `check_menu_copy` **UNCHECKED** unless a subsequent HANDOVER explicitly reports a pass.

## v163 applied and Editor runtime evidence received

The user's v163 HANDOVER confirms the official bundle was applied to the original project: 1,928 manifest-matched files, clean HEAD `f828f3b`, BuildVersion 163, successful .NET build, and `ALL TESTS PASSED`. The `check_menu_copy` document gate was explicitly **UNCHECKED**. The log records a verified pre-apply snapshot at `C:\Users\User\HR-ZeroDay.preapply-20261208-094433-863`; preserve it. The prior named snapshot must also remain preserved.

The user confirmed that the supplied runtime dump came from Unity Editor/PC. It reports 1920x1080, 120 DPI, a full app-window safeArea, no Unity-reported cutouts, Unity 6000.3.29f1, and a 16:9 canvas filling that window. This is useful Editor runtime evidence only; it is not the reported RMX2170 profile (2400x1080, 480 dpi), and the screenshot does not show Android system/gesture bars. Do not treat it as physical-device safe-area, cutout, DPI, or touch-size evidence.

## v164 Android file-retrieval correction

A path audit found the v163 dump wrote to `Application.dataPath/../Library`. That correctly maps in Editor, but Unity documents Android `Application.dataPath` as normally the APK itself. A Player must instead use `Application.persistentDataPath` for writable app-specific output. v164 therefore preserves the existing Editor path and redirects built Players to `persistentDataPath/HRZeroDay-state.txt`; the dump prints the selected full path and keeps a console fallback if writing fails. This is a diagnostic delivery-path correction only: it changes no gameplay, camera, layout, safe-area policy, or hit geometry. Detailed research and validation limits: `docs/v164-android-diagnostic-path.md`.

After applying v164, run a built Player on the RMX2170 in landscape, retrieve the file from the printed persistent-data path (or send the console copy if file writing fails), and provide a system/gesture-area screenshot plus Android API level. The Editor output cannot substitute for this run.

## Research / constraints

- `docs/p6-qa-matrix-v152.md` defines the original three-profile geometry and manual matrix; this v162 note updates its baseline after the user's apply.
- Unity's `Screen.safeArea` documentation describes the safe rectangle in screen pixels with bottom-left origin: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen-safeArea.html
- Android accessibility guidance recommends touch targets of at least 48dp square; measure on the actual device before comparing with Unity logical pixels: https://developer.android.com/guide/topics/ui/accessibility/apps
- Current automated profile coverage does not implement or prove safe-area handling. Report device evidence honestly; do not infer it from the viewport geometry test.
