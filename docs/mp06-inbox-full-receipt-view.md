# v175 / MP-06 -- full inbox receipt view

**Status:** source candidate implemented; CoreTests, Editor/Player stub compiles, Art Pipeline, publish/twin and source/document gates pass. The user supplied v175 HANDOVER confirming original-project apply/build/CoreTests and listed document gates except `check_menu_copy`, explicitly UNCHECKED. User then said "Everything confirmed"; record as verbal MP-06 confirmation only, since no screenshot/video/Unity Console artifact was supplied. Preserve the reported pre-apply snapshot. Local `check_menu_copy --require` passed separately and does not change user-side status.

## Reproduction

Before this patch, `InboxRules.AnswerRowsReserved` was 2. In answered mail, `AnswerLines` printed the verdict and only the first 25-column row of `Judge(...).DebriefLine`. The shipped `email_lookalike_it` wrong-ALLOW receipt is 156 characters and wraps to seven rows: `It went through. The tell was there to read: The message claims a NIST destination, but nist-review.invalid is not www.nist.gov. HTTPS alone proves nothing.` The old view exposed only `It went through. The tell`, leaving the actual reason entirely offscreen. A second source defect became visible when sweeping actual templates: ordinary `TextWrap` marks and cuts a long address token in a false-refusal receipt (e.g. `rosa.delgado@panaylogistics.example`). The dedicated view therefore uses `TextWrap.WrapReceipt`, which preserves long identifiers character-for-character while breaking at address punctuation where possible. This is source/layout reproduction, not a Unity runtime observation.

## Bounded fix

- A verdict immediately switches the glass to a dedicated receipt view: heading, `ANSWER <verdict>`, and the complete `DebriefLine`, wrapped at the real glass columns.
- The receipt uses available screen rows instead of shrinking the email body budget. Email `SheetCount`, copy, and sheet indices do not change.
- The existing PREV/NEXT route now includes the receipt as a single extra stop after the current email's last sheet. The verdict opens the receipt immediately; PREV restores the exact mail sheet on which the player answered. NEXT then continues through any remaining mail sheets; NEXT from the final mail sheet opens the receipt again, and NEXT from that receipt continues to the following email. Going backward from the next email lands on the prior answered receipt.
- Email pages retain the two-row fixed answer area. It prints `ANSWER <verdict>` plus `NEXT: RECEIPT` on the last email sheet or `NEXT: MAIL / RECEIPT` when more mail sheets remain; it no longer presents an incomplete sentence fragment as the full receipt.
- `ReceiptView` is transient UI state, cleared when closing/reopening the inbox; it does not alter persisted verdicts, trust, breach count, deadlines, link simulation, or controls.
- The monitor repaint signature includes `ReceiptView` so switching between receipt and mail repaints even when `Sheet` remains unchanged.

## Design research used

- Chrome for Developers says not to cut the source string in script and to provide a way to reveal full content on demand: <https://developer.chrome.com/docs/modern-web-guidance/guides/ui-atoms/single-line-overflow>. This drove the separate complete receipt view and the character-preserving wrapper for long address tokens.
- Workday Canvas's Overflow guidance recommends keeping critical information whole where space permits, placing a nearby indicator when more exists, and providing a reveal route that works across input methods: <https://web.archive.org/web/20240118144316/https://canvas.workday.com/patterns/overflow/>. This informed the `NEXT: RECEIPT` / `NEXT: MAIL / RECEIPT` labels and reuse of the existing touch PREV/NEXT pads instead of altering the verdict controls.

## Added checks

`InboxGlassTests` now contains:

1. `FullReceiptViewShowsEveryShippedVerdictOnTheRaster`: 15 shipped templates x 3 verdicts (45 cases), JSON-loaded with public fields enabled; checks every wrapped row against the exact `Judge` receipt, reassembles all non-space characters (so no address tail is lost), enforces glass bounds/line width, paints with the shipped atlas and requires ink on each receipt row.
2. `ReceiptViewUsesTheExistingMailTurns`: checks PREV to the answer-time sheet, traversal through remaining email sheets, receipt reopening, next-email traversal, reverse navigation to the prior receipt, and invariant sheet counts.
3. The existing monitor signature test now requires `Mail.ReceiptView`.

Executed: `dotnet run --project tools/CoreTests -c Release` -> `ALL TESTS PASSED`, including the 45-case sweep. Editor `CompileCheck.csproj` and `CompileCheckPlayer.csproj` both built with 0 warnings / 0 errors. `.\\scripts\\Test-ArtPipeline.ps1` -> `ART PIPELINE OK`; publish and twin checks passed. Source/document gates also passed. No original-project apply or Unity runtime screenshots/HANDOVER were produced.

## Required Unity review after official v175 apply

In the original project, enter a shift, open **INBOX**, select a hostile message with the longest tell (the NIST destination/lookalike message, `email_lookalike_it`), press **ALLOW**, then capture the immediate full-screen receipt. Expected: `ANSWER ALLOWED` and the entire NIST tell through `HTTPS alone proves nothing.` are readable on the glass with no row clipped; the verdict controls remain disabled, and only one verdict/penalty is applied. Tap **PREV** to return to the exact mail sheet where the answer was made. If the email has more sheets, use **NEXT** through them; from the final mail sheet, **NEXT** must reopen the complete receipt. Then **NEXT** advances to the next email and **PREV** returns to the prior answered receipt. Verify the email's original sheet count/body pages are unchanged and no external URL opens.

Evidence requested: `proof/v175-mp06-unity/email_lookalike_it-allow-receipt.png` and a short screen recording at `proof/v175-mp06-unity/email_lookalike_it-receipt-navigation.mp4`, plus complete original-project HANDOVER/build/CoreTests/Unity Console results. Keep `check_menu_copy` **UNCHECKED** unless the HANDOVER explicitly reports it passed.

## Changed source

- `unity/Assets/Scripts/Core/Rules/InboxRules.cs`
- `unity/Assets/Scripts/Core/Rules/HudRules.cs`
- `unity/Assets/Scripts/Game/Desk/MonitorScreenView.cs`
- `unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs`
- `unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs`
- `tools/CoreTests/InboxGlassTests.cs`
