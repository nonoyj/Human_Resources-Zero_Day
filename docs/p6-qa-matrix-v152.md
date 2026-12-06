# P6 QA matrix -- v152 foundation

**State:** matrix and CPU-only viewport regression are prepared. This does **not** complete P6 QA: no Unity Editor/device run, Android build, low-memory run, cutout test, or first-time-player study is claimed.

**Baseline:** GitHub `main` at v151 `a67a2ecad95261efda2cdfc536c2024657b5f5d2`. The current repository ledger says v151 original-project apply/build and Unity Play review are pending. No HANDOVER transcript or physical-device evidence is included in this batch, and `check_menu_copy` remains **UNCHECKED**. Treat all Unity/runtime/device status as unverified unless the player returns the requested HANDOVER evidence.

## Scope for this batch

- Formalize the three landscape viewport profiles for P6 QA and gate the 480x270 render/pointer mapping through them.
- Record the manual checks for A16's newcomer clarity, action acknowledgement, readable text, visual cues, touch, offline start, orientation lock, memory pressure, and safe areas.
- Make no gameplay, scoring, hit-target, screen-art, reward, or pacing changes. In particular, the inspect/pacing-reward proposal remains approval-gated.
- Keep the existing user-side menu-copy gate **UNCHECKED** until the user's own HANDOVER reports it passed.

## Reference profiles

These are **aspect-ratio test profiles**, not claims about specific phone/tablet models. The selected dimensions make the ratios exact and align with the project's existing camera/input test harness.

| Profile | Test resolution | Ratio | Expected 480x270 canvas rect (screen pixels, bottom-left origin) | Automated evidence |
|---|---:|---:|---:|---|
| Baseline handset | 1920x1080 | 16:9 | `(0, 0, 1920, 1080)` | `p6_reference_viewport_profiles_round_trip` |
| Long handset | 2000x900 | 20:9 | `(200, 0, 1600, 900)` | same |
| Landscape tablet | 1600x1200 | 4:3 | `(0, 150, 1600, 900)` | same |

The existing fixed canvas is 480x270 at 16 PPU. The profile test independently checks the expected centered contain/letterbox rectangle and round-trips four corners, center, and representative interior points through the shipped screen-to-canvas conversion. It validates logical geometry only; it does not simulate Unity's Android player, a physical screen cutout, device DPI, touch precision, or Play-mode rendering.

## Manual run matrix -- original Unity project only

Run each row in `C:\Users\User\HR-ZeroDay\unity` after applying the official v152 bundle. Record the actual device/emulator model, resolution, `Screen.dpi`, Unity version, and screenshot/clip path. If no physical device/emulator is available, mark that row **NOT RUN**, not pass.

| Check | 16:9 handset | 20:9 long handset | 4:3 tablet | Pass evidence |
|---|---|---|---|---|
| Launch + offline | Start/enter a shift with network unavailable; no network dependency blocks play | Same | Same | Play capture + Console; record any network requirement |
| Landscape/orientation lock | Rotate device while running; content remains usable and state is not lost | Same | Same | Before/after capture + project orientation setting |
| Canvas + safe area | Confirm full 480x270 playfield is visible; capture `Screen.safeArea` and cutout/gesture exclusions | Check side notches/gesture region against the letterbox | Check top/bottom slack and any system bars | Screenshot annotated with safe-area rectangle; mark P1 safe-area as open if UI intersects it |
| Primary actions + feedback | Tap inspect, APPROVE and REJECT; one tap causes one action, stamp swing/receipt/debrief are apparent | Same | Same | Short clip including both verdicts and transition; Console/state dump if wrong |
| Openable/page controls | Tap Letter, Inbox, Alerts, Help/Manual; navigate and close using visible controls | Same | Same | One capture per open page; note missed taps and text clipping |
| Typography/readability | Inspect labels/body at native device scale; record clipped/ambiguous text; preserve the repo's contrast/pitch gates | Same | Same | Captures at native scale; do not enlarge screenshots before judging |
| First-time-player clarity (A16) | With an unbriefed player, ask them to process one applicant and describe what their last action did; do not coach | Same if a second participant/device is available | Same | Task log: completion without hint, wrong/missed actions, participant's own interpretation; no speed/reward score invented |
| Memory/offline-resume | Low-memory/background-resume attempt; record app state and memory result | Same | Same | Device model + OS + reproduction steps; if no constrained device, mark NOT RUN |

### Objective recording rules

- A **pass** requires an executed gate or recorded original-project evidence. A profile's existence or source render is not a device pass.
- For a first-time-player trial, record whether the participant completes the four actions without moderator hints and what they believed each acknowledgement meant. Do not infer comprehension from the author or from a screenshot.
- Measure touch sizes in **dp** on the actual device. Android guidance recommends at least 48 x 48 dp for interactive targets; logical 480x270 pixels do not automatically equal dp. Do not change the approved 74x24 verdict hit geometry in this batch; if a measured target is undersized, report it as a concrete follow-up for approval.
- Unity's `Screen.safeArea` is a pixel rectangle with a bottom-left origin. Unity's Unity 6.3 documentation notes that Android 15/API 35 can render into cutout regions and that `Screen.safeArea` excludes them. The current project source has no `Screen.safeArea` integration, and the mobile phase list still marks notch/gesture-bar handling open. Therefore this matrix cannot claim safe-area compliance yet.

## Current status and next closure condition

- **Prepared in v152:** named ratios, exact expected canvas rectangles, a source-level round-trip regression, and the player-facing manual evidence checklist.
- **Still open:** original-project Play-mode checks; actual Android devices at three shapes; safe-area/cutout; measured dp targets; low-memory/offline-resume; first-time-player comprehension; store/signing tasks.
- P6 remains **2/8** until the required player/device evidence is returned and reviewed. The v152 source matrix is a prepared test instrument, not a closed QA gate.

## Research references

- Unity 6.3 LTS, [`Screen.safeArea`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen-safeArea.html): safe-area pixels, bottom-left origin, Android 15/API 35 behavior.
- Android Developers, [Make apps more accessible](https://developer.android.com/guide/topics/ui/accessibility/apps): recommends touch targets of at least 48dp square and text contrast thresholds. Device DPI must be measured before comparing the game's logical target dimensions to dp.
- Existing repo geometry contract: `unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs`, `tools/CoreTests/InputPathTests.cs`, `orders/10-interface-standard.md`.
