# Current project handoff

This is the current source/status summary. For first-time setup and run steps, start with [README.md](README.md).

## Project snapshot

- Project: Human Resources: Zero Day, a Unity cybersecurity-awareness game.
- Source baseline: v184, including the read-only Security guide in the Field Manual.
- Unity project: `unity/`; authored content and artwork: `content/` and `art/kit/`.
- Supporting code and checks: `tools/`, `scripts/`, `backend/`, and `prototype/`.

## Current verification boundary

The original-project v184 HANDOVER supplied by the user reports an exact 2,025-file apply, clean source HEAD `18653e0`, BuildVersion 184, successful .NET build and CoreTests. These are user-supplied handover results, not a new build performed in this workspace.

- P6 remains 2/8.
- `check_menu_copy` remains **UNCHECKED**.
- Current Android installation/launch and the three-profile device QA matrix are not established here.
- The user-reported debug APK metadata is not independent build or device evidence.
- This is a development source project, not a store-ready release. Release signing, AAB and store submission are out of scope.

## Source of truth

- [Asked-for list and evidence](docs/95-THE-ASKED-FOR-LIST.md) is the authoritative task ledger.
- [Phase board](orders/05-phases.md) is the authoritative eight-phase progress board.
- [Project ledger](docs/92-THE-LEDGER.md) records decisions, completion and open work.
- [v184 handover review](docs/v184-handover-review.md) records the user-supplied apply/build evidence and its limits.

Older root-level handoff, task-board and research snapshots are preserved under `handoff/archive/legacy-root-docs/`; they are historical records, not current instructions.
