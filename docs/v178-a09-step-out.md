# v178 A09 -- between-interview STEP OUT source candidate

## Scope and approved rules
The selected A09 contract is one shared 480-minute budget per day. STEP OUT costs 15 minutes and returns one evidence clue. At 0-14 remaining minutes, STEP OUT is disabled but NEXT APPLICANT remains available. Remaining minutes, fork state, applicant index, claimed clue IDs and the latest clue receipt survive save/resume. Audio and scoring are unchanged.

The user chose applicant evidence as the source for the clue. `SideWorkRules.EvidenceFromApplicant` reads only the applicant's displayed record fields and calls `RecomputeFactualTells()`; it does not inspect archetype, ground-truth, or the hidden `tellsPresent` list. If no factual contradiction exists, it returns a neutral cross-check lead based on the displayed employer/start/founding values. Claim IDs are keyed by applicant ID plus clue type.

## Implementation
- `DeskSession` owns the day budget and fork/claim state and serializes them into `SaveData`.
- `DeskBootstrap` opens a fork after a non-final stamp, blocks debrief auto-advance while the choice is open, restores an interrupted fork, and routes STEP OUT through a one-shot action.
- `HudRules` renders NEXT APPLICANT alongside STEP OUT; at insufficient time the STEP OUT plate remains visible but disabled.
- `SideWorkTests` covers 480/15 arithmetic, eligibility/zero-time boundary, public-field-only clue derivation, save/resume, and the debrief control state.

## Research and design rationale
CISA's #StopRansomware Guide recommends offline encrypted backups, tested restoration and an exercised incident-response plan. NIST SP 800-84 describes tabletop exercises as scenario-driven prompts that support role-specific discussion and decision-making. These sources support keeping cyber incident response distinct from an applicant-record side trip; they do not justify inventing a relationship between a candidate's profile and an attack. Therefore, this implementation follows the user's explicit applicant-evidence choice and restricts the clue to displayed profile values. The future A10 puzzle work should use bounded scenario evidence, a clearly defined decision, and preserve established incident pricing; it remains unimplemented here. Sources: CISA, "#StopRansomware Guide," https://www.cisa.gov/stopransomware/ransomware-guide; NIST, SP 800-84, https://csrc.nist.gov/pubs/sp/800/84/final (accessed 2026-11-25).

## Validation boundary and current disposition
The v178 work was first recorded as a source candidate. Its tests and Unity-stub compile checks are agent-side source evidence only; they do not prove original-project apply, Unity Editor/runtime/device behavior, or player comprehension. As of the v179 A09+A10 bundle, A09 remains part of the source implementation described here. `docs/v179-a10-evidence-puzzle.md` records the combined v179 implementation, current gate evidence, package identity, and runtime acceptance checklist. User-side `check_menu_copy` remains **UNCHECKED**.

## A10 follow-up
A10 was implemented in v179 as the untimed, source-backed evidence brief and reasoned alarm card described in the v179 report. The player-facing evidence and unanswered-runtime limits are documented there; this older A09 note is retained for design provenance.
