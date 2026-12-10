# v181 follow-up: applicant interview + desk HUD redesign proposal

**Status:** research/design proposal only. No gameplay/UI source, sprites, layout, hit targets, or BuildVersion were changed. The proposal is not yet approved for implementation. v181 remains the applied original-project baseline; Unity runtime visual review of the current interview is still pending. User-side `check_menu_copy` remains **UNCHECKED**.

## Request and evidence reviewed

The request is to replace the screen-filling interview sheet with a compact dropdown/slide-in question group, show the applicant's answer in a speech bubble near their head, and reduce desk HUD crowding through better placement/grouping, with contextual clickable world objects considered as an option.

Reviewed the two supplied original-project captures (`image-95.png` and `image-96.png`, user-provided attachments): the interview sheet occupies nearly all of the game view, with a large title/prompt, substantial blank paper, and the desk/applicant almost entirely obscured. The desk capture shows several unrelated control groups stacked at the left over/alongside the applicant portrait, while status sits at the top and document/monitor controls occupy the lower rail. The applicant's face and desk scene compete with controls for the same visual space.

These images establish the shown layout only. They do not establish runtime resizing, touch-target accuracy, text scale on a physical phone, animation, interaction sequence, or how the UI behaves at other aspect ratios.

## Recommended direction

Adopt a **compact, applicant-anchored interview interaction with progressive disclosure**, while keeping the fixed letter classifications and ordinary desk controls out of the interview flow.

1. **Closed state:** replace the full-page take-over with one clearly named `INTERVIEW` affordance in the applicant/application context. Prefer a desk-side physical object or a small contextual object plate near the clipboard/application, not a hotspot over the applicant's face. Keep it a distinct action from body-inspection hotspots and letter evidence choices.
2. **Question state:** use a narrow dropdown/sidecar that slides in from a screen edge into a reserved low-conflict zone. It should read as a short prompt card, not a new full-screen page. Preserve the exact approved question and visible-field boundaries. Keep the applicant, face, relevant clipboard information, and essential status visible. Use one compact action row: `CLOSE` first, `ASK` second, consistent with `orders/10-interface-standard.md`.
3. **Answer state:** after `ASK`, show the response as a non-interactive speech bubble adjacent to the applicant's head/shoulder, with a tail pointing to the applicant and the explicit label `APPLICANT STATEMENT`. Preserve the approved wording. Keep the bubble on-screen and readable; if there is no safe space next to the head, flip it to the other side or use a short leader-tail card near the subject rather than covering the face, clipboard, monitor text, or another active target. Keep a clear `CLOSE`/dismiss action outside the bubble text.
4. **Modal ownership:** while the prompt or statement is active, prevent clicks from passing through to stamps, classifications, applicant inspection, or other desk actions. The existing interaction remains informational and free: no time/resource/evidence/score/trust/security/hiring mutation. Do not add dialogue variants or scoring in this UI pass.

### Compactness and layout criteria (proposal, not measured implementation values)

- Target an interview prompt card occupying **no more than about one-third of the 480x270 logical canvas**, with its height driven by the actual wrapped prompt and button row. This is a design ceiling to test, not a shipped measurement; if copy cannot fit legibly within that bound, simplify the card composition before shrinking the text.
- Use the smallest established heading style that remains legible. Avoid oversized all-caps title treatment and avoid unused blank panel area. Preserve a readable question, clear attribution/state, and control labels.
- Determine the actual slide-in edge and rectangle from the current composed desk and safe-area/layout rules. Do not assume a location based on the screenshot crop alone. Measure overlap against applicant silhouette, clipboard, monitor/CRT, physical desk objects, and existing hit targets before choosing final coordinates.
- The answer bubble must be spatially associated with the applicant but must not imply that the statement is evidence or an automatically verified fact. Use contrast and a solid/local backing that remains readable against the scene.
- Respect the project's existing 20 px minimum hit-target rule and control-label/contrast gates. Platform-sized dp/pt values do not map directly to this fixed raster; final physical target size needs device-scale evidence.

## HUD grouping proposal

Do not simply replace every screen button with a world object. Use a **hybrid, context-sensitive desk**:

| Group | Proposed treatment | Guardrail |
|---|---|---|
| Shift status (day/time/hires; security/trust) | Keep in a stable, compact status rail. | Critical state remains glanceable and readable; do not bury it in a clickable prop. |
| Desk documents and panels (Letter, Inbox, Alerts, Help) | Keep the established bottom desk rail as one consistent document/tool group; preserve its current routes and control ownership. | Avoid duplicate floating labels for the same actions. |
| Applicant interaction (Interview / inspect) | Place together in the applicant/application context, preferably on a visible desk-side object plate or contextual object. | Interview remains distinct from body inspection and fixed letter-evidence classifications; never cover the face. |
| Verdict actions | Keep as one clearly bounded decision group near the document/evidence work area, separate from navigation and applicant interaction. | No change to verdict semantics, scores, targets, or sequence; do not make an unapproved mechanic change merely to simplify the screen. |
| Investigation reasons / letter flags | Keep attached to their evidence task and reveal only in the appropriate task context if existing ownership allows. | Preserve the six reason meanings and five fixed letter flags; do not blend them into dialogue or label them as interview questions. |
| Low-frequency navigation (Staff/Menu) | Keep together in a stable secondary/navigation cluster, visually quieter than the current task. | Keep labels and access discoverable; no hidden gesture-only entry. |
| Touch movement / interaction controls | Retain their established touch-first affordances. | These are explicit exceptions to replacing buttons with physical openables. |

