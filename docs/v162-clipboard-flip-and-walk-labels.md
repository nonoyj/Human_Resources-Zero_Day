# v162 -- Clipboard binding flip and visible walk-control names

**State:** source batch, not applied to the player's original Unity project. The user supplied Unity screenshots of the existing role-skill clipboard and walk HUD, then approved continuation and requested both a page flip and restored right-side button text. Those screenshots show only static screens; they do not show animation in motion or device behavior.

## Requested acceptance criteria

1. Replace the clipboard sheet's horizontal slide/reveal with a recognizable flip around its existing left binding.
2. Restore visible CLOCK OUT and CHECK BOARD labels on their existing right-side walk controls.
3. Preserve the page/action routes, page-turn duration and lockout, close action, status-strip effects, INTERACT nameplate, and touch hit geometry.
4. Include the next versioned package and leave future batches as choices rather than silently broadening this implementation.

## Research and design decisions

### Clipboard page turn

The Unity Book Page Curl project documents a native Unity UI page-turn approach, explicit page-flip timing/frame configuration, and manual direction control. A separate page-flip transform analysis describes a two-stage turn (old face up to edge-on, then reverse face down), the cosine-projected apparent width, and a fold shadow near the crease. The sources support a page-turn visual rather than an x-position slide.

For this game's pixel-raster clipboard, importing a full-book package or converting the clipboard to a new canvas hierarchy would be disproportionate and would disturb established pointer routing. The implementation keeps the existing 0.42-second unscaled clock and reuses the current face painter. It places the destination face beneath the outgoing leaf, fixes the hinge at the existing left binding, scales the projected leaf width by `abs(cos(pi * progress))`, and changes to the destination face after the edge-on midpoint. A narrow moving fold shadow/highlight makes the turning edge legible. This is a lightweight raster page flip, not a deforming mesh or a physically simulated curl.

### Walk control names

Android's accessibility design guidance recommends useful, descriptive labels for interactive controls and warns that custom-drawn controls need deliberate accessibility semantics. The user specifically noted the visible text missing. The implementation restores concise visual names directly beneath the existing icons, rather than relying only on the effect key in the status strip. These visible pixels do **not** constitute Android TalkBack/Voice Access semantics; no accessibility-tree/device proof is claimed.

### Sources

- Dandarawy, *Unity3D Book Page Curl Wiki*: https://github.com/Dandarawy/UnityBookPageCurl/wiki
- Mark Pospesel, *Anatomy of a Page Flip Animation*: https://mpospese.com/2012/05/
- Android Developers, *Principles for improving app accessibility (Views)*: https://developer.android.com/guide/topics/ui/accessibility/views/principles-views

## Implementation map

- `unity/Assets/Scripts/Game/Desk/ClipboardPage.cs`: renders outgoing/destination faces to reusable buffers; draws the destination under the leaf; projects the leaf around x=150 (paper inset starts x=148) with cosine width; midpoint exposes the destination at edge-on; keeps the held object's controls and swing path.
- `unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs`: existing 0.42s unscaled turn clock and repeat-turn lockout are unchanged.
- `unity/Assets/Scripts/Game/Interaction/SweepView.cs`: prints CLOCK OUT and CHECK BOARD as two full-size 5x7 atlas rows on 33x16 plates in the lower half of their existing circles. Coordinates: CLOCK OUT plate x=349..381, y=179..194; CHECK BOARD x=426..458, y=87..102. Every plate pixel stays within the existing 48-page-pixel circular hit region (center/radius 365,186/24 and 442,94/24), so pressing the name still activates the original control. Circle centers/radii, hit geometry, INTERACT plate and status effects are unchanged.
- `tools/CoreTests/ClipboardTests.cs`: checks distinct outgoing/intermediate/incoming frames and exact edge-on/settled-target agreement, plus the live turn lockout and duration.
- `tools/CoreTests/WalkTests.cs`: invokes the shipped `PaintControlStrip` painter with the shipped glyph atlas and asserts actual CLOCK OUT/CHECK BOARD ink pixels; existing geometry and route assertions remain.
- `tools/UnityStubs/PageDump.cs`, `tools/CoreTests/DumpWalk.cs`: offline render tools invoke the same page/control painters for inspectable PNG output.
- Menu art/palette and shared menu generator were not changed.

## Validation and evidence status

