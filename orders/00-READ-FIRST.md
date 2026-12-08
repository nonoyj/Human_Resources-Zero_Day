# CURRENT ROUND OVERRIDE -- READ BEFORE THE HISTORICAL NOTES

**Latest standing user correction -- every response:** upload the official ZIP and round report/research notes to the approved Google Drive delivery folder, verify them, then remove only local duplicate delivery artifacts. Preserve the active source project, `.git`, actual edits, uploads and unrelated proof. The visible response must provide the Drive link/identity/hash and explicitly distinguish a real ZIP + exact PowerShell command from direction-only. Do not claim upload or delete the only copy if a gate or verification is blocked. The exact user request and enforcement steps are on the first page of `04-IMPORTANT-MEMORY.md`, `CHECKLIST.md`, and `02-report-format.md`.

**Newest user correction:** "We'll be quick and increase accuracy this time and always update and read to do list to finish them quickly". Read and update `docs/95-THE-ASKED-FOR-LIST.md` and `TO-DO-BOARD.md` each round; batch compatible work efficiently without skipping gates. Authorized repo-local Git author: `June0904 <ilczar9@gmail.com>`; do not set global config.

**Concrete "what to check" contract (2026-11-25):** every player-facing check instruction must name the exact screen/modal and prerequisite state, the exact tap/key/target, the expected on-screen text/layout/action/result plus invariants, and the exact screenshot/video/log evidence and output location to return. State actual results only when shown by evidence. Do not write generic "check it" requests or treat tests/offline renders as Unity runtime proof; see `orders/02-report-format.md` and `CHECKLIST.md`.

**The user's latest direction supersedes the older one-time TEST-ONLY wording:** deliver A16 into the original Unity repository, `C:\Users\User\HR-ZeroDay` (project `unity\`); do not create/use a separate test project and do not call the integration a one-time test candidate. This does not itself mean release approval. Keep the apply preflight read-only first, then apply only after the player reviews it.

**Drive-first hygiene:** once a round artifact/report is complete, upload it to the HR-ZeroDay Drive `bundles/` or `living-docs/` folder, verify the upload (name, size, and SHA-256 where available), then remove the finished duplicate from the workspace. Do not delete the source repo, `.git`, user uploads, or unrelated proof.

**Version is not identity.** The player-reported v138 apply log gives SHA-256 `bbd2d3b93e250c2eec6a96a45d19a95fb10e1ea13ab49c818b7c8182e6e97d9a`, size 49,663,845 bytes and adopted history at `42633e5`. It is not byte-identical to a later refreshed v138 artifact (`24f3af7be28e63a0dd772f953dd5ded3e5439a9d5d5366a29bdc50e686473aeb`, 49,680,143 bytes, source `31b248a`). Never treat matching `v138` labels as matching source. The refreshed source must use a new version number.

---

# ORDER 00 -- READ THIS BEFORE EVERY REPLY

This file is the **gate**. Every response starts by working through `CHECKLIST.md`. If that file has not been
re-read in this turn, the response is not ready.

The other files in this folder are one subject each, and `CHECKLIST.md` indexes them:

| File | What it holds |
|---|---|
| `CHECKLIST.md` | the tick-list, walked before every reply |
| `01-art-rules.md` | copy the menu; placement; props in the surface's layer |
| `02-report-format.md` | the four headings, defined; the mandatory PowerShell block |
| `03-unity-and-bundle.md` | source of truth, what each gate's pass looks like, the bundle |
| `04-IMPORTANT-MEMORY.md` | the player's corrections, verbatim, newest first |
| `../docs/95-THE-ASKED-FOR-LIST.md` | **EVERYTHING HE HAS ASKED FOR, with a state and an evidence path per row** -- gated by `tools/check_asks.py`; a deleted row fails the build |
| `05-phases.md` | phase board, steps left in each, and every pending item |
| `99-v130.51-what-I-need.md` | **this round's handover**: BUG-178 -- the inbox was a sheet over the desk and he said the MONITOR should switch cards. The sheet is deleted, the mail is on the glass, and three gates keep it there. Three questions at the end, all about the tube |
| `../docs/92-THE-LEDGER.md` | **the player-facing ledger**: every finished thing with its proof, every open item, every phase, what is owed by him -- **update it at the end of EVERY round** |
| `06-art-and-light-research.md` | the study (colour, light, texture, UI, mobile, animation) with **the enforcer named next to each rule** |
| `07-THE-REPO.md` | the repo in undeletable memory: what the game is, its mechanics, its locked decisions |
| `08-angles-and-placement.md` | the second study: perspective, desk zones, occlusion, a person behind a table, mobile hover, pacing, animation |
| `10-interface-standard.md` | **the interface standard** (v130.31): one control row, one exit, labels that fit, the contrast floor |
| `09-what-we-learned.md` | **the ledger of every bug, as a rule, sorted by the symptom you would see.** Read this first when something breaks |
| `../docs/21-agent-handover.md` | **the handover for a NEW agent or a new backend model**: what the game is, the ten rules, what is built, what is not, what to do next |
| `../docs/mobile-polish-batch-map-research.md` | Current bounded mobile-polish issue map, research, evidence limits, acceptance criteria, and open tests; extend it rather than creating a parallel backlog |
| `RUN-v130.51.ps1` | the one-paste handover for this round (verifies the bundle, applies it, runs every gate into `gate-v130.51.log`, merges to main) |
| `PASTE-v130.51.ps1` | the short paste: extract, delete the retired sheet by hand, commit, push, merge |

## The four-heading report -- the exact definition

The player corrected my reading of these headings once, so they are written down verbatim:

```
## What I did      -> WHAT YOU TOLD ME TO DO, as an instruction list, INCLUDING the PowerShell
                      command I am giving the player. This is my deliverable to them.
## What you did     -> WHAT THE PLAYER DID: the instructions and corrections they gave me.
## What to expect   -> what they will see, where, and what is deliberately NOT done.
## What's next      -> the ordered next steps, smallest first.
```

The distinction matters and has been got wrong twice: **the headings describe the reader's actions, so
"What I did" is my instruction to the player** -- it is not a diary of my edits. A diary of my edits belongs in
`What to expect` or in the commit message, never in `What I did`.

## The six hard rules

1. **Always hand over the command.** Every delivery ends with a PowerShell block the player can paste, that
   extracts the bundle, applies it, pushes it, and **pipes the gate output to a file they can send back**.
   A bundle without that block will not be extracted, and refusing is correct.
2. **The player's owed output is part of the deliverable.** "What I did" says exactly which log file to send
   back and where to look in it for the ERROR lines.
3. **Copy the menu; change only what the game requires.** Not "in the same palette", not "the same vibe" --
   the same *function*. If it exists in `make_menu_room`, call it.
4. **Never guess.** Every claim is a render or an executed check with its output quoted.
5. **State the phase.** Every response names the phase we are in, the phases left, and what is left in this one
   (see `PHASES.md`).
6. **Verify alignment numerically.** Anchors are y-UP; a prop's base sits ON the surface line; nothing is drawn
   in a band another layer covers. Check the numbers, then look at the render.

## Why this folder exists

The player asked, on 2026-11-28: *"make a folder for it that you will always check and it will contain EACH AND
EVERY instructions I have given to you all this time that you need to do at every response."* That is this
folder. Each entry in it came from a round where I got it wrong.
