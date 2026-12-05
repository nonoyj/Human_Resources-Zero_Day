# A16 - Controls and affordances: source audit and research-to-design map

**Status:** source and shipped-art inventory completed; the first all-controls affordance source pass is now implemented and headless-tested. Offline renders exist; this is not a Unity runtime, device, or first-time-player review. The authored hit rectangles, labels, interaction semantics, and page ownership were deliberately left unchanged. Actual in-engine appearance and phone-scale target behavior still require runtime review.

## Scope and boundaries

The user selected **all actionable controls** and a **mix of semantic pixel-art objects and tactile idle/hover/pressed cues**. Keep existing labels and accessible hit areas. This audit includes menu and settings controls, the intro, desk props, applicant inspection targets, HUD actions, full-page controls, incident/debrief/ending flows, and after-hours walk actions. It does not authorize new gameplay, rewards, inspection costs, pacing incentives, or changes to the Field Manual's meaning.

The Field Manual remains observational-only. Do not add forensic truth, matching, scoring, costs, evidence/proof, verdicts, or decision effects. Do not treat any offline render or source inspection as Unity runtime evidence.

## Research findings and concrete design consequences

1. **NN/g, "Beyond Blue Links: Making Clickable Elements Recognizable"** - https://www.nngroup.com/articles/clickable-elements/ . Clickability needs consistent perceptible signifiers; shape, border, placement, contrast, icon, and label can work together. Noninteractive content should not borrow button styling. **Decision:** preserve the game's distinction between controls and readings; add semantic cues only to actionable things and retain the visible verb/name beside any new symbol.

2. **Game Accessibility Guidelines, "Give a clear indication that interactive elements are interactive"** - https://gameaccessibilityguidelines.com/give-a-clear-indication-that-interactive-elements-are-interactive/ . Consistent contrast/style and hover or glow cues can clarify interactivity. Hover cannot be the only cue on touch. **Decision:** keep a visible idle signifier for touch users, then make hover and press states stronger; never make a control discoverable only by pointer hover.

3. **Microsoft Xbox Accessibility Guideline 113, "UI Focus Handling"** - https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/113 . A focus cue should remain highly visible across backgrounds and overlays; border, contrast, size, or weight can be combined because a subtle glow alone can disappear. This is design guidance, not a claim of platform certification. **Decision:** use at least two distinguishable visual changes for keyboard focus/hover/pressed where layout allows (for example, outline plus fill/label change; inset plus edge/shape change), and verify them over every relevant page background.

4. **Microsoft Xbox Accessibility Guideline 114, "UI Context"** - https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/114 . Controls should communicate role, expected result, and state; reused functions benefit from consistent labels and iconography. **Decision:** use icons as redundant semantic cues, not replacements for current labels. Keep labels near the object and keep on/off, selected, disabled, and page-boundary states understandable without color alone.

5. **W3C WCAG 2.2, SC 2.5.8 Target Size (Minimum)** - https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html . The criterion's 24 by 24 CSS-pixel threshold has exceptions and spacing conditions. It is a web reference, not a Unity canvas-pixel conversion or a claim of conformance. Apple HIG Buttons - https://developer.apple.com/design/human-interface-guidelines/buttons - also recommends clear button content, padding, and perceptible feedback. **Decision:** measure target size at actual rendered device scale and include the touch hitbox, spacing, and neighboring targets; do not equate canvas px with CSS px or points. Do not shrink hit regions to make room for icons.

6. **NN/g, "Visibility of System Status"** - https://www.nngroup.com/articles/visibility-system-status/ . Feedback should promptly reveal whether input registered. **Decision:** audit acknowledgement by action family, especially keyboard-triggered actions and no-op/disabled paths. Reuse existing receipts/state changes where they already answer the action; do not add duplicate scores, rewards, or state effects without a demonstrated gap.

