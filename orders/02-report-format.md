# ORDER 02 -- THE REPORT FORMAT, AND THE POWERSHELL HANDOVER

## The where-we-are box -- mandatory, above the headings, every reply

The player asked for this on 2026-12-02: *"This is becoming a little confusing, kindly state what we are doing in
every response from now on."* Three lines, before anything else:

```
WHERE WE ARE:            P<n> -- <phase name>. Task: <the one thing being done right now>.
WHAT I AM DOING NOW:     <one sentence, concrete>.
WHAT YOU DO NEXT:        <one sentence, one action>.
```

Then the four headings. The box is not a replacement for them and it does not replace the phase board.

## The headings, defined

```
## What I did
```
**= what the player must do, written as instructions, including the PowerShell.** It is the deliverable. It is
not a diary of my edits; my edits appear in `What to expect` and in the commit message.

```
## What you did
```
**= what the player did**: their instructions and corrections this round, in their own terms.

```
## What to expect
```
**= what they will see and where, plus what is deliberately not done.**

```
## What's next
```
**= ordered next steps, smallest first.**

## Drive upload and workspace cleanup -- mandatory every response (latest user correction)

The user explicitly corrected the missed delivery: *"you did not send the workspace files over to our google drive, and remove their existence in this workspace. KINDLY PUT IT IN THE MUST READ FILES TO ENSURE IT HAPPENS IN EVERY RESPONSE"* and *"you did not tell me whether you have a zip file or a powershell command you want me to do or you are just updating me"*.

Before every deliverable response, upload the official versioned project ZIP plus the round's report/research notes to the approved Drive folder, verify parent/name/size and hashes/bytes where available, and only then delete local duplicate delivery artifacts. Keep the active source repo, `.git`, actual source edits, user uploads and unrelated proof. The visible report must give the Drive link, exact name, size, SHA-256 and deleted duplicate paths. It must explicitly say whether a ZIP and exact PowerShell command are included, or this is direction-only. If bundling/upload/verification is blocked, be direct and preserve the only copy; do not pretend delivery happened.

## Batch execution, speed and accuracy (newest user correction)

The user said: **"We'll be quick and increase accuracy this time and always update and read to do list to finish them quickly"**. Read `docs/95-THE-ASKED-FOR-LIST.md`, `TO-DO-BOARD.md`, and `orders/05-phases.md` at the start of each batch; update affected states/evidence/next actions before replying. Complete compatible, sufficiently specified work and its checks in one pass; stay concise and efficient without skipping gates or accuracy checks. Do not pause after intermediate tool calls. Pause only for genuine ambiguity, safety boundary, or missing authorization.

## Git author identity supplied by user

For commits in this repository, the user explicitly supplied `June0904 <<YOUR_GITHUB_NOREPLY_ADDRESS>>`. Set with `git config --local user.name 'June0904'` and `git config --local user.email '<YOUR_GITHUB_NOREPLY_ADDRESS>'` only when needed; never configure globally or use it for unrelated accounts.

## Git push troubleshooting: check root and local ref first

The v180 push incident established two distinct errors. `main has no upstream` means the current local branch lacks an upstream configuration; it is normally fixed by `git push --set-upstream origin <local-branch>`. `src refspec main does not match any` means the selected repository context has no local ref named `main` (for example, the command ran from the wrong checkout, the branch has a different name, or HEAD is detached/has no commit). It is not an authentication error.

Before prescribing a push command, confirm the user's actual project root, branch, HEAD and remote with read-only commands:

```powershell
Set-Location 'C:\Users\User\HR-ZeroDay'
git rev-parse --show-toplevel
git status --short --branch
git branch --show-current
git branch --list
git log -1 --oneline --decorate
git remote -v
```

For the confirmed v180 checkout, these returned root `C:/Users/User/HR-ZeroDay`, branch `main`, and HEAD `17782d8`. The correct upstream-setting command from that root is `git push --set-upstream origin main`. A later attempt reached GitHub but was rejected with `GH007: Your push would publish a private email address`. This is distinct from the earlier local-ref error and confirms the push reached the remote; the branch update was rejected, so no successful push is established. The rejected commit `17782d8` is authored and committed as `June0904 <<YOUR_GITHUB_NOREPLY_ADDRESS>>`; the repo's single local commit is one ahead of the observed remote `d61f01d`.

