# ORDER 11 -- WHAT MUST NOT BE DELETED, AND WHY NOTHING ELSE GETS TO DECIDE

**Written 2026-12-01, at the player's instruction:**

> *"Maybe you should write something on our must not delete files in order to avoid further mistakes and we can go for
> a smoother run on our sessions, its been bug fixing and recovering nowadays rather than making progress."*

That sentence is the whole justification. Two consecutive sessions were spent recovering from deletions and
half-deletions. This file is the answer to it, and it is built so that **it enforces itself** -- a list that depends
on my memory is the thing that failed.

---

## 1. Why a list was not enough before

This project already had one. `docs/90-bug-log.md` records, in its own words, that when a fix "lived in the
workspace and not in the thing the player pastes", rounds were lost. `docs/97` measures the result: **48 of the last
60 commits produced no game.**

The pattern in every loss was the same shape: **something was deleted, moved, or replaced, and the thing that
depended on it was not consulted.** So this file does not list what to keep. It lists what breaks when each thing
goes, and pairs every entry with a gate that fails the moment it does.

---

## 2. TIER 0 -- cannot be deleted or replaced by anything, ever

| what | where | if it goes |
|---|---|---|
| **`docs/95-THE-ASKED-FOR-LIST.md`** | the player's own words, 34 rows | the reasons for every round disappear. Rows are only ever **added to or re-stated**, never removed, never reworded |
| **`docs/90-bug-log.md`** | ~5,700 lines, every closed bug | the same mistake is made again. It has happened: BUG-182 diagnosed the plumbing loop, then BUG-200-207 repeated it six times |
| **`docs/92-THE-LEDGER.md`** | what shipped, with hash and Drive id | "what is the current build" has no answer, and a stale bundle gets described as current (BUG-206) |
| **`orders/00` through `11`** | the standing orders | the rules stop existing the moment they are inconvenient. `02-report-format.md` was ignored for twenty rounds because nothing checked it |
| **`orders/HANDOVER.ps1`** | the single deliverable | the player is handed a script that is not the one that was tested |
| **`content/emails/*.json`** | 15 templates, 8 real / 7 hostile | the mail screen has nothing to show, and every fairness gate loses its subject |

**Gated by:** `tools/check_orders.py` (file must exist, be non-trivial, contain its required section),
`tools/check_asks.py` (every row keeps a state word and an evidence path), `tools/check_handover.py` (exactly one
deliverable).

---

## 3. TIER 1 -- code the player's screen depends on

Deleting or "simplifying" any of these reproduces a bug that is already closed:

| what | if it goes | the bug it reopens |
|---|---|---|
| `Core/Rules/InboxRules.cs` -- `ReadingLine` | the plate prints its own arithmetic | **BUG-197** (`INBOX 0/2` with 2 waiting) |
| `Core/Rules/TextWrap.WrapAddress` | an address is one unbreakable word and is cut | **BUG-204** (the domain tail -- the whole tell -- destroyed) |
| `Core/Rules/InboxRules` `MailContentRows` single source | two row budgets that agree by luck | **BUG-196**, **BUG-195** |
| `Game/Desk/InboxGlass.InkFor` | every rank paints the same ink | the four-ink screen collapses to one ribbon |
| `tools/UnityStubs` -- `Color32Util.Same` | a gate compiles `==` on a type Unity has no operator for | **BUG-203**, and the player's editor breaks |
| `RuntimeStateDump.BuildVersion` | provenance is a lie | **BUG-198** (five rounds of false evidence) |

**Gated by:** `tools/check_one_source.py`, the CoreTests suite, and `tools/check_build_version.py`.

---

## 4. TIER 2 -- must never enter the workspace again

This is the list that caused the two budget warnings.

| what | cost | rule |
|---|---|---|
| **`.dotnet` / `.dn` / any SDK** | **772 MB, ~8,000 files** (BUG-208) | a compiler is a tool, never an artifact. It belongs in a snapshot-excluded path -- `.local/` -- and is deleted when the round ends |
| **`.git/objects/` loose blobs** | **203 MB of unreachable SDK blobs** survived a reverted commit and were counted in the budget | never `git add` a build tool. If it happens: `git reflog expire --expire=now --all && git gc --prune=now` |
| **`bin/`, `obj/`, `Library/`, `Temp/`** | build output | gitignored, removed before any snapshot |
| **the bundle zip in the repo root** | 22 MB | it lives on **Drive**; the workspace keeps the manifest, never the artifact |
| **screenshots in `uploads/`** | 1.3 MB and growing | read them, note what they show, then remove the file |

**After cleanup this workspace is 31 MB / 1,586 files**, against a 128 MB / 10,000-file budget. That is the number
to keep.

**Gated by:** `.gitignore` (`.dn/`, `**/bin/`, `**/obj/`, `*.zip`), and `tools/check_workspace.py` below.

---

## 5. THE RULE THAT ACTUALLY PREVENTS THIS

**Nothing is deleted until the gate that depends on it has been asked.**

Concretely, before any `rm`, `git rm`, or "cleanup":

1. **Search for the dependents.** `grep -rn "<name>" --include=*.cs --include=*.py --include=*.ps1 .`
2. **Ask the gate.** Run the check that owns that file. If it passes only because the thing is gone, the deletion is
   wrong -- a green gate after a deletion is evidence of a blind gate, not of a safe deletion.
3. **Prefer retiring to deleting.** Move it to git history (`git rm`, which keeps the blob) rather than erasing it.
   Every one of the seven handover scripts is still recoverable; they are gone from the working tree, not from git.
4. **Never delete the only copy of anything the player cannot regenerate.** The bundle, the asked-for list, the bug
   log, the ledger: the player has no way to reconstruct these. I do.

---

## 6. What to check, every round, in one command

```powershell
python tools\check_orders.py; python tools\check_asks.py; python tools\check_handover.py; python tools\check_workspace.py
```

If all four pass, nothing on this page has been lost. If any fails, **the round does not ship** -- that is the point
of putting the list in a gate rather than in a sentence.

---

## 7. The honest limitation

This file cannot stop a future round from deleting something. It can only make the deletion fail a gate in the same
minute. That is a real limit, and the reason the list above is paired with checks rather than trusted: **the
previous version of this idea was a bug-log entry, and it did not survive contact with the next round.**