- `dotnet run --project tools/CoreTests -c Release`: **PASS -- ALL TESTS PASSED**. The new rendered-frame gate checks that the midpoint is exactly the destination face and that the settled end matches the target sheet. The walk regression calls the shipped painter and counts actual atlas-ink pixels for both labels.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: **PASS**, 0 warnings / 0 errors.
- `dotnet build tools/UnityStubs/CompileCheckPlayer.csproj -c Release`: **PASS**, 0 warnings / 0 errors.
- `scripts/Test-ArtPipeline.ps1`: **PASS -- ART PIPELINE OK**. `scripts/Test-Scripts.ps1`: **PASS -- All scripts healthy**.
- `tools/check_ascii.py`, `check_csharp_locals.py`, `check_project_files.py`, `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_ghosts.py`, `check_handover.py`, `check_powershell_syntax.py`, `check_apply_fresh_install.py`, `publish_to_unity.py --verify`, and `twin_desk.py --verify`: **PASS**. `verify_fresh_clone.py`: **PASS** on clean source commit `f86bdf8`. The ASCII check normalized punctuation in the v161 memo and ledger so the repository's Windows PowerShell gate can parse all tracked docs; no gameplay/art data changed.
- Offline Unity-painter outputs: `proof/v162-clipboard-flip/turn-cycle-offline.gif` and the 0/10/25/40/50/60/75/90/100 PNG frames; walk painter output: `proof/v162-walk-labels/walk-hud.png`. These are code-path/offline render proofs, not Unity Editor evidence.
- During the first offline PageDump restore, NuGet reported existing NU1902/NU1903 advisories for the PageDump project's `SixLabors.ImageSharp` 3.1.5 dependency; this batch did not change that diagnostic-only dependency. The game source compiles/tests pass; this note does not reclassify those package advisories as runtime proof.
- Original-project Unity Play, Android/device scale, safe-area, and screen-reader behavior remain unverified. The user-supplied screenshots show the static prior state only, not the animation. User-side menu-copy review remains **UNCHECKED** unless the user's own HANDOVER explicitly reports a pass.

## PowerShell handover

Save the official `HR-ZeroDay-bundle-v162.zip` in Downloads. From `C:\Users\User\HR-ZeroDay`, run the read-only check first, inspect its log, then apply only if the preflight reports the expected v162 ZIP and project path. The commands below capture the complete tool output in logs in the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\orders\HANDOVER.ps1 -Check -Zip "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v162.zip" 2>&1 | Tee-Object -FilePath .\gate-v162-check.log
powershell -NoProfile -ExecutionPolicy Bypass -File .\orders\HANDOVER.ps1 -Zip "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v162.zip" 2>&1 | Tee-Object -FilePath .\gate-v162.log
```

Send the entire `gate-v162.log` (from `==> the bundle` through the verdict), including any `[ok]` lines. Also report the read-only preflight log. If there are failures, send the whole log so the build number and prior working-copy snapshot remain visible.

## Delivery identity and verification

- Source commit: `f86bdf80a23a` (`feat(ui): flip clipboard and label walk controls`). The archive was built from the clean committed tree; manifest and embedded `main` history resolve to this commit.
- Official ZIP: `HR-ZeroDay-bundle-v162.zip`, **53,592,899 bytes**, local SHA-256 `2be8a53629cbe903ca7a37a595cd8bda23555c978d354422b6bfb9c19b0f80f5`, local MD5 `b9c7ba19ddcf63f1908fd550ae760927`.
- Drive file: [HR-ZeroDay-bundle-v162.zip](https://drive.google.com/file/d/1x0HKpMIB23u9rpiTyTHTffbOr_8gSF3c/view?usp=drivesdk), ID `1x0HKpMIB23u9rpiTyTHTffbOr_8gSF3c`, parent `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`. A fresh metadata read verified exact name, ZIP MIME type, parent, byte size and Drive MD5; the Drive MD5 matches the locally computed MD5. The archive also passes `check_bundle_shape.py` (1,926 manifest files, all hashes match; history matches source commit) and read-only `HANDOVER.ps1 -Check`.
- Drive exposes MD5 metadata here; the archive was not downloaded back for an independent SHA-256 recomputation. The local SHA-256 is the handover identity; the matching Drive MD5/size/parent verifies the uploaded object to the available metadata level.

The hash is recorded outside the ZIP itself because embedding a ZIP's own hash would change that hash.
- Source render output is offline evidence only. It does not prove Unity Editor Play, the animation as perceived in the original project, Android/device scale, safe areas, or screen-reader behavior.

## Next validation requested from the player

Apply v162 only to `C:\Users\User\HR-ZeroDay`, then in Unity Play open the role-skill clipboard sheet, turn forward and backward, and check that the old page narrows to the left binding, passes edge-on, and reveals the new face; then open the walk HUD and confirm both labels are visible while the existing icons still tap CLOCK OUT / CHECK and INTERACT remains unchanged. Return the full v162 HANDOVER log and screenshots or a short capture showing the turn in motion and the walk HUD. Do not repeat v161 apply/build/tests.
