# Slow-burn identity investigation — v130.196

## Player-facing sequence

1. When an after-hours walk contains a substantive trace, the most severe trace supplies one short clue. The game saves the clue and carries it across the shift boundary.
2. On the following shift, the clue is available in the existing **ALERTS** panel. It points toward a second record but does not name or classify the presence.
3. After a later completed walk, the case advances once and the alert reports that the records corroborate an AI presence. A completed case does not advance again.

A quiet trace cannot start a case. The clue and stage are public save fields for the existing JSON save flow, so closing and resuming does not lose an open investigation. Both investigation notices have zero security-rating delta.

## Scope and limits

This is a separate narrative/state feature, not part of the v130.195 roaming update. It does not alter patrol routes, figure count, TALK/WATCH, or the existing floor/traces/request rules. The later event identifies an AI presence, not a named individual; no unsupported person name is invented. The new event sequence has not yet had its own Unity Play review.

## Source and gates

- Rules: `unity/Assets/Scripts/Core/Rules/IdentityInvestigation.cs`
- Saved state and event wiring: `SaveData.cs`, `DeskBootstrap.cs`
- Notices: `SecurityRating.cs` and the existing ALERTS panel
- Tests: `tools/CoreTests/IdentityInvestigationTests.cs`, `SaveResumeTests.cs`, `SecurityTests.cs`

`dotnet run --project tools/CoreTests -c Release` passes, including lead privacy, delayed reveal, zero rating delta, save/resume, atlas paintability, and existing regression gates. This is headless evidence only; review the clue on the next shift and its later corroboration in the original Unity project before treating runtime behavior as confirmed.
