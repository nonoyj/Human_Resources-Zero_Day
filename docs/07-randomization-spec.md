# Randomised Runs -- Specification & Fairness Invariants

**Goal:** no two playthroughs are the same -- applicants, identities, tells, distractors, emails and
attack events are all drawn per run -- **while guaranteeing every AI is catchable from on-screen
evidence.** Randomness must never manufacture an unfair loss.

**Reference implementation (port this, don't reinvent):** `prototype/generator_sim.py`
**Historical reference proof:** the original prototype covered 23 applicants per run. The current Unity roster contract below was revised by the user-approved A09 schedule (2026-11-25); do not use the historical 23-applicant counts or exact-synthetic invariant as current acceptance.

**Current A09 source candidate (BuildVersion 180; local CoreTests and Editor/Player Unity-stub builds pass, original Unity/runtime verification remains open):** 15 applicants per day; base AI/HumanBait targets D1-D5 = 5/5, 7/3, 6/4, 6/5, 8/3, each independently varied by seeded +/-1; ordinary humans fill the remainder. AI means only `SyntheticPolished`, `SyntheticCloned`, and `SyntheticCollusion`; `HumanBait` is separate. The current report and acceptance checklist are `docs/v180-a09-applicant-a10-rotation.md`.

```
python prototype/generator_sim.py --runs 1000
```

---

## 1. Seeding model

- One `runSeed` (`int`, from `Guid` hash or `Environment.TickCount`) is stored in the save file.
- One `Random` stream is created from the seed and **shared across the whole run**, so day 3 depends
  on days 1-2 having been generated (this is what makes identities unique per run).
- Every bug report includes the seed. A tester with the seed reproduces the exact run.
- **Debug override:** `SeedOverride` in the editor (see `docs/guides`), plus "Replay this run" in
  the ending screen for QA.

## 2. The eight invariants (enforced in code + tested in EditMode)

| ID | Invariant | How it is enforced |
|---|---|---|
| **I1** | Every synthetic has >= 1 tell | `SynthArchetype` requires `minTells >= 1`; validator rejects |
| **I1b** | That tell's reveal surface is **unlocked on that day** | `SurfaceUnlock[day]` table; generator filters candidate tells |
| **I2** | No duplicate name or ID within a run | `NameRegistry` (HashSet) per run, shared across days |
| **I3** | Every arithmetic contradiction is really contradictory | `Applicant.RecomputeContradictions()` is the source of truth; validator compares claimed vs actual |
| **I4 (current A09)** | 15 applicants/day; seeded AI and HumanBait counts independently vary by +/-1 around the approved day targets; ordinary humans fill the remainder | `ApplicantCompositionSchedule` uses independent stable seed/day salts; `RunValidator` checks bounds and seeded counts; `HumanBait` never enters the AI archetype count |
| **I5** | Humans never carry a hard tell | `human_bait` is the only human archetype allowed compromised documents, and its tells are *soft* (coercion) |
| **I6** | Every distractor has a resolving field/tool | `Distractors` dict maps each distractor to its resolution source |
| **I7** | Determinism from seed | Same seed -> identical applicant list (test asserts equality of IDs) |
| **I8** | Never colour-only | Every `Tell` carries a `textSurface` string shown in UI |

## 3. Day plan (difficulty is *categories*, not timers)

| Day | Applicants | AI base target +/-1 | HumanBait base target +/-1 | Ordinary humans | New category taught |
|---|---:|---:|---:|---|---|
| 1 | 15 | 5 | 5 | exact remainder after independent rolls | `SYNTHETIC_MEDIA` |
| 2 | 15 | 7 | 3 | exact remainder after independent rolls | `DOC_INCONSISTENCY` |
| 3 | 15 | 6 | 4 | exact remainder after independent rolls | `COERCION` |
| 4 | 15 | 6 | 5 | exact remainder after independent rolls | `SOCIAL_ENGINEERING` |
| 5 | 15 | 8 | 3 | exact remainder after independent rolls | `IMPERSONATION` |

Total 75 applicants per run. AI archetypes alone count as AI; `HumanBait` remains separately counted even though it is not an ordinary human. The current v180 report records source/test limits.

## 4. Archetypes (historical prototype weights; not current Unity roster quotas)

The table's prototype weights are historical; current Unity daily AI/HumanBait counts are specified by the A09 schedule above. The weights below must not be used to infer current day composition.

| Archetype | Is synthetic | Tells | Distractors | Weight | Purpose |
|---|---|---|---|---|---|
| `human_solid` | no | 0 | 0-1 | 40 | the honest baseline; teaches you not to over-reject |
| `human_nervous` | no | 0 (behaviour only) | 0-1 | 22 | teaches "nervousness != guilt" |
| `human_bait` | **no** | 1-2 soft (coercion) | 0-1 | 16 | the victim: a real person used by the AI. Reject the application, not the human |
| `synthetic_polished` | yes | 2-3 | 0-1 | 10 | portrait/voice/tidy-document tells |
| `synthetic_cloned` | yes | 1-2 | 1 | 6 | identity clone: ID belongs to a real person; referee denies knowing them |
| `synthetic_collusion` | yes | 2-3 | 0 | 6 | needs a human insider: fast-track referral, requisition number missing |

**Historical prototype restriction only:** `human_bait` was not allowed before day 3. Current A09 composition includes HumanBait on all five days. `synthetic_collusion` remains gated to day 4+; day 1 AI uses only `synthetic_polished`, and day 2+ may also use `synthetic_cloned`.

## 5. Tell catalogue (v1 -- extend via content, not code)

| Tell id | Category | Surface (revealed by) | Player-facing wording |
|---|---|---|---|
| `portrait_asymmetry` | SYNTHETIC_MEDIA | applicant stage (zoom) | "Mole on the left cheek in the photo, right cheek in real life" |
| `portrait_blend_seam` | SYNTHETIC_MEDIA | applicant stage (metadata/zoom) | "Hair edge cuts a straight line into the background" |
| `voice_flat_metrics` | SYNTHETIC_MEDIA | cover letter | "Every sentence is the same length; no contractions" |
| `exp_vs_grad` | DOC_INCONSISTENCY | resume row | "8 years of experience, graduated 4 years ago" |
| `employer_founded` | DOC_INCONSISTENCY | resume row | "Worked at a company 3 years before it existed" |
| `grad_too_young` | DOC_INCONSISTENCY | resume row | "Graduated at 16" |
| `id_checksum` | DOC_INCONSISTENCY | ID Registry tool | "Checksum digit does not validate" |
| `ref_unreachable` | IMPERSONATION | Reference Call tool | "Referee says they have never heard of this applicant" |
| `identity_clone` | IMPERSONATION | ID Registry tool | "This ID is registered to a different name" |
| `bait_script` | COERCION | cover letter | "Reads like dictated instructions, not a person writing about themself" |
| `bait_pressure` | COERCION | cover letter | "'I need an answer by Friday or I lose my home'" |
| `golden_fast_track` | SOCIAL_ENGINEERING | referral row | "Director fast-track with no requisition number" |

**Distractors** (look like evidence, are resolvable -- this is where the real learning is):

| Distractor | Looks like | Resolved by |
|---|---|---|
| `career_gap` | 12-month employment gap | cover letter explains caring duties |
| `surname_change` | Different name at university | cover letter mentions marriage |
| `short_stints` | 3 employers in 18 months | cover letter explains a company closure |
| `odd_lighting` | Portrait lighting is uneven | metadata scan shows a real camera + timestamp |

## 6. Content surfaces that must exist for the invariants to hold

`applicant_stage` - `cover_letter` - `resume_row` - `id_tool` - `reference_tool` - `metadata_tool` -
`inbox`

If a tell's surface doesn't exist yet on a given day, the tell **cannot** be drawn (I1b). When you
add a new tell, you must also add its surface + the day it unlocks, or the validator fails the build.

## 7. Emails & attack events (also randomised)

- Each day draws 1-2 inbox items from a pool; at least one per run must be malicious.
- Email attack types: `lookalike_domain`, `urgency`, `authority`, `unexpected_attachment`,
  `wrong_thread`, `credential_request`.
- Day 4-5 pool adds `grant_database_access` and `referral_fast_track` (the golden-opportunity trap).
- Same seed -> same emails. Emails are authored, then **selected + parameterised** (names, days,
  amounts) from pools -- never generated as raw text by code.

## 8. Tuning procedure (do this, don't guess)

1. Run `python prototype/generator_sim.py --runs 2000`.
2. Check: violations = 0; synthetics/human ~ 35/65; tells/synthetic median 2.
3. Run a playtest; if the day feels unfair, lower `tells/synthetic` or raise `distractors` -- **never**
   add a timer.
4. Log the change + the numbers in `docs/90-bug-log.md` or the tuning table below.

### Tuning history
| Date | Change | Before -> After | Why |
|---|---|---|---|
| 2026-11-25 | initial weights | -- | baseline, 0 violations @1000 runs |

## 9. Porting checklist for Dev A (C#)

- [ ] `RunGenerator` with a single `System.Random` seeded from the save
- [ ] `NameRegistry` per run; throws/excludes on collision (never silently duplicates)
- [ ] `SurfaceUnlock` table as a `static readonly Dictionary<int, HashSet<Surface>>`
- [ ] `ApplicantRecord` as a plain `[Serializable]` class -- **no MonoBehaviour**
- [ ] Generator + validator in an assembly with **no** `UnityEngine` reference (asmdef with
      `noEngineReferences: true`) so EditMode tests run in milliseconds
- [ ] EditMode tests: `Invariants_AreSatisfied_For1000Seeds`, `SameSeed_SameRun`,
      `Synthetic_AlwaysHasReachableTell`, `Human_NeverHasHardTell`
- [ ] Expose `runSeed` in the save file and in the crash/bug report payload
