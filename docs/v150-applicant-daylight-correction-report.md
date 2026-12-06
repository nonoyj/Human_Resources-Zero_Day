# v150 applicant daylight correction -- integration report

**Round:** v150, BuildVersion 150. **Delivery state:** integration bundle prepared for the original Unity repository; not release approval and not a separate test-project handoff.

## Reported defect and runtime baseline

The user confirmed the prior screenshots/project were running official v149 and supplied a Unity 6 Play-mode screenshot showing `D1/5 5/15 HIRED 1/3`. Its room/window is still dark/night-like at applicant 5/15. The Console counters show 0 warnings and 0 errors (24 log entries). The analog wall clock is too small in the capture to verify the exact hour. This is evidence of the v149 baseline defect only; it is not evidence of v150 runtime behavior.

## v150 change

`DeskLightDriver.ProgressOf` now converts elapsed to remaining seconds before calling `Daylight.Progress`, whose contract uses remaining seconds; the display curve is eased with p-squared so applicant 5/15 stays before 10:00 on the shared 08:40-to-midnight clock. `DeskSession` now maintains a per-applicant visual-only timer using existing `ShiftClock` rates, resets it at applicant start, pauses for the game's blocked states, and slows to the established letter-reading rate. Timer expiry remains visual-only and cannot affect verdicts, applicant advancement, scores, or penalties. Gameplay M0 dawn art is brightened; approved menu composition and L0/L1/L2 corruption-stage assets remain unchanged.

## Research basis

The implementation was guided first by tracing the repository's production argument and call-path contracts (`Daylight.cs`, `ShiftClock.cs`, `DeskLightDriver.cs`, `DeskSession.cs`, `DeskBootstrap.cs`, `DeskSceneBuilder.cs`) and expanding tests to cover the actual driver/session handoff. Unity's Unity 6.3 manual notes `Time.deltaTime` is affected by time scaling and capped, while `Time.unscaledDeltaTime` is timeScale-independent ([Unity, Handling variation in time](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/managing-time-and-frame-rate/time-handling-variations)); this supports the unscaled frame delta with explicit game-specific ShiftClock state handling. This was a focused documentation check, not a broad external research study.

## Verification performed in the workspace

- CoreTests: `ALL TESTS PASSED`.
- Unity-stub CompileCheck: build succeeded, 0 warnings and 0 errors.
- Full `Test-ArtPipeline.ps1`: `ART PIPELINE OK` when run with the cached .NET SDK on PATH.
- `Test-Scripts.ps1`: `All scripts healthy`; 22 PowerShell scripts parsed.
- Asks/evidence/phase/version gates pass: 43 ask rows intact, 35 progress claims cite evidence/gates, all 8 phase bars agree; version checks report game and ledger v150.
- C# locals/project checks: 0 duplicate locals; 11 XML projects and 4 asmdef files valid.
- Art: gameplay pane median luminance morning/dusk/night `52.8 / 18.6 / 10.6`, upper-sky median 65.9, 4,796 pixels above luma 70 and 4,221 warm sunrise pixels; 0 off-palette pixels across 8 sprites. Publish verification: 145 sprites SHA-256 verified. Twin desk: 8 layers and 9 hotspots resolve.
- `check_menu_copy` is not user-confirmed; the user's `check_menu_copy` remains **UNCHECKED**.

## Evidence boundary and player action

The v149 screenshot proves only the old-build baseline symptom. It does not establish v150 import/build or Unity runtime behavior. The player should first run the v150 read-only `orders/HANDOVER.ps1 -Check` preflight against the named ZIP, review its result, and only then run the apply/build/gates against the original repo `C:\Users\User\HR-ZeroDay`. Return the full HANDOVER output from the bundle section down. After apply/build passes, verify applicant 1/15 morning; applicant 5/15 morning with the shared clock before 10:00; and later dusk/night in Play mode. Timer expiry must remain visual-only.

The ZIP's exact byte size, SHA-256, and Drive identity are reported in the visible delivery message and verified upload metadata; they are not embedded here to avoid self-referential archive hashes.
