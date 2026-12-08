# CHECKLIST -- run this, in order, before every reply

Tick each line. If one cannot be ticked, the reply is not ready.

## A. Before touching anything
- [ ] `orders/00-READ-FIRST.md` re-read this turn.
- [ ] `orders/01-art-rules.md` re-read (menu = the standard, copy the function).
- [ ] `orders/02-report-format.md` open while writing the reply.
- [ ] `orders/03-unity-and-bundle.md` open if a bundle is being handed over.
- [ ] `orders/04-IMPORTANT-MEMORY.md` -- the player's own words, verbatim, this turn's instructions included.
- [ ] `docs/mobile-polish-batch-map-research.md` whenever the A16/mobile-polish batch is active; update its existing MP rows and evidence instead of restarting or duplicating the research.
- [ ] `orders/10-interface-standard.md` re-read before touching ANY screen: one control row, the exit left-most on it,
      labels that fit their plates, every printed pair above the 3.0 contrast floor.
- [ ] `orders/05-phases.md` -- know the phase, the phases left, and this phase's remaining steps.
- [ ] **Read `docs/95-THE-ASKED-FOR-LIST.md` AND `TO-DO-BOARD.md` before work; update every touched item, current state, evidence path, and next action as work progresses.** The A-list is authoritative; the old board is historical/secondary and must link back to `docs/95` and `orders/05` rather than override them. `python tools/check_asks.py` must print PASS before the reply.
- [ ] **Efficiency + accuracy (user direction):** batch compatible work and finish promptly, while preserving all verification gates; speed is never a reason to skip evidence or overstate completion.
- [ ] Git author identity supplied by the user is `June0904 <ilczar9@gmail.com>`; if needed, set it repo-locally only. Never silently choose or configure a global identity.
- [ ] The workspace is clean: no stale bundles, no scratch PNGs, no tool caches.
- [ ] **DRIVE-FIRST DELIVERY, EVERY RESPONSE (user's latest correction):** upload the official versioned ZIP and
      round report/research notes to Drive folder `1M9chjpPJMvtnMpyEoFEf3esqMC75T7xw`; verify the exact parent,
      name, size and available hashes/bytes; only then remove local duplicate delivery artifacts. Never delete the
      active source repo, `.git`, actual source edits, user uploads or unrelated proof. State Drive link, filename,
      size, SHA-256, deleted duplicate paths, and ZIP/PowerShell-versus-direction-only status in the reply. If a
      bundle/upload/verification cannot be completed, say so and preserve the only copy. This requirement applies
      to EVERY response with deliverables, not just the last response of a round.

## B. While working
- [ ] **Batch by default:** complete compatible, sufficiently specified work and its checks before replying; do not pause for confirmation after each intermediate step. Ask only when a real ambiguity, safety boundary, or required authorization blocks the next action.
- [ ] Did I look for an existing generator before writing anything new? (`make_menu_room`, `make_desk_room`,
      `make_desk_props`.)
- [ ] Is the new thing a **call** to the menu's function, or a second drawing of it? If a second drawing, stop.
- [ ] Have I checked the numbers, not the picture: surface rows, base rows, anchor y-UP conversion?
- [ ] Have I looked at the render, not just the code?
- [ ] Have I bounds-guarded any `putpixel` loop with a computed coordinate?
- [ ] If I changed something the menu uses, did I verify the menu is **byte-identical** afterwards?

- [ ] Every control the pointer can land on LIFTS on hover and again when chosen (`DeskReadTests.HoverLifts`) --
      a control whose hover is its own idle is a control nobody believes in.

## B2. THE HANDOVER ITSELF (added v130.51, after BUG-179/180/181/182 -- four attempts lost to wrapper code)
- [ ] **What the player pastes is a FILE in this repo, quoted verbatim from that file.** Not a block retyped into
      chat. If the file and the message can differ, they will.
- [ ] **The first script of a round is READ-ONLY.** It reports what is on disk and touches nothing. Mutation is
      a second, separate step, run only after the report has been read.
- [ ] **No function is named after the program it calls** (`function Git` calling `git` recurses).
      `python tools/check_powershell_syntax.py` fails the build on this -- run it before shipping a script.
- [ ] **The short block and the long block use the SAME helper names.** A helper name is part of the interface.
- [ ] **`$LASTEXITCODE` is read immediately after the native call**, before any pipe. Never after `ForEach-Object`.
- [ ] **No path is assumed.** The bundle and the repo are SEARCHED for and printed, or the failure lists where it
      looked. "Put the file here first" is not a step.
- [ ] **stderr is not failure.** A native program's exit code decides, never the colour PowerShell prints.
- [ ] If a paste attempt fails, **the next reply is a smaller script, not a better one** -- and it does not
      re-ship game code until the previous round's log has been read.

## C. Before saying it works
- [ ] `python tools/check_csharp_locals.py` -> `0 duplicate local(s)`
      (v130.51, BUG-185: six compile errors reached the player because no gate compiles anything. This is the
      one class that can be checked without a compiler, and it is checked against a planted copy of its own bug.)
- [ ] `python tools/check_project_files.py` -> `PASS: ... project file(s) load ...`
      (v130.51, BUG-184: an XML comment containing a two-hyphen dash pair made MSBuild refuse to load
      CoreTests.csproj, so the entire gate suite was unreachable and every other gate was green.)
- [ ] `CoreTests` -> `ALL TESTS PASSED`
- [ ] `CompileCheck` -> `0 Error(s)`
- [ ] `Test-ArtPipeline.ps1` -> `ART PIPELINE OK`
- [ ] `publish_to_unity.py --verify` -> sprite count + sha256 verified
- [ ] `twin_desk.py --verify`
- [ ] `verify_fresh_clone.py` -> `PASS`
- [ ] The measured number for any light/position change is quoted in the reply.
- [ ] `python tools/check_asks.py` -> `PASS: ... asked-for rows intact`
- [ ] `python tools/check_asks_evidence.py` -> `PASS: ... every file and every gate they cite exists` (v130.60)
- [ ] `python tools/check_phase_board.py` -> `PASS: eight phases, every bar is ten cells` (v130.60)
- [ ] Anything unverified is named as unverified.

## D. The reply itself
- [ ] All four headings, spelled exactly: **What I did / What you did / What to expect / What's next**.
- [ ] "What I did" is an instruction list for the player, and it contains the **full PowerShell block**.
- [ ] The PowerShell block is complete: copy the zip, extract, apply, push, and write the gate log to a file.
- [ ] "What I did" says which file to send back and where the ERROR lines are in it.
- [ ] Every reply names **what was added/changed**, **how to trigger/check it**, and **what the player should do next**.
- [ ] Every "what to check" is operational: exact screen/modal + required state, exact tap/key/target, expected visible/action result and invariants, actual observed result only if evidenced, and the exact screenshot/video/log filename and location to return. No vague "please test" and no source-test-to-runtime overclaim.
- [ ] State the batching decision: which related, fully specified items were grouped and what remains separate/unresolved; honor the player's request to batch compatible work.
- [ ] Include relevant side notes/caveats, especially destructive apply effects and evidence limits.
- [ ] For each implementation, perform and summarize deep research; say which concrete implementation choices it informed and cite reliable sources.
- [ ] State explicitly whether the reply includes a ZIP and exact PowerShell command, or is only research/direction with no bundle/command.
- [ ] "What you did" records the player's instructions from this round, in their own terms.
- [ ] "What to expect" names what is deliberately **not** done.
- [ ] The phase line: current phase, phases left, what is left in this one.
- [ ] No claim of "works" without a render or an executed check.
