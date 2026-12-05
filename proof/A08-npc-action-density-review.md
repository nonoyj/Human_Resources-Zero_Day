# A08 sparse, contextual NPC prototype review

## Scope and isolation

- Worktree: `/home/user/prototype-a08-npc`
- Branch: `prototype/a08-npc-action-density`
- Base: `94a486b`
- The protected `/home/user/HR-ZeroDay` project was not edited.
- User acceptance carried into this prototype: **one or two figures total across the entire walk**, not per floor; contextual, eerie silhouettes must remain distinguishable at the game view size.

## Implementation

- `WalkRules.cs` now limits people to a hard maximum of two for the whole building, leaves surplus roster entries untouched in run data, and chooses database, then server, then corridor fallback. The player's own desk floor stays empty.
- Anchors carry an action pose and facing. Database uses a low huddle beside archive cartons; server uses a kneeling repair lean; corridor fallback reaches toward corridor glass.
- `SweepPeople.cs` receives the anchor pose/facing in the live drawing call and paints the corresponding silhouette through the existing fixed-source lighting path.
- `WalkTests.cs` checks the 1-5 floor / 0-15 roster matrix, the two-person whole-building cap, the desk-floor vacancy, database/server priority, corridor fallback, distinct archive/server silhouette masks, and visible pixels from the real painter. These are internal regression safeguards, not player-facing files or steps.
- `DumpWalk.cs` is an offline preview helper; its extra player-position argument is only for staging review frames.

## Executed checks

- `dotnet run --project tools/CoreTests -c Release` - **452 PASS lines; `ALL TESTS PASSED`**.
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release` - **0 Warning(s), 0 Error(s)**.
- `pwsh -NoProfile -File scripts/Test-ArtPipeline.ps1` - **ART PIPELINE OK**; includes Unity-stub compile and CoreTests.
- `python tools/check_sweep_lighting.py` - PASS; lighting remains fixed-source and no actor-following halo was introduced.
- `python tools/art/publish_to_unity.py --verify` - PASS, 139 sprites hash-verified.
- `python tools/comp/twin_desk.py --verify` - PASS, 7 layers and 9 hotspots resolve.
- `python tools/check_csharp_locals.py` - `0 duplicate local(s)`.
- `python tools/check_project_files.py` - 7 project files and 4 asmdefs valid.
- `python tools/check_asks.py` / `python tools/check_asks_evidence.py` - PASS, 43 rows intact and evidence paths resolve.
- `python tools/check_phase_board.py` - PASS, eight phases and progress counts match.
- `python tools/check_menu_copy.py --require` - PASS, both committed menu references reproduced byte-for-byte (`3e2c1aa6c9bd6b35`, `cc0a81e95ba4f5ce`).
- `python tools/check_orders.py` - PASS, 15 order files intact.

## Offline visual evidence

The following three 480x270 PNGs were written by `DumpWalk` through the C# game's page, lighting, people, and strip painters, then visually inspected:

- [A08-npc-wall-check-preview.png](A08-npc-wall-check-preview.png) - one leaning figure reaching toward corridor glass; one person on this floor.
- [A08-npc-huddled-archive-preview.png](A08-npc-huddled-archive-preview.png) - one curled figure beside the archive cartons; one person on this floor.
- [A08-npc-server-repair-preview.png](A08-npc-server-repair-preview.png) - one kneeling figure reaching into a server rack; one person on this floor.

These previews show the selected poses and compositing offline. They are **not Unity Editor, Play-mode, device, or player-side runtime evidence**. The new density/poses still need review in a separate Unity copy if this prototype is promoted. No bundle was built and no GitHub push was made.
