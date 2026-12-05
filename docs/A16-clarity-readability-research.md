# A16 -- clarity/readability: research-to-implementation note

**Status:** first bounded source change implemented for the Help page; headless test suite passes. This is not a Unity-runtime review, a complete A16 pass, or approval of new pacing/reward mechanics.

## Scope and acceptance boundary

A16 asks for first-time-player clarity, readable text, more emphatic visual cues, and visible acknowledgement when an action is chosen. The user selected **keep the uppercase 5x7 pixel atlas; improve readability through reflow and hierarchy**, not a replacement typeface. The Help page was the first bounded target because it is instructional copy, already rendered by the project's pixel painter, and its text/layout can be measured in the existing headless suite.

Keep the Field Manual observational-only: no forensic truth, matching, scoring, costs, evidence/proof, verdicts, or decision effects. Inspection/pacing incentives are **proposal-only** and need explicit approval before implementation. Do not change rewards or day pacing as part of typography work.

## Research and how it changes the implementation

### 1. Information hierarchy and first-time comprehension

- Nielsen Norman Group, [10 Usability Heuristics Applied to Video Games](https://www.nngroup.com/articles/usability-heuristics-applied-to-video-games/): game interfaces should keep the player informed about system state, use language the player recognizes, and prefer visible recognition cues over making the player remember hidden rules. This is heuristic guidance, not a substitute for first-time-player observation.
- Applied decision: keep the existing title and copy, make the page's actual topic a distinct visual landing point, and keep the page number visible as a separate reading-orientation cue. Do not introduce additional rules or compress navigation into the heading.

### 2. Typeface, size, spacing, and contrast

- W3C, [WCAG 2.2 contrast minimum -- understanding](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) and [Recommendation SC 1.4.3](https://www.w3.org/TR/WCAG22/#contrast-minimum): the web criterion is 4.5:1 for normal text and 3:1 for large text, calculated from relative luminance. This is a useful measurable reference, not a claim that a pixel-art game is WCAG-conformant; the project's stronger local interface rule explicitly requires 4.5:1 for body copy and at least 3.0 for printed pairs (`orders/10-interface-standard.md`).
- Practitioner direction from [Typography for game UI: the part players read under pressure](https://h-idris.com/blog/game-ui-typography.html) and [Game UI Design: Principles, Best Practices & UI Kits](https://generalistprogrammer.com/tutorials/game-ui-design-best-practices): hierarchy, line spacing, contrast, and checking at actual viewing size are useful prompts, but these are not standards and do not overrule this project's measured geometry or the player's font choice.
- Applied decision: retain the same shipped atlas and 2x body text. Use integer 3x pixel blocks for the first heading, add measured vertical leading, and preserve the existing page-width/copy budget. A new typeface, fractional scaling, or a global font migration would violate the selected direction and risk blurring the pixel art.
- Measured in the code test: title ink 21 px high at 3x; body ink 14 px at 2x; title/body clear gap 8 px; body line advance 22 px; ink/paper contrast 15.58:1 for the shipped Help palette. The title, all three page markers, and the last body line on each page are checked from the actual raster output.

### 3. Action acknowledgement and visual state

- NN/g's visibility-of-system-status and feedback heuristics support prompt, unmistakable acknowledgement; the game's existing interface contract also says controls expose their own labels and states (`orders/10-interface-standard.md`).
- Audit findings: the inbox answer changes the CRT to a receipt and disables answered verdicts; the stamp flow opens a debrief/receipt; press/hover/disabled states are painted by `ObjectPlate`; inspection has a one-shot glint. These are existing acknowledgements, not new A16 mechanics. The next audit should check their consistency in Unity at real display scale, especially keyboard-triggered actions; do not duplicate receipts or add a second score/currency signal without a specific observed gap.
- No action-feedback change is bundled into this Help-page patch. Headless state/render gates are evidence about source behavior only, not runtime evidence.

### 4. Inspection incentive / pacing

- `docs/94-pacing-plan.md` is a proposal, not authorization. A16's request to make inspection feel more rewarding does not specify a mechanic or economy.
- Decision: leave every inspection reward, time cost, point, evidence system, pacing penalty, and run-rule change untouched. Bring back concrete alternatives for approval only after the clarity/readability audit is complete.

## Cross-screen source audit and candidate decisions

This is a source/test audit, not Unity display evidence. A later player-facing pass must inspect these surfaces at the actual game window and target-phone scale.

| Surface | Current text path / measured contract | A16 implication |
|---|---|---|
| Applicant CRT and inbox | Shipped 5x7 atlas raster; glass is 25x11 cells; copy/layout and page clipping are tested. Inbox uses a rank ladder to distinguish title/rule/address/body/answer inks, with pagination and complete-address tests. | Retain compact atlas labels for this fixed glass; investigate real display size and body contrast on device rather than shrinking content or rebuilding the glass speculatively. |
| Letter and Help | Same 5x7 atlas at 2x on paper. Letter has its own 2x layout and wrapping gates; Help now has a 3x title with body at 2x. Both share 456x246 paper and bottom control band. | Help hierarchy/leading is the first bounded implementation. Letter remains unchanged because its prose has distinct layout constraints and existing fitted geometry. |
| Stamps, plaques, page controls | Atlas labels on measured plates; target minimum is 20 px each axis; controls print their own labels. Existing gates check state legibility, >=3.0 printed-pair contrast, 2 px label margins, and hover/armed visual lifts. | The biggest first-time cue opportunity is Unity review of interaction states, not making labels larger than their measured plates. Preserve disabled-vs-live distinction and color/state semantics. |
| Alerts, debrief/incident, clipboard and walk pages | Project atlas painters and surface-specific layout/palette; incident card, alerts and walk have pixel/layout gates. | Audit their page-level hierarchy and real-screen scale together; do not apply one global font size across different materials/surfaces. |
| Menu / Field Manual | Atlas-painted menu rows and descriptions; menu tests cover wrapping, reachability, disabled-row navigation, page actions, and current Manual structure. | Preserve row/action separation and test selection feedback in Unity. No scope to change Manual semantics. |
| Day summary and ending prose | The only remaining body-prose path using Unity `TextMesh` and `LegacyRuntime.ttf` is `GameHud`: summary uses 0.36 world-unit character size; other prose/ending uses 0.19, over dark bands/backscreen. | This is the clearest typeface-consistency candidate. Do not convert it in this pass: first measure the actual rendered height/line pitch in Unity, compare at 1x/phone scale, and prototype the existing atlas without changing timing/copy. The user's preference rejects a new typeface, not an unmeasured mass migration. |

Action acknowledgement inspection found existing feedback rather than a proven blanket gap: answered inbox items repaint to a receipt and disable the verdict pads; stamps lead to a debrief receipt; `ObjectPlate` provides idle/hover/armed/disabled states; page turns/open-close use cues; inspection uses a one-shot glint. Source gates cover parts of pointer, state, and receipt behavior. Remaining work is to test every pointer and keyboard action in Unity--including denied/no-op paths--and judge whether the acknowledgement is visible at actual size. Do not add redundant signals until a reproducible failure is identified.

## Implemented scope

`unity/Assets/Scripts/Game/Desk/HelpPage.cs` now paints the first line as a 3x title from the existing 5x7 atlas; body copy stays at 2x; a right-aligned `PAGE n/3` marker is separately laid out and measured using atlas pitch; 8 px title separation and 22 px body-line advance improve grouping; body ink remains the existing high-contrast paper ink. Existing copy, page order, page controls, navigation, rules, rewards, and the Field Manual are unchanged.

`tools/CoreTests/HelpPageTests.cs` reads the shipped atlas and palette, measures actual pixels and relative luminance, and checks the title/body hierarchy, clear title gutter, page-number placement/non-overlap, all page markers, last body line on each page, and clearance above the shared control rail. `tools/UnityStubs/PageDump.cs` now accepts `help`, `help2`, and `help3`, so all three surfaces can be read back from the same live painter; inspected offline renders are `proof/A16-help-page-1.png`, `proof/A16-help-page-2.png`, and `proof/A16-help-page-3.png`. These renders are not Unity runtime evidence.

## Still required before calling A16 complete

1. Trace every text surface at its actual rendering scale: CRT/inbox, letters and help, menu/Field Manual, plaques/control labels, alert/incident cards, walk dialogue, day-summary and ending prose. Check line length, wrap, alignment, hierarchy, local contrast, and whether text is body copy or a control label.
2. Review every action family (pointer and keyboard) for visible acknowledgement, including denied/no-op presses, page turns, inspection, toggles, and irreversible verdicts. Keep the current receipt/state model unless a reproducible clarity failure is found.
3. Compare source measurements with Unity at real display size; an offline/headless raster does not prove Unity runtime rendering or phone legibility.
4. Use first-time-player observation to validate comprehension; heuristic research and gates do not establish usability by themselves.
5. Present any inspection/pacing incentive as a separate proposal for approval. Do not implement it in this batch.

## Verification so far

- `dotnet run --project tools/CoreTests/CoreTests.csproj` -- **ALL TESTS PASSED**, including the new pixel-level Help hierarchy gate.
- `PageDump` successfully rendered and the three 480x270 outputs were visually inspected. Its existing ImageSharp 3.1.5 package emitted NU1902/NU1903 vulnerability advisory warnings during restore; that opt-in harness is not part of the runtime game or CoreTests dependency graph, and this A16 pass did not change package versions.
- This is headless/source verification only. No Unity Editor build, Unity Play observation, or device test was run in this round.
- `check_menu_copy` remains **UNCHECKED**; no user-side v134 apply/build/test was repeated.
