# v169 -- Personnel ledger + application-link evidence

## Scope and status

This is a source-only follow-up to v168's A24 firing and A22 suspicious-link evidence. It does not change hiring verdicts, applicant truth, scoring, link navigation, daily firing limits, the one-fire-per-day rule, the 4-trust cost, modal ownership, or original control hit rectangles. The edit has not been applied to the user's original Unity project. Headless source tests and the compile gate are the only runtime-adjacent evidence; no Unity Editor screenshot, Android/device review, first-player comprehension test, bundle, or user-side preflight is claimed here. `check_menu_copy` remains **UNCHECKED**.

## Research findings and implementation choices

### Personnel ledger and destructive action

- Material Design guidance recommends concise button labels, sufficient contrast and visible interaction feedback; touch targets should remain generous. The game uses a fixed 480x270 canvas and an established shared control rail, so this pass keeps the existing four authored hit rectangles rather than importing dp dimensions or silently resizing touch targets. Source: [Material Design 3 -- Buttons accessibility](https://m3.material.io/components/buttons/accessibility) and [Accessibility designing](https://m3.material.io/foundations/designing/structure).
- Apple HIG says to reserve alerts for uncommon/irreversible actions and state consequences directly, with a clear cancel choice. The existing staff action already has a one-per-day gate, explicit trust cost and a disabling state. This pass preserves those rule safeguards and puts the cost in the ledger before the action, while stamping FIRE-4 onto the action itself; it does not add a redundant confirmation modal. Source: [Apple HIG -- Alerts](https://developer.apple.com/design/human-interface-guidelines/alerts).
- NN/g's visibility-of-system-status and error-prevention heuristics support clear status and immediate, consistent feedback. The updated copy distinguishes an available daily dismissal from an already-used allowance. Source: [Visibility of System Status](https://www.nngroup.com/articles/visibility-system-status/) and [10 Usability Heuristics](https://www.nngroup.com/articles/ten-usability-heuristics/).
- Diegetic/game-display evidence does not support replacing every HUD element with fiction: controlled FPS comparisons found that no display type was universally best, and some critical information performed better in a HUD. Therefore the dossier motif is decorative/affordance-enhancing, while name, role, trust cost, availability and button words remain explicit. Source: Peacocke et al., [An empirical comparison of FPS information displays](https://www.sciencedirect.com/science/article/abs/pii/S1875952117300435).

Concrete choices: file-card/tabs for CLOSE and record turns; a handled red stamp for FIRE, with a pressed/hover seat and explicit FIRE-4 label. The action labels, state routing and hit targets remain owned by HudRules. No color-only warning: text and stamp silhouette carry the action distinction. A test asserts distinct appearance and rendering stays inside existing controls.

### Suspicious URLs

- Chromium's URL display guidance recommends making the hostname/registrable-domain identity inspectable rather than allowing path text to masquerade as identity. W3C internationalized-domain guidance explains that visually similar characters can mislead. Google and CISA advise comparing a displayed link with the expected address and warn that HTTPS does not establish trust. Sources: [Chromium URL Display Guidelines](https://github.com/chromium/chromium/blob/main/docs/security/url_display_guidelines/url_display_guidelines.md), [W3C multilingual web addresses](https://www.w3.org/International/articles/idn-and-iri/), [Google phishing guidance](https://support.google.com/mail/answer/8253?hl=en), [CISA secure website tips](https://www.cisa.gov/resources-tools/training/tips-stay-safe-while-surfing-web-part-2-accessing-websites-securely).
- RFC 6761 reserves `.example` for documentation; synthetic patterns use this reserved namespace, not a real employer/domain. Source: [RFC 6761](https://datatracker.ietf.org/doc/html/rfc6761).

Concrete choices: print OFFICIAL DOMAIN, then a separately parsed LINK HOST, then the full inert URL. Vary careers-like path/query shapes and reserved `.example` mismatch hosts, without using live brands; preserve the full literal URL through punctuation-aware wrapping. The URL is evidence text only, not a clickable navigation affordance. HTTPS remains neutral evidence, not a trust signal. Tests cover deterministic assignment, human-link controls, mismatch visibility, host/path variety and unaltered full URL text.

## Changed files

- `unity/Assets/Scripts/Game/Desk/StaffPage.cs` -- employee-file language, explicit trust cost, daily availability/used status, and empty-roster copy.
- `unity/Assets/Scripts/Core/Rules/HudRules.cs` -- retain established staff rail geometry and label FIRE-4.
- `unity/Assets/Scripts/Game/Desk/ObjectPlate.cs` -- staff-specific file navigation and handled FIRE stamp rendering; unchanged action ownership/target rectangles.
- `unity/Assets/Scripts/Core/Data/Paperwork.cs` -- realistic seeded inert routes/hosts, separate parsed host row, explicit mismatch parser guard.
- `unity/Assets/Scripts/Core/Rules/TextWrap.cs` -- wrap addresses on URL punctuation while retaining original characters.
- `tools/CoreTests/StaffTests.cs`, `tools/CoreTests/LinkTellTests.cs` -- targeted regressions.
- `unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs` -- BuildVersion 169.

## Validation results and known limits

- CoreTests: `ALL TESTS PASSED`, including route diversity/full-URL retention and staff-control owner/bounds/hover/press regressions.
- UnityStubs CompileCheck: build succeeded with 0 warnings and 0 errors.
- Test-ArtPipeline: `ART PIPELINE OK`; it ran the suite and compile from the pipeline environment after the dotnet path was supplied.
- Test-Scripts: `All scripts healthy.`; art publish SHA verification and twin-desk layout gates passed.
- Source/document checks: `git diff --check`, `check_ascii.py`, `check_csharp_locals.py`, `check_project_files.py`, `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_orders.py`, `check_menu_copy.py --require`, and `check_handover.py` passed. The menu-copy pass is agent-side only; the user's own `check_menu_copy` remains **UNCHECKED**.
- `verify_fresh_clone.py` passed on the committed v169 source tree before final bundle publication. Official Build-Bundle v169, bundle-shape validation, and read-only `HANDOVER.ps1 -Check` passed. Drive metadata verifies the uploaded exact-name bundle and research note in the approved `bundles` folder; local ZIP SHA-256 is recorded in the user handoff.

No Unity Editor/Play image, original-project apply, Android/device review, touch-scale check, or first-player comprehension result is available. The custom pixel control tests establish source raster output and unchanged target bounds, not an in-engine visual acceptance. This remains source-only, not a runtime-tested build or release approval.
