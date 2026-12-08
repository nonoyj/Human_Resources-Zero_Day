# v163 P6 display diagnostics

**Scope:** The user delegated the next P6 implementation choice to research and confirmed the Editor Game-view controls work without clipping on the in-scope target profiles. The observed 4:3 crop is accepted as a non-target limitation. This v163 batch is deliberately limited to read-only display diagnostics: it does not alter camera fit, UI placement, gameplay, or hit geometry.

## Why this batch

The remaining target-device questions cannot be answered from an Editor Game view: the physical RMX2170 reports Android 12, 2400x1080 landscape / 1080x2400 portrait and 480 dpi, but the actual app-window safe area, system-bar/cutout exclusions, and runtime-reported DPI have not been collected. The user's Android API level is still unknown.

Unity documents `Screen.safeArea` as a rectangle in screen pixels with a bottom-left origin. On Android 14/API 34 and earlier, if `renderOutsideSafeArea` is disabled, Unity may receive a window already resized to the safe region, making the returned safe area equal to the app window. On Android 15/API 35 and later, Unity always renders into cutout regions and `Screen.safeArea` excludes them. Therefore a full rectangle is recorded literally; it is not treated as proof that the physical display has no system exclusions. `Screen.dpi` is also reported raw; zero is explicitly labeled unavailable rather than guessed.

Android's accessibility guidance recommends touch targets of at least 48dp square. For this project's fixed 480x270 canvas, applying a physical minimum safely requires actual runtime density and projection, plus overlap analysis. The present batch gathers those values first and does not resize targets based on the reported model density alone.

## Implementation

`RuntimeStateDump.BuildVersion` is 163. The existing runtime dump now prints:

- Screen pixel width and height (already present);
- Unity-reported `Screen.dpi`, with unknown values labeled;
- `Screen.safeArea` x, y, width and height in pixels, explicitly labeled bottom-left origin;
- `Screen.cutouts` rectangles when Unity reports them, or `none reported`.

The existing automatic dump runs after four seconds of Play and writes `Library/HRZeroDay-state.txt`; it is also available via `HR//0D > Write Runtime State File (while playing)`. It does not collect personal data, network data, or touch coordinates.

A CoreTests regression verifies inset/full rectangles, coordinate-origin labeling, and unknown DPI behavior. Unity Editor/Player stub compilation checks API usage, but only the original Unity project on the RMX2170 can provide actual device values.

## Validation run

- CoreTests: `ALL TESTS PASSED`, including `runtime display diagnostics report DPI and safeArea in pixels, label origin, and preserve unknown values` (now also checks a cutout rect).
- Unity-stub Editor compile: build succeeded, 0 warnings / 0 errors.
- Unity-stub Player compile: build succeeded, 0 warnings / 0 errors.
- Art pipeline: `ART PIPELINE OK`.
- Script suite: `All scripts healthy.`
- Publish verification, twin-desk, agent-side menu reference (`--require`), C# duplicate-local, project-file, build-version, asked-for/evidence, phase-board, order, HANDOVER, workspace and fresh-install regression checks: PASS.
- Unity Editor runtime, Android build/install, physical device, actual safe-area/DPI and touch accuracy: NOT RUN in this workspace.

## Acceptance boundary and next step

After the official v163 bundle is applied to the original project, run Play on the RMX2170 in landscape and send `Library/HRZeroDay-state.txt` plus a screenshot showing the system bars/gesture area. Also report Android API level. Use the measured safe-area and DPI values to decide whether a separate camera/UI adaptation or a measured hit-area change is needed. Do not infer a safe-area or 48dp pass from the editor profile screenshots.

The user's Editor QA report is recorded as user-confirmed for in-scope profiles; 4:3 is explicitly accepted as non-target. Physical-device QA remains open. The user-side `check_menu_copy` remains **UNCHECKED**.

## Sources

- Unity 6.3 LTS, `Screen.safeArea`: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen-safeArea.html
- Android Developers, *Make apps more accessible* (48dp x 48dp touch target recommendation): https://developer.android.com/guide/topics/ui/accessibility/apps
