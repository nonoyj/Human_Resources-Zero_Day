# v172 -- In-run menu, save/front-door, surrender, and Escape

**Status update (2026-11-25): v172 was applied to the original project per user HANDOVER (1,989 exact manifest files; clean HEAD `8452f10`; BuildVersion 172; build and `ALL TESTS PASSED`). Runtime acceptance is not established: the user's in-game screenshot shows no MENU plate. Source diagnosis confirms its target overlaps the later-painted upper-left status/read band; see `docs/v172-menu-visibility-diagnosis.md`. No fix is included in v172. `check_menu_copy` remains UNCHECKED. The user requested an in-run menu consistent with the approved pause-menu direction in `docs/89-decided.md`, with Save Now, Save & return to the front door, settings/manual access, surrender confirmation, and Escape access.

## User-locked behavior

- **Save & Front Door** writes the current run and returns to the existing front-door menu. It is not `Application.Quit`.
- **Surrender** requires a separate confirmation and ends the run using the existing `DefeatedGhostQuota`/trust-collapse defeat outcome. It does not alter trust, score counters, hiring, or applicant progress.
- Preserve existing autosave and scoring; do not add a surrender-specific penalty or outcome.
- Keep gameplay/HUD pointer routing in the established touch-first `GameInputRouter`. Escape is implemented as one bounded, separate pause-menu shortcut so legacy input-router restrictions remain intact.
- `check_menu_copy` remains **UNCHECKED** unless the user's own HANDOVER says it passed.

## Implementation map

- `MenuRules.Pause()` exposes Resume Shift, Save Shift, Field Manual, Settings, Save & Front Door, and Surrender Shift. `MenuRules.SurrenderConfirm()` separates the destructive choice from Back.
- `GameHudObjects` routes the in-world MENU plate to `DeskBootstrap.OpenPauseMenu()`. The pause state persists, hides the desk presenter/actors, and freezes normal shift actions through the existing `ShowingMenu` gate.
- `MenuView` reuses the approved front-door menu art and row/hit conventions, returns nested Manual/Settings/Consent screens to the pause list, and refuses to leave for the front door if the save write fails.
- `PauseMenuEscapeInput` handles only Escape: at an eligible idle desk it opens pause; while that pause menu is open it backs out of nested pages and closes at the pause root. It does not intercept Escape on the front door or other modal states.
- `ShiftController.Surrender()` only changes the live run outcome to the existing defeat outcome. The existing ending/HUD path then presents that loss. A save/resume regression protects the ended state and unchanged counters.
- `RuntimeStateDump.BuildVersion` is 172.

## Research informing the boundary

- The approved project decision already specifies a full pause menu with Settings, Manual, and Quit/back to the front door (`docs/89-decided.md`, answer 5); the user has now specified explicit save and surrender semantics. This is the source of truth for reuse rather than a second menu treatment.
- Unity's Input System documentation documents per-key frame-edge reads (`Keyboard.current.escapeKey.wasPressedThisFrame`) and describes the Escape control in `Keyboard`; this supports a single edge-triggered shortcut rather than held-key repetition. The project's installed package is Input System 1.11.2; its API exposes `Keyboard.escapeKey` as a `KeyControl`, whose frame-edge `wasPressedThisFrame` is inherited from `ButtonControl`. [Keyboard API 1.11.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/api/UnityEngine.InputSystem.Keyboard.html) and [ButtonControl API 1.11.2](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/api/UnityEngine.InputSystem.Controls.ButtonControl.html).
- Unity documents `Application.Quit` as exiting the player and ignored in the Editor; it is intentionally not used because the user selected return-to-front-door behavior. [Unity Application.Quit](https://docs.unity3d.com/ScriptReference/Application.Quit.html).
- Unity's `PlayerPrefs.Save` guidance about occasional disk writes is not evidence for the game's `SaveSystem`; the project-owned `SaveSystem.Write` result is used for the explicit Save & Front Door action, and the menu stays open with `SAVE FAILED` if that write fails. Existing autosave paths remain untouched.

## Verification and limits

- CoreTests: `ALL TESTS PASSED` after adding the Escape component and correcting its `.meta` plus the version/ledger match.
- Unity-stub Editor/Player CompileCheck: 0 warnings, 0 errors. Test-ArtPipeline: `ART PIPELINE OK`. `publish_to_unity.py --verify` and `twin_desk.py --verify` pass.
- `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_orders.py`, `check_workspace.py`, `check_script_copies.py`, `check_one_source.py`, `check_project_files.py`, `check_build_version.py`, and `check_asmdefs.py` pass; PowerShell parse check passes for 22 files. `git diff --check` passes.
- Fresh-clone passes on the clean committed source. The official v172 ZIP was built from the clean commit, passed `check_bundle_shape.py` and read-only HANDOVER preflight, and was uploaded to the approved Drive `bundles/` folder. Its Drive name, parent, byte size, and available MD5 were rechecked against the local artifact. Original-project apply and Unity Play remain pending; no Unity Editor/runtime evidence is claimed.
- No screenshot/render or Unity runtime behavior is claimed from source inspection alone.
- User-side `check_menu_copy` remains **UNCHECKED**.
