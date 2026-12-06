# v144 -- applicant-two input, stamp impressions, and desk-object press motion

**Status:** source implementation and headless/painter gates in progress; no original-project Unity/device result is claimed.

## Findings from source tracing

The APPROVE/REJECT hit geometry is shared and unchanged: 74x24 canvas targets at `(6,240)` and `(86,240)`. The live HUD hit-tests the object list first; `HudRules.Available` enables both verdicts whenever an applicant is active, unstamped, and no debrief/summary/ending/incident owns the screen. Applicant progression resets the decision lock and clears the stamped-index marker when the new applicant arrives. The evidence-open requirement applies only to CONTAIN, by design; do not remove it.

A separate, concrete pointer defect exists: `GameInputRouter` used one global **120 ms elapsed-time debounce** for all pointer releases. That means a legitimate fast tap at the next screen/control can be discarded even when the pointer lands on the correct applicant-two target. `HudClick` also shared that timestamp despite being called from `DispatchPointer` itself on a few full-screen routes, allowing an already-accepted release to suppress its own HUD action. This is a credible source-level cause of intermittent rapid follow-up clicks, but without a capture/state dump from the specific applicant-two failure it cannot be proven to be the only cause in that individual session.

The new guard de-duplicates only same-location releases delivered within two frames; a later tap is accepted regardless of elapsed time. It uses the router's existing screen-to-canvas conversion and leaves the 74x24 target rectangles, pointer-down/release contract, debounce-free action semantics, scoring, reasons, and applicant progression intact.

## Research and implementation decisions

1. **Fast, local input acknowledgement:** Apple HIG Motion advises purposeful, brief, gesture-consistent feedback; Material Design 3 puts small state changes in short 50-200 ms ranges and describes decelerated/eased settling. Therefore the five requested desk objects use one 120 ms, bounded press-travel state, with the object/outline pressing into place, not a long transition that delays its existing action. Each click remains actionable on the same release frame.
2. **Persistent verdict must be legible and redundant:** WCAG 2.2's Use of Color guidance says color cannot be the only way to distinguish meaning. The saved mark therefore prints the actual word `APPROVED` or `REJECTED`, with green/red palette ink and an in-bounds outline. The wording carries the verdict independently of hue. The prior verdict remains on its corresponding stamp target while the next active applicant is shown and is replaced by the next APPROVE/REJECT. Full-screen pages/debriefs keep their own ownership; the mark does not write across their content.
3. **Do not trade clarity for target size:** Android Accessibility guidance recommends at least 48dp touch targets. This patch preserves existing hit geometry rather than pretending that 74x24 *canvas* pixels prove adequate Android dp at device scale. Physical-device scale/overlap/touch acceptance remains a required, separate Unity/device check.
4. **Respect reduced-motion and preserve state feedback:** Apple HIG says motion should be optional, brief, gesture-consistent and not the only meaning channel; WCAG's color criterion and the game's existing Reduce Motion implementation shape the same rule. The impression is static and textual after the drop; the animation adds tactile feedback but does not gate the action. No new player-facing Reduce Motion preference is added in this batch.

## Implemented changes

- `GameInputRouter`: replaced the broad 120 ms global suppression with same-point, adjacent-frame duplicate-delivery suppression; removed the nested `HudClick` time lockout.
- `PointerRules`: added the pure duplicate-delivery predicate and test coverage proving a real next tap is not globally time-blocked.
- `DecisionInputController`, `GameHudObjects`, `HudModel`, `ObjectPlate`: retain the last APPROVE/REJECT choice and paint its persistent word impression at the matching stamp target on the next active desk view; reset clears the mark.
- `GameHudObjects` / `ObjectPlate`: timed, small press travel now covers Letter, Alerts, Help, Clipboard and Inbox in addition to previously animated controls; hit rectangles do not move.
- `ControlAffordanceTests`, `DeskReadTests`, `InputPathTests`: check applicant-two target availability/routing, rapid next action, impression ink/placement, all five press animations, and preserved bounds.

## Sources

- Apple, *Motion*, Human Interface Guidelines: https://developer.apple.com/design/human-interface-guidelines/motion
- Apple, *Accessibility*, Human Interface Guidelines: https://developer.apple.com/design/human-interface-guidelines/accessibility
- Material Design 3, *Easing and duration*: https://m3.material.io/styles/motion/easing-and-duration/tokens-specs
- W3C WAI, *Understanding SC 1.4.1 Use of Color*: https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html
- W3C WAI, *Understanding SC 1.4.11 Non-text Contrast*: https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html
- Android Developers, *Make apps more accessible*: https://developer.android.com/guide/topics/ui/accessibility/apps
- Nielsen Norman Group, *Executing UX Animations: Duration and Motion Characteristics*: https://www.nngroup.com/articles/animation-duration/
- Nielsen Norman Group, *Microinteractions in User Experience*: https://www.nngroup.com/articles/microinteractions/

## Evidence boundary

Headless geometry/state/painter tests, CompileCheck, and offline RenderDump can verify source contracts and raster output only. They do not establish that this patch has been applied to the player's original Unity project, that input timing feels right on Android, that text is legible at the player's target resolution, or that no runtime scene/input-order issue remains. The user's v143 apply/build/C# tests are previous-batch evidence, not proof for v144. `check_menu_copy` remains UNCHECKED unless the user's own later log says otherwise.