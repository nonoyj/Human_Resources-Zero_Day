# v160 walk-control clarity -- screenshot review and research

**Scope:** address the user's report that the v159 right-side walk controls are hard to understand, using their supplied walk screenshot and the current project instructions. Preserve all action semantics and game rules. This is a scoped A16 usability follow-up, not a broad control redesign.

## Screenshot-based diagnosis

The supplied runtime capture shows three circles on the right: CHECK / BOARD above CLOCK / OUT and INTERACT. The lower HUD says `NO TARGET` and `MOVE WITH LEFT STICK`.

The labels name the controls but not all their outcomes. `CLOCK OUT` does not say that it exits the walk; `CHECK BOARD` does not say it reads the security-status line; and `INTERACT` is generic. In the no-target state, the only movement instruction does not explain that the player must approach an in-reach anchor before INTERACT becomes available. The disabled INTERACT nameplate is particularly faint against the lower room art, so it is easy to miss even though the word is present. This is a clarity/visual-hierarchy problem, not evidence that the routes are broken.

The source trace confirms the existing effects: `SweepClockOut()` calls the current `Walk.ClockOut()` path; `SweepReadBoard()` calls `Walk.ReadBoard()` and prints the security line in the HUD strip; `SweepAct()` calls the existing `Walk.ActHere()` path, which checks its existing in-reach anchor and uses that anchor's verb. No new panel or interaction was needed.

## Research findings and implementation choices

1. **Name the action with a recognizable verb; give only useful outcome detail.** Apple Human Interface Guidelines for Buttons recommend a clear label or symbol that communicates purpose, starting text labels with a verb where useful, and adding secondary text only when it supplies useful detail ([Apple HIG: Buttons](https://developer.apple.com/design/human-interface-guidelines/buttons)). This led to keeping the established `CLOCK OUT`, `CHECK BOARD`, and `INTERACT` labels while adding a one-line effects key in the lower status strip: `CLOCK OUT: END WALK CHECK BOARD: READ STATUS`. The label-to-effect mapping stays visible without making the explanatory text look like an extra tappable target. The contextual strip names the current reachable verb and explicitly connects it to INTERACT (`TAP INTERACT TO TALK`, etc.) instead of adding generic copy or a new tutorial flow.
2. **An unavailable action should explain the next valid step without implying it is available.** The existing walk rule is that an action only occurs at its current in-reach anchor. Accordingly, no-target status becomes `NO ACTION IN REACH` / `MOVE CLOSER TO A TARGET`; when an anchor is already in reach, the status names the existing verb and tells the player which visible control performs it. This does not widen reach or silently trigger an action.
3. **Text and controls need discernible visual separation, but page pixels are not device dp.** Android's official accessibility guidance calls for clearly discernible UI, at least 48 dp touch targets, and sufficient text/non-text contrast ([Android Developers: Accessibility](https://developer.android.com/design/ui/mobile/guides/foundations/accessibility)). The screenshot is a scaled Unity canvas and cannot establish dp or safe-area compliance. v160 therefore only improves the visibly low-contrast disabled INTERACT label by using the project's secondary text ink, retains the existing 48-canvas-pixel hit circles, and makes no phone/dp claim. Per `orders/10-interface-standard.md`, the project-specific palette and label measurements remain authoritative.

## Exact source changes

- `unity/Assets/Scripts/Core/Rules/SweepScript.cs`: central, tested touch-status copy; the `CLOCK OUT: END WALK CHECK BOARD: READ STATUS` effect key; concise supporting hint.
- `unity/Assets/Scripts/Core/Rules/WalkTouchLayout.cs`: existing control geometry is unchanged. The 48 px status band begins at y=222; its three text rows start at y=228, 240, and 252.
- `unity/Assets/Scripts/Game/Interaction/SweepView.cs`: paints the effects key and state-appropriate action guidance; uses a light secondary ink for disabled INTERACT. Existing action methods and input routing are unchanged.
- `tools/CoreTests/WalkTests.cs` and `PageTransformTests.cs`: contract checks for the no-target/ready copy, known walk verbs fitting the 36-column status line, effect-key width, and retaining the four control names.
- `tools/comp/preview_sweep.py`: the offline composition now mirrors the status-band effects key and contextual status. On the 960x540 offline raster, the disabled INTERACT label's median glyph-to-local-plate contrast measures 10.21:1 (textdim ink versus sampled dark plate pixels); this is an offline local sample, not a whole-screen or device contrast certification. The resulting `proof/v160-walk-control-clarity-offline.png` is an offline mockup only, not a Unity screenshot or player acceptance.

## What does not change / validation boundary

No change to `SweepClockOut`, `SweepReadBoard`, `SweepAct`, `WalkState`, movement speed, reach, interaction rules, timing, scoring, hit circles, page ownership, pointer capture, or room/world geometry. The three right-side controls remain in their existing positions and order. No phone build or device test is in scope. Desktop Unity Editor Play and a first-time-player check are still needed to establish whether the labels are now understood in the original project. User-side `check_menu_copy` stays **UNCHECKED** unless the user's HANDOVER reports a pass.

## Sources

- Apple Developer, *Human Interface Guidelines -- Buttons*: https://developer.apple.com/design/human-interface-guidelines/buttons
- Android Developers, *Accessibility*: https://developer.android.com/design/ui/mobile/guides/foundations/accessibility
- Project-specific control, contrast, and label-fit rules: `orders/10-interface-standard.md`
- Existing v159 routing and evidence record: `docs/mobile-controls-v159-report.md`
