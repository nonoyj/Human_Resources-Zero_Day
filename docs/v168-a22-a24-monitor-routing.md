# v168 — A24 firing + A22 application-link fairness + monitor routing

**Status:** source candidate in the shared project checkout. The v167 apply is not repeated. No original-project apply, Unity Editor/Play, Android/device run, or release approval is claimed. User-side `check_menu_copy` remains **UNCHECKED**.

## Batch decision and approved scope

The user approved batching A24 and A22 after reporting that tapping the monitor opened the cover-letter tab, including while another tab was already open.

- **A24:** once per day, remove one previously hired person from active staff; cost 4 trust; do not rewrite the original hire's truth, score, or verdict.
- **A22:** show the complete readable URL and the employer's stated official domain; hostname mismatch is suspicious; URLs are inert; legitimate human links/distractors are allowed; only assign the tell when it is visible and inspectable.
- **Monitor routing:** the monitor glass is not a cover-letter shortcut. The LETTER object owns that action. An inbox glass tap returns to the applicant card; any other modal miss is swallowed.

## Technical trace / research basis

The source audit followed the live state path rather than adding a second decision system:

1. `RunGenerator.Build` already creates each applicant from an employer, synthetic/human truth, and applicant-facing documents. It had a public `id` field but did not populate it; this made applicant-keyed links/roster saves collapse to null. v168 now assigns a deterministic day/ordinal ID without consuming new RNG.
2. `Paperwork.For` owns the cover-letter text and flags; `TellCatalog` owns evidence family/category/surface; `EvidenceMap.ForTell` is the resolution map; `EvidenceLedger.OpenSurface` only yields tells on unlocked, opened surfaces. Therefore link evidence is generated only when an application URL is printed and is mapped to the existing Cover Letter inspection surface. The link tell is marked suspicious/non-factual, and `IsReasonSupported` recognizes it under Impersonation.
3. `LetterLayout.Wrap` previously treated long URL tokens like ordinary words, which could mark/truncate the hostname. v168 routes the URL line through the punctuation-aware, lossless `TextWrap.WrapAddress`, then checks exact reconstruction and address fit.
4. `ShiftController.Submit` owns the already-filed verdict/trust and the day/run counters; `EndDay` is the day boundary; `WriteTo`/`FromSave` are the save boundary. A24 keeps the roster and firing counters beside that state. `FireEmployee` changes only roster membership, trust, and firing counts; it does not call ScoringService or modify hire/rejection truth/counters.
5. `GameInputRouter` dispatches HUD objects before world fallback. The monitor route used to make the CRT itself open the cover letter and had no complete modal-owner rule. The route now resolves modal ownership before the room fallback, and its pure rule is called by the runtime router and exercised directly by tests.

The fairness policy is the user's approved rule, cross-checked against `docs/86-whats-owed.md`'s requirement that evidence be provable on the day it appears. CISA advises checking URLs for slight misspellings or incorrect domain extensions and recommends not clicking email links; that supports showing the full host as text and treating mismatch as suspicious evidence, not as proof or a live destination ([CISA](https://www.cisa.gov/resources-tools/training/tips-stay-safe-while-surfing-web-part-2-accessing-websites-securely)). Link display uses a reserved `.example` domain mapping, not real employer domains or live destinations. No browser, network request, or external URL-open path is introduced.

## Implementation inventory

- Stable per-applicant IDs, employer-specific official-domain labels, deterministic one-in-three application-link availability, and inert HTTPS application URLs.
- Synthetic lookalike URL only; human and human-bait links, when present, use the printed official domain. The mismatch tell is added only when a URL exists; the Cover Letter surface is available on every day in the current unlock table.
- Full URL printed in the letter and wrapped losslessly over lines; the official domain is printed alongside as the comparison reference.
- STAFF plate and personnel ledger page: selected person's name/role, active count, trust cost, PREV/NEXT, CLOSE, and FIRE. One fire per day; save/resume retains the active roster and spent allowance.
- Monitor power/card action no longer opens a letter. Inbox monitor tap returns to applicant details; other modal misses stay in their owner.
- New CoreTests for link seeding, human-link fairness, full URL rendering, tell reachability/reason support; firing amount/roster/counter/save/day-reset behavior; and monitor ownership. Added BUG-282 to `docs/90-bug-log.md`.

## Verification state (agent-side, source only)

- `dotnet run --project tools/CoreTests -c Release --no-restore`: **ALL TESTS PASSED** (including new A22/A24/router suites).
- `dotnet build tools/UnityStubs/CompileCheck.csproj -c Release`: **Build succeeded; 0 warnings, 0 errors**.
- `scripts/Test-ArtPipeline.ps1`: **ART PIPELINE OK**.
- `scripts/Test-Scripts.ps1`: **All scripts healthy**.
- `python tools/art/publish_to_unity.py --verify` and `python tools/comp/twin_desk.py --verify`: both **PASS**.
- `check_asks.py`, `check_asks_evidence.py`, `check_phase_board.py`, `check_orders.py`, `check_ghosts.py`, `check_menu_copy.py`, and `check_apply_fresh_install.py`: **PASS**. The menu-copy result here is agent-side reproducibility only; user's `check_menu_copy` review remains **UNCHECKED**.
- `git diff --check`: **PASS**. Unity `.meta` generation repaired `StaffPage.cs.meta` with 0 problems.
- `python tools/verify_fresh_clone.py`: **PASS** on implementation commit `4619fe2`; exported 1,941 files / 18.1 MB and verified the listed asset/import/render checks. The report/status update following this run is a documentation-only commit and will be rechecked.
- The official ZIP/Drive verification is the remaining delivery check.

Source tests do not establish Unity import, click geometry, visual legibility, save migration in an existing user save, device behavior, or first-time comprehension. The user must review the original project before the row can move beyond source-only status.

## Exact Unity review requested

1. Run the package in the original Unity project and inspect the Console/build result.
2. Approve an applicant; open **STAFF**. Confirm the roster shows the person's name and role, plus `TRUST COST TO FIRE: 4`.
3. FIRE once. Confirm that person disappears, trust falls by exactly 4, and the original applicant decision/identity is unchanged. Confirm FIRE is disabled for the rest of that day and no second employee can be fired. After the next day begins, the allowance is available again.
4. Find one human application with a link and one synthetic application with a link. In each letter, confirm `OFFICIAL DOMAIN` and the complete `APPLICATION LINK` are readable. Confirm the synthetic hostname differs visibly, the human hostname matches, and tapping/activating the printed text does not launch anything.
5. With the letter, Help, Alerts, Clipboard, Staff, and Inbox open in turn, tap the monitor glass. No tap may open a hidden cover letter. Inbox should return to applicant details; other modal misses remain on their own screen. With no modal open, the monitor only toggles its power/card state.

Return the full build/CoreTests output, one screenshot of the STAFF ledger before/after FIRE, and screenshots of the linked human and synthetic letters plus monitor behavior. Keep `check_menu_copy` explicitly **UNCHECKED** unless the user's handover separately reports it as passed.
