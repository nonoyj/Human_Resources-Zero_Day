# v170 test-only source bundle — delivery and verification receipt

**Classification:** test-only/source candidate, not production approval or Unity runtime evidence.

## Source and artifact identity

- Source commit before this receipt: `8126473` (v170 batch integrated).
- BuildVersion: `170`.
- Bundle: `HR-ZeroDay-bundle-v170.zip`.
- Bundle SHA-256: `727a9c4ff56469eb136e64b659cf1990b79a23551f608c9474b9479d21bbd031`.
- Bundle size: `53,972,043` bytes.
- Bundle MD5: `add366808a3d54ed3f1b686c4f2c8455`.

## Source/bundle gates

- CoreTests: `ALL TESTS PASSED`.
- Unity-stub Editor and Player Release builds: each 0 warnings/errors.
- Art Pipeline: `ART PIPELINE OK`; Test-Scripts: `All scripts healthy`.
- Fresh clone exported from `8126473`: 1,954 files / 18.3 MB; manifest, history, sprite/import/font/render checks passed.
- Bundle builder: clean tree, 1,954-file manifest, history bundle verified, sole `orders/HANDOVER.ps1`, all 24 bundled PowerShell files parse, bundle archive checks passed.
- `check_bundle_shape.py`: all 1,954 manifest hashes and history match.
- `check_publish.py`: archive is exactly the tree, 1,954 files.
- Read-only `orders/HANDOVER.ps1 -Check -Zip <bundle> -WorkingCopy /tmp/hr0d-v170-readonly-check`: bundle ZIP, SHA-256, version, history, branch, Apply-Bundle and manifest verified; ended at “check only — nothing has been changed.” The temporary destination did not exist; no project was modified.
- Agent-side menu-copy source reproduction passed. User-side `check_menu_copy` remains **UNCHECKED**.

## Approved Drive archive

Folder: `v170-test-only` — ID `1u73MWllI1ixlV-vOg9Dy-kAvKPN91yXT`, under approved parent `1fny-poVYyAEJV-DL7Yzn8pRJB5ozjfsZ`.

A Drive folder listing after upload returned eight expected files with exact names, parent folder, size and Drive MD5 values:

| File | Drive ID | Size | Drive MD5 |
|---|---|---:|---|
| `HR-ZeroDay-bundle-v170.zip` | `1zgYws_1CD91A5Ba_oiCCI6YXoY5WKA41` | 53,972,043 | `add366808a3d54ed3f1b686c4f2c8455` |
| `v170-proposed-batch-research.md` | `1GbYdhpB6zBMz0W1HU4KfkfTna9XAtuYx` | 15,517 | `004bd338f9eb2e60b4d9cf2135499064` |
| `v170-source-gate-results.txt` | `1nBZ2G2wPcZ0k7DL-IesLfKiCz-wpNrXJ` | 2,073 | `34d02e0f01df7a3d7c6d69b8e28464ba` |
| `v170-letter-preview.png` | `1-7UUMETphcuA1MtNEivoyfSX3AL8ScO6` | 7,316 | `0f756334180026612a80d24ba67ae31c` |
| `v170-help-preview.png` | `18cVmmGsWGCo1vst5U0AEnwq9E7Wz9UzX` | 7,893 | `5e91e435f97ca61e0b681b68fde10da8` |
| `v170-staff-preview.png` | `1VhprlEeUbY4Dtj0uyZe62w-d_rkBz0GG` | 6,996 | `9241bb151395b9893b8f03e5e8eba2fc` |
| `v170-inbox-preview.png` | `1Qy8HgxT7TCydGaG_KhwSZBqa_rAmtyzg` | 17,167 | `09f5867e78fddaec2c6d17445deb8416` |
| `v170-tutorial-preview.png` | `157tgwEnWqvHitXAntm36cd2xGAkFGd3D` | 12,526 | `0f0c90db4a4f3f0d4e6b0f199bcb5b32` |

Drive MD5/size matching confirms uploaded bytes at the metadata level; the ZIP's local SHA-256 is from the verified local artifact. No independent Drive-side SHA-256 download/recomputation was performed.

## Validation limits / next action

No original-project apply, Unity Editor/Play session, Android/device test, first-player comprehension review, or user-side menu-copy pass has occurred. Offline PNGs are source painter previews only. Preserve all original-project backups. The user's later review should use the bundle HANDOVER read-only preflight first and only apply if separately authorized. Do not describe this as a release or as runtime-verified.
