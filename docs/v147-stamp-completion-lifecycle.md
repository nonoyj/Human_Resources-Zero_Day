# v147 - verdict stamp completion survives Unity deactivation

## Scope

This batch fixes the reported APPROVE/REJECT flow fault at the stamp-animation completion boundary. It preserves verdict meaning, scoring, reason handling, stamp art/targets, the v146 committed-applicant display lock, debrief timing, and next-applicant routing. It also tests both existing verdict routes under Unity-equivalent `OnDisable` behavior. No unrelated control family is included.

## Source diagnosis

`StampAnimator.Finish()` previously deactivated the stamp GameObject before reading its completion delegate. Unity calls `OnDisable()` synchronously when `GameObject.SetActive(false)` changes the object from active-in-hierarchy to inactive. This component's `OnDisable()` clears `_onComplete`; therefore the delegate that raises `DecisionInputController.Committed` (and lets `DeskBootstrap.OnCommitted()` open the debrief) could be erased before `Finish()` captured it.

This is a concrete source-order defect consistent with the reported stall. It was not reproduced in the user's Unity Play session in this work round; source diagnosis and headless regression are not runtime proof.

## Research and implementation choice

Unity's API reference for [`GameObject.SetActive`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/GameObject.SetActive.html) states that deactivation disables attached behaviours and invokes `OnDisable` when active-in-hierarchy changes. Unity's [`MonoBehaviour.OnDisable`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.OnDisable.html) reference confirms the callback is invoked when the behaviour or its GameObject is disabled. The key consequence is synchronous lifecycle ordering, not a later-frame cleanup.

Implementation follows that ordering: `Finish()` marks motion stopped, resets the impression, copies `_onComplete` to a local, clears the stored delegate, deactivates the GameObject, then invokes the local callback. This retains exactly-once completion and makes the stored callback unavailable to re-entry/disable cleanup before the action is delivered. `Cancel()` still clears the callback before deactivation, so cancellation remains non-committing.

## Regression model

`tools/UnityStubs/UnityStubs.cs` now tracks components added to a `GameObject` and synchronously calls enabled components' `OnDisable()` methods when `SetActive(false)` transitions active-in-hierarchy to inactive. The regression attaches the real `StampAnimator` to an active test GameObject, routes both `Decision.Approve` and `Decision.Reject` through `DecisionInputController`, and verifies:

- `OnDisable` executes as a result of deactivation;
- `Committed` runs exactly once after the stamp motion completes;
- the stamp ends inactive and the controller stays locked for the existing debrief;
- an additional update does not repeat the callback.

This is a deliberately small lifecycle model for this ordering edge, not a Unity engine emulator. Editor Play and the original-project handover remain necessary to verify the complete runtime.

## Evidence and boundaries

- Regression: `ControlAffordanceTests.StampCompletionSurvivesUnityOnDisableForBothVerdicts`.
- Core suite: run `dotnet run --project tools/CoreTests -c Release`; expected final line `ALL TESTS PASSED`.
- Unity runtime: still unverified until the user applies v147 to `C:\Users\User\HR-ZeroDay`, opens its existing `unity` project and exercises both verdict paths in Play.
- Keep the user-side `check_menu_copy` status **UNCHECKED** unless the user's own HANDOVER output says it passed.
- No Android-device behavior claim is made from desktop Play or headless checks.
