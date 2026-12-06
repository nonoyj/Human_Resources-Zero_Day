# Page navigation controls -- research and implementation record

## Scope

This batch covers only the existing `Close / Prev / Next` controls owned by the Letter, Inbox and Field Manual (Help) views. It does not alter page content, action routing, verdict/stamp controls, the night incident, menus, visible labels, or hit rectangles.

## Research reviewed

1. **Nielsen Norman Group -- "Touch Targets on Touchscreens"** (April 2023): recommends touch targets at least 1 cm x 1 cm and notes that size alone is insufficient if adjacent targets are too close; larger targets and adequate spacing reduce mistaps. [Article](https://www.nngroup.com/articles/touch-target-size/)
2. **Android Developers -- "Make apps more accessible"** (current guidance): recommends a 48 dp x 48 dp focusable area for each interactive element, with larger targets preferred. [Guidance](https://developer.android.com/guide/topics/ui/accessibility/apps)
3. **W3C WAI -- WCAG 2.2, SC 2.5.8 "Target Size (Minimum)"**: requires a 24 x 24 CSS-pixel pointer target unless an enumerated exception applies; its explanation explicitly notes that larger targets help many people and that spacing reduces accidental activation. [Understanding SC 2.5.8](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html)
4. **Peacocke, Teather, Carette, MacKenzie & McArthur (2018), "An empirical comparison of first-person shooter information displays"**: four experiments found no one display class universally best; results varied by information/task. The useful implication here is not "make everything diegetic" or "make everything HUD"; preserve the familiar page-attached control system when it already supports the task, rather than adding novelty without task-specific evidence. [Paper (PDF)](https://www.yorku.ca/mack/ec2018.pdf)
5. **Nielsen Norman Group -- "10 Usability Heuristics Applied to Complex Applications"**: visibility, recognition over recall, consistent terminology and consistent behavior reduce learning and memory burden. [Article](https://www.nngroup.com/articles/usability-heuristics-complex-applications/)

## Concrete design decisions

- Keep the page-owned `CLOSE`, `PREV`, and `NEXT` wording (Letter retains `CLOSE FILE`) and each existing owner/ID. Explicit labels remain; navigation is not hidden behind gestures or icon-only affordances.
- Keep the established common control row and 4 px separations. Sharing one geometry helper across the three page owners makes the same action occupy the same place and keeps target bounds from drifting independently.
- Preserve the current canvas rectangles exactly: turn targets remain 74 x 26 at y=232, with `NEXT` right-aligned to x=464; `PREV` is 4 px to its left; Close remains label-sized and 4 px to the left of Prev. The longer Letter label retains its 70 px band; `CLOSE` retains its 40 px band.
- The research standards use physical dp/CSS-pixel dimensions, while these controls are authored in a 480 x 270 game canvas. A headless canvas rectangle cannot establish physical device target size. This batch therefore does not claim 48 dp compliance or enlarge bounds against the user's explicit constraint; Unity/device scaling and touch testing remain necessary.
- Keep the existing live/dead state feedback and semantic directional/latch cues already painted by `ObjectPlate`; this batch does not redesign their appearance or change action timing.

## Source and verification boundary

`HudRules.AddPageNavigation` now owns the shared placement calculation for Letter, Inbox and Field Manual. A new CoreTests gate checks all three sets for ownership, exact labels, target dimensions, positions and spacing. This gate is source/headless evidence only; it is not Unity rendering, device-scale, touch-overlap or player-comprehension evidence.
