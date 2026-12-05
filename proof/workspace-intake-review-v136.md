# Workspace budget, v136 handoff, and intake archive - 2026-11-25

## The corrected workspace measurement

The user is right: the platform Workspace panel is about **57.2 MB**, not 17.6 MB. My previous reply incorrectly treated the snapshot-budget gate's partial scope as the total Workspace size.

Measurements from this checkout:

- Full file-tree scan after the documentation-only commit: **60,268,758 bytes = 60.27 MB (decimal) / 57.48 MiB**, across **1,921 filesystem entries** (including Git metadata). The screenshot's Workspace panel shows **57.2 MB / 1.9K files** and still says **Updating**; both measurements are around 57 MB, while the panel refreshes.
- `python tools/check_workspace.py`: **17.6 MiB across 1,786 files**, PASS. This gate deliberately excludes `.git`, `.cache`, `.dotnet`, build/cache directories, and other snapshot-excluded paths; it is a snapshot-budget measure, not raw total Workspace usage.
- `.git` alone is about **41.55 MB** and 112 files, mostly packed Git history. It must not be removed: it is the project's history and the bundle workflow uses it.
- At the start of this correction, Git was on branch `front-end`, HEAD `e1e8679`, with 1,778 tracked files and clean status. This correction adds only documentation/archive records; no game code changed after source commit `6ce69c04`.
- No files were deleted during this check.

## File structure reviewed

Top-level project structure includes `art/`, `backend/`, `content/`, `docs/`, `google_drive/`, `handoff/`, `orders/`, `proof/`, `prototype/`, `scripts/`, `tools/`, `unity/`, and `uploads/`, plus Git metadata and project root instructions/configuration. The Unity project is `unity/`; `orders/HANDOVER.ps1` is the single apply/build/test launcher. Protected unrelated/personal material includes `google_drive/Resume`; `.arena-env`, `.cache`, `.dotnet`, tracked proofs, and source history were left untouched.

## User-supplied screenshots archived in Drive

All listed Drive sizes and MD5 hashes were checked against the local files. The local originals remain preserved.

| Workspace input | What it shows | Drive file | Drive ID | Size | MD5 |
|---|---|---|---|---:|---|
| `uploads/image-1.png` | Portrait clipboard/application-ID screen | `unversioned-intake-clipboard-page.png` | `1_tonU43qyfgT9yRQKIQo4WDK6zxKXncc` | 13,340 | `aabddbd0fad529c2cc1d2a2561c8b936` |
| `uploads/image-2.png` | Full desk/applicant/monitor screen | `unversioned-intake-desk-screen.png` | `124xz6H3kGDCqhh-Z00dvNGzXdYIbR9zF` | 45,640 | `8b24556ec2e20925dc60c2090a5ea550` |
| `uploads/image-3.png` | Workspace header about 142.8 MB; warning says 143.3 MB / 128 MB, 4,156 files, 60 unsaved | `workspace-budget-warning-143MB-60-unsaved.png` | `1V7ubYYn5PHuYk355qxZr4gDOkE5mbetd` | 32,412 | `a1e3ba9fb1688df8cf697ee401caa350` |
| `uploads/image-4.png` | Workspace warning says 142.6 MB / 128 MB, 4,221 files, 4 unsaved | `workspace-budget-warning-142MB-4-unsaved.png` | `1edGCAgqHnvDTKwYAvpl5cLeB_eR7fd7v` | 28,038 | `09395d729347d2be7ecdcf7653c136bc` |
| `uploads/image-5.png` | Current Workspace panel says 57.2 MB and 1.9K / 10K files | `workspace-current-57MB-1.9K-files.png` | `1S0TCyiAuf43b6-jbqJHnA89AzfIbSFvI` | 21,863 | `3d402f5e8f9b4d0091215c8716dac13b` |

The older 4-file and 60-file warnings do not reveal the paths of the omitted files. They are historical states and must not be confused with the current 57.2 MB / 1.9K screenshot.

## Existing v136 delivery

The official v136 bundle already exists in the approved Drive archive folder `HR-ZeroDay` (ID `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`): `HR-ZeroDay-bundle-v136.zip`, Drive ID `1G-e-4Wca-5wk6DewOTo2bmH-mxAVjRGO`, 49,480,307 bytes, SHA-256 `df79638584534e2866c1b1147a5d290d9636a360bffaac73261319496fedf1cd`. It is built from game-source commit `6ce69c04`; later workspace commits were documentation-only. The bundle's read-only `HANDOVER.ps1 -Check` and bundle shape/manifest were verified before the local ZIP was removed. No new game-code bundle was built for this workspace-size correction.

Unity Editor/Play, target-phone scaling/touch, and first-time-player review remain open. These screenshots and offline source renders are not Unity acceptance evidence.