7. **Local interface contract, `orders/10-interface-standard.md`** - directly read. It requires full-screen page composition through the shared control painter; controls own their labels; `HudRules.TapMin` is 20 canvas px per axis; and controls remain distinct from passive readings. The source geometry also contains 12 px plaque/flat-hint heights, a 16 px letter plate, and a 13 px menu row, so the documented minimum is not currently met everywhere. **Decision:** retain the 5x7 atlas, `ObjectPlate`, page ownership, label fit, control rails, current state rules, and existing palette semantics. Treat every smaller target as a measured gap for a deliberate hitbox review, not as permission to shrink existing controls.

## Source and art inventory

This is based on direct reads of source and shipped image assets, not directory/search output alone. Relevant direct reads: `Core/Rules/MenuRules.cs`, `MenuLayout.cs`, `HudRules.cs`, `Game/Interaction/MenuView.cs`, `GameInputRouter.cs`, `DeskBootstrap.cs`, `IntroView.cs`, `SweepView.cs`, `SweepTargetCuePainter.cs`, `HotspotInteractor.cs`, `HotspotOutline.cs`, `GameHudObjects.cs`, `Game/Desk/ObjectPlate.cs`, `ClipboardPage.cs`, `HelpPage.cs`, `LetterView.cs`, `CoreTests/MenuTests.cs`, `HudTests.cs`, `orders/10-interface-standard.md`, and `Assets/Content/desk_layout.json`.

### 1. Front-door menu, settings, consent, and Field Manual navigation

- **Actions:** root menu rows (start/continue/new shift/manual/settings/credits or consent routes, as rules allow); settings volume adjustment, mute, data/consent, and back; consent choice/back; Field Manual prev/next/back. Manual explanation rows are deliberately noninteractive.
- **Other menu props:** lamp, main monitor glass, six separate wall-monitor cells, and keyboard-triggered text window. Rows and props have separate hit tests. Pointer hover moves row selection; mouse activates a row; touch requires a first tap to arm and a second to confirm. Lamp/monitor/keyboard props act on a single touch/click.
- **Current visual baseline:** menu rows are CRT-style framed pills; hover adds a cyan edge/light label, selection has a dark bar/bright text, and touch arm uses a bright fill/dark cutout. Lamp, monitors, keyboard are semantic room objects; hover is surfaced through menu repaint/glow cues. Current row pills are `148x13` canvas px, lower than the local 20 px HUD target minimum in one dimension; measure at phone scale and address the input rect without changing action ordering or row text. Prop visuals come from the room art; no generic overlay is justified where the object itself is clear.
- **Design direction:** retain CRT row and touch-confirm idiom. Consider compact, distinct pixel marks for action categories only where they fit without stealing label width; maintain selected/hover/armed contrast as shape/edge plus fill/ink, not color alone. Add an obvious persistent on/off mark to the two switchable light surfaces only if the existing lit/unlit art does not already communicate state at actual scale. No new shortcut or action semantics.

### 2. Intro card

- **Actions:** click/tap or Space/Enter advances; X/Escape skips. Voiced beats can also auto-advance after the authored hold.
- **Current visual baseline:** framed story card, progress/beat line and text prompt; pointer uses a whole-card advance rather than a visible discrete button. The prompt already names the keys, but the card's clickability is mainly behavioral.
- **Design direction:** preserve story copy and timing. If runtime review confirms the card still reads as inert, add a small, labeled next/skip control treatment within its existing prompt rail (or equivalent tactile edge/pressed-in response), not a new action. Keep click-to-advance and keys, and do not let an embellishment cover story text.

### 3. Applicant and evidence inspection

