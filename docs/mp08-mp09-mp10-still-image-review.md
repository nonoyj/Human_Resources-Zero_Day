# MP-08/09/10 still-image review (2026-11-25)

## Evidence boundary

The user cannot record video and supplied 11 PNGs at `/home/user/uploads/image-75.png` through `image-85.png`. These are original-project stills. They establish only the screen content visible in each captured frame; they do not establish navigation, action-result timing, continuity between frames, save/resume, or Console warning/error counts. No gameplay code was changed. User-side `check_menu_copy` remains **UNCHECKED**.

## MP-08: visible rating-label inconsistency; positive-loss parity still open

- `image-75.png` visibly shows `SECURITY 67`, `SHAKY`, TRUST contribution 39 with raw input `(92)`, CORRUPT 21 `(0/3)`, HIRES 7 `(0)`, and `HUMAN RUIN 0`. The shown bar is the panel's rating bar. This frame does **not** qualify as a positive-HumanRuin case.
- `image-76.png` visibly shows `SECURE 92` beside three filled and two outlined pips. The shared HUD source confirms the text is built with `HudRules.BoardLine(m.Trust)`, while its pips are filled from `m.Security`. `image-75` also shows raw trust 92 and panel security 67. Taken together, this is direct evidence that the HUD combines the trust value/band (`SECURE 92`) with security-rating pips, while ALERTS labels the security rating 67 / SHAKY. This is a visible semantic parity defect, not a HumanRuin test: the screenshot's Human Ruin is zero.
- Source still shows both the HUD score field and `SecurityPanelModel()` use the shared `AfterHumanRuin` finalizer, but this source architecture does not override the captured label mismatch or prove positive-loss runtime parity.
- The images do not show a saved state or resumed state. Do not test by deliberately wrong-containing someone in the only active run. Use only a safe existing positive-HumanRuin save; otherwise record that blocker.

## MP-09: screen snapshots only

The supplied set includes a static applicant decision screen, but no still sequence proves hotspot press/result, HUD plate press/open/close, a disposable-run answer route, verdict/debrief timing, or next-applicant reset. Do not claim those actions or add an effect. A user cannot provide video; if stills are used next, request paired before/after captures for concrete states and keep timing/continuity explicitly unknown.

## MP-10: static copy and fit reviewed

- `image-85.png` shows the Reason Key page 3/4: six existing reasons, `MATCH A REASON TO EVIDENCE`, then `THEN REJECT OR CONTAIN.` The visible copy fits the page. CLOSE / PREV / NEXT controls are present.
- `image-84.png` shows Letter Flag Key page 4/4: MON/PRE/TEM/REF/SIG definitions and the statements `FLAGS HELP REVIEW; NOT PROOF.` and `USE REASON + EVIDENCE TOGETHER.` The visible copy fits. CLOSE and PREV are present, with NEXT visibly disabled at the last page.
- These images support static content/layout review only. They do not prove the controls were pressed, page turns worked, Close worked, or gameplay mechanics were unchanged. Other supplied Field Manual pages show 1/5 and 3/5-5/5; they are outside the requested Help-page sequence check.

## Next evidence requests (stills accepted)

1. MP-08: if a safe/disposable save with HumanRuin > 0 already exists, send one HUD + ALERTS set before saving and the same pair after resume, with enough surrounding context to identify the same run. If no such save exists, stop and report the blocker.
2. MP-09: only if useful, send paired before/after stills for a hotspot receipt, plate open/close, verdict/debrief, and next applicant. These can establish visible states, not feedback timing. Use a disposable run for consequential answers.
3. MP-10: copy fit is visually approved from these frames; optional page 2/4 and an open-after-press/closed-after-press pair can establish more static states, but not video-like continuity.
4. No need to repeat the v176 HANDOVER. No Console counts were supplied.

## User-selected follow-up: HUD display direction

After review, the user selected **Show Security on HUD**. A v177 source candidate now formats the HUD band/number from the same `model.Security` value used by its pips and shares `SecurityRules` band thresholds. For the captured state, the intended reading is `SHAKY 67`, not `SECURE 92`. No scoring, trust, save-data, verdict or interaction behavior changed. The candidate is compiled and source-tested: CoreTests `ALL TESTS PASSED`, Editor/Player stub builds 0 warnings/errors, Art Pipeline `ART PIPELINE OK`, and publish/twin + repository-document gates pass. Fresh-clone, v177 bundle shape, and read-only HANDOVER checks now pass; original-project apply and Unity Play remain separate. Details and evidence boundaries are in `docs/v177-hud-security-display.md`.
