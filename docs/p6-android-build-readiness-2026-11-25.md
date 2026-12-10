# P6 Android build/signing readiness - 2026-11-25

## Latest user-side Android activity (2026-11-25)

The user now clarifies that they have played the game on an Android phone in earlier testing. Record that as a user-reported prior phone run; the version and evidence were not specified, so it does not prove this current v184 APK installed or close the current profile/safe-area/touch matrix.

The user reports a debug APK built in the original project and saved at `C:\Users\User\Downloads\Dales's Masterhub files\HR-ZeroDay.apk`. Reported size is 29,298,490 bytes; reported SHA-256 is `47B2DA6B46F090FE933916C0F1F1AC06B2B1271B3332A80AA3A70BBA3BA7A33E`. PowerShell showed `LastWriteTime` as the literal `10/12/2026 12:29:50 PM`; do not normalize that locale-specific date without confirmation. Unity showed two warnings: Active Input Handling `Both` (unsupported on Android per Unity dialog) and Android IL2CPP with no native 64-bit support. No explicit build-success dialog was captured. The APK exists on the user's PC; the agent workspace still has no Unity/APK build.

Wireless QR pairing succeeded; a manual `adb connect` then listed a connected device, model `RMX2170`. The user's streamed `adb install -r` returned failure without an `INSTALL_FAILED_*` reason while the user reports an unstable connection. No install/launch pass is established. When stable, retry only the local install with `adb install --no-streaming -r`; if it still fails, capture exact ADB output and device logs before any project change.

Read-only source audit in this retained v184 checkout: `ProjectSettings/ProjectSettings.asset` says `activeInputHandler: 2`, matching the screenshot's `Both` selection; `Packages/manifest.json` includes `com.unity.inputsystem` 1.11.2; game C# input paths use `UnityEngine.InputSystem` (`Mouse.current`, `Touchscreen.current`, `Keyboard.current`, EnhancedTouch). A search of Assets C# found no executable legacy `UnityEngine.Input` API call; one code comment references `Input.mousePosition`. This makes Input System Package (New) only a possible setting alignment to investigate, not an approved change or runtime proof. No source or ProjectSettings were altered. User requested progress on other work while the network is unstable; this bounded source audit is completed. Do not begin unrelated gameplay work without a selected scope. P6 remains 2/8; three-profile QA and user-side `check_menu_copy` remain open/UNCHECKED. Local debug APK only remains authorized; release signing/AAB/store work is not authorized.

## Scope and decision

The user replied **Yes - debug APK only** to the question of overriding the earlier no-phone-build direction for a local Android device-test build. This authorizes a **local debug-signed APK only**. It does not authorize a release keystore/signature, AAB, store upload, or any gameplay/settings/source change. P6 remains 2/8.

The build has **not** been run in this workspace: no Unity Editor, `adb`, or `keytool` executable is available here. Do not represent the authorization as a completed build. No APK/AAB exists from this pass.

## Read-only project inspection and user screenshots

Inspected the retained v184 project at `unity/`:

- Unity editor version in `ProjectSettings/ProjectVersion.txt`: `6000.3.29f1`.
- `ProjectSettings/ProjectSettings.asset`: Android application ID `com.nonoyj.hrzeroday`; app version `0.1.0`; minimum SDK 24; target SDK 35; serialized Android target-architecture value `1`; serialized Android scripting-backend value `1`. The serialized numeric values are recorded as-is and are **not** interpreted here.
- No explicit `AndroidBundleVersionCode` was found in the tracked Player Settings file.
- `ProjectSettings/EditorBuildSettings.asset` has an empty `m_Scenes` list. The retained checkout contains no `.unity` scene file or Build Profile asset. Project guidance says the empty scene is intentional and the game bootstraps its desk at runtime (`orders/03-unity-and-bundle.md`).
- User-provided Editor evidence is `/home/user/uploads/image-1.png` (Build Profiles) and `/home/user/uploads/image-2.png` (Player Settings). They show Android selected as the active platform; Unity states it is using the **shared scene list**, with `Scenes/Desk` checked at index 0. The Build Profiles pane says "Welcome to Build Profiles" and offers "Add Build Profile", so there is no Android-specific profile shown. Player Settings show **Landscape Left**; **Hide Navigation Bar** and **Render outside safe area** are checked. The Build App Bundle (Google Play) option is unchecked. These are Editor settings screenshots, not proof of a device build or actual runtime safe-area behavior.
- `Scenes/Desk` shown in the user's Editor is not present as a `.unity` file in the retained checkout. Preserve the discrepancy; do not add or invent a scene.
- No keystore file was found in the retained project.