- **Actions:** nine body targets from `desk_layout.json`: seam/hairline, eyes/cheeks, ear, glasses arms, jaw/neck, hands, badge/lanyard, desk shadow, and timed no-blink eye-band target. The smallest containing hit target wins when targets overlap. Keyboard shortcuts also open reference/background tools and select reason categories; inspection is not a verdict.
- **Current visual baseline:** target brackets sit on the art, faint at rest and brighter on desktop hover; a one-shot inspection glint and artifact callout provide response. No box should obscure the painted portrait. Two targets share the eye region (`mirror`/`no_blink`); preserve that overlap-resolution rule.
- **Design direction:** keep the subtle-at-rest/strong-on-hover bracket language and add no blanket full-face wireframe. For touch, keep a legible idle clue and return an immediate selected-target/callout response. Audit all nine hit rectangles and overlap spacing at target-phone scale; e.g. the ear target is 16 px wide in authored local coordinates. If expanding would cause overlap, adjust the hitbox or selection cue deliberately and keep visual targeting aligned with the selected artifact. Do not add rewards, evidence truth, or scores for inspecting.

### 4. Desk-level object and decision controls

- **Actions:** letter tray open/close; clipboard prop open; inbox; alerts; help; approve, reject, contain; room lamp and monitor switches; clipboard photo; on the physical keyboard/mouse/monitor art. Existing key bindings provide parallel access for many actions. A reading (day/person/security) is not a control.
- **Current visual baseline:** shared HUD plates already model Idle/Hover/Armed/Disabled. `ObjectPlate` renders a bevel; hover/armed have brighter edges and fills; pointer holds inset the plate; disabled controls stay visible with muted but legible words. Approve/reject are stamp-shaped color-coded pads with existing `stamp_approve.png` / `stamp_reject.png`; contain has its own signal-colored plate. Letter, Alerts, Help, Inbox have labels. Clipboard has physical prop art; the on-hover/press state is corner marks rather than a generic plate. The keyboard and mouse are visible desk props. Read-only data deliberately lacks button chrome.
- **Design direction:** keep the shared `ObjectPlate` as state/painter foundation; add distinct pixel-art semantic marks to the key action classes (paper/tray, stamps, evidence/contain, message/alert, reference/ID) where label fit remains intact. Prefer using existing prop silhouettes and sprite language instead of drawing a second generic button on top. Use shape/mark plus label for approve/reject/contain; maintain warm/cold/signal meanings already encoded in `HudRules`. Do not style readings as actionable. Audit whether physical lamp/monitor toggles have a persistent, non-color-only state cue.

### 5. Full-page and panel controls

- **Letter:** five named flag tabs; close file; prev/next, with disabled ends visible. Stamp pads are removed while a page owns the screen.
- **Help:** close, prev, next; the Field Manual itself stays observational-only and its explanatory entries remain noninteractive.
- **Inbox:** close, prev/next, and allow/refuse/report. Answered verdicts become disabled and the page becomes a receipt.
- **Alerts:** one close action while panel is open.
- **Clipboard:** close, hold-lower control, and four photo quadrants; selection frame, arrow navigation, and Enter inspect the selected region. Close/lower controls are on the clipboard rail; the prop hit region remains distinct.
- **Current visual baseline:** paper/card surfaces with controls on their reserved rail/spine; labels are printed on controls; turn pads are 74x26; flag tabs are 24x20; clipboard close/lower are 50x26 and 128x26; photo regions are 28x28 subregions. Disabled page ends and answered inbox choices remain visible. The page painter composes controls after content.
- **Design direction:** preserve the local page-ownership and labeled-rail contract. Use compact semantic page/tab/arrow/close marks as redundant cues, keeping PREV/NEXT/CLOSE and each verdict word visible. A selected clipboard photo region must remain a clear outline/shape cue; do not use color alone. Hold-lower is an intentional hold action and should be visually distinct from a tap button, with an obvious held-in state and release return. Do not reintroduce desk stamps under a page.

### 6. Incident, debrief, summary, and ending

- **Actions:** incident has three answer rows and a manual/hint toggle; hold is not a commit, qualifying release is. Once settled, the receipt is dismissed by a separate press/Space/Enter. Debrief continues; summary is timed and advances automatically, not a Continue-button screen; ending offers New Run.
- **Current visual baseline:** incident answers use large rows with 2x label and idle/hover/armed fills; the held state is inset. The incident card owns input; answer changes to a receipt. Continue/New Run share a forward object. Summary has no actionable control by rule.
- **Design direction:** retain answer labels and numeric key mapping; keep down/held/release states visibly distinct and preserve the receipt as the commit acknowledgement. Use a consistent forward/action pixel motif only on actual continue/restart controls. Do not make a noninteractive alarm plaque or timed summary look pressable.

