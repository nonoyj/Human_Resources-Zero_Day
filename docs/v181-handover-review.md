# v181 original-project HANDOVER review

## User-supplied apply/build/test evidence

The user supplied the full `orders/HANDOVER.ps1` output for `C:\Users\User\HR-ZeroDay`.

- Bundle: `HR-ZeroDay-bundle-v181.zip`, 61,035,127 bytes, SHA-256 `01946874a3fa3943f7b93a4e5deb0df3d920c0d25c6c93a3f1eda0ad0d0c8504`.
- Read-only preflight: ZIP header/hash/version checks passed; bundle is v181; installed disk was v180.
- Before apply, the script verified the sibling snapshot `C:\Users\User\HR-ZeroDay.preapply-20261209-221201-111` (483 local files plus `.git`). It then reported discarding local changes while preserving that working copy's `.git`, adopted the bundled history, and applied the source.
- Applied result: all 2,016 files match the bundle manifest; clean `HEAD c026bbd` (714 commits); BuildVersion 181; working tree clean.
- Build: succeeded.
- CoreTests: `ALL TESTS PASSED`. Interview-specific assertions shown in the supplied output include approved clipboard-visible experience fields, no use of founding year, distinct informational interview controls, applicant-statement attribution, and no gameplay-clock mutation. The test's source assertion specifically requires the session tick to be suspended while the interview modal is open.
- Document gates passed: asks, asks-evidence, phase board, orders, ghosts and apply-fresh-install. `check_menu_copy` was explicitly **UNCHECKED** on the user's machine; do not mark it passed.
- The handover output contains no Unity Play screenshots/video, actual runtime UI review, or device evidence. Do not claim those checks are done.

## What to check next in the original Unity project

No re-apply, full handover, build or CoreTests rerun is needed based on the supplied log. In Unity, open the original project at `C:\Users\User\HR-ZeroDay\unity`, allow import to finish, press Play, and start/load a run with an active, un-stamped applicant whose clipboard-front employer and years are visibly populated.

1. On the normal applicant desk, inspect the visible clipboard front and note `Employer` and `YearsExperience`. Confirm the desk `INTERVIEW` target is separate from applicant taps and body-inspection hotspots.
2. Capture the desk before opening, then tap `INTERVIEW`. Expect a modal prompt using only those visible clipboard values: `How much experience does your application list with [Employer]?` It must be a question, not an accusation or proof claim. `ASK` and `CLOSE` should be available; unrelated desk/body actions should not activate through the modal.
3. Compare the displayed applicant/shift clock and decision resources before and after leaving the modal open for about 10 seconds. Expect the interview to be free and the session clock/state to remain unchanged; no save, time/resource/evidence/score/trust/security/hiring mutation should occur.
4. Tap `ASK`. Expect the response under `APPLICANT STATEMENT`, with the wording `It lists [YearsExperience] years with [Employer].` using only the values visible on the clipboard. Confirm no hidden-field reference, truth verdict, demeanor cue, or additional prompt appears; `ASK` should be gone after the single answer.
5. Close with `CLOSE`; repeat opening once and close with Escape. Confirm both paths return to the same active applicant and do not alter decision state. The supplied source test supports Escape closure; the actual Unity interaction still needs visual confirmation.
6. Review the line wrapping/readability and neutral tone in the actual Game view. Check that the desk action is visibly distinct, not overlapped, and that the answer is clearly a statement rather than proof.

Return two screenshots saved in the original project at `C:\Users\User\HR-ZeroDay\proof\v181-applicant-interview\`: `01-interview-prompt.png` (modal before ASK) and `02-applicant-statement.png` (after ASK). Also report the roughly 10-second clock/resource comparison and whether CLOSE/Escape worked. A video is optional; screenshots are enough for static presentation, but sequence/timing claims should be reported separately. Do not deliberately make a bad hiring decision just to test this informational feature.

## Current acceptance state

- Original project v181 apply, build, CoreTests and listed document gates: **USER-HANDOVER CONFIRMED PASS**.
- User-side `check_menu_copy`: **UNCHECKED**.
- Unity Play visual/tone/readability/interaction review: **PENDING**.
- Device behavior and first-time-player comprehension: **NOT TESTED**.

The dedicated action and approved one-prompt/one-answer copy remain separate from the five fixed letter-evidence classifications, after-hours speech, and A39. Hidden archetype, ground truth, tells, distractors, and the unverified `EmployerFounded` field remain excluded.
