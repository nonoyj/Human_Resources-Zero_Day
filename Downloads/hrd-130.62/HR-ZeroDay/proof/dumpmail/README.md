# proof/dumpmail -- the screen, printed

`dotnet run --project proof/dumpmail` prints the ACTUAL rows `InboxRules.MailLines` produces as an ASCII glass.

## Why this exists

On 2026-12-01 every gate in the suite passed while the mail screen was eating the word `POSITION` out of a subject
line and stamping `~MORE` onto pages that had already said `1/2` in their heading (BUG-205). No gate noticed,
because no gate had been written to ask. Twenty seconds of printing the real output found it.

**A gate asks a question someone thought to ask. A dump shows what is on the screen.** Every round that changes a
surface should ship its dump in the reply, so the player can read what the screen will say without launching Unity.

## What it prints

Four emails: a lookalike hostile (the tell is `-support` in the domain), a plain real one, one with a long sender
and subject, and the same email after being answered. Each with its row count, the glass height, and its sheet count.
