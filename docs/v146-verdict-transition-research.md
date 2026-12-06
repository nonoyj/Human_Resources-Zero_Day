# v146 -- verdict debrief keeps the decided applicant visible

## Scope

This batch addresses only the APPROVE/REJECT one-shot flow around the decision-to-debrief-to-next-applicant transition. It preserves verdict semantics, reason handling, scoring, the CONTAIN evidence gate, stamp target geometry, and the required debrief. It does not redesign other control families.

## What the full source trace found

The v145 apply log the player supplied confirms a manifest-exact apply to the original repository at commit `7b4a844` (1,815 files). The two new Unity images show the handled verdict imprint over the stamp target while the HUD counter reads subject 2 of 15. They do not show the transition before/after, a post-transition tap, or the Unity Console; therefore they cannot prove whether a new applicant's pad remains disabled after the debrief.

A separate, reproducible state mismatch did remain in source:

1. `ShiftController.Submit()` increments `CurrentIndex` as soon as the decision is committed.
2. The desk intentionally keeps the old portrait and verdict receipt visible until the debrief is dismissed/auto-advances.
3. Before v146, `GameHudObjects.BuildModel()` read the new queue index/current record immediately, while `DecisionInputController` kept both verdict actions locked and kept the prior word impression until `NextApplicant()`.
4. Thus the view could announce the next queue number while still showing the previous applicant's debrief and disabled/stamped controls. That mismatch is a real defect and can make the pad look stuck even though the one-shot lock is behaving as coded. The supplied screenshots are consistent with this timing, but do not establish whether they were captured during the debrief or after its completion.

The earlier v144 global 120 ms debounce was a separate possible input-loss path (BUG-271); v145 fixed the stale impression's post-transition lifecycle (BUG-272). Those fixes addressed different failure classes. Repeatedly treating each report as a single isolated cause, without the exact live transition state, did not close the full flow.

## Research and implementation decision

Apple's HIG guidance on Feedback says users should understand current status, action result, and what is available next; it recommends placing status near the item it describes. Apple's Gestures guidance explicitly warns that an unavailable control with an unclear state can make the app seem frozen, and recommends immediate feedback for direct manipulation. Its Buttons guidance says custom buttons need a press state or they can feel unresponsive. Nielsen Norman Group's visibility-of-system-status heuristic likewise emphasizes timely, relevant feedback so users know whether a press registered and what state they are in. Together, these sources support the actual correction rather than another debounce or extra confirmation: keep displayed applicant identity/index aligned with the still-visible debrief, and switch only when the decision controller unlocks and starts the next applicant. Existing verb, green/red word impression, debrief and stamp press response remain the confirmation; no extra modal, delay, scoring change, or new hint was added. Apple documents 44x44 pt iOS control sizes and says larger touch regions help; this project uses a 480x270 virtual canvas, so no real-device-point conversion or Android target-size compliance is asserted from headless source checks. The pre-existing hit geometry is intentionally unchanged for this batch and remains a separate device-scale QA item.

Sources:

- Apple HIG, **Feedback**: https://developer.apple.com/design/human-interface-guidelines/feedback
- Apple HIG, **Gestures**: https://developer.apple.com/design/human-interface-guidelines/gestures
- Apple HIG, **Buttons**: https://developer.apple.com/design/human-interface-guidelines/ios/controls/buttons
- Apple HIG, **Accessibility / control sizes**: https://developer.apple.com/design/human-interface-guidelines/accessibility/overview/user-interaction
- Nielsen Norman Group, **Visibility of System Status**: https://www.nngroup.com/articles/visibility-system-status/

Sources:

- Apple Human Interface Guidelines, **Feedback**: https://developer.apple.com/design/human-interface-guidelines/feedback
- Apple Human Interface Guidelines, **Design principles**: https://developer.apple.com/design/human-interface-guidelines/design-principles
- Apple Human Interface Guidelines, **Gestures**: https://developer.apple.com/design/human-interface-guidelines/gestures

## v146 changes

- `DecisionInputController` snapshots the committed applicant and pre-submit queue index before `DeskSession.Stamp()` advances the shift. While locked, it exposes that snapshot as the displayed applicant/index; `NextApplicant()` clears the snapshot with the verdict imprint.
- `GameHudObjects.BuildModel()` now gets its subject counter, name, and role from that displayed identity. `DeskBootstrap.StampedToday` and its debrief stamp marker use the same displayed index, so the word mark and disabled state belong to the person still shown.
- `RuntimeStateDump` now prints locked state, last decision, committed/displayed index, queue index, displayed applicant, debrief state and stamped state. This makes a future exact-runtime failure diagnosable rather than inferring from a still image.
- The transition regression proves the queue advances internally on commit while the debrief continues to present the decided applicant; after `NextApplicant`, the display follows the new queue entry and both verdict pads remain routable through the shared hit-test.

## Evidence boundary and remaining uncertainty

Headless C# tests, stub compilation, source gates and offline renders cannot prove Unity's live input-system delivery, the user's exact wait/tap sequence, or Android touch behavior. The supplied post-v145 captures show the verdict-mark state but not the next-applicant transition; a post-v146 original-project Play check is still required. If a pad fails after the subject counter/name have switched, send the new full runtime dump from `Library/HRZeroDay-state.txt` plus before/after screenshots; its queue/display/lock fields distinguish stale view, active debrief, and failed hit routing.
