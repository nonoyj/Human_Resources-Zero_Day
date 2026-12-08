# v170 test-only source archive -- verification record

**Classification:** source-validation candidate, not production approval, an applied build, or Unity runtime evidence.

## Candidate identity and checks

- BuildVersion: `170`; source commit is recorded by the bundle's included git history and manifest.
- Artifact name: `HR-ZeroDay-bundle-v170.zip`.
- CoreTests, Editor/Player Unity-stub Release builds, Art Pipeline, Test-Scripts, clean-clone checks, bundle shape, publish-tree equality, and read-only HANDOVER ZIP preflight passed. See `proof/v170-batch/source-gate-results.txt` for the source-gate summary.
- Offline painter PNGs in `proof/v170-batch/` are not Unity runtime/device evidence.

## Archive location

The test-only candidate and supporting materials are stored in the approved Drive `v170-test-only` folder under the authorized round archive. The live Drive listing is the source of truth for current IDs, checksums, sizes, and names. The current delivery's exact metadata and Drive listing verification are supplied in the user-facing handoff; Drive MD5/size matching is not an independent Drive-side SHA-256 calculation.

## Scope and outstanding checks

The candidate has not been applied to the original Unity project. No Unity Editor/Play, Android/device, first-player comprehension, or user-side `check_menu_copy` result is available. Keep the user-side menu-copy result **UNCHECKED**. Preserve all original-project backups. Any apply requires the user's separate authorization and the bundle's read-only HANDOVER preflight first. Do not describe this source archive as a release or runtime-verified build.
