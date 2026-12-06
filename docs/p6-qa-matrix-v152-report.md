# v152 report -- P6 QA-matrix foundation

## WHERE WE ARE

**P6 -- Ship, 2/8.** This batch prepares the screen-shape QA instrument; it does not pass or close the P6 QA step.

## What changed

- Added `docs/p6-qa-matrix-v152.md`: reference profiles for 16:9 (1920x1080), 20:9 (2000x900), and 4:3 (1600x1200); expected rendered 480x270 canvas rectangles; and an original-project manual matrix covering offline launch, landscape/orientation lock, safe area, verdict acknowledgement, page controls, readability, first-time-player clarity, and memory/background resume.
- Added `p6_reference_viewport_profiles_round_trip` in `tools/CoreTests/InputPathTests.cs`, which checks each profile's camera-projected canvas rectangle and pointer coordinate round trips.
- Bumped `RuntimeStateDump.BuildVersion` to 152 and updated the ledger, P6 step description, and A28 status. A28 is partly progressed; the P6 QA checkbox remains open and the phase stays at 2/8.
- Fixed the ASCII-gate violations in two existing v151 research/report notes using the repository's prescribed replacements; this was required for the full art-pipeline gate to pass.
- No gameplay, art, touch geometry, scoring, rewards, pacing, Android signing, or store assets changed. Inspect/pacing reward remains awaiting approval.

## Why these profiles and checks

The ratios are test profiles, not device-model claims. The 480x270 canvas geometry and camera letterbox behavior already exist in `GameInputRouter`; the selected resolutions produce exact, centered expected rectangles and exercise width- and height-limited contain behavior. The added test ties drawing geometry to pointer conversion at corners and interior samples; it is an offline CPU/stub regression only.

Unity's `Screen.safeArea` is in screen pixels with a bottom-left origin. Unity 6.3 documentation says Android 15/API 35 renders into cutouts and `Screen.safeArea` excludes them; this makes device-reported safe-area capture necessary and means the current aspect-ratio test cannot establish cutout compliance. Android's accessibility guidance recommends touch targets of at least 48x48 dp; actual device DPI and the shipped target's measured size must be recorded before comparing it with the game's logical 480x270 coordinates. No hitbox expansion is included here.

## Gate results and limits

Passed:

- `python3 tools/check_asks.py` -- 43 asked-for rows intact.
- `python3 tools/check_asks_evidence.py` -- 43 rows, evidence references exist.
- `python3 tools/check_phase_board.py` -- eight phases; P6 remains 2/8.
- `python3 tools/check_build_version.py` -- game stamp and ledger both v152.
- `python3 tools/check_project_files.py` -- 5 XML project files and 4 asmdefs valid.
- `python3 tools/check_csharp_locals.py` -- 0 duplicate locals.
- `dotnet run --project tools/CoreTests -c Release` -- `ALL TESTS PASSED`, including the new three-profile regression.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release` -- 0 warnings, 0 errors.
- `pwsh -NoProfile -File scripts/Test-ArtPipeline.ps1` -- `ART PIPELINE OK` after correcting pre-existing non-ASCII characters in two v151 notes.
- `pwsh -NoProfile -File scripts/Test-Scripts.ps1` -- `All scripts healthy.`
- `python3 tools/art/publish_to_unity.py --verify` -- 147 sprites and data mirror SHA verified; `python3 tools/comp/twin_desk.py --verify` -- 8 layers and 9 hotspots resolve.
- `python3 tools/check_handover.py`, `python3 tools/check_script_copies.py`, `python3 tools/check_one_source.py`, `python3 tools/check_powershell_syntax.py`, `python3 tools/check_orders.py`, `python3 tools/check_ghosts.py`, and `git diff --check` -- passed.
- Independent Python arithmetic reproduced the three centered contain rectangles and five sample pointer round trips per profile. This supplements, but does not replace, the C# test.

The repo's tool bootstrap initially hit the 1 GB `/tmp` tmpfs limit while expanding the SDK. Setting `TMPDIR` under the excluded `$HOME/.cache` directory succeeded; no toolchain files are in the project tree. **Still not run:** Unity Editor, Android device/emulator, low-memory test, safe-area/cutout run, and first-time-player session. These are not implied by the source/offline gates.

## HANDOVER

Download the official `HR-ZeroDay-bundle-v152.zip` from the Drive link in the delivery message to `Downloads`. Run the repository's single HANDOVER launcher in two stages. First, read-only:

```powershell
& "$env:USERPROFILE\HR-ZeroDay\orders\HANDOVER.ps1" -Zip "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v152.zip" -Check
```

After reviewing that output, apply/build/run:

```powershell
& "$env:USERPROFILE\HR-ZeroDay\orders\HANDOVER.ps1" -Zip "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v152.zip"
```

The delivery message carries the specific ZIP size, SHA-256, and Drive verification metadata.

## Player evidence needed to close QA

Apply v152 to the original project using the official handover, run its build and gates, then execute the manual matrix on actual devices or clearly mark unavailable profiles NOT RUN. Return the entire HANDOVER output, including pass/fail lines, plus device models/OS/resolution/DPI, safe-area values, captures/clips, and the first-time-player task notes. `check_menu_copy` stays UNCHECKED until the user's own HANDOVER says it passed. The current repository ledger still has earlier versions' Unity/runtime tasks open; v152 does not retroactively close them.

## References

- Unity 6.3 LTS, `Screen.safeArea`: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen-safeArea.html
- Android Developers, "Make apps more accessible": https://developer.android.com/guide/topics/ui/accessibility/apps
- Project behavior/tests: `unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs`, `tools/CoreTests/InputPathTests.cs`, `orders/10-interface-standard.md`.
