# v161 candidate -- walk HUD text simplification and controls / analytics answer

**State:** Source candidate v161, combined with the user-approved role-skill / clipboard task-sheet and page-turn implementation. BuildVersion is 161 and the repository ledger agrees. The official bundle and anonymous Drive integrity verification are reported in the delivery handoff; this note does not claim Unity/device runtime validation or release approval.

## Screenshot crops: what those controls are

- `MON / PRE / TEM / REF / SIG` are tabs for the five checks when reviewing a letter: **money/fees**, **pressure/deadline**, **template or another person's letter**, **reference mismatch**, and **signature/contact details missing**. These are letter-flag categories (`PaperFlag`), not movement or inventory controls.
- `MEDIA / DOCS / IMPERSON / COERCION / SOCIAL / INSUFF.` are the six evidence-reason choices (`EvidenceCategory`). They mean suspicious synthetic media/photo or voice; document mismatch; impersonation/ID or referee; coercion/letter pressure; social engineering/authority or fast-track; and insufficient evidence / no tell identified yet. `HelpPage` provides the user-facing explanations; `EvidenceReasonCopy` provides the canonical category labels.

## Implemented candidate change

Removed the `MOVE` joystick caption and the `CLOCK OUT` / `CHECK BOARD` words from the two non-action round controls. The player-facing effect key remains in the status strip (`CLOCK OUT: END WALK CHECK BOARD: READ STATUS`), and the existing `INTERACT` nameplate remains attached to the action control. The repaint retains the existing stick and circle artwork, centers, target radii, hit layout, control-routing methods, movement/action semantics, reach, timing, scoring and ownership. The offline walk composer was adjusted to mirror this textless presentation.

## Cross-device choice collection -- source-trace result

**The Unity game client currently does not emit or transmit choices, but the repository does contain a working backend ingestion/storage path.** `unity/Assets/Scripts/Core/Analytics/AnalyticsEvents.cs` defines event names/payload models; repository-wide C# search finds no client callers, analytics service/outbox, or network sender. Consent (`consentDecided`, `consentGranted`, `consentVersion`) is saved locally by `SaveSystem` / `DeskBootstrap.ApplyConsent` and is not wired to gate a client upload. On the server side, `backend/app/main.py` accepts a run with UUID `deviceKey` + `runId`, accepts typed event payloads at `/v1/runs/{run_id}/events`, and stores each event under that run; `backend/app/db.py` stores `device_key` on the run and events reference the run. That supports joining multiple runs submitted with the same device key (the documented design intends a random per-install key), but there is no account/person identifier or cross-device identity resolution in the schema. Two devices using separate keys therefore remain separate; the backend does not establish that they belong to one person. The server validates the key's UUID shape, not that it was randomly generated or unique to a physical installation.

The backend's `/v1/research/export` currently returns aggregate **event-type counts** subject to `minCell`; event payloads, including decision choices, are retained in `run_events` and are not included in that aggregate response. The `/v1/devices/{device_key}` purge implementation deletes that device key's runs and their events, protected by the content key. The event-ingestion route itself does not check consent, so consent enforcement would have to occur in a client that sends events; that client wiring is absent here. Code proves the backend can accept/store events, not that any deployed server has received real player traffic. The Unity client source shows no current telemetry collection/transmission; backend storage can correlate submitted runs per device key, not across distinct devices/persons.

## 2-3 sentence project description

HR//0D is a narrative cybersecurity-awareness game in which players screen applicants, inspect documents and identity clues, respond to workplace messages, and walk the office after a shift to investigate what changed. Its experience is built around careful observation and consequential choices rather than reflex combat, helping players practice spotting impersonation, document inconsistencies, coercion, social engineering, and synthetic media without treating any single clue as proof.

## Research applied

Apple's [Human Interface Guidelines -- Buttons](https://developer.apple.com/design/human-interface-guidelines/buttons) emphasizes that controls should communicate their purpose and favors familiar symbols or concise verb-led text when text is useful. Material Design 3's [Icon buttons accessibility](https://m3.material.io/components/icon-buttons/accessibility) says icon-only controls need a clear action/accessibility meaning and recommends adequate targets; the project therefore removes redundant button-face words only because the existing status strip continues to state both effects, while the action control retains `INTERACT`. Material's 48dp guidance cannot be established from this project's 48-page-pixel target dimensions without device-scale validation.

## Validation / delivery boundary

- `python3 tools/comp/preview_sweep.py --check`: PASS (walk layouts for 1/2/3 hires, artwork present, raster render succeeds).
- `git diff --check`, `python tools/check_asks.py`, `python tools/art/publish_to_unity.py --verify`, and `python tools/comp/twin_desk.py --verify`: PASS.
- `dotnet run --project tools/CoreTests -c Release`: PASS (`ALL TESTS PASSED`), including role-skill, clipboard turn and walk-control regressions.
- Unity-stub Editor and Player compile checks: PASS, 0 warnings / 0 errors. `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`.
- Backend contract tests and deployment remain unverified; the prior test collection was blocked because FastAPI was not installed (`ModuleNotFoundError: fastapi`). No backend runtime traffic or deployment was tested.
- No Unity Editor Play/device/safe-area/two-thumb/first-time-player evidence was produced. `check_menu_copy` remains **UNCHECKED**.
- The official ZIP is a committed-tree source candidate, not a release approval. Its archive/Drive integrity checks are documented in the delivery handoff; Unity Editor Play/device/safe-area/two-thumb/first-time-player review and original-project apply remain outstanding.
