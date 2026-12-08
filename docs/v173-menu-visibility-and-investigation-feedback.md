# v173 -- MENU visibility and MP-03 observation receipts

**Status:** source candidate; BuildVersion is 173. CoreTests pass (`ALL TESTS PASSED`), including the new MP-03 result/raster cases and the MENU full-painter ink check. Unity-stub CompileCheck reports 0 warnings/errors; Test-ArtPipeline reports `ART PIPELINE OK`; publish/twin and source/document gates pass. Fresh-clone verification passed; the official bundle passed bundle-shape and read-only HANDOVER preflight. Original-project apply and Unity Play evidence remain pending. v172 remains the latest applied build; the user-side `check_menu_copy` review remains **UNCHECKED**.

## User-selected batch and delivery scope

The user asked to pair the missing MENU fix with a selectable addition, and selected **MP-03 investigation acknowledgment**. The user now asks for the ZIP and PowerShell command and workspace cleanup. Delivery scope: build the official bundle from a clean committed tree, upload the bundle and round report to Drive, verify metadata/hash, then remove only local duplicate delivery artifacts. Preserve the active source repo, `.git`, user uploads, unique proof and source edits.

## 1) MENU hidden by status text

The v172 HUD put `PauseMenu` at `(8,4,74,20)`, overlapping the top-left status/read band. `ObjectPlate.DrawHud()` paints object plates before it paints the day/person readings, so the status ink covered MENU. This matches the user's supplied screenshot: the top status text and STAFF are visible, but MENU is not.

v173 keeps the same `HudId.PauseMenu` action, `ObjectPlate` treatment and touch-first route. It moves the plate to `(8,54,56,20)`: below STAFF `(8,28,74,20)` with 6 px vertical clearance, below the read-band end at y=26, and ending at x=64. The applicant sprite's first-frame alpha begins at canvas x~72.6 in the MENU's y band, leaving about 8.6 px between art and target. No shared menu art or generator was changed.

`MenuTests` checks the canonical rect, status-band separation, STAFF gutter, tap action, hit geometry and actual MENU ink after the complete `ObjectPlate.DrawHud()` painter has rendered its later readings. Offline overview: `proof/v173-menu-mp03-menu-placement.png`. It is a geometry/offline preview, not Unity evidence.

## 2) MP-03 inspection acknowledgments

`EvidenceLedger` now records whether an inspected artifact or its tell was already known, without changing `_tells`, surfaces, scores or decision rules. `EvidenceMap.InspectionFeedback` separates the receipt heading from the unchanged tell copy:

- Newly proven tell: `RECORDED` + the existing catalog wording.
- Completed inspection with no usable observation: `CHECKED` / `NO USABLE OBSERVATION RECORDED.`
- Repeat with a known tell: `ALREADY RECORDED` / `NO NEW OBSERVATION.`
- Repeat without a new tell: `ALREADY CHECKED` / `NO NEW OBSERVATION RECORDED.`
- Timed no-blink observation keeps its existing watch-more instruction.

These receipts report the completed inspection only. They do not say the applicant is human, synthetic, or cleared; no evidence category, score, reveal schedule or decision semantics changed. The existing callout panel and 5x7 atlas are reused; its heading slot carries the acknowledgment so the evidence sentence itself is not lengthened.

`InteractionTests` covers evidence-found, art-only/no-usable, no-tell, repeat, prior-recorded, evidence-count/scoring invariants, hidden-identity wording, and paints the callouts with the existing `TextPanel`. CoreTests pass, including that regression.

## Research basis and design consequence

- Nielsen Norman Group's visibility-of-system-status heuristic recommends prompt, appropriate feedback so users know whether an interaction registered. Here that led to explicit `RECORDED` / `CHECKED` states rather than extra animation or a new scoring reward. [NN/G, Visibility of System Status](https://www.nngroup.com/articles/visibility-system-status/).
- The 4E investigation-games model separates Exploration, Elicitation, Experimentation and Evaluation. The receipt is constrained to confirming the observation step, leaving interpretation and identity evaluation to the player; it does not reveal ground truth. [Marques et al., A Conceptual Model for the Analysis of Investigation Elements in Games (2024)](https://arxiv.org/html/2403.10272v1).
- Project interface orders require one shared menu-style painter, touch-first reachability, clear labels and measured screen geometry (`orders/01-art-rules.md`, `orders/10-interface-standard.md`). That is why this uses the existing MENU object/painter and changes only its rect.

## Verification and next

- `dotnet run --project tools/CoreTests -c Release`: `ALL TESTS PASSED`.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: 0 warnings, 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`.
- `python tools/art/publish_to_unity.py --verify`: 147 sprites, SHA-256 verified; `python tools/comp/twin_desk.py --verify`: 8 layers and 9 hotspots resolve.
- Build-version, asked-list/evidence, phase, order, workspace, one-source, project/asmdef, ASCII, PowerShell parser, HANDOVER structure, agent-side menu-copy, and `git diff --check` gates pass. The user-side `check_menu_copy` review remains **UNCHECKED**.
- Offline HUD preview reports 29.6% screen coverage and an empty middle band. This is not Unity runtime proof.
- `verify_fresh_clone.py` passed for the committed source; `check_bundle_shape.py` confirmed all 1,992 manifest files and history match, and `orders/HANDOVER.ps1 -Check` confirmed the final archive's version, byte count, and SHA-256 in read-only mode; the exact delivery values are in the handoff. No original-project apply or Unity Play evidence yet. The final Drive upload identity and hash are supplied in the separate delivery receipt.

The separate delivery handoff gives the verified Drive links and exact size/hash. Only the local ZIP duplicate is eligible for deletion after Drive verification; keep this tracked report, proof, source repo, `.git`, uploads and unrelated proof. Next, apply through read-only HANDOVER first. In Unity Play, capture MENU and its opened pause screen, then exercise one newly recorded tell, one no-usable-observation case, and a repeat. Do not claim the user-side menu-copy review passed unless their HANDOVER says so.
