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
