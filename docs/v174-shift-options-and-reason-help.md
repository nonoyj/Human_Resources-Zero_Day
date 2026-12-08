# v174 - Shift Options overlap and explanation key

## Current status correction (2026-12-08)

v174's code is included in the user's applied v176 project. The v176 HANDOVER confirms the original-project apply, exact 1,997-file manifest, successful build, and `ALL TESTS PASSED`. MP-10 is selected with MP-08 and MP-09 for a combined Unity Play review. On the current source tree, CoreTests again pass the four-page Help copy/raster/fit/navigation assertions; Unity-stub Editor/Player builds report 0 warnings/errors. These are source/gate results, not runtime Help evidence. The user has since supplied `image-85.png` (Reason Key page 3/4) and `image-84.png` (Letter Flag Key page 4/4); both visibly fit and show the relevant controls. Page-turn and Close actions remain unproven from stills. The user cannot record video; paired stills are acceptable but do not establish action timing/continuity. User-side `check_menu_copy` remains **UNCHECKED**.

**Status:** source candidate; the official v174 ZIP is built and locally verified. CoreTests, Art Pipeline, Unity-stub Editor/Player compiles, source/document checks, fresh-clone, bundle shape, publish parity, and read-only HANDOVER preflight pass. Drive upload and original-project runtime proof are not yet complete.

## User-selected batch

The user reported "Fix menu interface since there are overlaps" and supplied `/home/user/uploads/image-69.png`. The screenshot shows the final `SURRENDER SHIFT` option colliding with the `TAP ROW TWICE / ESC TO RETURN` footer in the live SHIFT OPTIONS monitor. The user also asked whether clearer investigation reasons / media, docs, impersonation, coercion, social, insufficient / MON, PRE, TEM, REF, SIG explanations were pending. The existing A16/MP map had no such selected item. Help page 3 already had brief reason hints; this direct request re-prioritizes only a bounded reason/flag explanation exception to default-deferred A23. No general Help/mismatch rewrite is included.

## Implementation

- BuildVersion: 174.
- Pause menu has six 13 px row targets. The common layout began at `PillTop` and laid six rows at the ordinary 14 px pitch; its last row collided with the unchanged footer. v174 shifts only the Pause screen's tagline, divider, and six-row block upward 14 px. It preserves each target's 148x13 dimensions, 14 px pitch, labels, order, keyboard/touch routing, actions, fixed footer, and all non-pause menu layout. `RowAt`/`InRowBlock` accept the same pause-specific top used by the painter so the painted and tappable bands remain aligned.
- Help now has four pages: two controls pages, the six-category reason key (page 3), and a separate five-tab letter-flag key (page 4). Each category is framed as an evidence-led question/observation; the flag page expands MON/PRE/TEM/REF/SIG from the actual `PaperFlag.cs` triggers and says flags inform review but are not proof. It does not add or rename categories, change flag IDs/semantics, scoring, truth, routes, or touch targets. The tabs themselves retain their short labels.
- Page 4 is included in the existing page-count, indicator, paint-fit and navigation model; `LETTER FLAG KEY` was added to the explicit heading list.
- Instruction files now require every "what to check" to state the exact screen/state, exact action/target, expected output and invariants, observed result only when evidenced, and exact proof filename/location.

## Reason/flag copy boundary

The six reasons remain `MEDIA`, `DOCS`, `IMPERSONATION`, `COERCION`, `SOCIAL`, and `INSUFFICIENT`. The five letter flags remain separate and are not extra rejection reasons: `MON` is a money/fee request; `PRE` is urgency/deadline pressure; `TEM` is generic/copied-letter language; `REF` is no referral on record; `SIG` is missing sign-off/contact detail. Flags are review prompts, not proof of identity or wrongdoing. This reading follows the existing `EvidenceCategory`, `EvidenceReasonCopy`, and `PaperFlag` rules.

## Research that informed the choices