### 7. After-hours walk

- **Actions:** Left/A and Right/D move; Up/W/Space/Enter perform the current in-reach action; Down/S steps back; J jumps; Tab reads the board; X/Escape clocks out. Touch taps on left/right thirds move; middle third acts. In-reach anchors: inspect desk, talk/watch person, use lift, go down stairs, enter hall.
- **Current visual baseline:** quiet target glints on visible anchors; active anchor gets a stronger cue and a short verb label; a strip names controls and reports the last action. This already avoids an icon-only or hover-only action.
- **Design direction:** preserve the contextual verbs and three-zone touch behavior; use distinct pixel object marks per anchor category only if they do not compete with the action text or room art. Keep action/focus feedback both visible on the strip and in-world. Do not make the walk a reward economy or change its rules/pacing.

## Control-to-hitbox inventory (source geometry, 480x270 canvas unless noted)

This ledger records the visible control family, its input target, and the existing response. It is a source map, not a runtime measurement. Pixel coordinates are authored canvas dimensions; they are not a substitute for the rendered phone-scale measurement.

| Surface/state | Action target and source geometry | Input/response that must remain |
|---|---|---|
| Menu root/settings/consent/manual | Row pills at `PillX=170`, width 148, height 13, step 14; `RowAt` accepts only the pill band inside the glass. Settings volume rows are selected and stepped; consent/data rows and Manual page rows follow their screen rules. | Up/Down or W/S select; left/right or A/D step the selected row; Space/Enter choose; mouse click activates; touch row is arm-then-confirm. Disabled Manual prose does not catch taps. |
| Menu lamp / main CRT / six monitors / keyboard | Lamp uses the measured fixture hit regions in `MenuLayout.InLamp`; glass hit is the glass minus the row block; six cells use `StackCells` (roughly 31-35 x 23-27); keyboard is x300..384, y186..206 (84x20). | One prop click/tap toggles light/stack or opens the keyboard text window. Row hit wins over glass; no action on blank room. K/M/T and keyboard activation remain unchanged. |
| Intro | Whole 480x270 card accepts pointer click; no separate hitbox/button. | Click/tap or Space/Enter advances; X/Escape skips; authored hold may auto-advance. Preserve the exact existing timing and copy. |
| Applicant hotspots | Nine applicant-local rectangles from `Assets/Content/desk_layout.json`: seam (68,196,56,16); eyes (76,156,40,28); ear (64,148,16,44); glasses (66,160,60,16); jaw/neck (80,112,32,24); hands (16,20,160,28); badge (80,54,32,48); shadow (0,0,192,14); no-blink (76,156,40,28). | Router selects the smallest containing hitbox; hover brightens brackets and names the artifact; click calls inspection/callout. Preserve eyes/no-blink overlap resolution and avoid expanding into neighboring targets without a test. |
| Desk HUD | Letter x6,y26,74x16; Alerts/Help are 46x12 plaques at the upper-right; Inbox x412,y54,64x12; Approve x6,y240,74x24; Reject x86,y240,74x24; Contain x6,y212,74x20; clipboard prop x205,y168,44x46; monitor glass x273..454,y69..162; desk lamp broad canvas box x420..476,y83..215, with menu lamp's separately measured tight geometry. | HUD target is hit-tested before hotspot/prop; actions are release-committed, not down-committed. Disabled controls are not hit. Physical switch actions must not leak through an owning page. `HudRules.TapMin=20` applies to HUD objects, so 12 px plaque heights need an explicit review against actual scaling and touch hit-slop. |
| Letter page | Five flag tabs: x14, y46 + 24 px step, each 24x20. Page close is 70x26; Prev and Next each 74x26 on the shared lower band. | Number keys 1-5 and flag tap toggle a flag; A/Left and D/Right turn; L/X/Escape closes; close/turn pads match the same actions. Dead page ends remain visible/disabled. No stamps on page. |
| Help page | Close is 40x26; Prev and Next are each 74x26 on the shared lower control row. | H/X/Escape closes; A/Left and D/Right turn; controls work by tap/click. Page owns keys and pointer; no desk click-through. Manual text is noninteractive and observational-only. |
| Inbox | Three verdict bands sized from label width; Close is 40x26; Prev/Next are 74x26. Verdicts are on the page's left text column, turns/exit on the bottom band. | Number keys 1/2/3 choose Allow/Refuse/Report; A/Left and D/Right turn; I/X/Escape closes. Answered choices are disabled; receipt remains. No Space-as-verdict shortcut. |
| Alerts panel | One 46x12 close plaque at panel bottom-right; panel itself has no other action. | Alerts plaque toggles panel; while open the close plaque is the sole HUD target. Review the 12 px visual height and underlying hitbox against phone scale; preserve no hidden controls under the panel. |
| Clipboard | Prop 44x46; open board; photo 56x56 split into 4 quadrants (28x28 each); Close 50x26; Lower 128x26. | V or prop opens; photo tap selects/inspects; arrows select; Enter inspects; Space hold lowers and release raises; X/Escape/V closes. The clipboard shape stays diegetic; control hitboxes remain stable while it swings. |
| Incident card | Three answer rows x16,y126 + 32 px step, each 440x26; flat manual/hint row x16,y112,440x12; alarm plaque is a heading/decorative indicator, not an action. | 1/2/3 or short same-target release chooses; Tab opens/closes hint. Pointer down arms; long hold never answers. Once settled, Space/Enter or card tap dismisses receipt as a separate action. Review flat hint hit height at touch scale. |
| Debrief / summary / ending | Continue/New Run is 88x24; summary exposes no button and auto-advances. | Space/Enter/R or the actual forward plate dispatches continue/restart as appropriate. Summary timing stays unchanged; do not add a fake button to the timed sequence. |
| Walk | Pointer touch zones: x<160 step left; x>320 step right; center performs action. In-reach anchors are contextual; the cue is at the anchor and a verb appears only for the in-reach one. | A/Left and D/Right move; W/Up/Space/Enter act; S/Down backtracks; J jumps; Tab reads board; X/Escape clocks out. Keep the strip's action receipt and contextual verb synchronized. |

