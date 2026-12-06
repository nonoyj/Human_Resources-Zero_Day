# v151 -- APPROVE/REJECT handled-stamp swing report

## Scope

The user requested a deeply researched, full physical stamp swing when APPROVE or REJECT is clicked. v151 adds a pair of compact palette-bound 40x56 handled-stamp sprites and replaces the overlay-only drop with a parent-pivot animation of the complete handle/block/die. It keeps the existing verdict decisions, scoring, labels, input routes, 74x24 hit rectangles, persistent verdict feedback, and debrief/completion lifecycle unchanged.

## Source/offline validation recorded for this revision

- `dotnet run -c Release --project tools/CoreTests` -- **ALL TESTS PASSED**. The new assertions cover anticipation, inward/downward travel, landing flat, squash, one follow-through, on-canvas silhouette at sampled times, unchanged verdict target dimensions/positions, both sprite choices, exact-once callback, cancellation, reduce-motion, routed approve action, and debrief's Unity-equivalent `OnDisable` boundary.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release` -- **0 warnings, 0 errors**.
- `pwsh -NoProfile -File scripts/Test-ArtPipeline.ps1` -- **ART PIPELINE OK**. Includes new handled-stamp art contract, manifest/publish SHA verification, point-filtered kit, sprite import metadata and existing desk/menu gates.
- `pwsh -NoProfile -File scripts/Test-Scripts.ps1` -- **All scripts healthy**.
- `python3 tools/check_csharp_locals.py` -- **0 duplicate local(s)**.
- `python3 tools/check_project_files.py` -- **11 XML project files load; 4 asmdefs parse**.
- `python3 tools/art/publish_to_unity.py --verify` -- **147 sprites SHA verified**.
- `python3 tools/comp/twin_desk.py --verify` -- **8 layers + 9 hotspots resolve**.
- Agent-side `python3 tools/check_menu_copy.py` -- **menu reference renders byte-identically** (`3e2c1aa6c9bd6b35` at 1x, `cc0a81e95ba4f5ce` at 3x). This is not the player's separate menu-copy review; keep that user-side gate **UNCHECKED** unless their HANDOVER says otherwise.
- Asked-for/evidence/phase/orders/scene binding/ASCII/workspace/HANDOVER/Powershell-syntax checks pass. User-side Apply/Unity runtime is not part of these results.

## Offline render evidence

`proof/v151-stamp-swing/approve-swing.gif` and `reject-swing.gif` plus endpoint/contact frames visualize the sampled motion over the existing offline HUD render. They demonstrate the proposed pose sequence and the stamp silhouettes only; they are not a Unity Editor capture, device/touch proof, or evidence of first-time-player comprehension.

## Research and implementation rationale

See `docs/stamp-swing-research.md` for the source-by-source findings. Manufacturer/practitioner guidance shaped a flat, even die contact and straight lift without rocking over the impression. W3C's interaction-motion guidance shaped a short, single, purposeful event and documented that the existing `reduceMotion` component path still is not wired to a player-facing/platform preference. The physical sprite anatomy and the anticipation/arc/contact/settle motion follow those findings.

## Delivery/runtime boundary

The official versioned ZIP and its Drive identity/hash are given in the user-facing HANDOVER. The original-project `C:\Users\User\HR-ZeroDay` Apply/build and Unity Play inspection of both verdict animations remain the next user-side validation. Do not describe the change as already applied or runtime-verified. Keep the prior v150 HANDOVER result distinct: v150 applied and passed source build/CoreTests, but did not contain v151's swing and left `check_menu_copy` UNCHECKED.
