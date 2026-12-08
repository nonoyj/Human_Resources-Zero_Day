# v170 proposed batch: unified diegetic tabs, inbox threats and deadlines, tutorial

## Status and provenance

The user-provided v169 HANDOVER confirms v169 was applied to the original `C:\Users\User\HR-ZeroDay`: 1,942 manifest-matched files, clean HEAD `8af4d74` (684 commits), BuildVersion 169, successful .NET build and `ALL TESTS PASSED`. The user's `check_menu_copy` remains explicitly **UNCHECKED**. The HANDOVER also reports a verified pre-apply snapshot at `C:\Users\User\HR-ZeroDay.preapply-20261208-121956-752` (483 local files plus `.git`); preserve it and all earlier snapshots. No Unity Play screenshot or device evidence was supplied.

This document records the v170 batch, research basis, and source validation. BuildVersion is 170. The work is a source candidate, not an applied build; no original-project apply or Unity runtime/device validation is claimed. Bundle and Drive receipt details are tracked separately from this source/research note. The mail/link implementation uses one explicit local-only `SIM OPEN` action (never a browser or network call), safe-reference allow-listing for `www.nist.gov`, reserved `.invalid` hostile training hosts, and one `-2` trust charge per actionable unresolved email after its due day, with FYI exempt and no repeat charge. The user selected a **skippable/replayable core tutorial in a separate safe practice**, with advanced systems taught contextually before first use. Tutorial integration is now implemented in the working tree and has focused tests; it is not yet packaged, applied, or runtime-validated.

Current snapshot checks: `tools/check_workspace.py` reports 18.2 MB / 1,947 files (within 128 MB / 10,000); the user's screenshot shows 94.0 MB / 2.8K files, also below those limits. The yellow banner says **656.4 MB / 6,967 files created cumulatively this session**, not the present saved snapshot. The snapshot gate excludes `.git`, `.cache`, `.dotnet`, `bin/obj`, and Unity generated folders; this explains why its 18.2 MB differs from the Workspace panel's 94 MB. No project source, proof, user file, or backup was deleted to chase the cumulative counter.

Implemented and source-gated so far: compact shared Letter/Help/Staff dock `(40,12,400x208)` with controls on the existing `y=232,h=26` rail; seven ordered Inbox controls; link training moved out of applicant letters into staff-originated email; host/expected-domain/full URL visible on sheet one; strict allow-list / reserved-host validation; per-message one-shot local simulation receipts; actionable carryover/deadline state and a visible day-summary deadline receipt. Offline rendering was inspected at 480x270 in `proof/v170-batch/{letter,help,staff,inbox,tutorial}.png`; these are painter outputs, not Unity runtime screenshots. CoreTests, Editor/Player stub builds, full Art Pipeline, Test-Scripts, fresh-install regression, publishing, twin-desk, docs/ask/phase, and workspace gates pass at this checkpoint. One earlier sign-direction defect in the missed-deadline count was caught and corrected; the first-sheet URL gate caught a three-sheet layout and prompted a shorter reserved `.invalid` destination plus first-sheet ordering. These are working-tree results, not an official v170 acceptance or Unity review.

## Research synthesis and proposed design

### 1. Rebuild all information tabs as one compact interface family

The game already has a recognizable material language: CRT glass, teal/cyan signal, warm brass, steel, wood, and paper records. Proposed direction: one shared **casework terminal / evidence dock** shell, derived from the game's existing monitor and desk materials, not a generic white paper sheet and not a different unrelated widget on every page.

- Keep the room visible around a compact inset panel. The panel should read as a piece of the workstation: dark phosphor glass, restrained scanline/bezel, paper or card only as an inserted evidence object, and a small warm status indicator tied to state. Avoid decorative grain behind prose.
- One common shell owns title/status, page count, CLOSE, and page navigation. Keep CLOSE at the left of the control rail and PREV/NEXT grouped at the right, using one consistent physical control design and the existing touch-first state/contrast rules.
- Vary the *content object* inside the shared shell: applicant letter as an evidence folio held beneath a transparent CRT viewer; Help as a compact annotated reference strip inside the same glass; Staff as a roster/index view with employee cards and a stamped action, not a full-page sheet. The common dock, typography, control placement and state changes remain constant.
- Keep critical facts explicit: full readable sender/host, cost in TRUST, deadlines, employee identity and live action state. Diegetic chrome must never replace the text needed to decide.
- Candidate prototype frame for study only: preserve room margins in the 480x270 source canvas, retain one control rail, and measure every content and hit rectangle numerically before locking coordinates. No geometry or final art has been approved yet.

