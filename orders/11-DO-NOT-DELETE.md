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
| **the bundle zip in the repo root** | 22+ MB | upload the official versioned bundle to the approved **Drive** folder, verify it there, then remove the local ZIP; the active workspace keeps the tracked source tree and manifest, not a duplicate delivery ZIP |
| **screenshots in `uploads/`** | 1.3 MB and growing | inspect/read each image, upload user-relevant evidence to its Drive round folder, verify the uploaded file, record what it shows, then remove only the confirmed duplicate; keep the original if it has not been read or verified |
| **dependency caches / tool outputs** | variable; rebuildable | remove `.cache`, `.local`, `.dotnet`, `.nuget`, `bin/`, `obj/`, `__pycache__/` after tests; never mistake these for source |
| **untracked user/personal files** | contents may be unique or sensitive | never bulk-delete or blindly upload; read/identify first, retain unrelated personal material outside project archives, and preserve project evidence before cleanup |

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

---

## 8. DRIVE IS THE ARCHIVE; THE WORKSPACE IS THE EDITING COPY (player-approved 2026-11-25)

Google Drive can preserve and return files, but it is not a mounted working tree: code cannot be edited, built, or
Unity-tested in-place there. Keep one active Git checkout in the workspace for source edits and tests; use the
user-approved Drive project folder as the archive for complete versioned bundles, reviewed evidence, and round
notes. The official bundle contains the complete tracked repository snapshot and Git history, so do not upload
thousands of tracked source files as unrelated duplicates unless the player specifically asks for that layout.

### Archive structure and lifecycle

- Work only under the approved parent folder `v130.203-original-project-review` (Drive folder ID
  `1fny-poVYyAEJV-DL7Yzn8pRJB5ozjfsZ`) unless the player authorizes another. The player has authorized creating
  subfolders there. Existing children group current delivery (`v133-current-delivery`) and the old round
  (`v130.203-previous-round`); continue with one versioned current-delivery folder and an archive folder per
  superseded round. Keep screenshots/review notes with the round they describe.
- Build the official ZIP from a clean commit. Run its manifest, bundle-shape, publish and HANDOVER checks before
  upload. Upload the exact ZIP; record its name, Drive link, size and locally computed SHA-256 in the reply/round
  ledger (not inside the ZIP itself, which would make the hash self-referential).
- After upload, retrieve the Drive file's metadata and verify its ID, parent, exact name, byte size, and MD5
  against a locally computed MD5 when available. For a claim of byte-for-byte SHA verification of the Drive copy,
  download that exact Drive ID and recompute SHA-256; metadata/listing alone is not content verification.
- Only after the final Drive copy is verified may the local delivery ZIP or a duplicate evidence file be removed.
  Keep a previous official bundle until the replacement is uploaded and verified; then move it into its archived
  round folder, or trash it only when the user explicitly requested cleanup and the current archive is confirmed.

### Read-before-claim rule

- **A check must read the file it claims to check.** A Drive listing, name, description, size, MD5, search snippet,
  or a prior note is not a content review. For text/Markdown/PDF/Office, read the actual file with the Drive read
  tool and inspect the relevant content. For images, open/read the image and inspect what it depicts. For ZIP/code,
  download the exact version, verify its manifest/hash, then inspect or test the files from that extracted copy.
- When bringing an archived code file back for work, identify it by exact Drive file ID and path/name, download it
  into the active checkout, verify it against the archived bundle's manifest, and read it locally before editing.
  Never patch a source based only on a file's Drive name or a remembered earlier version.
- Do not upload `.arena-env`, credentials, tokens, `.git/config`, caches, build outputs, or unrelated personal
  files into the project archive. The player's request to transfer project files means all needed tracked source,
  docs, proof and version history are retained in the complete bundle, not indiscriminate copying of every local
  cache or private file.

**Budget closeout:** after a verified Drive upload, remove only known-rebuildable caches and verified duplicate
artifacts. Run `python tools/check_workspace.py`, inspect `git status --short`, and report raw workspace size as
well as the gate's snapshot count. If a platform warning names files that were not saved but does not list their
paths, say the exact paths cannot be recovered from that warning; audit current tracked files and nontracked user
files separately rather than claiming the missing list was identified.
