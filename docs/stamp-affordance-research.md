# APPROVE / REJECT stamp affordance and motion -- v143

## Scope and preserved contract

This follow-up changes only the visual affordance and feedback for the existing APPROVE and REJECT verdict controls. It does **not** change `HudRules` positions/sizes, hit testing, target bounds, labels, keyboard/touch routing, decision timing, scoring, reasons, or the `DecisionInputController -> DeskSession.Stamp -> ScoringService` path. Existing verdict meaning remains explicit in the words **APPROVE** / **REJECT**, with a check/cross as a second visual cue; color is supplementary.

The fixed 480x270 desk still uses the existing 74x24 target for each verdict. The printable stamp impression art is 56x20 at 16 PPU, leaving 9 px horizontally and 2 px vertically at rest. The transient art is centered on the chosen existing target. Its maximum rise is capped at 2 canvas pixels, and the impact scale is checked against the same bounds. The hit rectangle never moves or grows.

## Research findings and implementation decisions

1. **Purposeful, brief, precise and optional motion.** Apple's HIG says custom motion should support the task without overshadowing it; feedback should follow the gesture, be brief and precise, not make people wait unnecessarily, and not be the only feedback channel. The animation therefore runs once in response to the verdict, drops toward the selected stamp target, gives one small squash, and settles; it has no idle loop or large rotation. The existing debrief/audio acknowledgement remains the outcome channel. The `reduceMotion` path skips the flourish and immediately runs the existing completion callback. This guidance supports the direction, not a claim that 0.32 seconds is an experimentally optimal duration. [Apple Human Interface Guidelines: Motion](https://developer.apple.com/design/human-interface-guidelines/motion)
2. **Pressed state should change composition, not only hue.** Material Design 3 documents pressed states as user-triggered feedback and describes them through a composition change / high-emphasis state treatment. The rack stamps therefore seat into the platen over the current short 120 ms press interval, with four repaint buckets; a bevel disappears and the body shifts down by at most two pixels. The visible action word remains. [Material Design 3: States](https://m3.material.io/foundations/interaction/states/applying-states)
3. **Meaningful controls and state cues must remain perceivable.** W3C WCAG 2.2 SC 1.4.11 calls for meaningful control/state information to have sufficient contrast against adjacent colors; the associated guidance notes that informative indicators should not disappear into their surroundings. WCAG is a web-content standard, not a direct certification rule for this Unity game; it is used here as a conservative design check. The word stays on each stamp face, the silhouette and hover frame use shapes as well as palette differences, and the test asserts visible pixels and distinct states. [W3C Understanding SC 1.4.11: Non-text Contrast](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html)
4. **Color is not the sole verdict distinction.** The same W3C guidance and the project's established affordance standard favor redundant meaning. The design keeps each verb fully spelled and adds a check for APPROVE and a cross for REJECT; the palette is never the only semantic key. This does not change what either decision does.

## Implemented and tested

- `ObjectPlate.DrawVerdictStamp` paints a wooden stamp/handle and rubber platen within each existing target; hover raises the body and closes a complete inset frame. Pointer press seats the shape without changing the hit rectangle.
- `GameHudObjects` includes APPROVE and REJECT in the existing four-bucket timed repaint signature. `DrawHud` sends their held progress to the same verdict-specific painter.
- `StampAnimator` uses the existing 56x20 approve/reject imprint sprites, centers the selected imprint over the corresponding target, and performs one short drop/squash/settle. It hides the transient layer before invoking the existing completion callback; `Cancel` clears motion/callback state. Reduce Motion skips the motion and completes immediately.
- The decision router's stamp GameObject is intentionally inactive before a verdict. The previous `activeInHierarchy` guard therefore skipped `Play()` and bypassed feedback. The router now invokes `Play()` whenever the component reference exists; `Play()` owns activation and handles a missing transform safely. A routed end-to-end regression test covers this previously unreachable animation path.
- `StampMotion` is separately sampled by headless tests. The lift is limited to 2 px and one rebound pixel; test samples check both width and height at every tested time, and Animator lifecycle tests verify both sprite choices, exact target centers, one completion, cancellation and Reduce Motion.
- Offline raster tests check nonempty semantic stamp shapes, distinct idle/press phases, and no pixels beyond each fixed target. They do not establish Unity import, actual rendering/sorting, Android device scale/touch behavior, audio, or a first-time-player's understanding.
- `reduceMotion` is currently a tested `StampAnimator` component flag. This batch does not add or wire a player-facing settings control or platform accessibility preference; that remains open and must not be described as an in-game preference users can currently toggle.

## Evidence

- Related source: `unity/Assets/Scripts/Game/Desk/ObjectPlate.cs`, `unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs`, `StampAnimator.cs`, `StampMotion.cs`, `DeskRuntimeScene.cs`.
- Regression tests: `tools/CoreTests/ControlAffordanceTests.cs` plus existing HUD, routing, scoring, and decision tests.
- Offline renders: `proof/v143-stamp-affordance/` (idle, hover, seated press). These are headless painter images, not Unity/device captures.
- `BuildVersion` is v143. Unity Editor/device validation remains outstanding; no claim is made that v143 has been applied to the user's original project.
