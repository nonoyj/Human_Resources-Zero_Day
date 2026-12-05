# v131 clipboard — research and implementation decisions

**Scope:** the already-approved v131 clipboard/application + ID presentation and free face-tap confirmation. A19's ending-outcome mapping is out of scope. This does not reopen v130.203.

## Research reviewed

1. **W3C WCAG 2.2, SC 2.5.8 — Target Size (Minimum)**, [Understanding Target Size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html). The guidance sets a 24×24 CSS-pixel minimum or a spacing exception for pointer targets; its rationale calls out accidental activation and motor accessibility. This is a web criterion, not a certification rule for this Unity game. **Design effect:** make the face comparison one generous, contiguous tap target rather than many tiny facial hotspots; visually and spatially separate it from page-close/turn controls; test both mouse and touch hit paths. A larger-than-minimum target is preferable where the composition permits.
2. **NIST Face Recognition Technology Evaluation — Demographic Effects**, [overview](https://pages.nist.gov/frvt/html/frvt_demographics.html) and [NISTIR 8280](https://nvlpubs.nist.gov/nistpubs/ir/2019/NIST.IR.8280.pdf). NIST reports false non-matches depend strongly on image quality (including lighting/exposure), while false-match differentials can occur even with high-quality images; performance is algorithm- and application-dependent. **Design effect:** do not add an algorithmic biometric verdict or imply that this interaction proves identity. The requested answer is an authored game comparison result: free, honest feedback to a player's suspicion, not evidence, validation, or a score event.
3. **Existing project contracts:** `docs/89-decided.md` records the player's exact decision: the face tap is a confirmation, costs nothing, returns whether the suspected difference is actually there, and never counts as proof. `docs/17-paperwork-mechanic.md` specifies a 48×48 nearest-neighbour ID photo in the monitor and says photo/live-person consistency matters, with `synthetic_cloned` as an intentional mismatch. `docs/08-behaviour-model.md` independently establishes the same-person document-photo rule and clone exception. `ApplicantViewData` deliberately omits truth/tells; `TellCatalog`/`EvidenceMap` keep factual evidence separate from player presentation. **Design effect:** keep comparison truth in a Core rule/internal record path, and pass only a result string/state to presentation after the player's tap. Do not add truth/tell fields to the view DTO. Reuse approved portrait assets and deterministic appearance keys; no new generated face art or runtime facial recognition.
4. **Asset/layout reconnaissance:** existing palette-safe 96×96 `art/kit/portraits/portrait_<variant>_96x96.png` crops and corresponding Unity Resources assets are present; `art/kit/README.md` documents the `synthetic_cloned_a` portrait as intentionally different. The `props_clipboard.png` is in the kit but absent from `desk_layout.json`. `ApplicantViewData` already exposes application/ID facts and the sprite key, but there is no clipboard screen or comparison action. **Design effect:** use existing diegetic desk art and existing generated facts/portrait crops; avoid invented personal facts. Add the clipboard affordance to the existing desk interaction vocabulary and make it close/tap-operable.

## Decisions for the implementation

- Group only the clipboard application/ID card, its applicant-face/ID-photo comparison presentation, and the free confirmation verb.
- Show the existing application/ID values with the applicant portrait, using current pixel-art palette/font/layout rules. Do not introduce a biometric matching model, new scoring, costs, validation budget, proof, or decision effects.
- Use a single accessible tap area for the face rather than inferring which tiny anatomical feature the player means. Its response is explicit and truthful for the authored comparison state; repeated taps do not create extra evidence or accumulate costs.
- Keep `ApplicantViewData` player-safe. Keep a hidden comparison fact (if needed) on the game/rules side and expose only the confirmed outcome after a tap.
- Verify responsive reachability, overlap/occlusion, layout/paint, deterministic applicant/art pairing, feedback wording, free/no-proof invariant, existing project compile/tests, and relevant art/manifest gates. `check_menu_copy` remains **UNCHECKED** unless separately run and reported.

## Sources

- W3C WAI, Understanding SC 2.5.8: https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html
- NIST FRTE Demographic Effects: https://pages.nist.gov/frvt/html/frvt_demographics.html
- NISTIR 8280: https://nvlpubs.nist.gov/nistpubs/ir/2019/NIST.IR.8280.pdf
- Internal authority: `docs/89-decided.md`, `docs/17-paperwork-mechanic.md`, `docs/08-behaviour-model.md`, `docs/15-interaction-layer.md`, `art/kit/README.md`
