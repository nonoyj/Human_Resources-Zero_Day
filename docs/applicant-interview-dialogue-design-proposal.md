# Applicant interview dialogue -- design proposal

**Status:** approved design reference; the v181 source candidate now implements only the approved starter question/reply using clipboard-visible `Employer` and `YearsExperience`. The remaining examples in this proposal are illustrative only and are not implemented. Source validation does not establish original-Unity runtime behavior; `check_menu_copy` remains UNCHECKED until user-side evidence changes it.

## Recommendation

Add a distinct, player-selected applicant conversation during the active interview. Use a small menu of neutral prompts that asks the applicant to explain or restate details already printed in the profile, resume, or cover letter. Treat each answer as an applicant statement the player can compare with the visible record--not as a truth reveal, an identity test, or a verdict.

A first version should be bounded: a short opening prompt followed by at most one focused clarification. Questions and answer templates should be authored from the same public-facing fields for every applicant; do not branch them on archetype, ground truth, hidden tells, or distractors. Dialogue should not itself classify a letter, award identity evidence, or alter hiring results unless a separately approved design explicitly defines that interaction.

## Approved starter copy (v181 source candidate)

**Player:** "How much experience does your application list with [Employer]?"

**Applicant statement:** "It lists [YearsExperience] years with [Employer]."

The reply is displayed under **APPLICANT STATEMENT**, not as proof. Both placeholders are verified on the inspected clipboard front. `EmployerFounded` is not used because it was not verified as player-visible. The desk action is separate, free, and pauses the active session clock while its page is open; asking does not mutate decision resources or outcomes.

## Research-informed principles

- **Consistency:** OPM's structured-interview guidance recommends predetermined questions, common evaluation standards, and comparable opportunities for applicants. For this fictional mechanic, keep the core prompt set and the meaning of follow-ups stable across applicants. This is a design analogy; it is not a claim that this mechanic predicts real-world job performance.
- **Open first, clarify second:** College of Policing guidance describes beginning with open prompts and then using focused questions to clarify a topic. It cautions against leading, multiple, and forced-choice phrasing that may restrict or influence a person's account. Apply this as a writing principle, not as real-world validation of game outcomes.
- **Separate statement from evidence:** The applicant may restate a claim, but the game should label it as a dialogue statement. The player compares it against documents and existing tools; neither confidence, hesitation, fluency, nor tone should be treated as proof of deception.
- **Keep hidden truth out of the conversation layer:** Dialogue selection, text, branching, and feedback must not read or encode `archetypeRaw`, `groundTruthRaw`, `tellsPresent`, or `distractorsPresent`. Replies may use only fields that are actually visible to the player in the current UI.
- **Do not merge existing systems:** This is a new interview-dialogue feature. It does not replace or modify the five fixed letter classifications in `PaperFlag.cs`, and it is not the separate after-hours speech/dialogue in the walk (`SpeechBubble.cs` / `SweepView.cs`). Keep A39 separate.

## Illustrative samples -- placeholders, not authored final copy

The bracketed values stand for facts visible on the applicant's current profile or application. These examples intentionally avoid inventing a backstory or resolving a contradiction for the player.

### 1. Experience and education

**Visible record:** role `[Role]`; application says `[YearsExperience]` years with `[Employer]`; education shows `[University]`, graduation `[GraduationYear]`.

**Player:** "Tell me how your experience connects to the [Role] position."

**Applicant:** "My application lists [YearsExperience] years with [Employer]. My education entry lists [University] and [GraduationYear]. That is the information I submitted."

**Purpose:** Gives the player a concise, attributable restatement to compare with the letter and resume. It does not confirm that the claim is true.

### 2. Employment chronology

**Visible record:** `[Employer]`; employer founded `[EmployerFounded]`; employment start listed as `[EmploymentStartYear]`.

**Player:** "Could you walk me through the dates shown for your time at [Employer]?"

**Applicant:** "The resume lists [EmploymentStartYear] as my start year. The company information on the record lists [EmployerFounded] as its founding year."

