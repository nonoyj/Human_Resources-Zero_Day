# A16 page-navigation objects and motion -- v142 research / implementation record

## Decision and scope

This is the approved page-navigation follow-up for Letter, Inbox, and Field Manual (Help): page-owned `CLOSE` / `PREV` / `NEXT` controls keep their exact labels, `HudId` owners, action paths, positions, dimensions, and control-row order. The page-specific art remains recognizable as loose letter leaves, a bound handbook's page edge, and recessed CRT bezel hardware. Pointer-down adds a short timed seating/compression response; it does not replace text labels with icons or gestures.

This is **not** a global re-skin of every action control. The desk's four openables already have object forms: Letter/file jacket, Inbox/wire mail tray, Alerts/status annunciator, and Field Manual/book. This round modifies only the page-navigation family and its timed press feedback. Verdict/stamp actions, incident answers, menu controls, movement/interaction inputs and other action families stay on their separate existing treatments and are not newly redesigned here.

## Appearance research: page, book, and screen hardware

1. **Paper leaves / Letter.** Kim, Kim & Lee's W3C Electronic Books workshop submission describes the physical book's fore-edge as a bound stack of paper that communicates thickness and relative reading position; its prototype work treats turning as manipulation of a page edge, not simply an arrow glyph. This supports staggered sheet edges, a folded page corner, and a directional edge/leaf as the Letter's material cue. It does **not** imply that a realistic animated page curl is necessary for a small, labeled hit target. [W3C workshop submission (2012), "Enrichment of eBook User Interfaces: A Skeuomorphic Approach"](https://www.w3.org/2012/08/electronic-books/submissions/webooks2013_submission_20.pdf).
2. **Bound manual / Field Manual.** The project's existing book-construction research uses binding/spine, hinge, cover boards, and exposed text block as book-identifying anatomy (Berkeley Library Bindery; Princeton Public Library). The page controls reuse that semantic distinction: book edge/leaf rather than folder paper or a generic shared plate. [Berkeley Library Bindery terms](https://bindery.berkeley.edu/campus-libraries/definitions-common-terms); [Princeton Public Library book anatomy](https://princetonlibrary.org/book-anatomy/).
3. **CRT / Inbox.** An eReader-interface audit identified several page-turn methods (arrows, swipe, page curl, tap, slider, mini-view) and reported that tested apps used multiple methods and supplied visual cues. The current design intentionally keeps explicit, named, page-local turn controls: this is a fixed 480x270 CRT surface and the user's Android/touch requirement rules out making a hidden swipe gesture the only route. [Huang & Wang (2018), "eReader Interface Design for Page-turning"](https://www.researchgate.net/publication/328893353_eReader_Interface_Design_for_Page-turning).
4. **Hardware form limits.** The Inbox controls are based on the established CRT-bezel/recessed-rocker treatment in `ObjectPlate`, with screen-side metal and directional marks. I found no controlled study that establishes a specific "CRT rocker" raster as more usable; that exact shape is a design interpretation, not an empirical result. Preserve the clear `PREV`/`NEXT` label and the existing visible hit area so the metaphor never carries the whole burden of discoverability.
5. **Diegetic UI is not automatically clearer.** The broader game-UI study in the existing A16 research emphasizes matching the object to its action but keeping text readable and testing with novices. Evidence from VR/3D is not directly transferable to this fixed-view pixel-art desk. Accordingly, the art communicates material/owner, while explicit words remain primary. [A16 diegetic-openables research](A16-diegetic-openables-research.md).

## Motion research and concrete choice

- Apple HIG says custom motion should be purposeful, gesture-consistent, brief, precise, and cancellable; motion should not be the only feedback channel. [Apple HIG: Motion](https://developer.apple.com/design/human-interface-guidelines/motion).
- Material Design 3 separates transitions from small utility feedback, calls for coherent direction and restrained style, and says reduced-motion settings should replace strong spatial effects with subtle fades. [Material 3: applying transitions](https://m3.material.io/styles/motion/transitions/applying-transitions); [Material 3: easing and duration](https://m3.material.io/styles/motion/easing-and-duration).
- **Implementation decision:** while the pointer is held on one of these page-owned controls, the existing object seats downward/compresses within its fixed hit rectangle over 120 ms, in four repaint phases. It does not run while idle; release/page action remains immediate. The visual is confined to the pressed control, with no simultaneous independent page-object movement, decorative loop, full-screen slide, or spring overshoot. The label and state ink stay visible, so motion is supplemental. The 120 ms is a project-specific short-feedback choice (not a measured optimum).
- **Not implemented:** full page-turn/curl animation, separate page-slide-in/out, system Reduce Motion setting integration, audio/haptics, Unity/device animation verification. The source motion plan's larger page transition remains separate work.

## Targets and checks

- Existing shared geometry remains the source of truth in `HudRules.AddPageNavigation`; this round does not edit its rectangles. Letter, Inbox and Manual retain page-owned close/turn controls at the pre-existing 480x270 positions and 74x26 turn targets. TapMin and bounds remain unchanged.
- `ObjectPlate.DrawPageControl` uses pointer-held elapsed time from `GameHudObjects`; the signature changes only in four timed phases during the 120 ms press, not every frame. Tests render intermediate rasters and assert pixels stay inside the unchanged target rect.
- Offline proof frames: `proof/v142-page-controls/letter-full-press-0.png`, `letter-full-press-1.png`, `letter-full-press-2.png` (full Letter-page renders at 0%, 50%, and 100% press travel), plus the idle page renders in the same folder. These are headless raster output, not Unity or Android captures.
- Source-space pixels do not establish device dp. Original-project Unity, Android scale/touch-overlap, and first-time-player comprehension remain open; `check_menu_copy` remains **UNCHECKED** unless the user supplies a passing handover.

## Sources

- Kim, J., Kim, S., & Lee, S. (2012). "Enrichment of eBook User Interfaces: A Skeuomorphic Approach." W3C Workshop on Electronic Books and the Open Web Platform. https://www.w3.org/2012/08/electronic-books/submissions/webooks2013_submission_20.pdf
- Huang & Wang (2018). "eReader Interface Design for Page-turning." https://www.researchgate.net/publication/328893353_eReader_Interface_Design_for_Page-turning
- UC Berkeley Library Bindery. "Definitions of Common Terms." https://bindery.berkeley.edu/campus-libraries/definitions-common-terms
- Princeton Public Library. "Book anatomy." https://princetonlibrary.org/book-anatomy/
- Apple Developer. "Motion." https://developer.apple.com/design/human-interface-guidelines/motion
- Material Design 3. "Applying transitions." https://m3.material.io/styles/motion/transitions/applying-transitions
- Material Design 3. "Easing and duration." https://m3.material.io/styles/motion/easing-and-duration