## Research and implications

Unity 6.3's Android build instructions distinguish APK from AAB and state Android apps must be digitally signed. A default debug-signed build is suitable for local device testing but is not publishable; custom signing is required for publication. Unity advises supplying custom signing credentials only when preparing a publish build and does not persist keystore/key passwords on disk. Android signing guidance describes the distinct app-signing and upload-key roles and the importance of preserving key continuity. Therefore, for this authorized local-test build, leave **Custom Keystore off** so Unity uses debug signing; do not enter, send, or commit signing passwords/key material.

Sources:
- Unity 6.3 LTS, [Build your application for Android](https://docs.unity3d.com/6000.3/Documentation/Manual/android-BuildProcess.html)
- Unity 6.3 LTS, [Android Player settings](https://docs.unity3d.com/6000.3/Documentation/Manual/class-PlayerSettingsAndroid.html)
- Android Developers, [Sign your app](https://developer.android.com/studio/publish/app-signing)

## Authorized bounded build procedure

Run only in the original project `C:\Users\User\HR-ZeroDay\unity` with Unity `6000.3.29f1`:

1. In **File > Build Profiles > Android**, verify Android is active and the shared scene list still shows `Scenes/Desk` checked. Keep **Build App Bundle (Google Play)** unchecked to produce an APK.
2. In **Player Settings > Android > Publishing Settings**, inspect **Custom Keystore**. If it is off, continue; if it is on, stop and report that state without changing it or exposing any credential. Do not create a key or type signing credentials. Leave other build options unchanged.
3. Click **Build** (not **Build And Run**) and save outside the repository. The user reports the actual save path as `C:\Users\User\Downloads\Dales's Masterhub files\HR-ZeroDay.apk`; verify `LastWriteTime` against the build attempt. Do not install until the artifact timestamp/result is reviewed.
4. After a successful build, run command 9 in `docs/80-COMMAND-BOOK.md` to print the APK path, byte size, and SHA-256. Return that output, a screenshot of the successful build result (or exact error), and the relevant Unity Editor log/Console error lines. Do not send secrets or the keystore.

This is a user-side step because the workspace has no Unity Editor. No separate Unity project/copy is permitted. No source bundle or PowerShell apply command is needed because this batch changes no source.

## Evidence status

- User-reported v184 apply/build/source tests: confirmed in HANDOVER; not Android build evidence.
- User's "Everything confirm": verbal confirmation only; screenshots show Editor configuration, not profile runtime QA.
- Android configuration: Android active; shared scene list `Scenes/Desk` checked at index 0; Landscape Left selected; `Render outside safe area` and `Hide Navigation Bar` checked; AAB option unchecked.
- User explicitly authorized a local **debug-signed APK only**. The user reports a local APK and SHA-256; no success dialog was captured. Its install attempt failed without a reason during unstable network. Android install/launch, device safe-area/DPI/touch, and release signing remain unverified/out of scope.
- Three-profile runtime matrix remains open; P6 remains 2/8. `check_menu_copy` remains **UNCHECKED** unless a user HANDOVER explicitly reports PASS.

## Latest user-reported rebuild after New Input System-only authorization (2026-11-25)

The user reports that Unity now works again after selecting **Input System Package (New)**, and supplied this PowerShell metadata for the rebuilt local debug APK:

- Path: `C:\Users\User\Downloads\Dales's Masterhub files\HR-ZeroDay-inputsystem-new-debug.apk`
- Size: 29,298,622 bytes
- SHA-256: `BB350D13C14E54608CFE66A6483A4B1A0BE5B7F629F8E9B928F77104B8A9A038`
- Timestamp as supplied: `10/12/2026 1:42:13 pm` (date ordering remains locale-ambiguous)

This records user-supplied artifact metadata and their report that Unity works; the file, setting, and build provenance have not been independently inspected from this workspace, which has no Unity Editor or access to the user's Windows project. This does not establish installation, launch, touch behavior, or three-profile QA. Next: confirm the previously reported RMX2170 is connected with `adb devices -l`, install this exact APK non-streaming, and capture the exact install output. If installation succeeds, launch it and return a front-door/first-screen capture plus a brief touch-and-landscape smoke-test result. If install fails, stop and return the full error; do not uninstall the existing app or change signing/build settings. P6 remains 2/8.