**Purpose:** Focuses on two already-visible dates without saying that they conflict or suggesting the answer. The player--not the dialogue--decides what the comparison means.

### 3. Referral

**Visible record:** referral `[Referral]` (or an empty referral field, if the UI visibly presents it that way).

**Player:** "What can you tell me about the referral listed on your application?"

**Applicant:** "The application lists [Referral] as my referral source."

**Purpose:** Lets the player inspect the source claim without adding a hidden contact, motive, or special truth-specific response.

### 4. If a field is blank or unavailable

**Visible record:** no referral value is displayed.

**Player:** "Is there a referral listed with this application?"

**Applicant:** "I don't see a referral listed on the application in front of us."

**Purpose:** Avoids inventing a person or asserting a hidden explanation. Only use this line if the blank field is actually visible in the shipped UI.

## Boundaries and acceptance gates for future additions and runtime review

1. **Field audit:** For any additional question or reply token, map it to a specific value proven to be player-visible in the actual runtime UI. The starter's `Employer` and `YearsExperience` fields were verified on the clipboard front. `ApplicantViewData` is a public-facing DTO, but DTO presence alone does not prove a field is visibly rendered; original-project runtime review is still required.
2. **Truth-isolation test:** For the same visible fields, changing only hidden truth, archetype, tells, or distractors must not change available questions, replies, dialogue feedback, or any recorded result.
3. **No proof by demeanor:** No mechanic may infer deception from response speed, confidence, pauses, grammar, or speaking style.
4. **Evidence separation:** Dialogue does not change the five `LetterFlags.Build` options, their labels, scoring, or classification results. Any future scoring/economics proposal needs separate approval.
5. **Tone/readability review:** Check concise lines, line wrapping, accessibility/readability in the game's actual interface, and consistency with character voice. Avoid accusatory prompts and answer-revealing wording.
6. **Playtest:** Validate comprehension, perceived fairness, repeated-line fatigue, and whether players understand that an applicant's statement is not proof. This is a game usability review, not a real-world interview-validity study.
7. **Scope:** Do not wire this into after-hours walk dialogue or A39. Do not alter v180 acceptance evidence; `check_menu_copy` remains **UNCHECKED** absent user HANDOVER confirmation.

## Source audit notes

Source review confirms the record contains hidden fields (`archetypeRaw`, `groundTruthRaw`, `tellsPresent`, `distractorsPresent`) separately from public application fields. `DeskSession.ApplicantViewData` intentionally copies visible-facing values and excludes those hidden fields. `EvidenceMap` maps existing resume tells to document rows; `PaperFlag.cs` defines five fixed letter-classification choices. `SpeechBubble.cs` draws the existing compact bubble used in walk interactions. These are boundaries/source references, not evidence that an interview feature already exists or that every DTO field is currently displayed.

Relevant files reviewed: `unity/Assets/Scripts/Core/Data/ApplicantRecord.cs`, `unity/Assets/Scripts/Game/Interaction/DeskSession.cs`, `unity/Assets/Scripts/Game/Interaction/EvidenceMap.cs`, `unity/Assets/Scripts/Core/Data/PaperFlag.cs`, `unity/Assets/Scripts/Game/Interaction/SpeechBubble.cs`, and `unity/Assets/Scripts/Game/Interaction/SweepView.cs`.

## Sources

- U.S. Office of Personnel Management, [Structured Interviews](https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/): common predetermined questions, probes, consistent standards, and piloting.
- U.S. Office of Personnel Management, [Structured Interview Guide (PDF)](https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/guide.pdf): structured-question development and use of consistent probes.
- College of Policing, [Investigative interviewing](https://www.college.police.uk/app/investigation/investigative-interviewing/investigative-interviewing): open prompts before specific clarification; avoid leading, multiple, and forced-choice questions where possible.

**Delivery type:** approved design reference with the v181 starter implementation documented in `docs/v181-applicant-interview-dialogue.md`. The official versioned ZIP, PowerShell command, and Drive receipt are identified in the delivery handoff. Source/stub checks are not Unity runtime or player acceptance; original-project review remains pending.
