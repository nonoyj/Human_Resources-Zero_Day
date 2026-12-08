# v166: make the automatic runtime dump wait for the desk

## User evidence that prompted the batch

The user applied v165 to the original `C:\Users\User\HR-ZeroDay` project. Their HANDOVER reports HEAD `d555b15`, 1,930 exact manifest files, a clean tree, BuildVersion 165, successful .NET build and `ALL TESTS PASSED`. The document gate explicitly says `check_menu_copy: UNCHECKED on this machine`; do not claim it passed.

The returned v165 state dump says 1920x1080, 120 DPI, full app-window safe area, no cutouts, and Unity `6000.3.29f1`. The dump is Unity Editor/PC output, not an Android Player or RMX2170 measurement. It was auto-captured at four seconds while `ShowingMenu=True` (the front door owns input). At that point it printed 14 cached desk HUD objects versus zero rule objects, called this a live-layer disagreement, and described page/hotspot data as if the desk owned pointer input. That comparison is not meaningful while the front door owns input.

## Source investigation and research basis

The project input router is the authoritative source for input ownership: `GameInputRouter.Update` handles `ShowingMenu`, `ShowingIntro`, and the after-hours walk in earlier branches, then returns before normal desk pointer dispatch. `HudRules.Objects` returns an empty desk list whenever `HudModel.ShowingWalk` is true. `GameHudObjects.ModelNow` sets that flag for menu, intro and sweep states. `RuntimeStateDump` was sampling after a fixed four seconds from Play and unconditionally comparing its HUD list, which is why a front-door capture could present a stale/cached desk list as active controls.

Unity 6.3 documents `Time.unscaledDeltaTime` as frame elapsed time unaffected by `Time.timeScale`, with a transient small first-frame value after Android resumes from pause/unfocus: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/time/unscaleddeltatime . The existing unscaled timer is retained; it now starts accumulating only when the normal desk owns input. This avoids tying the capture delay to timeScale and prevents the front-door auto-capture.

## v166 change

- Keep the existing four-second auto-capture interval but count it only while the desk owns input. Menu, intro and sweep time do not consume the one-shot capture. Manual Inspector-triggered dumps remain available in any mode.
- Print the active input owner (`FRONT DOOR`, `INTRO`, `AFTER-HOURS WALK`, or `DESK`).
- When another mode owns input, identify HUD entries as cached, skip the desk-rules mismatch verdict, and mark hotspot geometry as non-actionable in that mode. Compare desk rules and live objects only while the desk owns input.
- Preserve the v165 Editor/Player output-path behavior, screen metrics, gameplay, UI layout and hit geometry. No safe-area adaptation is added.

## Validation / boundary

CoreTests add ownership-mode and auto-timer guard regressions. CompileCheck and document/bundle gates are run for v166. This agent environment cannot verify Unity Play ordering, Android Player behavior, the RMX2170 cutout/safe area, reported 480 dpi, device API level, or touch target size. After v166's Windows HANDOVER passes, a built Android Player run on the RMX2170 is still needed; return the dump from its printed `Application.persistentDataPath`, a screenshot including status/gesture areas, and the Android API level.