## Cross-cutting implementation rules for the next batch

1. Preserve uppercase 5x7 atlas and existing labels; symbols are supplementary and must fit measured label bounds.
2. Give each control family a stable semantic silhouette/mark while retaining the room's pixel-art materials. Reuse one cue convention for the same action in menu, desk, and pages where their different materials permit it.
3. Make idle discoverability available without hover; make hover/focus and pressed/held states visibly different from each other and from persistent toggled state. Use at least two cues when feasible (e.g. outline plus fill/ink; inset plus edge; icon orientation plus label/state word), not hue alone.
4. Preserve each current pointer/touch rule: menu touch's arm-then-confirm; gameplay down-to-arm and qualifying same-target release-to-commit; clipboard lower as a hold; no click-through under owning pages; no action on inert room background.
5. Preserve the existing hit rectangles in this implementation. W3C CSS-pixel values are reference principles, not direct canvas-pixel requirements. Specifically measure the menu row (13 px high), letter plate (16 px high), plaques/hint (12 px high), and narrow applicant hotspots against the project's target-size intent at rendered device scale; `HudRules.TapMin=20` is a source contract, not a rendered-device measurement. Any hitbox/slop revision is separate and requires approval.
6. Keep passive readings and noninteractive explanatory Manual rows free of button chrome.
7. Do not add inspection rewards, costs, pacing incentives, evidence/proof, verdict effects, or Field Manual truth/decision semantics.
8. Validate every state and action with source tests, then inspect in Unity at runtime and on the target phone. Offline rasters and source-derived visuals are not Unity evidence; heuristic research is not first-time-player testing.

