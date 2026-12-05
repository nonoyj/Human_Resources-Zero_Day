# v134 A20 -- Field Manual design research

**Decision under study:** teach the nine already-shipped desk artifacts in a discoverable menu page, without turning descriptive prompts into findings or verdicts.

## Research and implementation consequences

1. **Separate observation from evaluation.** The National Academies paper on observational methods describes recording evidence before applying evaluative criteria; it also warns that greater inference in an observation increases the judgment being made. Applied narrowly here, each manual row names an observable action to attempt: check an edge, compare sides, trace a shape/source, or watch for the specified six seconds--rather than asserting that an applicant is false, suspicious, or a match. The manual's "ONE DETAIL NEVER DECIDES" line makes that boundary visible. This does not imply that the paper validates the game's artifacts or their fictional diagnostic value; it informs the copy boundary only. Source: Drew H. Gitomer, *Observational Methods for Assessment of Informal Science Learning and Education*, National Academies-hosted PDF: https://sites.nationalacademies.org/cs/groups/dbassesite/documents/webpage/dbasse_072559.pdf

2. **Keep help retrievable, concise, and task-relevant.** Nielsen Norman Group's game-heuristics article says instructions should be visible or easily retrievable (recognition rather than recall), and recommends curating dialogue/info to avoid irrelevant material (aesthetic/minimalist design). The implementation uses five short pages of two inspection prompts each, puts navigation on actual menu controls, and preserves the existing menu painter and atlas rather than introducing a second interface style. Source: Alita Kendrick, "10 Usability Heuristics Applied to Video Games," NN/g, 19 May 2019: https://www.nngroup.com/articles/usability-heuristics-applied-video-games/

3. **Do not teach unapproved consequences.** The nine IDs and desk hotspots are the game's existing list in `unity/Assets/Content/desk_layout.json`; the prompts are a player-facing index of that list, not a new evaluator. The no-blink duration is sourced directly from `EvidenceMap.NoBlinkObserveSeconds` and tested for parity. No matcher, automated recognition, score, cost, evidence/proof, or decision effect was added. A player-led inspection mechanic remains future design scope and is not implied by this manual.

## What this research does not prove

The sources support the information-design boundary above; they do not establish that the prompts are factually or artistically correct as forensic science. Source gates verify content coverage, layout action behavior, bounds, paintability, and the no-blink duration. They do not establish Unity Editor import, readability in the running game, or player approval. Those require the original-project post-apply review.
