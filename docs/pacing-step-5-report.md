# Pacing Step 5 - paired letter / face clues (v155)

**Status:** source implementation and offline CoreTests pass; original-project apply/build and Unity Play remain pending.

## User-approved scope

A synthetic applicant's cover letter may contain one short identification claim contradicted by one existing inspectable face artifact. Honest-human applicants are checked against their recorded facts; both honest humans and human-bait applicants receive no synthetic face-claim line. The existing applicant hotspot/reveal route is reused. This batch does not change scoring, verdicts, timers, day sizes, or the wider pacing plan.

## Implementation

`Paperwork.ContradictionFor` selects one authored profile by the shipped synthetic sprite variant; `Paperwork.For` appends one short `IDENTIFICATION NOTE` line only when that profile exists. The profile binds the exact claim, the already-shipped body hotspot, and the tell ID. `RunGenerator` guarantees the paired visual tell is present in the synthetic's generated `tellsPresent`, using one slot in the existing tell budget. `RunValidator` reports P5 if a generated synthetic is missing its paired tell. The inspection and reveal continue through `EvidenceLedger` and `EvidenceMap`; no parallel inspection API or view was added. The seven profiles cover all three synthetic archetypes' seven shipped sprite variants, and no profile is assigned to humans.

The claims are concrete and falsifiable against their artifact: hairline shape (`seam`), jaw/neck shading (`skin_band` or the existing `shadow` artifact), one cheek mark (`mirror`), or ear-edge shape (`ear`). The `mirror` wording now agrees with the published artifact legend's two cheek marks. `synthetic_collusion_b` uses its already-shipped no-contact-shadow-under-the-jaw artifact; the retired art generator was not altered. The stale artifact legend and Field Manual prompt now correctly describe that existing jaw/neck clue. Existing hotspot mappings for ear, glasses-merge, skin-band, and shadow name their corresponding applicant-stage tell while preserving their hotspot and reveal style.

## Gate and executed result

Added `tools/CoreTests/PacingStep5Tests.cs` to the CoreTests project and runner. It generates applicants across fixed seeds and checks:

- every synthetic receives exactly one note and exactly one paired claim;
- each claim resolves as evidence through the named live body hotspot, and not through another applicant hotspot as the same tell;
- each generated synthetic has its paired tell in the generated tell set;
- all seven shipped synthetic sprite profiles occur in generated applicants;
- 5,740 generated honest humans retain role/employment/education consistency and receive no false identification note; 760 human-bait applicants also receive no synthetic face claim;
- same-seed generation keeps the claim text stable.

Executed: `dotnet run --project tools/CoreTests -c Release` - `ALL TESTS PASSED`. Step 5 output: 2,000 generated synthetics checked, all seven profiles exercised; 5,740 honest-human letters checked against record facts, 760 human-bait applicants checked for no synthetic face-claim line; deterministic letter text passed. Earlier in this batch the first suite run exposed two compatibility failures (existing callout length budget and a no-blink manual-concept check); both were corrected, and the final full suite passes. This is generated-data / headless evidence, not Unity Editor evidence or player comprehension research.

## Research and design rationale

The design follows the principle that investigation uncertainty should come from interpreting evidence, not from uncertainty about how to inspect it. The *Inkblood* design interview describes the sequence "observe, capture, organize, interpret, commit," warns against single points of failure and pixel-hunting, and notes that a visual clue can become unreadable after final art and must be playtested again ([80.lv interview](https://80.lv/articles/redefining-detective-games-inkblood-moody-deduction-led-occult-puzzle)). This informed using the existing inspectable hotspot and reveal instead of a hidden click target or string-only puzzle, and testing the mapping through the production evidence path. Games user-research guidance recommends observing actual play to see whether intended interactions and understanding match behavior, rather than treating a source-level test as a usability result ([PlaytestCloud, 2026](https://start.playtestcloud.com/blog/the-4-ingredients-of-effective-games-user-research)). Consequently, this report does not claim the clue is player-clear; original-project Editor review is still needed.

## Still open

- Apply the official v155 bundle to the original repository and return the complete HANDOVER output.
- In Unity Editor Play, open a generated synthetic's letter, then inspect its named body region; confirm the callout/ring presents the matching tell. Check at least one honest human's letter for absence of an identification note. Send the screenshot and Console/build result.
- No Android/device, first-time-player, or player-fairness claim is made. `check_menu_copy` is not re-certified by this batch; follow the new HANDOVER output.
- The rest of Pacing Steps 1-4 and 6-8, including timing/scoring/day-length changes, stays separate and out of scope.
