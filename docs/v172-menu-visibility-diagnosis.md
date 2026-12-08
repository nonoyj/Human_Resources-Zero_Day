# v172 menu visibility diagnosis -- 2026-11-25

## Evidence

The user's in-game screenshot at `/home/user/uploads/image-68.png` shows the active desk and the STAFF plate, but no MENU plate or pause overlay. It is valid visual evidence that the touch MENU affordance is not visible in this captured state. It does not test Escape.

## Source-confirmed cause

`HudRules.Objects()` places the MENU target at `(8, 4, 74, 20)` and STAFF at `(8, 28, 74, 20)` (`unity/Assets/Scripts/Core/Rules/HudRules.cs:1017-1021`). The placement comment incorrectly treats y=4..24 as free.

The existing desk status/read band occupies the same upper-left region: `ReadX=8`, `ReadY1=6`, `ReadY2=16`, and `ReadBottom=26` (`HudRules.cs:310,337`). `ObjectPlate.DrawReadBand()` fills behind those rows, and `ObjectPlate.DrawHud()` calls `DrawObjects()` before painting the day/subject and person readings (`unity/Assets/Scripts/Game/Desk/ObjectPlate.cs:1235-1268`). Thus the status text is painted over the MENU object in the exact area where MENU should appear. The screenshot's two-line D/S/HIRED and applicant/trust status occupies this band; STAFF below it remains visible. This explains the missing touch label without assuming a broken input route or wrong applied version.

The v172 unit test validates the MENU object's geometry relative to STAFF and other clickable HUD targets, but not against this separate, later-painted status band (`tools/CoreTests/MenuTests.cs:80-95`). Core/build gates can therefore pass while this visual collision remains.

## Fix direction (not implemented)

Keep the approved menu treatment and touch-first routing. Relocate the existing MENU plate to a genuinely unoccupied visible desk region (do not add a lookalike), then extend the overlap/paint regression to include the status band and render/assert that MENU remains visible after all desk readings are drawn. Verify its tap opens the approved pause menu in Unity Play. Keep Escape isolated from `GameInputRouter`. Do not mark `check_menu_copy` passed without the user's HANDOVER.

## Boundaries

No source code or bundle was changed in this diagnosis. The original-project HANDOVER still establishes BuildVersion 172, clean manifest-matched apply, successful build and `ALL TESTS PASSED`; it does not establish MENU visibility. The screenshot confirms the visibility defect. Escape, click behavior, pause contents, save flows, surrender flow, Unity Console and `check_menu_copy` remain unverified here.
