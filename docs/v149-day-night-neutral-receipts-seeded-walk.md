# v149 batch: daypart rooms/menu, neutral decision receipts, seeded walk scatter

## Scope and boundaries

This batch completes the three compatible items from the user's next-batch review: (1) day/night progression without conflating time with corruption, (2) procedural post-verdict wording that never signals the investigation result, and (3) measured, deterministic starting-position scatter for the after-hours walk. The menu receives a separate eligible-return window reroll. The user also explicitly removed player cosmetics from scope: one character only; A25 remains in the asked-for list as a superseded historical row.

No existing scoring, decision, truth, evidence, cast, floor, anchor, interaction, or approval-menu semantics are changed. Source/headless/compile/art checks do not establish original-project Unity Play Mode, device behavior, or user review.

## Day/night gameplay room

- Gameplay time maps to three dedicated `office_M0_day`, `office_M0_dusk`, and `office_M0_night` backgrounds. The generator calls the same authored desk-room/window function and applies time-of-day palette remaps only inside its pane. The selected M0 source is the stage art; `office_L0/L1/L2` are not used as time-of-day substitutes.
- `RoomStage` changes at the existing progress cut points (<0.34 day, <0.72 dusk, otherwise night). `Daylight.RoomExposure()` feeds the existing CPU `ScreenLight` baker from the same clock progress; its authored stops are 0.85, 0.45, and 0.15, with monotone interpolation. Quantization prevents redundant repaints between visible dither steps.
- The default `office_M0.png` remains the authored standard. The generated menu's existing default window and reference composite are not rewritten by opening a game shift stage.

## Menu window reroll

- Three separate 88x160 menu window sprites preserve the approved framing and city scene; only the pane treatment varies (overcast day, amber dusk, night). The default window asset and initial appearance remain the approved unchanged composition.
- The existing eligibility contract rerolls on every menu opening after either ten full minutes since the menu was closed or ten full minutes since the app became inactive. On a long app return while the menu is already visible, it rerolls immediately. A non-eligible short absence does not reroll. The chosen daypart persists so an ordinary reopen does not accidentally change it.
- Inactivity timestamps use UTC ticks. The app pause callback is used for background/return, with the menu-close time tracked separately; tests cover the exact ten-minute boundary, just-before boundary, and future timestamps.

## Neutral post-APPROVE/REJECT wording

Four procedural receipts vary by a stable hash of run seed, day, and applicant index. Each is independent of verdict, correctness, hidden ground truth, score, or inspected evidence. Example wording is procedural only (e.g. "DECISION FILED. THE NEXT RECORD IS READY."). Tests compare the receipt across approve/reject/contain and human/synthetic/bait truth values, prohibit result-revealing terms, and confirm that correctness calculation itself is unchanged. The debrief heading is fixed to "DECISION RECORDED".

## Seeded walk scatter

The starting x-position for a person is deterministically scattered only inside the measured zone around that floor's contextual prop: archive/cartons, server rack, or corridor window. The scatter is based on run seed plus closed day, so the same walk reconstructs the same positions after save/resume. It does not change cast selection, poses, clues, roaming motion, floor access, or the authored prop context. Existing guards remain for actual-corruption-based cast selection, no player-office occupant, reachable interaction anchors, and the global two-visible-figure cap.

## Research basis and decisions