For a private-email-safe correction, do not disable privacy or publish the personal address. The user should copy their account-specific GitHub noreply address from GitHub Settings > Emails, set it **locally in this repo**, and amend only the unpublished commit metadata (the tree/code stays unchanged):

```powershell
git config --local user.name 'June0904'
git config --local user.email '<YOUR_GITHUB_NOREPLY_ADDRESS>'
git commit --amend --no-edit --reset-author
git show -s --format='commit=%h%nsubject=%s%nauthor=%an <%ae>%ncommitter=%cn <%ce>' HEAD
git push --set-upstream origin main
```

Replace the placeholder locally; do not send the address in chat. Confirm the shown author/committer are `June0904` plus the noreply address before pushing. This rewrites the unpublished commit hash but not its tree. If the amended push is rejected because the remote moved, stop and share the full output; never force-push. Keep all identity configuration repo-local, never global.

## Required content in every response (user instruction, 2026-11-25)

Always make these items explicit, under the four headings above:

1. **What was added or changed:** name the feature/fix, version, and what did (and did not) ship. Distinguish source edits, a bundle, an applied build, and Unity evidence.
2. **How to trigger or check it (concrete acceptance checklist):** for each changed item, specify (a) the exact screen/modal and required game state or save prerequisite, (b) the precise tap/key/action and target, (c) the expected visible text, layout/action/result, including what must remain unchanged, (d) the observed outcome only when evidence actually exists, and (e) exactly what proof to return (named screenshot/video/log and where it is saved). Never substitute a generic "check it" or report source tests as Unity runtime proof. For command-based work, give the exact command and output path.
3. **What the player should do next:** one ordered action at a time, plus exactly what to send back and where to find it.
4. **Batch decision:** when the player has asked to batch work, name the related, sufficiently specified items grouped together and what stays separate or awaits a decision. Do not silently drop the batching instruction or invent unspecified scope.
5. **Side notes:** include relevant caveats (destructive apply, deleted untracked files, save-state prerequisites, unverified visuals); label them as side notes. Do not bury a blocker.
6. **Research:** for each implementation, summarize the deep-research findings, cite reliable sources in the visible reply, and state which concrete design/implementation choices follow from them. Do not dress up a quick search as deep research.
7. **Delivery mode:** explicitly say whether this reply includes a versioned ZIP and exact PowerShell apply command, or is research/direction only with no bundle/command.

Missing any of the four = incomplete delivery. This has been missed twice and refused twice.

## The PowerShell block -- mandatory every time

**Corrected 2026-12-01 (docs/97, Mechanism A).** This section previously specified a block that ran `git pull`,
`Expand-Archive`, `Apply-Bundle.ps1 -Reinstall`, `Push.ps1` and four gate commands -- **fetched from a git repo**.
This project does not deliver through a repo. It delivers a zip from Google Drive, and the repo is not on the
player's machine in the shape that block assumes. The order and the reality disagreed for twenty rounds; the order
lost, and every round I invented a new block instead.

That is the origin of seven competing "run this" scripts and of four delivery failures. So the block is no longer
improvised:

**The deliverable is `orders/HANDOVER.ps1`.** One file, committed, attached to the reply, and quoted verbatim if the
player needs to paste it. It is not regenerated per round; it reads the round's version **from the bundle it is
given**, so it cannot name a round it is not installing.

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1 -Check     # inspect, change nothing
powershell -NoProfile -ExecutionPolicy Bypass -File .\HANDOVER.ps1            # apply, build, run
```

Its four guards are mandatory and gated by `tools/check_handover.py`:

1. a **read-only** mode, so the first contact with the player's machine cannot destroy a round;
2. a **zip header check** (`0x50 0x4B`) before hashing, because a private Drive file serves an HTML page that saves
   perfectly under a `.zip` name (BUG-201);
3. a **build-exit check** before any run, because `dotnet run` executes the previous binary after a failed build
   (BUG-203);
4. a **build-number proof** before any gate result, because a verdict about the wrong code is worse than none
   (BUG-198).

A round that needs something else does not get a second script. It gets `HANDOVER.ps1` with another flag.

## What the player sends back

1. The whole output, from `==> the bundle` down. Not the FAIL lines alone: the `[ok]` lines are what made BUG-202
   diagnosable, and a player who sent only the error got a patch to the wrong thing.
2. The sha256 the script printed, if it stopped on a mismatch.
3. A screenshot, if the round changed a surface -- and `tools/dump_screen.py` output so the screen can be read
   without launching Unity.