Evidence: Peacocke et al.'s four-task comparison found no universally best diegetic/HUD format: some tasks favored a diegetic/spatial cue, while health monitoring favored an explicit HUD; the display should match the information task ([study](https://www.sciencedirect.com/science/article/abs/pii/S1875952117300435)). NN/g recommends progressive disclosure, clear information scent, and limiting initial choices ([progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/)). The project will therefore use a unified in-world frame with explicit HUD-like words for critical data, not an all-diegetic replacement.

### 2. Move suspicious URL evidence from applications to staff mail

The user's direction supersedes v169's placement of the seeded link in the applicant's cover letter: staff emails in the inbox should present a believable business reason to check a destination. The applicant's application should no longer carry the link evidence. Preserve A22's core fairness properties: show the full host/destination, compare against a clearly stated expected official domain, distinguish a suspicious mismatch from proof, and only score/report what the player can actually inspect.

Recommended safe interaction model:

- Staff sender + purpose + visible deadline + full destination host + a compact cue row (sender context, domain, path, urgency) appear together.
- The displayed URL itself is a literal, inspectable string. A separate, clearly labeled **SIMULATE OPEN** action invokes only the local game simulation; it never launches a browser, makes a network request, downloads a file, executes code, or collects credentials. A malicious simulation can schedule an in-game attack/malware incident; REPORT or REFUSE resolves it safely. A benign link only produces its authored safe result.
- Use verified official public domains only for legitimate, non-harmful examples (for example, the actual official NIST website as a lesson source). Do not label a third party's live domain as malicious, register/use a lookalike of a real brand, or activate any real destination. A hostile training destination must be a domain the project owner controls or has explicit authorization to use. If no authorized domain is provided, use a clearly fictional non-resolving training host rather than inventing a real target. The chosen working-tree policy is `www.nist.gov` as the allow-listed safe reference, reserved `.invalid` training hosts for hostile examples, and a separate local-only `SIM OPEN` action. No real hostile domain is used.

