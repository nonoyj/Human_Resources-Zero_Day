# v180 original-project HANDOVER review

**Continuation note (updated after user HANDOVER):** This file remains the historical v180 apply/verification record. The user later supplied the v181 HANDOVER confirming the separate applicant-interview batch applied to the original project at clean HEAD `c026bbd`, with BuildVersion 181, successful build and CoreTests. `check_menu_copy` remained UNCHECKED and no v181 Unity Play/runtime capture was supplied. See `docs/v181-handover-review.md`. The numbered follow-up items below are historical for v180 and should not be treated as proof of v181 behavior.

## User-reported apply and build evidence

The user supplied the full `orders/HANDOVER.ps1` output for `C:\Users\User\HR-ZeroDay`.

- Read-only preflight: ZIP `HR-ZeroDay-bundle-v180.zip`, 60,745,040 bytes, SHA-256 `65c8e7414225e7390384c84400b18f4506ee5f3bbf540db4c323bdfe1f4bc505`; bundle BuildVersion 180, installed disk was v179.
- Apply: successful. Verified pre-apply sibling snapshot: `C:\Users\User\HR-ZeroDay.preapply-20261209-211207-233` (483 local files plus `.git`).
- Applied tree: all 2,007 files match the bundle manifest; clean HEAD `17782d8` (713 commits); BuildVersion 180; origin URL preserved by the apply script.
- Build: succeeded, 0 warnings, 0 errors.
- CoreTests: `ALL TESTS PASSED`, including A09 composition, STEP OUT action dispatch, A10 answer position rotation, and the v180 controlled three-AI-hire ending rule regression.
- Document gates: asks, evidence, phase board, orders, ghosts, and apply-fresh-install passed. `check_menu_copy` was explicitly reported **UNCHECKED** because it was skipped on the user's machine.

This HANDOVER verifies apply, build, C# tests and listed document gates; its transcript itself contains no Play screenshots or state dump. The user subsequently supplied one Unity screenshot showing the STEP OUT/evidence applicant surface, applicant profile text, and the `STEP OUT -15M / LEFT 465M` status. This is limited visual evidence only; without a before-state or interaction capture it does not prove the 15-minute delta, one-use behavior, disabled-at-0-14 state, or save/resume. It is retained locally at `proof/v180-original-project/v180-stepout-applicant-record-runtime-2026-11-25.png` and in Drive as `v180-stepout-applicant-record-runtime-2026-11-25.png`, ID `18IyGSNu3GZWUPuhZft1ts4XI_8Bfm8h1`, 119,810 bytes, MD5 `11af451cb00ae0500571528d2c8a7905`, SHA-256 `a067ae6224598a6a5f2132de84d275621b96f33770d03520ab42f9897903d783`. No roster dump, other incident-card captures, ending presentation, save/resume proof, device evidence, or first-player comprehension evidence has been supplied.

## Git push result and confirmed correction

The first user push reported that local branch `main` had no upstream. A retry from prompt `C:\Users\User>` failed `src refspec main does not match any`, indicating that invocation did not resolve a local `main` ref in its repository context. The user then ran read-only diagnostics from the correct project folder; they confirm root `C:/Users/User/HR-ZeroDay`, clean branch summary `## main`, current branch `main`, and HEAD `17782d8` (`v180: finish seeded A09 and A10 source candidate`). The origin URL is the expected GitHub repository. Thus `main` does exist in the correct checkout; the earlier refspec failure was context-specific, and the no-upstream form is appropriate from this confirmed project root.

The user's push from the confirmed project successfully sent objects but GitHub rejected the branch update with `GH007: Your push would publish a private email address`. Thus the upstream was not established and remote `main` was not advanced. Local `17782d8` is authored/committed as `June0904 <<YOUR_GITHUB_NOREPLY_ADDRESS>>`. Read-only `git ls-remote --heads origin main` from the agent workspace returned `d61f01d5eeb02782cebdeee1fe183dd67ac4ff10`, the parent of `17782d8`; no remote write succeeded.

Recommended fix: use the account-specific GitHub noreply email from Settings > Emails, configure it **repo-locally**, amend only the unpublished commit metadata (the code/tree stays the same), verify, then push:

```powershell
Set-Location 'C:\Users\User\HR-ZeroDay'
git config --local user.name 'June0904'
git config --local user.email '<YOUR_GITHUB_NOREPLY_ADDRESS>'
git commit --amend --no-edit --reset-author
git show -s --format='commit=%h%nsubject=%s%nauthor=%an <%ae>%ncommitter=%cn <%ce>' HEAD
git push --set-upstream origin main
```

Replace the placeholder on the user's machine; do not post the noreply address in chat. Verify the author/committer output uses `June0904` and that exact noreply address before pushing. This changes the unpushed commit ID, not the applied source tree. Do not disable privacy or force-push. If the amended push is rejected because remote changed, stop and return the full output.

## Screenshot review and applicant-conversation question

The screenshot is now in Drive and retained in the repo proof path above. It confirms the visible STEP OUT/evidence-record surface and the `-15M / LEFT 465M` label. It does not show a before/after state or interaction trace, so it is not enough to attest the deduction or one-use/persistence behaviors.

A source audit found **no applicant interview dialogue-choice system** in the current v180 build. Applicants have randomized, seeded personal/application fields and situation-specific tells; `LetterFlags.Build(ApplicantRecord, letterBody)` offers five fixed evidence-classification choices whose truth state depends on the generated letter. That is evidence selection, not conversational Q&A. The only speech-bubble dialogue found is in the after-hours sweep: human interaction returns the same generic line, and AI watching uses a fixed line (`WalkRules.Act`, rendered by `SweepView`). A10 incident choices are the existing three responses with seeded position rotation, not applicant-specific conversation. If desired, context-aware interview Q&A would be a new batch; it is not part of v180 and is not claimed as implemented.

## Current next steps

1. Apply the repo-local noreply commit-metadata fix above, verify it with `git show`, push, and send the full output. No successful push is yet established.
2. In the original Unity project, run the v180 acceptance items in `docs/v180-a09-applicant-a10-rotation.md`: STEP OUT once/disabled state/save-resume; same-seed and different-seed rosters; third-AI hire ending; and each incident's answer order, untimed brief, 1:15 alarm and Field Manual cost.
3. Return screenshots/state dumps in `C:\Users\User\HR-ZeroDay\proof\v180-original-project\`. Keep `check_menu_copy` **UNCHECKED** unless the user's gate output reports a pass.

A39 remains separate until its gameplay caller is defined. No code, scoring, economics, timer, audio, or choice text changes were made in response to this HANDOVER.