- The supplied Drive review `HR-ZeroDay-next-batch-review-2026-11-25.md` called out three concrete code gaps: `RoomStage` still mapped time to L-stage art, `DeskLightDriver` did not drive the actual `ScreenLight.roomLevel`, and walk anchors were fixed positions without a declared deterministic scatter policy. It also set the constraints followed here: separate gameplay M0 time art, retain the approved menu composition except for its window, use only neutral acknowledgement text, and scatter within context-appropriate zones repeatably.
- Unity 6.3 documents `SpriteRenderer.color` as the rendering vertex color, defaulting to white. This supports keeping room tint a distinct multiplicative channel and using authored palette remaps for the discrete window-pane appearance rather than introducing arbitrary new colors or replacing the underlying room artwork: [SpriteRenderer.color](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SpriteRenderer-color.html).
- Unity 6.3's `OnApplicationPause(bool)` is called when the app pauses/resumes, and explicitly notes Android's Home/keyboard interaction may use pause instead of focus. That supports the existing pause lifecycle callback plus a separate menu-close timer, rather than relying only on quit/focus: [OnApplicationPause](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.OnApplicationPause.html).
- Unity's `PlayerPrefs.Save()` documentation warns that writes can cause hiccups and should not be called during gameplay. The menu state is saved at menu lifecycle boundaries and eligible window selection, not per frame or in the shift gameplay loop: [PlayerPrefs.Save](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/PlayerPrefs.Save.html).
- Project evidence: the existing `Daylight`, `RoomLighting`, `ScreenLight`, and `DeskLightDriver` establish the palette/tint and CPU-baked source pipeline; `WalkRules` and `WalkTests` establish cast, anchoring, corruption, and figure-cap invariants; the menu reference and the shared `window()` generators establish the approved composition to preserve. These project facts, not external research, set the exact values and bounds.

## Current verification boundary

Agent-side checks run for the v149 candidate: CoreTests, Unity-stub compile checks, source/art/import/manifest/menu-copy checks, and repository/document gates. Exact results and bundle identity are in the round delivery message/receipt. These do not prove an original-project Unity import or Play Mode, the mobile app-pause lifecycle, daypart visibility in the assembled scene, phone-scale readability/touch behavior, or the menu's elapsed-time behavior on the user's device. The player-side `check_menu_copy` remains **UNCHECKED** until a user HANDOVER says otherwise.

## How to review in the original Unity project

After applying the official v149 bundle to the original project:

1. Run the supplied HANDOVER preflight first, then its apply/build/test step. Send back the **entire** HANDOVER output, not only errors; `check_menu_copy` status must remain as the log reports it.
2. Start a fresh run and observe the gameplay room near shift start, near its midpoint, and near its end. Expected: DAY -> DUSK -> NIGHT with the dedicated M0 stage art and a corresponding gradual reduction in window/floor light; corruption visuals remain independent.
3. Open and close the front-door menu, return after ten minutes, and confirm the window treatment rerolls while the shell, layout, furniture, menu copy, and approved initial composition remain unchanged. Separately background the app for ten minutes with the menu visible, resume, and confirm a reroll. For each, a return before ten full minutes should keep the current window.
4. Submit varied approvals and rejections and confirm the receipt wording may change but stays neutral; it must not say whether the choice was right, reveal a tell, or expose truth/evidence.
5. Visit the after-hours walk repeatedly in the same run/day and after save/resume. Expected: the same cast/positions for that saved state, with figures remaining near their relevant props and never exceeding two visible figures total.
6. Send Unity Console/build evidence and screenshots or a short clip of the time-stage progression, menu returns, receipts, and walk placements. Still screenshots do not by themselves establish movement or elapsed-time behavior.

## Agent-side candidate checks

- CoreTests: 504 PASS lines and `ALL TESTS PASSED`.
- `CompileCheck.csproj` and `CompileCheckPlayer.csproj`: both builds pass with 0 warnings and 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK` with the toolchain explicitly on PATH.
- Sprite publish/manifest and Unity meta checks: 145 sprites SHA-verified; all 219 runtime images have import settings; 21 reference sheets verified.
- `twin_desk.py --verify`: 8 layers + 9 hotspots verified. `check_menu_copy.py --require`: regenerating the menu reproduces both approved references byte-for-byte.
- Pixel-diff inspection: gameplay M0 day/dusk/night changes stay within the window pane; the menu window variants change only the pane, and the menu night/default variant is byte-identical to the approved default.
- Build-version, asked-for/evidence/phase/orders, workspace-budget, project-file, duplicate-C#-local, PowerShell parser, handover structure, fresh-install, and ASCII checks pass. Workspace gate: 16.9 MB / 1,858 files at the source-check point, within the 128 MB / 10,000 file budget.
- A separate clean-clone and official-bundle preflight is required after the final commit; the final delivery receipt will state whether those stages passed.