Evidence: NIST TN 2276 distinguishes visible cues from premise alignment and warns that link text can conceal a different underlying URL ([NIST Phish Scale User Guide](https://nvlpubs.nist.gov/nistpubs/TechnicalNotes/NIST.TN.2276.pdf)). NIST SP 800-50 Rev. 1 treats phishing simulations as learning exercises, recommends behavior measurement and says responses should not be punitive ([official publication](https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.800-50r1.pdf)). Domain-focused lessons should teach the registrable/official host and verification through a known route, not tell players that HTTPS or familiar branding makes a link safe.

### 3. Carry unanswered actionable mail with visible deadlines and bounded consequences

Research on workplace email finds that users respond faster to explicit urgent deadlines, but urgency can override importance; it also finds that not all messages require action ([Cox et al.](https://www.tandfonline.com/doi/abs/10.1080/07370024.2020.1835481)). A study of email load links ambiguous communication messages with strain, reinforcing the need not to turn every notification into a mandatory task ([email-load study](https://pmc.ncbi.nlm.nih.gov/articles/PMC11484023/)).

Recommended rules to validate before implementation:

- Give every actionable email an explicit due point and consequence category; label FYI mail as no-response-needed.
- Carry only unresolved actionable messages forward, preserving sender, destination, arrival day and deadline. New daily mail joins the queue; the inbox sorts by deadline/importance, not just arrival order.
- Missed deadlines cause a message-specific effect once when the deadline is crossed. If left unresolved through later days, escalate the already-pending issue at defined stages, with a hard cap and a day-summary receipt; do not repeat an uncapped trust drain per frame/day or multiply one message into duplicate incidents.
- Keep penalties separate by class: missed legitimate request may cost time/trust; unreported suspected attack may increase security exposure; malicious open is the separate simulated compromise. The implemented bounded consequence is one `-2` trust charge per actionable unresolved message after its due day; FYI is exempt and the per-message penalty flag prevents repeats. This is still subject to in-game balance review.

### 4. Add a tutorial phase before the first full run

The established story is the player as the last human screener in a company silently replenished by synthetics; hires and the after-hours traces connect the desk to the wider infiltration. The tutorial should explain that premise without revealing applicant truth or future tells. Teach by safe practice, not a wall of text: brief story/setup, inspect a sample record, compare sender/domain, practice letter evidence and a reasoned stamp, resolve a harmless training email, then enter the first real shift. Further systems (staff ledger, full email deadlines, incidents, after-hours walk) should be taught just before their first use or in optional replayable modules rather than front-loaded all at once.

Andersen et al.'s CHI study across 45,000+ players found tutorial value depended on complexity; tutorials helped most in the more complex game ([CHI paper](https://dl.acm.org/doi/abs/10.1145/2207676.2207687)). NN/g's contextual-help guidance says interactive instruction should be relevant at the moment of need and remain dismissible/retrievable ([NN/g](https://www.nngroup.com/articles/onboarding-tutorials/)). The selected scope is a **skippable/replayable core tutorial in a separate practice**, while advanced systems are taught contextually before first use. Implemented practice copy covers inspecting a sample before deciding, matching a document-mismatch reason to visible facts, comparing the hostile reserved host against the official safe reference, and stating that no external site/network call or live-run effect occurs. Profile completion persists through the existing `tutorialDone` field; Settings exposes `PRACTICE AGAIN`. This first slice deliberately does not simulate a live applicant, mail queue, incident or scoring effect.

## User-selected implementation boundaries and remaining review

- Link behavior: URL text remains inert; `SIM OPEN` is a separate local-only simulation action. No navigation, network request, execution, download, or credential collection.
- Host policy: `www.nist.gov` is the allow-listed safe reference. Hostile examples use reserved non-resolving `.invalid` domains; no third-party live domain is labeled malicious or activated.
- Unanswered mail: unresolved actionable messages carry forward and incur one `-2` trust charge after the due day; FYI is exempt; the penalty cannot repeat for the same message. Balance still needs first-player review.
- Tutorial: user chose skippable/replayable core practice, separate from a live run; advanced systems are taught contextually before first use.
- Still required: inspect the actual Unity presentation and touch behavior; validate the menu-copy result on the user's side; complete all source/document gates before any packaging or Drive action. No original-project apply or backup cleanup has been performed. Source gates passed; release packaging/Drive delivery is still a separate step and has not occurred.

## Updated status / to-do

### Previously verified from user HANDOVER

- v169 applied to original `C:\Users\User\HR-ZeroDay`; exact 1,942-file manifest, clean `8af4d74`, BuildVersion 169, .NET build succeeded and CoreTests `ALL TESTS PASSED`.
- No Unity Play image was included; user-side `check_menu_copy` remains **UNCHECKED**.
- Preserve `C:\Users\User\HR-ZeroDay.preapply-20261208-121956-752` and every earlier backup.

### v170 working-tree status / remaining

1. **Done in source, not yet bundled:** one compact dock for Staff/Letter/Help; visible 7-control inbox rail; applicant letters no longer carry link prompts; staff links are literal text plus separate `SIM OPEN`; safe host allow-list (`www.nist.gov`), hostile reserved `.invalid`; expected host, actual host and complete literal URL appear on the first inbox sheet.
2. **Done in source, not yet bundled:** actionable overdue mail carries with arrival/deadline, answer/link state and one-time charge flag; FYI does not carry or charge; missed deadline costs `-2` trust once per unresolved message; summary receipt is generated before day record/summary. Save/resume and per-message simulation receipts have focused tests.
3. **Source gates after tutorial integration:** CoreTests `ALL TESTS PASSED`; Unity-stub Editor and Player Release builds each 0 warnings/errors; Test-ArtPipeline `ART PIPELINE OK`; Test-Scripts `All scripts healthy`; fresh-install regression, PowerShell parse, publish/twin-desk, asks/evidence/phase/order, build-version/menu-copy source, project/scripts/local, ghosts and workspace gates pass. `check_menu_copy` is the agent-side source reproduction only; user-side result remains UNCHECKED. This validates source, not in-editor/device behavior.
4. **Tutorial integration implemented and gated:** separate `TutorialView` modal; first-run trigger after the intro (or menu close when no intro is available); touch-first answer/prev/next/skip controls; correct answers gate progression; completion/skip persist to `profile.tutorialDone`; Settings offers `PRACTICE AGAIN`; the tutorial owns pointer input and freezes the live desk clock. `TutorialRulesTests` cover rule gating, painter output, settings geometry, profile/first-run/replay/modal source hooks. A 480x270 offline practice frame is `proof/v170-batch/tutorial.png`.
5. Delivery status and user-side validation are recorded in the round handoff; no original-project apply should occur without the separate read-only HANDOVER preflight. Unity runtime/device and user-side `check_menu_copy` remain unverified.
