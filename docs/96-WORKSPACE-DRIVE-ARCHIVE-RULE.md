# Workspace and Drive: working/archive boundary

**Effective:** 2026-11-25, based on the player's explicit approval of Drive as an archive and request to keep the active project workable in the workspace.

## Rule

Use **one active local Git working tree** for edits, tests, Unity import/build, and package generation. Use the player-approved Drive parent folder `v130.203-original-project-review` (`1fny-poVYyAEJV-DL7Yzn8pRJB5ozjfsZ`) to retain complete versioned bundles, reviewed evidence, and round notes. Drive is an archive and recovery source, not a mounted working tree. Continue creating subfolders within the approved parent, preserving current-delivery and prior-round separation.

The complete official bundle contains the source snapshot and history. Do not scatter thousands of duplicate tracked source files into Drive. Upload discrete readable research/evidence notes when helpful. Exclude credentials, environment files, personal files, caches, and generated build outputs.

## Verify-before-delete

1. Read/inspect the actual content before claiming a file was checked. For a Drive file, fetch/read the actual text or image; metadata, name, description, and previous notes do not count as a content check.
2. For bundles: build from a clean commit; run manifest, bundle-shape, archive-vs-tree publish, fresh-install, and HANDOVER gates. Record exact filename, Drive ID/link, size, and locally computed SHA-256.
3. Verify the Drive upload by ID, parent, name, size and available MD5; to claim SHA-256 of the stored bytes, download that exact ID and recompute SHA-256. Listing metadata alone is not byte verification.
4. Only after successful verification remove the local duplicate ZIP/evidence copy. Preserve the previous official bundle until its replacement is verified. Archive superseded deliveries under their round rather than mixing them with current delivery.
5. Keep the active source tree. Remove only known-rebuildable caches and confirmed duplicates; do not bulk-delete or blindly upload untracked files. Read/identify untracked material first and preserve unrelated personal files outside the project archive.
6. At cleanup, run `python tools/check_workspace.py`, inspect `git status --short`, and report raw workspace size in addition to the gate result. If a platform alert omits paths for unsaved files, state that exact paths cannot be identified from the alert rather than guessing.

## Current Drive layout

- Latest validation candidate: `v138-test-only` (`1ojoFKiZej20o19JnTTNZQytaxMkQQBQp`), inside the approved HR-ZeroDay archive. This is TEST ONLY / NOT RELEASE; it exists only to collect original-project Unity, Android-scale touch/overlap, and first-time-player evidence. Current bundle, readable A16 research note, and headless preview are in that folder; exact bundle ID/SHA-256/MD5/size are in the current round ledger/reply. The exact Drive ZIP bytes were downloaded and SHA-256 compared to the locally built artifact. Do not apply anything from `superseded-builds-and-notes` (`1F4JoC3koCPAqiDYc5TWRywz2rdb1h14-`).
- Last release delivery: `v134-current-delivery` (`17O4kzGmVIxEKK5voWPS_1TisPRCmLhc8`), retained as the latest approved production bundle.
- Superseded-build folder: `v134-superseded-builds` (`1G6WSs246vTX453ye89Th7e1q82tdYWbE`) retains superseded v134 ZIP attempts under explicit filenames for audit. Use only the bundle in the current-delivery folder; do not apply an item from the superseded folder.
- Previous round: `v133-previous-round` (`1U6wu1gd9HDIYoyuW-m_HG4OY4unp6CJZ`), formerly `v133-current-delivery`; it contains the v133 bundle and readable clipboard research note.
- Older archive: `v130.203-previous-round` (`1fLgNEsNX8ZO24rwi1HwqP2dPMjR0ui--`) with its v130.203 bundle, four screenshots, and review note.
- The workspace remains the active v134 A20 source tree; Drive is the verified archival copy, not the working tree.
