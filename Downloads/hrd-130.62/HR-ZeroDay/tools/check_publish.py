#!/usr/bin/env python3
"""
THE STALE-PUBLISH GATE (v130.58, BUG-206, the second time).

On 2026-12-01 I published a bundle at 13:24, fixed five compile errors at 13:36, and told the player v130.57 was
ready. His run reproduced errors I had already fixed. I called that BUG-206 and wrote it in the log.

Then I did it again. At 13:42 I published v130.57 and verified it -- honestly, anonymously, gates green -- and then
wrote `docs/97`, `orders/11-DO-NOT-DELETE.md`, `orders/HANDOVER.ps1` and two new gates. **The published bundle does
not contain any of them.** The game code is right; the tree the player receives is not the tree I describe.

The lesson is not "be careful". The same class has now cost four rounds, and the reason is structural:
**publishing is a manual step at the end, so it races every edit that follows it.**

So this gate removes the race. It compares the archive's own manifest against the working tree, file by file:

  * a file in the tree that the archive does not have  -> the bundle is BEHIND the repo
  * a file in the archive whose hash differs from the tree -> the bundle is STALE
  * a file in the archive that the tree no longer has -> the bundle is AHEAD (a retired file)

Run it BEFORE uploading, and again against the downloaded copy after uploading. The second run is the one that
proves the player gets the tree that was described.

USAGE  python3 tools/check_publish.py <bundle.zip>
"""
import hashlib
import os
import subprocess
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MANIFEST = "HR-ZeroDay/bundle-manifest.sha256"

# files that legitimately are not in the bundle: transport, generated, excluded by the builder
NOT_SHIPPED = {".gitignore", "bundle-manifest.sha256"}

# THE JOURNALS. These files record what happened, which means the entry for a round is written AFTER that round's
# bundle is built and uploaded -- the ledger row contains the hash, so it cannot precede the thing it hashes.
# They are therefore allowed to be BEHIND the tree, but only on one strict condition: every line the bundle carries
# must still exist, in the same order, in the tree. That proves nothing was lost or rewritten, only added to.
# Any other file that differs is still a hard FAIL.
JOURNALS = {"docs/90-bug-log.md", "docs/92-THE-LEDGER.md", "docs/95-THE-ASKED-FOR-LIST.md",
            # v130.60: the board and the bug count move with the journey too -- a phase bar and a "next free
            # number" are written after the round is packaged, for the same reason the ledger row is.
            "orders/05-phases.md", "docs/98-THE-RUN-THROUGH.md"}


def tracked_files():
    out = subprocess.run(["git", "-C", ROOT, "ls-files"], capture_output=True, text=True, check=True)
    skip_dirs = {".dotnet", ".nuget", ".tooling", ".cache", ".local", ".dn", ".vs", ".idea", "__pycache__",
                 "node_modules", "Library", "Temp", "Logs", "obj", "UserSettings", "Build", "Builds", "bin",
                 "hr0d-boot", ".arena-env", "uploads", "proof"}
    skip_ext = {".zip", ".bundle", ".pyc", ".log"}
    result = []
    for line in out.stdout.splitlines():
        if not line.strip():
            continue
        parts = set(line.split("/")[:-1])
        if parts & skip_dirs:
            continue
        if os.path.splitext(line)[1].lower() in skip_ext:
            continue
        if line in NOT_SHIPPED:
            continue
        result.append(line)
    return result


def main(argv):
    if len(argv) != 1:
        print(__doc__)
        return 1
    path = argv[0]
    if not os.path.isfile(path):
        print("FAIL: no bundle at %s" % path)
        return 1

    with zipfile.ZipFile(path) as z:
        names = set(z.namelist())
        if MANIFEST not in names:
            print("FAIL: the bundle carries no manifest -- nothing to compare against")
            return 1
        want = {}
        for line in z.read(MANIFEST).decode("ascii", "replace").splitlines():
            if not line.strip():
                continue
            h, _, rel = line.partition("  ")
            rel = rel.strip()
            if rel and rel != "bundle-manifest.sha256":
                want[rel] = h.strip().lower()

    tree = tracked_files()

    def still_a_superset(bundle_text, tree_text):
        """True when every line of the bundle's copy survives, in order, in the tree's copy."""
        it = iter(tree_text)
        return all(any(line == t for t in it) for line in bundle_text)

    behind = [f for f in tree if f not in want]
    stale = []
    journals_ahead = []
    for rel, h in want.items():
        full = os.path.join(ROOT, rel)
        if not os.path.isfile(full):
            stale.append(rel + " (in the bundle, gone from the tree)")
            continue
        with open(full, "rb") as fh:
            tree_bytes = fh.read()
        if hashlib.sha256(tree_bytes).hexdigest() == h:
            continue
        if rel in JOURNALS:
            with zipfile.ZipFile(path) as z:
                bundle_text = z.read("HR-ZeroDay/" + rel).decode("utf-8", "replace").splitlines()
            tree_text = tree_bytes.decode("utf-8", "replace").splitlines()
            if still_a_superset(bundle_text, tree_text):
                journals_ahead.append("%s (bundled %d lines, tree %d -- additions only)"
                                      % (rel, len(bundle_text), len(tree_text)))
                continue
            stale.append(rel + " (a journal, and it was REWRITTEN, not appended to)")
            continue
        stale.append(rel + " (differs)")

    print("bundle: %d file(s)   tree: %d file(s)" % (len(want), len(tree)))

    if journals_ahead:
        print("\nNOTE: %d journal(s) are written after the bundle (their entry describes it):" % len(journals_ahead))
        for j in journals_ahead:
            print("   " + j)
        print("   Nothing was lost -- every bundled line is still present. This is expected, not a fault.")

    if behind:
        print("\nTHE BUNDLE IS BEHIND THE REPO -- it is missing %d file(s):" % len(behind))
        for f in behind[:10]:
            print("   missing %s" % f)
        if len(behind) > 10:
            print("   ... and %d more" % (len(behind) - 10))
    if stale:
        print("\nTHE BUNDLE DOES NOT MATCH THE REPO -- %d file(s):" % len(stale))
        for f in stale[:10]:
            print("   %s" % f)

    if behind or stale:
        print("\nFAIL: this archive is not the tree it would be described as. Rebuild it from the current HEAD")
        print("      and run this gate again BEFORE uploading. See BUG-206 -- this is the second time.")
        return 1

    print("PASS: the archive is exactly the tree -- %d file(s), no file behind, none stale" % len(want))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
