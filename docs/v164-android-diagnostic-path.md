# v164 P6 runtime diagnostic path for Android

## Scope and trigger

The user applied the official v163 bundle to the original `C:\Users\User\HR-ZeroDay` project. Their HANDOVER confirms the bundle SHA-256, manifest-exact 1,928-file apply, clean HEAD `f828f3b`, BuildVersion 163, successful .NET build, and `ALL TESTS PASSED`. The user's `check_menu_copy` was explicitly **UNCHECKED**.

The returned v163 runtime dump was confirmed by the user as captured from Unity Editor/PC, not the RMX2170. It reports a 1920x1080 window, 120 DPI, full app-window safe area, and no Unity-reported cutouts. That is useful Editor evidence only; the image does not show Android system bars/gesture regions. The reported phone profile remains RMX2170, Android 12, 2400x1080 landscape / 1080x2400 portrait, stated 480 dpi, Android API level not yet supplied.

A source-path review found a blocker in the next-device step: the dump wrote to `Application.dataPath/../Library`. That is appropriate for Unity Editor, where `dataPath` is `<project>/Assets`, but Unity documents that Android `Application.dataPath` normally points directly to the APK. A built Android app must use a writable app data location instead. This v164 batch corrects only the diagnostic file destination and makes the actual destination explicit in the dump/console.

## Research and design decision

Unity's scripting reference documents `Application.dataPath` as `<project>/Assets` in Editor and normally the APK in an Android Player; it also describes `Application.persistentDataPath` as Android's app-specific files directory resolved through `Context.getExternalFilesDir`. It recommends passing a full path when writing files. Therefore:

- Editor keeps the existing `<project>/Library/HRZeroDay-state.txt` path, preserving the workflow already used by the user.
- A non-Editor Player writes `<Application.persistentDataPath>/HRZeroDay-state.txt`, instead of attempting to write beside/under the APK.
- The dump prints `state file <full path>`; on file/path failure, its console copy states the exception type and remains available for log capture.
- No new Android permissions, network calls, telemetry, or user-data collection are introduced.

Sources:
- Unity 6.3 `Application.dataPath` (Editor uses `<project>/Assets`; Android normally points directly to the APK): https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-dataPath.html
- Unity 6.3 `Application.persistentDataPath` (Android app-specific files directory via `getExternalFilesDir`; use a full file path): https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-persistentDataPath.html

The player file path is expected to be under Unity's Android app-specific `Android/data/<package>/files` location on typical devices. Android 12 access/retrieval still needs the user's actual device run; source path selection and Unity-stub tests do not prove a deployed APK wrote a file.

## Implementation

`RuntimeStateDump.BuildVersion` is 164. New `ResolveOutputPath` keeps the Editor `Library` path and routes built Players to `Application.persistentDataPath`. The state file and the one-shot console dump print the chosen path. Any write failure leaves a concise fallback note in the console output. No camera, UI, gameplay, safe-area policy, or hit geometry is modified.

## Validation

- CoreTests: `ALL TESTS PASSED`, including Editor path preservation, Player path selection, empty player path rejection, display-metrics regressions, and BuildVersion provenance.
- Unity-stub CompileCheck: build succeeded, 0 warnings / 0 errors.
- Art Pipeline: `ART PIPELINE OK`; `Test-Scripts.ps1`: `All scripts healthy.`
- Publish verification, twin-desk, duplicate-local, project-file, build-version, asked-for/evidence, phase-board, orders, HANDOVER syntax, agent-side menu-copy (`--require`) and workspace-budget checks: PASS.
- No Unity Android build/install or device run was performed in this workspace. Unity-stub builds validate API use only; they do not prove a deployed APK wrote the file.

## Device evidence still needed

After applying v164 to the original project and building/running on the RMX2170 in landscape, retrieve the `HRZeroDay-state.txt` from the printed `state file` path (or send the runtime console copy if file access fails). Also send a screenshot that includes the Android status and gesture/navigation areas, and report Android API level. The current 1920x1080 / 120-DPI Editor capture cannot establish device safe area, cutouts, Android DPI, or 48dp touch size.

Keep the user-side `check_menu_copy` **UNCHECKED** until a HANDOVER explicitly reports otherwise.
