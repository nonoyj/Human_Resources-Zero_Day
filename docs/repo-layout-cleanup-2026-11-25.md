# Repository organization and v184 integration status

## Target

The user requested that the **whole project** be organized for a source handoff and selected v184 as the version public `main` should represent. This is not a request for an Android store release.

## Public repository finding

After README PR #10 merged, public `main` was at merge commit `d30cabe`, based on v177 source. The public `unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs` reports BuildVersion 177, while the new README describes v184. The next source-integration PR must bring the full v184 source tree to `main` so the source and documentation agree.

The user's v184 branch contains private-email commit metadata and has local Unity changes outside its commits. Do not push that history directly, make the user's email public, or disturb the original working tree. Prepare the integration from a clean worktree based on current `origin/main`, squash the committed v184 tree delta, and author the new integration commit with the GitHub-provided noreply address. The user-supplied PowerShell squash merge completed in `submission/v184-source`; it staged 93 files and was not committed at the time of this note.

## Root-level documentation cleanup

- Keep the root README, current HANDOFF and compact status index easy to find.
- Preserve the prior root `HANDOFF.md`, `TO-DO-BOARD.md` and `Research-v130.179-sweep-plan.md` in `handoff/archive/legacy-root-docs/`. Before publication, redact private account email addresses and document any such redaction in the archived copy.
- Replace the root HANDOFF and TO-DO board with short, current summaries that point to the authoritative A-list, eight-phase board, ledger and v184 handover.
- Keep the Unity project, art, content, scripts, tools, backend and prototype directory structures unchanged. Do not move Unity assets or `.meta` files; their paths and GUIDs are project inputs.

## Acceptance / remaining checks

- Review the v184 source-integration diff before commit; confirm it contains the intended source/docs changes and no unrelated Windows working-tree files.
- Run the repository's document/source gates on the clean integration worktree.
- Push the sanitized integration branch and merge its PR; only then is public `main` aligned to v184.
- Recheck the public `main` runtime version and README after merge.
- P6 remains 2/8. `check_menu_copy` remains **UNCHECKED**. Device installation/launch, safe-area/touch checks, and the three-profile QA matrix remain open.
