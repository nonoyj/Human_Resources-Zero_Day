# Applicant-linked daylight correction -- v150 integration record

**Status:** v150 source integration authorized; BuildVersion is 150. This is a versioned integration for the original Unity repository, not a separate test project and not release approval. The user-provided applicant 5/15 screenshot is from the official v149 build and shows a dark/night-like room, confirming the baseline defect. It does not show v150 and is not post-update verification. The v150 bundle/Drive identity is recorded in `docs/v150-applicant-daylight-correction-report.md` after artifact verification.

## User acceptance target

- Applicant 1/15 reads as early morning, not night.
- Applicant 5/15 remains in early morning and the shared wall clock is before 10:00.
- Daypart changes use the live applicant clock; do not infer runtime behavior from offline images.
- The visual applicant timer never changes verdicts, queue advancement, scores, or penalties.

## Root cause: reversed clock contract

`Daylight.Progress(remainingSeconds, totalSeconds)` defines progress as `1 - remaining / total`. `DeskLightDriver.ProgressOf` calculated elapsed seconds correctly, but passed that elapsed value as the *remaining* argument. At shift start, elapsed was zero, so the helper returned progress 1.0 and `RoomStage` selected NIGHT. Around applicant 5, elapsed was about 720 seconds of 2,700, so the inversion returned roughly 0.733, already in the NIGHT stage. This matches the user's v149 Play-mode baseline screenshot at applicant 5/15. The earlier explanation that focused only on stage thresholds missed the argument-contract inversion.

## v150 source changes

- `DeskLightDriver.ProgressOf` converts elapsed to remaining (`total - elapsed`) before calling `Daylight.Progress`, then applies a documented `p*p` presentation curve. This keeps applicant 5/15 at about 09:45 on the shared 08:40-to-midnight clock while still reaching dusk/night later.
- `DeskSession` owns a non-expiring visual applicant clock initialized/reset to 180 seconds per applicant and advances it using existing `ShiftClock` rules. It only drives presentation; clock expiry does not approve, reject, skip, or penalize an applicant.
- `DeskBootstrap.UpdateDesk` feeds that remaining time into the room driver. Existing pause conditions stop it for menu, intro, debrief, summary, ending and incident states; opening the letter uses the existing quarter-speed `Reading` state.
- The gameplay-only M0 day pane uses a visible low sunrise disc and warmer horizon. The menu retains its default moon and approved composition. Corruption-stage L0/L1/L2 assets are not repurposed.
- `check_gameplay_dayparts.py` measures the M0 window pane and is wired into `scripts/Test-ArtPipeline.ps1`.
- `DaylightTests` drives a real 15-applicant `ShiftController`, checks applicant 1 and 5 stage results, live clock advancement, pause/reading rates, the Unity-facing timer handoff, and later progression.

## Verification evidence

- CoreTests: `ALL TESTS PASSED`, including applicant 1/5 and live clock regression checks.
- CompileCheck: 0 warnings, 0 errors.
- Test-ArtPipeline: `ART PIPELINE OK`.
- Daypart pane median luma: morning/dusk/night `52.8 / 18.6 / 10.6`; morning upper-sky median `65.9`; 4,796 pane pixels above luma 70; 4,221 warm sunrise pixels.
- `make_desk_room.py --check`: 0 off-palette pixels across 8 sprites.
- `publish_to_unity.py --verify`: 145 sprites SHA-256 verified; generated day and dusk PNGs published to both Unity art mirrors.
- User's v149 Play-mode baseline at applicant 5/15: dark/night-like room; Console header showed 0 warnings and 0 errors. This is runtime proof of the baseline defect only, not proof of v150 behavior.

## Evidence limits and next check

Headless and pixel-metric checks do not establish Unity Editor behavior. The user must first run the **read-only** preflight from the delivered v150 `orders/HANDOVER.ps1`, then apply v150 to the original project and return the complete HANDOVER output. After apply/build passes, verify applicant 1/15 and 5/15 in Unity, including room appearance and shared clock; later dusk/night progression remains a separate runtime check. User-side `check_menu_copy` remains **UNCHECKED**.

## Research basis and implementation choices

The primary research was a trace of the repository's production contracts/call path in `unity/Assets/Scripts/Core/Rules/Daylight.cs`, `unity/Assets/Scripts/Core/Data/ShiftClock.cs`, `unity/Assets/Scripts/Game/Desk/DeskLightDriver.cs`, `unity/Assets/Scripts/Game/Interaction/DeskSession.cs`, `unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs`, and `unity/Assets/Scripts/Game/Desk/DeskSceneBuilder.cs`. That trace established the helper's `remainingSeconds` contract and showed the old regression test stopped at pure stage thresholds instead of exercising the driver's conversion. The resulting choices are to convert elapsed to remaining at the production boundary, reuse the established shift-clock rates/pause states, and keep expiry presentation-only.

Unity's Unity 6.3 manual explains that `Time.deltaTime` is affected by `timeScale` and capped by `maximumDeltaTime`, while `Time.unscaledDeltaTime` is independent of `timeScale` and reports the elapsed frame interval ([Unity, Handling variation in time](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/managing-time-and-frame-rate/time-handling-variations)). This supports the existing use of unscaled frame delta for the visual clock; game-specific pause/reading behavior is then applied explicitly by `ShiftClock` states. This is a focused documentation check, not a broad external research study.