## Implementation gate and next work

The source/action/hitbox/art ledger and research-to-design decisions are now recorded above. The controls batch can proceed without repeating that discovery work; actual Unity and target-phone inspection remains a post-implementation acceptance step, not evidence supplied by this audit.

1. Implement the cohesive all-controls visual pass from this map: semantic pixel marks only where they fit without displacing labels; tactile and persistent state cues with multiple signifiers; preserve current input ownership and action timing.
2. Keep the authored hitboxes unchanged for this batch. Measure the small-target cases (menu row 148x13; letter plate 74x16; ear hotspot 16 px wide; 12 px plaques and flat hint) in the rendered Unity/device context; present any hitbox/slop proposal separately for approval before changing geometry.
3. Add/extend gates for rules-to-actions parity, label fit, interaction target coverage/overlap, passive-vs-actionable treatment, and each distinct idle/focus/hover/armed/disabled/toggled rendering.
4. Run source/build/artifact gates and deliver only through the official versioned bundle workflow. Then request Unity runtime/device evidence; do not treat this note as proof of that review.

## Implemented all-controls affordance pass (v136 source candidate)

`unity/Assets/Scripts/Game/Desk/ObjectPlate.cs` is the shared painter for labeled HUD and page controls. It now adds a small, palette-ink pixel signifier for action families when the measured label span leaves a reserved 17 px on the plate: paper/page, alert, manual, check, reject, contain/shield, hint/eye, continue, close, previous/next, and lower. The cue is redundant with the unchanged text label. Dynamic CLOSE labels are resolved before choosing a cue. If a cue would compromise the label's existing 2 px margin (for example, the 24x20 flag tabs, 12 px corner plaques, or CLOSE FILE), it is omitted and the original text layout stays intact. The tab's own 3-letter name remains, and the clipboard's diegetic corner cue remains its special case.

The same painter now closes the right and bottom edges of the existing hover highlight, making focus a full frame in addition to the fill/ink change; the pressed pointer state continues to use the inset plate, and disabled stays muted and non-clickable. No new `HudState`, click target, input binding, gameplay feedback, reward, cost, timing, label, hitbox, or art asset was added. Existing menu CRT row states, semantic prop art/toggle response, applicant brackets/callout, intro prompt, incident receipts, clipboard selection/hold, and walk verb cues remain their existing surface-owned treatments. Readings and flat Field Manual explanations still bypass generic plate/icon chrome.

`tools/CoreTests/ControlAffordanceTests.cs` checks measured icon fit, the changed Letter-to-CLOSE label behavior, representative idle/hover/held/keyboard/disabled raster differences, complete hover frame edges, and passive-reading/flat-copy/clipboard distinctions. Offline outputs from the existing `RenderDump` harness are `proof/A16-controls-idle.png`, `proof/A16-controls-hover.png`, `proof/A16-controls-letter.png`, and `proof/A16-controls-alerts.png`; these prove only the source painter raster in the harness, not Unity.

The authored small-target geometry remains unchanged by design (menu row 148x13; letter desk plate 74x16; 12 px plaques/flat hint; ear target 16 px wide). Since the user required preserving current hit areas, this batch does not add touch slop or expand rectangles. Measure these at actual Unity/device scale and ask before any future hitbox change.

## Verification and delivery status

- `dotnet run --project tools/CoreTests -c Release` -- **ALL TESTS PASSED**, including the new affordance raster tests.
- `RenderDump.csproj` built and produced four reviewed offline images. Restore reported NU1902/NU1903 advisories for its existing ImageSharp 3.1.5 package; this batch did not change that opt-in harness dependency.
- The source hitboxes and source/action ledger remain unchanged; no assertion of runtime accessibility or first-time-player comprehension is made.
- Unity Editor import/Play, actual target-device scale, and first-time-player observation remain outstanding.
- Official bundle/build gates and Drive transfer are pending until the full source gate run is complete.
