# A09 + A10 v179 delivery checkpoint -- historical, 2026-11-25

**Do not apply this v179 artifact as the current candidate.** The working tree now has a BuildVersion 180 A09/A10 delta (seeded applicant composition, STEP OUT dispatch, and seeded answer-position rotation) recorded in `docs/v180-a09-applicant-a10-rotation.md`. v179 remains a valid historical Drive receipt, but does not contain those changes; no v180 ZIP or apply command exists yet.

## Delivery receipt

- Official bundle: `HR-ZeroDay-bundle-v179.zip`
- Source commit: `843f06a296a6` on `v179-a09-a10`; BuildVersion 179.
- Drive item: [HR-ZeroDay-bundle-v179.zip](https://drive.google.com/file/d/1FfGwXdw2fcn8b7pK4wnP39b7Fm77Bey0/view?usp=drivesdk), ID `1FfGwXdw2fcn8b7pK4wnP39b7Fm77Bey0`, parent folder `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`.
- Size: 60,707,793 bytes. SHA-256: `a8ddab88f9eeab00f9c591343a2f3037c11707e3ac5fbc9e396b535d1630cfbf`. MD5: `a2381d56729bc075c36a068665b42617`.
- Drive metadata was reread after upload: exact file ID/name, `application/zip`, parent, size and MD5 all match the local artifact. Local `check_bundle_shape.py` verified all 2,004 manifest files and Git history at `843f06a296a6`; the official `HANDOVER.ps1 -Check` verified ZIP header, BuildVersion 179, history and manifest entries without changing files.
- Research/status notes: [`v179-a10-evidence-puzzle.md`](https://docs.google.com/document/d/1znZr37bw1dFTBzBuxSC_Ds_HvyGMp6RB/edit?usp=drivesdk&ouid=109517899245681912409&rtpof=true&sd=true), ID `1znZr37bw1dFTBzBuxSC_Ds_HvyGMp6RB`, 6,516 bytes, MD5 `fc5dea0bf69f3365a0c8e6d6f9b18e6a`; [`v178-a09-step-out.md`](https://docs.google.com/document/d/1cTyWKTIfjT9Vyg5nRmGyfHohlsQ5z9Nn/edit?usp=drivesdk&ouid=109517899245681912409&rtpof=true&sd=true), ID `1cTyWKTIfjT9Vyg5nRmGyfHohlsQ5z9Nn`, 3,297 bytes, MD5 `70d8d8aec3b0bcfdc554929631586a3f`. Both were reread from Drive metadata; each name, parent, byte size and MD5 match the local file.
- Workspace duplicate cleanup: after those checks, the generated local ZIP was removed. The active repository, Git history, source, reports, proofs, user uploads, and unrelated research were preserved.

## Acceptance and evidence state

A09 retains the approved 480-minute day, 15-minute STEP OUT cost, one current-applicant visible-factual-profile clue, disabled unaffordable option while NEXT APPLICANT remains available, and save/resume persistence. A10 presents an untimed source-backed clue/glossary brief before START ALARM, then asks a family-specific reasoning question while retaining the existing 75-second alarm clock, response options, incident outcomes/prices, and 8-second Field Manual.

Agent-side verification: CoreTests `ALL TESTS PASSED`; Editor/Player Unity-stub builds succeeded with 0 warnings/errors; `Test-ArtPipeline.ps1` ended `ART PIPELINE OK`; PowerShell parsing passed for 22 scripts; publish/twin, fresh-clone, fresh-install, workspace, source, phase, asks/evidence, order, version, ASCII, and diff checks passed. Bundle shape and read-only HANDOVER checks passed. The clean-clone check was on commit `843f06a`.

Still outstanding: apply to the user's original `C:\Users\User\HR-ZeroDay`, Unity Editor Play/visual check, runtime save/resume and device checks, player comprehension, and user-side `check_menu_copy` (keep **UNCHECKED**). No local test is represented as Unity runtime evidence.

## PowerShell handover

First run only the read-only preflight and send back the complete `gate-v179-check.log`. Apply only after reviewing that preflight:

```powershell
$zip = "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v179.zip"
$repo = "$env:USERPROFILE\HR-ZeroDay"
$handover = Join-Path $repo 'orders\HANDOVER.ps1'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File $handover -Zip $zip -WorkingCopy $repo -Check 2>&1 | Tee-Object -FilePath (Join-Path $repo 'gate-v179-check.log')
```

After the preflight is confirmed, apply and run the bundle's own build and gates:

```powershell
$zip = "$env:USERPROFILE\Downloads\HR-ZeroDay-bundle-v179.zip"
$repo = "$env:USERPROFILE\HR-ZeroDay"
$handover = Join-Path $repo 'orders\HANDOVER.ps1'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File $handover -Zip $zip -WorkingCopy $repo 2>&1 | Tee-Object -FilePath (Join-Path $repo 'gate-v179.log')
```

Return the entire `gate-v179.log`, from the first `==> the bundle` section through the verdict. If it fails, include the complete log; do not rerun or manually apply. The handover applies and validates the bundle; it does not claim Unity runtime evidence or automatically push to an external Git remote.
