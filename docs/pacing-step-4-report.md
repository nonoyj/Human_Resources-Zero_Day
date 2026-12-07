# Pacing plan - step 4 seeded bot baseline

**Status:** v154 Step 4 test-only follow-up; agent-side CoreTests **passes** with both the original oracle comparison and the new live-hotspot observation comparison. The user supplied a successful v153 original-project HANDOVER: its seeded gate and suite passed, while `check_menu_copy` was explicitly UNCHECKED. This follow-up adds no player-facing mechanic or gameplay-rule change. BuildVersion 154 identifies the test/report candidate.

## Scope and implementation

This is the pacing plan's first approved slice: a reproducible, test-only comparison before changing the stamp gate, clock/timing, scoring, or day lengths.

- `tools/CoreTests/PacingTests.cs` compares two policies on the same `ShiftController(seed)` run for seeds 1-1,000.
- **Evidence-reading policy:** inspect every generated tell; reject when at least one tell is present, choosing the first tell's evidence category as the reason; otherwise approve. The decision policy does not read `Truth` or `Archetype`.
- **Random-stamping baseline:** use a separate fixed xorshift32 stream derived from the run seed to choose APPROVE or REJECT, inspect nothing, and assert no reason.
- Both policies submit through the production `ShiftController.Submit` / `ScoringService` path. The gate requires the evidence policy to complete all 75 decisions correctly and survive, and the random baseline to score fewer correct decisions on every matched seed. The report line includes aggregate correct decisions and random-run outcomes.
- `Program.cs` registers the suite, and `CoreTests.csproj` explicitly includes its source.

## Research and why these choices

Cogan's 2026 paper on instrumented game development describes fixed-seed autoplay as a repeatable *development signal* and explicitly cautions against treating it as a final player-facing balance or experience measure. Its engineering rationale is relevant here: deterministic runs can reveal regressions quickly while leaving human playtesting as a separate validation step ([arXiv:2605.08319](https://arxiv.org/html/2605.08319v1)). Accordingly, this batch uses the same production rules, a fixed seed range and a deterministic policy RNG; it reports correctness/outcomes rather than changing tuning values.

The evidence-reading policy is intentionally an optimistic upper bound: the current generator's `tellsPresent` list is treated as fully observed evidence after inspection. It is **not** proof that each tell is visible, understandable, or reachable in the Unity interface, and is not a human-player model. A pass would only establish that the current generated evidence can outperform an uninformed random action policy under the current rules. Unity Play and first-time-player checks remain necessary.

## Validation status and next command

Ran from the repository root with .NET SDK 8.0.428:

```powershell
dotnet run --project tools/CoreTests -c Release
```

**Result:** exit 0; the entire suite ends `ALL TESTS PASSED`. The new gate prints:

```text
PASS  seeded investigation baseline: evidence reader 75000/75000 correct; random stamper 16198 correct before run end; 1000 random runs defeated and 0 survived; random was worse on every matched seed
```

## v154 follow-up: player-observation-route comparison

The user chose a test-only fairness follow-up. The original v153 gate remains intact as an oracle upper bound. The second measurement uses `DeskSession.Inspect` for the nine applicant-stage hotspot IDs in the shipped layout and `DeskSession.Stamp` for decisions. The policy receives only returned `ObservationResult` values, never reads `tellsPresent`, `Truth`, or `Archetype`, and rejects only when the inspection result supplies a tell ID; otherwise it approves. It waits the implemented six seconds before inspecting `no_blink`, which remains art-only and yields no catalog evidence. The blind random baseline uses the same `DeskSession`/`Stamp` path but opens no hotspots. Both run on matched seeds.

This is still an optimistic upper bound, not a human policy: it inspects every body hotspot on every applicant without missed clicks or misunderstanding. Static call-site review found the current live hotspot route in `DeskBootstrap.OnHotspot`; `EvidencePresenter.Open` and `DeskSession.UseTool` have no runtime call sites in `unity/Assets/Scripts`, so the comparison does not pretend inactive document/tool surfaces or the standalone 2/2/1 budget helper are available constraints.

Fresh .NET 8.0.428 CoreTests result:

```text
PASS  visible-hotspot investigation comparison (measurement only): evidence policy 57508/68634 correct before run end; random stamper 16443/32753 correct; visible evidence found for 4199 applicants; matched-prefix seeds: evidence policy better 1000, random better 0, tied 0; survivals: evidence policy 477/1000, random 1/1000
```

The full CoreTests command exited 0 and ends `ALL TESTS PASSED`. The denominators differ because a run can end early. The per-seed comparison therefore also reports wins over each matched run's common applicant prefix; the evidence policy had more correct decisions on that shared prefix for all 1,000 seeds. This supports measuring the real observable route before proposing tuning; it does not approve or establish the fairness of a runtime change.

Historical v153 note: the first attempt redirected build output outside the repository, so path-based legacy gates could not find nearby source/data. The normal repository-root run with default project output passed in full. This v154 follow-up was also run from the repository root with default output paths.

Additional gates passed: CompileCheck (0 warnings, 0 errors); full Art Pipeline (`ART PIPELINE OK`); Test-Scripts (`All scripts healthy`); publish-to-Unity verification; twin-desk verification; ASCII, asked-for/evidence, phase, orders, project-file, C# locals, BuildVersion and workspace checks; and `git diff --check`. The off-tree v153 attempt is explicitly not counted as a pass.

BuildVersion 154 identifies this candidate. The supplied v153 HANDOVER did not include Unity Play; `check_menu_copy` remains UNCHECKED.

## Delivery and workspace state

The source edits are in the working repository. .NET SDK 8.0.428 is installed under `/var/tmp` only for this run. The v153 bundle was already applied and passed the user's CoreTests/HANDOVER; that log leaves `check_menu_copy` UNCHECKED and contains no Unity Play evidence. This v154 test-only follow-up will be packaged using the official builder after validation. No runtime mechanic is being changed. Preserve all other source/user data; remove only verified generated build/cache outputs when the package is uploaded and verified.
