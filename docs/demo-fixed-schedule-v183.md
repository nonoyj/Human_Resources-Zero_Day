# Android demo schedule and intro contract (v183 source candidate)

## Decisions applied

- Target remains an Android APK/device demo.
- Determinism is opt-in for Demo Mode only. Normal builds continue to use the configured seed and existing generator behavior.
- Demo seed: `RunStartPolicy.DemoSeed = 182001`.
- In Unity, `DeskBootstrap.deterministicDemoMode` defaults true only when compiled with `HR0D_DEMO_MODE`; without that symbol it defaults false. The Android demo Player must add `HR0D_DEMO_MODE` under Player Settings > Scripting Define Symbols. Remove it for production builds. The symbol has not been enabled in ProjectSettings in this source candidate.
- Scheduling remains fixed-seed shuffle, not a new type-cycle. The current generator still creates each day from its existing quota rules, independently varies AI and HumanBait quotas by +/-1 from `(seed, day)`, fills ordinary humans, and shuffles the roster with the existing RNG.
- Ending routes are unchanged. Only the three existing, defined and reachable outcomes are in demo scope: `ending_hold_the_line` (survival), `ending_capture` (third AI hire in a day), and `ending_erosion` (trust defeat). `ending_ghost_grade` and `ending_burnout` remain authored documents with no invented trigger or mapping.
- The existing skippable five-beat intro is shown before the first applicant of every new run. Restart resets only the run-scoped `introSeen` flag; consent, audio and tutorial profile choices remain. Save resume continues the saved run and does not replay the intro.
- No new intro animation or ending animation is added in this candidate.

## Exact applicant order

Order is left-to-right from applicant 1 to applicant 15. `A` = synthetic AI archetype; `B` = HumanBait (a human, separate from the AI quota); `H` = ordinary human. The `DEMO_seed_182001_matches_documented_order` CoreTests regression checks all five strings against the shipping generator.

| Day | AI | Human-bait | Ordinary human | Deterministic type order |
|---:|---:|---:|---:|---|
| 1 | 5 | 6 | 4 | `HHAAAAHBBHBBBAB` |
| 2 | 6 | 2 | 7 | `HAHAAHBHHHHAAAB` |
| 3 | 5 | 5 | 5 | `HBABBHHAAAHHBBA` |
| 4 | 7 | 6 | 2 | `BABHAAABHBABAAB` |
| 5 | 7 | 3 | 5 | `AAHAHBBAAHABAHH` |

Every day remains 15 applicants. No production randomization, quota rules, answer economics, scoring, or ending trigger was changed.

## Evidence boundary

Candidate branch: `demo-v183-candidate`; base commit `12b3cc91205b70ccd7f8ef86a96fc92c9c942b4c` (verified v182). The dirty BuildVersion-181 checkout remains separate and unchanged. Source/headless gates do not prove Unity Player or Android behavior. The Unity scene list is empty and no Android APK, signing, install, launch, or device run is established. See `docs/v183-demo-fast-track-validation-2026-11-25.md`.