1. Nielsen Norman Group's usability heuristics recommend keeping status visible, using familiar language, and favoring recognition over recall; this supports putting the six-row actions in distinct space and spelling out the abbreviations in contextual Help rather than changing the live tabs or adding more controls: https://www.nngroup.com/articles/ten-usability-heuristics/.
2. GOV.UK's UI writing guidance recommends clear, user-language wording, short direct copy, and scanning-friendly structure, and cautions that extra help text should be added only where a user need justifies it: https://www.gov.uk/service-manual/design/writing-for-user-interfaces. The explanation is therefore kept on a dedicated Help page, with the game rules as the source of each definition; no long copy is added to the crowded pause screen.
3. The source-of-truth audit of `PaperFlag.cs` revealed that REF is triggered by an absent referral (`string.IsNullOrEmpty(a.referral)`), not a generic mismatch. The Help copy says "NO REFERRAL ON RECORD" to match the rule exactly rather than teaching an inaccurate condition.

This is a targeted heuristic/content review, not a usability study. It does not establish first-time-player comprehension or runtime text readability.

## Verification

Agent-side results (run after implementation; not Unity evidence):

- `dotnet run --project tools/CoreTests/CoreTests.csproj`: `ALL TESTS PASSED` after the final copy/geometry assertions.
- `dotnet build tools/UnityStubs/CompileCheck.csproj`: 0 warnings, 0 errors (included in the final Art Pipeline run).
- `dotnet build tools/UnityStubs/CompileCheckPlayer.csproj`: 0 warnings, 0 errors.
- `scripts/Test-ArtPipeline.ps1`: `ART PIPELINE OK`; its embedded CoreTests also report `ALL TESTS PASSED`.
- `python tools/comp/twin_desk.py --verify` and `python tools/art/publish_to_unity.py --verify`: pass.
- C# locals, project XML/asmdef, ASCII, BuildVersion, asks/evidence, phase board, orders, workspace, Apply-Bundle copies, scene bindings, rule ownership, gate runner, and HANDOVER guards: pass. The PowerShell parser is rerun below using the installed PowerShell 7 runtime before packaging.
- `python tools/verify_fresh_clone.py`: `PASS` on the committed project; 1,993 files / 22.0 MB and all listed assets/render checks pass.
- `python tools/check_bundle_shape.py HR-ZeroDay-bundle-v174.zip`: `PASS`, 1,993 manifest files and bundle history matches the committed source.
- `python tools/check_publish.py HR-ZeroDay-bundle-v174.zip`: `PASS`, archive matches tracked tree with no missing/stale files.
- Canonical `orders/HANDOVER.ps1 -Check -Zip <bundle> -WorkingCopy <repo>`: `PASS`, v174 ZIP header/SHA/manifest/version verified; it reports no changes were made.
- `python tools/check_powershell_syntax.py`: 22 PowerShell files parsed by pwsh. `Build-Bundle.ps1` also parsed 24 bundled PowerShell files.
- Remaining: upload the ZIP and this report to the approved Drive folder, verify parent/name/size/hash, then remove only the verified local ZIP duplicate. Original-project apply/Unity proof remains pending.
- User-side `check_menu_copy`: **UNCHECKED**; the agent's static menu regeneration check is not a user visual review.

## Original-project check required

After applying v174 to the original `C:\Users\User\HR-ZeroDay` project:

1. Enter a live shift and press Escape (or tap the in-run MENU plate). Confirm `SHIFT OPTIONS` shows all six rows; inspect the bottom `SURRENDER SHIFT` target and footer. The last row must be fully readable, visibly separated from `TAP ROW TWICE / ESC TO RETURN`, and remain tappable; labels, order, footer, and actions must not change.
2. Open the Field Manual from Shift Options, open Help, and view pages 3 and 4. Page 3 must identify all six existing reasons and say to match a reason to evidence before Reject/Contain. Page 4 must expand MON/PRE/TEM/REF/SIG and state flags are not proof. Turn to the previous/next page; confirm page indicators update and Close still exits. No new category, score, route, flag action, or target is expected.
3. Return the full `orders/HANDOVER.ps1` output and Unity screenshots: a full SHIFT OPTIONS monitor view including the bottom row/footer; Help page 3; Help page 4; and one navigation/Close state. Include Console warning/error counts. These are separate from the automated CoreTests/CompileCheck and do not by themselves pass `check_menu_copy` unless the HANDOVER says so.

## Next

Complete the remaining gates, commit the source candidate, build the official v174 bundle with canonical `orders/HANDOVER.ps1`, verify bundle shape and read-only preflight, upload ZIP/report to the approved Drive folder and verify parent/name/size/hash. Delete only verified local duplicate delivery files; preserve the repository, `.git`, source, user screenshot, and unique proof. User-side apply/Unity review remains pending until their HANDOVER/captures arrive.
