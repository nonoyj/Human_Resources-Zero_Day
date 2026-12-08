# Role skill assessment and the access-to-exfiltration chain

## Design boundary

Role readiness is an assessor-rated axis, independent of identity truth. It does not alter the existing APPROVE/REJECT scoring or the applicant's hidden identity. The player sees a standardized job-relevant task, submitted-work sample, and one of READY / NEEDS COACHING / CRITICAL GAP; the player does not self-score the sample. Age, school, referral, name, employer, and other proxy fields are not inputs to the rating.

## Assessment construction

NICE work-role material frames cybersecurity work in terms of observable tasks and role-specific knowledge/skills. OPM's structured-assessment guidance recommends deriving content from job analysis and applying consistent questions/rubrics. Those principles are implemented as one common three-band rubric with a task and concrete sample for each of the eight shipped roles, rather than a rating inferred from biography.

The role samples cover:

- SOC Tier 1 Analyst: triage unusual outbound transfer and escalate with evidence.
- Systems Administrator: constrain temporary permission to least privilege.
- Data Engineer: minimize sensitive fields and verify the export destination.
- Compliance Officer: verify purpose and authorization before release.
- Network Technician: block an unapproved outbound route while retaining logs.
- Incident Responder: contain an outbound leak and preserve evidence.
- Database Administrator: grant read-only, table-scoped, expiring access.
- Helpdesk Specialist: verify identity through a trusted channel before credential/access changes.

The rating is a deterministic hash of the run seed, an opaque randomly generated record identifier, and role. The identifier is captured before any synthetic ID-checksum edits; it is not a biography/proxy field. The rule does not consume the applicant-generation RNG stream and does not accept identity truth, archetype, age, school, employer, referral, or name.

## Conditional consequence

A leak is not caused by hiring alone. Three roles are classified as direct data-access roles for this chain: Systems Administrator, Data Engineer, and Database Administrator. If the player approves a CRITICAL GAP applicant in one of those roles **and** allows the existing hostile `grant_database_access` email, the existing DataExfil incident is selected on the next eligible night. The chain is order-independent, saved/restored, and one-shot. It does not add a new incident or change existing DataExfil response options or pricing.

The conditional chain represents a plausible least-privilege / data-handling control failure, not a claim that a skill score by itself causes breaches. The EEOC selection-procedure guidance supports keeping assessment standards job-related and avoiding irrelevant proxies; NIST SP 800-53's least-privilege control informs the permission-scope work samples.

## User-approved evidence presentation

The user selected a second sheet on the existing held applicant clipboard. The first face remains the applicant record; a physical upper-right `TASK >` tab opens `ROLE SKILL CHECK`, with `< FILE` to return. The page face contracts toward the left binding, then the opposite face expands from that hinge over 0.42 seconds; the tab cannot trigger another turn until the motion settles, while CLOSE remains available. The task sheet keeps the same clipboard close/hold controls, hides photo inspection while open, and does not expose desk verdict controls underneath it.

## Sources

- Unity book/page-curl reference (manual forward/back turns, configurable flip duration, and page transition callbacks): https://github.com/Dandarawy/UnityBookPageCurl/wiki
- NICE work-role/task framing: https://www.nist.gov/itl/applied-cybersecurity/nice/nice-framework-work-role-videos
- NICE framework presentation (tasks, knowledge, skills): https://csrc.nist.gov/csrc/media/Presentations/2023/nice-framework-preparing-a-job-ready-cybersecurity-workforce/images-media/NICE_Framework_Preparing_a_Job-Ready_Cybersecurity_Workforce.pdf
- OPM structured interviews: https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/
- OPM FAQ on selecting job-analysis-based assessment content: https://www.opm.gov/frequently-asked-questions/assessment-policy-faq/structured-interviews/how-do-i-select-the-competencies-or-content-areas-i-want-to-assess-with-the-structured-interview
- EEOC employment tests and selection procedures: https://www.eeoc.gov/laws/guidance/employment-tests-and-selection-procedures
- NIST SP 800-53 Rev. 5: https://csrc.nist.gov/pubs/sp/800/53/r5/upd1/final

## Evidence boundary

The headless CoreTests suite, Unity-stub Editor/Player compiles, asked-for-list check, and whitespace check pass in this worktree. `proof/role-skill-check-page-offline.png` and `proof/role-skill-page-turn-offline.gif` are offline renders through the clipboard painter, composited over a neutral dark backdrop for inspection; they are not Unity runtime evidence. No Unity Editor import/Play, device review, official bundle, original-project apply, Drive upload, or release is claimed. The worktree contains unrelated pre-existing changes, so the official clean-tree bundle workflow remains blocked.