Prefer **progressive disclosure** over showing all controls at once: display only controls valid in the current owner/context, preserve stable positions for common actions, and give object controls a visible label, hover/press state where available, and equivalent touch indication (not hover-only discoverability). Reuse the visual grammar of existing physical props, but do not invent new interactive objects until their art, placement, action, and hit geometry can be audited together.

## Research findings and design consequences

- Peacocke et al. compared HUD, diegetic, and spatial displays across four FPS tasks. They found no presentation type universally best; outcomes depended on information/task, with HUD performing better for health in their experiments and diegetic/spatial displays better for ammunition. **Consequence:** keep glance-critical status in a stable HUD rail; try world/context placement for actions whose meaning is tied to a desk object. This is an analogy only--the study is FPS research, not an interview/desk simulation. [Paper preview / DOI](https://doi.org/10.1016/j.entcom.2018.01.003) and [author-hosted study summary](http://www.yorku.ca/mack/ec2018.html).
- Iacovides et al. studied removing non-diegetic HUD elements in an FPS and reported possible expertise-dependent effects on involvement; the work does not establish that removing all HUD improves usability or immersion for all players. **Consequence:** use a selective hybrid and progressive disclosure rather than a blanket HUD removal. [CHI PLAY 2015 paper](https://doi.org/10.1145/2793107.2793120) and [full text](https://eprints.whiterose.ac.uk/id/eprint/130581/1/Diegesis_and_immersion_final.pdf).
- Apple HIG advises enough visual separation and a clear press state, and says too many prominent buttons increase cognitive load; Android guidance recommends 48x48 dp touch areas. **Consequence:** reduce simultaneous emphasis, separate control groups, retain a visible activation state, and audit the final physical target size. Do not translate 48 dp mechanically into the custom 480x270 canvas. [Apple Buttons](https://developer.apple.com/design/human-interface-guidelines/buttons) ; [Android touch-target guidance](https://support.google.com/accessibility/android/answer/7101858?hl=en).
- Existing project rules are stricter and more specific to this game than generic platform advice: one control row on pages, exit left-most, labels fit, contrast floor, one page owns input, and no hit target below 20 logical pixels. **Consequence:** preserve those gates and modal ownership rather than introducing an alternate panel path that bypasses the shared composition/input system. See `orders/10-interface-standard.md`.

## Approval and implementation gates

Before source implementation, review/approve the proposed interaction and HUD grouping. If approved, implement this as a **bounded A16/A48 UI batch** and keep the A48 dialogue content, five fixed letter classifications, after-hours speech, A39, and all scoring/mechanics outside scope.

Required design/code acceptance after approval:

1. The prompt is a compact dropdown/slide-in, not a near-full-screen sheet; show the applicant and surrounding task context.
2. The reply is near the applicant's head with a visible tail/association and reads `APPLICANT STATEMENT`; neither face nor clipboard/important monitor text is obscured. Test both left/right fallback placements and clipping at supported aspect profiles.
3. The action route remains `INTERVIEW` -> prompt -> `ASK` -> one applicant statement; `CLOSE` and Escape return cleanly. No new dialogue, repeated answer, evidence, or outcome effect is introduced.
4. Taps while the interview is active are owned by it; no stamp, reason, navigation, or body inspection fires through it. Clock/resources remain unchanged while the panel is open.
5. Audit a desk map of all visible controls by group and context. Confirm no duplicate controls, no controls over the face, stable primary actions, visible pressed state, existing minimum target size, and no unintended hitbox changes.
6. Run source tests, render every relevant state, run the project's gates, then inspect in Unity Play in the original project. Offline render/source tests are not Unity runtime evidence. Physical-device scale and first-time-player comprehension remain separate evidence.

## Status and scope

- Current v181 interview: original-project apply/build/CoreTests are user-HANDOVER confirmed; Unity Play review remains pending per `docs/v181-handover-review.md`.
- Current screenshots: reviewed for visible composition only; no runtime interaction result inferred.
- Current response: research/proposal only. **No implementation, ZIP, version increment, apply command, or Unity evidence is included.**
- Keep `check_menu_copy` **UNCHECKED** unless the user's own HANDOVER explicitly reports a pass.

## Sources

1. Peacocke, M. et al. (2018), "An Empirical Comparison of First-person Shooter Information Displays: HUDs, Diegetic Displays, and Spatial Representations," *Entertainment Computing* 26, 41-58. https://doi.org/10.1016/j.entcom.2018.01.003
2. Iacovides, I. et al. (2015), "Removing the HUD: The Impact of Non-Diegetic Game Elements and Expertise on Player Involvement," CHI PLAY 2015, pp. 13-22. https://doi.org/10.1145/2793107.2793120
3. Apple Human Interface Guidelines, "Buttons." https://developer.apple.com/design/human-interface-guidelines/buttons
4. Android Developers, "Touch target size." https://support.google.com/accessibility/android/answer/7101858?hl=en
5. Project UI standard, `orders/10-interface-standard.md`.
