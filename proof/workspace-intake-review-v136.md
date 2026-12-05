# Workspace budget and intake image archive — 2026-11-25

This note records the four untracked intake images that were present in `/home/user/uploads/` and archived into the project Drive folder `HR-ZeroDay` (folder ID `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`). Each Drive MD5 and byte size was compared with the local file; all four local originals remain preserved.

## User-supplied images

| Workspace input | What it shows | Version / evidence limit | Drive file | Drive ID | Size | MD5 |
|---|---|---|---|---|---:|---|
| `uploads/image-1.png` | Portrait clipboard/application-ID overlay, applicant face image, and LOWER/CLOSE controls | Unversioned; do not treat as v136 Unity acceptance evidence | `unversioned-intake-clipboard-page.png` | `1_tonU43qyfgT9yRQKIQo4WDK6zxKXncc` | 13,340 | `aabddbd0fad529c2cc1d2a2561c8b936` |
| `uploads/image-2.png` | Full desk with applicant, monitor, and decision controls | Unversioned; do not treat as v136 Unity acceptance evidence | `unversioned-intake-desk-screen.png` | `124xz6H3kGDCqhh-Z00dvNGzXdYIbR9zF` | 45,640 | `8b24556ec2e20925dc60c2090a5ea550` |
| `uploads/image-3.png` | Workspace header reads about 142.8 MB; warning says this session created 143.3 MB / 128 MB across 4,156 files, 60 files not saved | The differing header/toast figures are both recorded; it does not reveal which 60 files were omitted | `workspace-budget-warning-143MB-60-unsaved.png` | `1V7ubYYn5PHuYk355qxZr4gDOkE5mbetd` | 32,412 | `a1e3ba9fb1688df8cf697ee401caa350` |
| `uploads/image-4.png` | Workspace warning: 142.6 MB / 128 MB, 4,221 files, 4 files not saved | It does not reveal which 4 files were omitted | `workspace-budget-warning-142MB-4-unsaved.png` | `1edGCAgqHnvDTKwYAvpl5cLeB_eR7fd7v` | 28,038 | `09395d729347d2be7ecdcf7653c136bc` |

## Current workspace checks

- Earlier in the review, with the four image copies still present and before this new record was added, `python tools/check_workspace.py` reported `workspace: 17.6 MB across 1,784 files (budget 128 MB / 10,000 files)` and `PASS: comfortably inside the budget`. The four small screenshots remain locally preserved.
- Repo HEAD: `6ce69c04` (`front-end`); 1,777 tracked files; zero untracked non-ignored files; clean Git status.
- The authoritative current v136 source snapshot is the verified official bundle in the same Drive folder: `HR-ZeroDay-bundle-v136.zip`, Drive ID `1G-e-4Wca-5wk6DewOTo2bmH-mxAVjRGO`, 49,480,307 bytes, local pre-cleanup SHA-256 `df79638584534e2866c1b1147a5d290d9636a360bffaac73261319496fedf1cd`. Agent-side bundle shape and HANDOVER read-only checks passed before the local zip was removed.
- Remaining Unity/device-scale and first-time-player acceptance is open. Offline painter renders and unversioned intake screenshots are not substitutes for current-v136 runtime review.

## Archive boundary

The complete tracked source tree/history and tracked proofs are in the official bundle; they should not be duplicated as thousands of loose Drive files. `.arena-env`, `.cache`, `.dotnet` (including local certificate-store data), the unrelated personal `google_drive/Resume`, and reusable `proof/dumpmail` helper material are not blindly uploaded or deleted. Drive is an archive, not a mounted checkout; source editing/build/tests still require the active workspace clone.