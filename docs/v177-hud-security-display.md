# v177 candidate: align HUD security label with security pips

Date: 2026-11-25

## Basis and user selection

The user's `image-76.png` shows `SECURE 92` beside three filled/two outlined pips. `image-75.png` shows ALERTS `SECURITY 67` / `SHAKY`, and its TRUST row shows 39 contribution from raw trust 92; HUMAN RUIN is 0. Source inspection found the HUD board used `m.Trust` for the band/number while using `m.Security` for the pips. The user selected **Show Security on HUD** for the display direction.

## Candidate change

- `ObjectPlate` now asks `HudRules.SecurityBoardLine(model)` for the board text; that formatter reads `model.Security`, the same value used by the five pips.
- The HUD band delegates to `SecurityRules.BandWord`, sharing ALERTS thresholds and vocabulary: `STABLE` at 70+, `SHAKY` at 40-69, `BREACHED` below 40.
- Regression case deliberately uses `Trust = 92`, `Security = 67` and expects `SHAKY 67`, with three of five pips filled. Tests also check shared band thresholds.
- `BuildVersion` is set to `177` as a candidate identifier. No scoring, trust input, save data, hit target, verdict, or route was changed.

## Verification and delivery state

The source edit has now been compiled/tested in this sandbox after installing the needed local toolchains: `dotnet run --project tools/CoreTests -c Release` -> `ALL TESTS PASSED`; Editor and Player Unity-stub builds -> 0 warnings / 0 errors; `scripts/Test-ArtPipeline.ps1` -> `ART PIPELINE OK`; publish verification, twin-desk, build-version, asked-for/evidence/phase, ASCII, C#-locals, project-file, HANDOVER-script, menu-copy, and PowerShell syntax gates pass. The regression covers Trust 92 + Security 67 -> `SHAKY 67` and three filled pips. The source and tracker updates are committed, and `python tools/verify_fresh_clone.py` passes for a clean 1,999-file checkout. The official v177 bundle builds from the clean commit; bundle-shape validation and read-only `orders/HANDOVER.ps1 -Check` pass. This is not original-project apply or Unity Play evidence. Positive-HumanRuin/save-resume still requires a safe existing save. User-side `check_menu_copy` remains UNCHECKED.

## Still-open MP-08 evidence

This fixes the separate label-axis mismatch in source, but the screenshots show `HUMAN RUIN 0`, so positive-loss parity and save/resume behavior remain unverified. Use only an existing safe/disposable positive-HumanRuin save. Do not deliberately create loss in the only active run.
