# v181 applicant interview dialogue -- source implementation report

**Status:** v181 applied to the original project per user HANDOVER (2,016 manifest-matched files, clean HEAD `c026bbd`, BuildVersion 181, build and CoreTests pass). Original Unity Play review remains pending.

## What I did

Implemented the approved minimal applicant-interview interaction in the original project source tree:

- Added a dedicated desk `INTERVIEW` object, separate from applicant/body inspection hotspots.
- Opening it shows a modal page with one prompt, an `ASK` control, and `CLOSE`; after asking, the prompt is followed by the response and `ASK` disappears. The response is explicitly labeled `APPLICANT STATEMENT`.
- Authored starter copy:
  - Player: "How much experience does your application list with [Employer]?"
  - Applicant: "It lists [YearsExperience] years with [Employer]."
- Both fields are on the inspected clipboard front. The UI does not read or mention `EmployerFounded` because player visibility of that field was not verified.
- The interview is free: no decision/evidence/score/trust/security/hiring mutation; the session clock is suspended while the modal is open. The panel closes with `CLOSE` or Escape.
- Kept the feature separate from the five fixed letter-evidence classifications, after-hours speech, and A39. No hidden archetype, ground truth, tells, or distractors are exposed.
- Added CoreTests for approved copy, visible-field boundaries, attribution, prompt one-shot behavior, HUD ownership/action gates and no-cost clock suspension.
- Updated the build identifier and ledger to v181. Updated A48's tracker status and current handover notes.
- Rechecked Google Drive's MUSIC/DIALOGUE/VFX folder inventories and compared their names/Drive MD5 metadata with the original project tree. The audit records that music and new dialogue files are not integrated; the nine Drive SFX hashes differ from current source. No audio was listened to, imported, or changed.
- Normalized punctuation in the audio metadata note to ASCII so the repository's PowerShell-compatibility source gate passes; no audio content or conclusions changed.

## What you did

You approved the dedicated desk INTERVIEW action, no gameplay cost, and this neutral first prompt/reply. You required player-visible evidence only, a statement rather than proof, separation from letter classifications/after-hours dialogue/A39, and no implementation claim beyond verified evidence.

## What to expect

Source/stub checks completed in this workspace:

- `dotnet run --project tools/CoreTests` -- `ALL TESTS PASSED`.
- Editor and Player Unity-stub builds -- 0 warnings and 0 errors each.
- `check_asks.py`, `check_asks_evidence.py`, phase/orders/build-version gates, source structure checks, and `git diff --check` pass.
- Agent-side `python3 tools/check_menu_copy.py --require` reproduces the two committed menu references. This does not change the user-side `check_menu_copy` state, which remains **UNCHECKED**.

The user-supplied original-project HANDOVER confirms the v181 apply, build, CoreTests, and listed document gates. The same output explicitly leaves user-side `check_menu_copy` **UNCHECKED**. The transcript does not establish Unity Play appearance, actual interaction, device behavior, tone, or readability. The UI uses the project's uppercase monitor-font presentation; see `docs/v181-handover-review.md` for the exact next runtime checks.

## What's next

The user supplied the full v181 HANDOVER, so do not ask for another apply/build/CoreTests run. The remaining task is original-project Unity Play review. Follow the exact screen/state/action/result checklist and return-evidence filenames in `docs/v181-handover-review.md`. Keep `check_menu_copy` **UNCHECKED** unless user-side evidence changes it.

## Research basis and design limits

- OPM's structured-interview guidance recommends common predetermined questions, consistent opportunities, open-ended and clear wording, and planned probes. This informed the fixed neutral starter and bounded one-question interaction; it is a design analogy, not a claim that this game mechanic predicts real job performance: https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/
- The OPM guide says probes should clarify responses and should be limited/planned consistently: https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/guide.pdf
- College of Policing guidance distinguishes open prompts from focused clarification and warns against leading/multiple questions and feedback that could influence an account. This informed neutral language and attribution; it does not validate game-world deception judgments: https://www.college.police.uk/app/investigation/investigative-interviewing/investigative-interviewing

No demeanor is treated as evidence, and no player assessment or outcome is made from the reply.
