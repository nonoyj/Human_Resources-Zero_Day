#!/usr/bin/env python3
"""
THE BUNDLE THAT CANNOT LIE ABOUT ITSELF (v130.56, BUG-202).

Two rounds of delivery failed at the last inch, and both times the bundle looked fine from here:

  v130.55  the player got an HTML page and "End of Central Directory record could not be found"
  v130.56  the player got the right files and was told "files do NOT match HEAD", exit 2

The second is the worse one. The apply was COMPLETE. The verification step was impossible to pass, because
BUG-191 stopped shipping .git (31.8 MB -> 6.4 MB) and Apply-Bundle verifies by asking git whether the tree
matches HEAD. Without history there is no commit to adopt, so HEAD stays on whatever the player last had and
the tree is "dirty" BY CONSTRUCTION. My own script then told him to re-run something that cannot work.

This gate checks the shape of a built zip BEFORE it is handed over:
  1. the transport files Apply-Bundle looks for are at the zip root
  2. the project carries a manifest of its own contents
  3. every file the manifest names is in the archive, with the hash the manifest claims
  4. the manifest does not try to describe itself (it changes as it is written -- 1489 matched, 1 differed,
     and the one that differed was the manifest)

USAGE  python3 tools/check_bundle_shape.py [path/to/bundle.zip]
"""
import hashlib
import os
import sys
import zipfile

REQUIRED_ROOT = ["Apply-Bundle.ps1", "history.bundle", "history.branch"]
MANIFEST = "HR-ZeroDay/bundle-manifest.sha256"


def main(argv):
    if not argv:
        zips = sorted(f for f in os.listdir(".") if f.startswith("HR-ZeroDay-bundle-") and f.endswith(".zip"))
        if len(zips) == 0:
            # THE BUNDLE IS NOT KEPT IN THE WORKSPACE (v130.57, BUG-208). It lives on Drive and is verified there
            # by tools/check_drive_public.py. Keeping a 22 MB copy here, in a workspace with a 128 MB budget, was
            # one of the things that blew it. The published artifact is the one that matters; this gate runs
            # against a path when one is given, and says so plainly when none is.
            print("SKIP: no bundle in the workspace -- it lives on Drive. Verify the PUBLISHED copy with:")
            print("      python3 tools/check_drive_public.py <drive_id> <sha256> <bytes>")
            print("      then run this gate against the downloaded file: python3 tools/check_bundle_shape.py <path>")
            return 0
        if len(zips) > 1:
            print("FAIL: expected at most ONE bundle in the workspace, found %d: %s" % (len(zips), zips))
            return 1
        path = zips[0]
    else:
        path = argv[0]

    print("checking %s (%d bytes)" % (path, os.path.getsize(path)))
    with zipfile.ZipFile(path) as z:
        names = set(z.namelist())
        problems = []

        for req in REQUIRED_ROOT:
            if req not in names:
                problems.append("missing at zip root: %s -- Apply-Bundle looks for it there" % req)

        if MANIFEST not in names:
            problems.append("missing %s -- the apply cannot be verified without it" % MANIFEST)
        else:
            want = {}
            for line in z.read(MANIFEST).decode("ascii", "replace").splitlines():
                if not line.strip():
                    continue
                h, _, rel = line.partition("  ")
                rel = rel.strip()
                if rel and rel != "bundle-manifest.sha256":
                    want[rel] = h.strip().lower()

            missing, wrong = [], []
            for rel, h in want.items():
                arc = "HR-ZeroDay/" + rel
                if arc not in names:
                    missing.append(rel)
                    continue
                got = hashlib.sha256(z.read(arc)).hexdigest()
                if got != h:
                    wrong.append(rel)

            if missing:
                problems.append("%d file(s) named by the manifest are not in the archive: %s"
                                % (len(missing), ", ".join(missing[:5])))
            if wrong:
                problems.append("%d file(s) differ from the manifest's hash: %s"
                                % (len(wrong), ", ".join(wrong[:5])))
            if not problems:
                print("  manifest: %d file(s), all present, all hashes match" % len(want))

        if any(n.startswith("HR-ZeroDay/.git/") for n in names):
            problems.append(".git leaked into the zip -- history must travel as history.bundle")

        for p in problems:
            print("FAIL: " + p)
        if problems:
            return 1

    print("PASS: %s is a bundle Apply-Bundle can install AND verify" % path)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
