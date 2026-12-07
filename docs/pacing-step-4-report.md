# Pacing plan — step 4 seeded bot baseline

**Status:** v153 Step 4 test-only batch; agent-side test run **passes**. A temporary .NET 8 SDK was installed outside the repository for this run. The user's supplied v152 log did not contain the new gate, so it did not validate this candidate; the fresh run below does. No player-facing mechanic or gameplay rule was changed. BuildVersion 153 only identifies this candidate.

## Scope and implementation

This is the pacing plan's first approved slice: a reproducible, test-only comparison before changing the stamp gate, clock/timing, scoring, or day lengths.

- `tools/CoreTests/PacingTests.cs` compares two policies on the same `ShiftController(seed)` run for seeds 1–1,000.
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

A first run with build outputs redirected outside the repository caused path-based legacy tests to fail because they locate source/data beside the default test output. That was a test-launch configuration issue, not a code failure; the normal repository-root run with default project output then passed in full.

Additional gates passed: CompileCheck (0 warnings, 0 errors); full Art Pipeline (`ART PIPELINE OK`); Test-Scripts (`All scripts healthy`); publish-to-Unity verification; twin-desk verification; ASCII, asked-for/evidence, phase, orders, project-file, C# locals, BuildVersion and workspace checks; and `git diff --check`. The off-tree initial test attempt is explicitly not counted as a pass.

BuildVersion 153 identifies this candidate. Unity runtime and `check_menu_copy` are not verified.

## Delivery and workspace state

The source edits are in the working repository. PowerShell 7.5.4 and .NET 8.0.428 were installed under `/var/tmp` only. The user has now authorized proceeding with publication. The official builder requires a clean committed tree, so the intended batch and preserved planning edits will be committed together, then packaged with `scripts/Build-Bundle.ps1`; the ZIP, SHA-256, and Drive verification will be reported separately. Unity runtime and user-side `check_menu_copy` remain unverified. Earlier workspace cleanup removed only 7 verified generated `.pyc` files from `tools/comp/__pycache__` and `tools/art/__pycache__`; no project/source, proof, or user files were removed.
