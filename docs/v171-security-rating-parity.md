# v171 source-candidate report -- BUG-283 security-rating parity

**Status (updated 2026-11-25):** narrow source patch prepared; CoreTests, Editor/Player Unity-stub compile projects, Art Pipeline, PowerShell parsing, document/source gates, fresh-clone, bundle-shape, and read-only HANDOVER checks pass. Official v171 bundle is prepared for Drive verification; original-project apply and Unity runtime review remain pending. This report is the round's Drive-uploadable status/research note.

## User-selected scope

The user selected **"Security-rating parity (recommended)"**: make the live HUD and Alerts panel agree after a HumanRuin penalty, and preserve existing score rules. This is one bounded correction under MP-08 / BUG-283. Inbox/credits readability, device joystick measurement, and intro/outro animation remain separate.

## Source trace and change

Before the patch, `DeskBootstrap.SecurityNow` computed the base rating then subtracted `Session.HumanRuin`, while `DeskBootstrap.SecurityPanelModel()` built an Alerts model from trust, corruption, and hires only. `SecurityPanel.Build` derived its own base headline, band, bar, and three-part breakdown. Thus positive HumanRuin could lower the HUD while leaving the panel at the base value.

The v171 source candidate:

- adds `SecurityRules.AfterHumanRuin(baseRating, humanRuin)` as the shared clamped finalization rule;
- routes both `DeskBootstrap.SecurityNow` and the Alerts panel model through that rule;
- passes `Session.HumanRuin` into `SecurityPanel.Build` and adds a visible `HUMAN RUIN -N` accounting row;
- preserves the three base contribution rows, with their rounded values plus the signed ruin row reconciling to the final headline; derives band, headline, bar, and fill from the same final rating;
- keeps the existing `HumanRuin` amount, zero floor, 70/40 band boundaries, trust/corruption/hire formulas, alerts, decision rules, and save format unchanged.

No runtime code beyond the security-rating model/HUD-panel path changed. There is no new penalty or event.

## Research and implementation rationale

The project's own `SecurityRating.cs` contract says the visible rating should be explainable and its breakdown must add to the HUD number. The defect was a duplicated finalization step: the HUD applied an additional penalty while the panel did not. The narrow repair centralizes only that finalization (`AfterHumanRuin`) and preserves the already-decided base formula and penalty amount. The panel now expresses the extra term rather than hiding it or folding it into an unrelated base category.

Microsoft's Power BI semantic-model guidance recommends placing frequently used/business-critical calculations in reviewed, reusable measures so consumers share consistent business definitions, and says those calculations should be clear and explainable: https://learn.microsoft.com/en-us/power-bi/create-reports/copilot-evaluate-data. This is a general design reference, not a claim that a game score is a financial KPI or that Power BI guidance is binding on Unity. The concrete transfer is to use one shared finalization helper for both displayed surfaces and give the penalty a named row. Microsoft's semantic-model overview also describes defining business logic/calculations in one semantic layer rather than letting reports independently reconstruct them: https://learn.microsoft.com/en-us/azure/architecture/data-guide/relational-data/online-analytical-processing.

## Regression coverage added and executed

`tools/CoreTests/SecurityTests.cs` adds `CheckHumanRuinIsSharedAndExplained`, including source-wiring assertions that the HUD and panel both receive the session value. `tools/CoreTests/NightCardTests.cs` extends save/resume coverage to build and reconcile the panel from a resumed positive-ruin shift:

- zero-loss control, one-person `-3` penalty, negative-input control, and final zero-floor case;
- exhaustive combinations of 11 trust values, 4 corruption levels, 5 hire counts, and 4 ruin penalties = **880 combinations**;
- checks the shared final formula, addition of all visible components to the rating, headline agreement, bar agreement, exact ruin row text, and row fit within the panel's text-cell budget.

**Execution status (2026-11-25):** installed sandbox-local .NET 8.0.428 and PowerShell 7.4.6 under `/home/user/.cache/hr0d-tools` (outside the repository); set PATH explicitly for script runs. `dotnet build` + `dotnet run` for CoreTests completed with `ALL TESTS PASSED`, including the 880-state HumanRuin regression and save/resume coverage. `CompileCheck.csproj` and `CompileCheckPlayer.csproj` each built with 0 warnings and 0 errors. Full Art Pipeline passed (`ART PIPELINE OK`); all 22 local PowerShell files parse; publish/twin, asked-for/evidence/phase/orders/ghost/fresh-install, one-source, build-version, C# locals, project-file, HANDOVER shape, ASCII, workspace, agent-side menu reproduction, script-copy and `git diff --check` gates pass. The clean committed-tree fresh-clone passed on the delivery source; official ZIP shape verifies all 1,986 files and embedded history, and read-only HANDOVER confirms version and ZIP integrity. These are source/stub/package gates only, not Unity runtime proof.

## Original-project check after a valid bundle is available

In the user's original Unity project only (not a separate project), run a controlled shift with zero HumanRuin, then one known human-containment event that creates a positive penalty. Open ALERTS and compare the HUD number with the panel number, band, bar fill, and `HUMAN RUIN -3` row; repeat after save/resume. The three base rows plus the ruin row must sum to the displayed rating. Also inspect zero-floor behavior if the controlled state can reach it. Capture a Unity Play screenshot and complete HANDOVER log. This plan does not establish a runtime reproduction or result.

## Delivery and cleanup status

- Source edits remain in `/home/user/HR-ZeroDay-work`; no source or evidence file was deleted.
- Source and instruction edits remain in `/home/user/HR-ZeroDay-work`; none of the source or user-provided proof assets were deleted. Git author identity is configured repo-locally as `June0904 <ilczar9@gmail.com>`; no global identity was set.
- Official v171 ZIP was created through `scripts/Build-Bundle.ps1` from a clean committed tree. `check_bundle_shape.py` verifies all 1,986 files and the embedded history at the same commit; read-only `orders/HANDOVER.ps1 -Check -Zip <path>` confirms ZIP header, version and expected payload without applying anything. The final reply carries the exact artifact name, size, SHA-256, MD5 and the user's PowerShell handoff. Do not apply by manual file copying.
- The approved Drive delivery folder is `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`. The final report and ZIP copies must be checked for parent/name/size/integrity and readback; their current Drive identities and hashes are reported in the user-facing handoff. Keep the local report as repository documentation.
- The sampled JPG/contact-sheet evidence remains preserved because previous Drive filename searches were inconclusive; no duplicate-cleanup claim is made. The only prior deletion was the local MP4 after byte-for-byte Drive match verification.
