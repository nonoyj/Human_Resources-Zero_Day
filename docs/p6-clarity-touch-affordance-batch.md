# P6 clarity and touch-affordance batch -- decision-receipt heading

**Status:** source change and offline checks completed; Unity Editor Play, device-scale/touch, and first-time-player review remain open. This is a bounded A16/P6 clarity slice, not P6 completion. User-side `check_menu_copy` remains **UNCHECKED**.

## Finding

The supplied Unity capture showed a post-stamp acknowledgement callout whose heading rendered as `DECISION REC~`. The callout was being placed and shown, and its receipt body was visible, but the heading lost the final part of the word `RECORDED`. The geometry contract gives the callout 13 character cells per line (`IncidentCard.DebriefCols`); the existing single-line fit reduced the 17-character heading to 12 characters plus `~`.

The decision receipt itself already existed: `DeskBootstrap.OnCommitted` displays `DECISION RECORDED` plus the seeded neutral receipt line. Existing tests confirm that the receipt copy is deterministic within a run and independent of verdict correctness and hidden truth. This batch preserves that behavior.

## Change

`IncidentCard.DebriefLines` is now the shared line-layout function used by both panel sizing and the overlay painter. It wraps the heading at word boundaries using the existing `TextWrap` rule, then appends the receipt body, preserving the full visible heading as `DECISION` / `RECORDED`. The painter colors both heading rows as heading ink and keeps the receipt body in its existing text ink. Panel width/height are measured from exactly the lines the overlay paints.

The measured offline receipt example now paints five complete rows (`DECISION`, `RECORDED`, `STAMP LOGGED.`, `THE NEXT FILE`, `AWAITS.`) into a 101x59 px panel; the existing maximum width/height and anchor remain unchanged. No hit target, gameplay rule, score, timer, route, applicant evidence, or verdict semantics changed.

## Research and rationale

- Nielsen Norman Group's visibility-of-system-status heuristic says an interface should give timely, visible feedback so people can tell that an action registered: https://www.nngroup.com/articles/visibility-system-status/. The project already provides the receipt; the screenshot revealed that its most explicit acknowledgement phrase was clipped, so this change repairs the signal rather than inventing new feedback or a new reward.
- Material Design 3's navigation-rail label guidance says to avoid truncation, and when necessary break longer phrases between words rather than shrink type: https://m3.material.io/components/navigation-rail/guidelines. This is not a direct prescription for a game callout; it supports the chosen low-risk treatment. The callout's narrow width and fixed 5x7 type stay as-is, while the existing 13-column word-wrap rule is reused.

## Evidence and limits

- `tools/CoreTests`: `ALL TESTS PASSED`, including the new `the_debrief_heading_wraps_instead_of_clipping` regression and existing neutral-receipt tests.
- Unity-stub `CompileCheckPlayer`: build succeeded, 0 warnings / 0 errors.
- `tools/UnityStubs/RenderDump.csproj`: the receipt panel was rendered using the production `TextPanel.Paint`, shared `IncidentCard.DebriefLines` and sizing/placement functions. Preview: `proof/p6-clarity/decision-receipt.png`.
- RenderDump builds with existing NU1902/NU1903 vulnerability warnings for ImageSharp 3.1.5; the unrelated dependency was not changed in this clarity batch.
- The preview uses an isolated neutral backdrop to show the panel at canvas coordinates; it confirms the full heading and receipt are inked at the current logical scale, but it is an offline source render, not the complete Unity scene or a touch/device readability pass. The supplied Unity screenshot remains the evidence for the prior clipped state; no post-change Unity capture or first-time-player trial is available yet.

## Touch-first scope audit and batching boundary

Already implemented in this repo's recent source history: four physical desk openables (Letter/Inbox/Alerts/Help), page-owned touch navigation with press travel, handled APPROVE/REJECT stamp feedback, the clipboard interaction, night answer controls, and v156's applicant-body world-tap route. Their existing ownership/routes and geometry are outside this one-line acknowledgement correction.

Not redesigned here: remaining CONTAIN/Continue and incident/menu control families, plus the active walk joystick and contextual TALK/WATCH work. The standing project constraint forbids changing other hit-target geometry without approval; a broad touch-first redesign would also mix P6 presentation polish with the separate A08/walk work. Keep those families queued as separate scoped changes. The current batch does not claim all controls are equally obvious, or that Android touch targets have been measured in dp.

## Next evidence

In the original Unity project, stamp either verdict and capture the live `DECISION RECORDED` callout at the normal Game view scale, with the adjacent applicant and CRT visible. Confirm the heading is on two complete rows, receipt text remains legible, and the existing Continue action still advances. Return the screenshot/clip and the build/CoreTests output. Do not mark `check_menu_copy` passed unless the user's HANDOVER reports a passing result.
