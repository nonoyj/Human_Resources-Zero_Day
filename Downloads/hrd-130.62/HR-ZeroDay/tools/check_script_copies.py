#!/usr/bin/env python3
"""
THE TWO-COPIES GATE (BUG-193, v130.53).

`Apply-Bundle.ps1` exists twice: at the repo root, and in `scripts/`. That is deliberate -- the zip needs
the bootstrap at its root, and `Build-Bundle.ps1` copies the one in `scripts/` there -- but nothing ever
checked that the two files AGREED, and they did not.

What that cost, measured on 2026-12-01:

    scripts/Apply-Bundle.ps1   read $LASTEXITCODE after Invoke-Git   <- the BUG-181 defect
    Apply-Bundle.ps1 (root)    read $script:GitExitCode              <- the fix

Every BUG-181 repair went into the root copy. `Build-Bundle.ps1` packages the copy in `scripts/`, so the
repair could not reach the player by construction, and the fix was verified against a file that never
ships. The next bundle would have re-shipped the bug with the fix written down next to it.

This gate requires the two copies to be byte-identical. Either file may be edited; run

    cp Apply-Bundle.ps1 scripts/Apply-Bundle.ps1

(and commit both) when the gate names them.
"""
import hashlib
import os
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAIR = ("Apply-Bundle.ps1", os.path.join("scripts", "Apply-Bundle.ps1"))


def digest(path):
    with open(path, "rb") as fh:
        return hashlib.sha256(fh.read()).hexdigest()


def main():
    a = os.path.join(REPO, PAIR[0])
    b = os.path.join(REPO, PAIR[1])
    for p in (a, b):
        if not os.path.isfile(p):
            print("FAIL: %s is missing -- the bootstrap must exist at BOTH paths "
                  "(the zip root needs one, Build-Bundle.ps1 packages the other)" % p)
            return 1
    ha, hb = digest(a), digest(b)
    if ha != hb:
        print("FAIL: the two copies of Apply-Bundle.ps1 have DIVERGED.")
        print("  %s  %s" % (ha[:16], PAIR[0]))
        print("  %s  %s" % (hb[:16], PAIR[1]))
        print("  Build-Bundle.ps1 ships the copy in scripts/. A fix applied only to the root copy is a")
        print("  fix the player never receives -- that is BUG-193, and it is why BUG-181 was still live.")
        print("  Decide which copy is the source of truth, copy it over the other, and commit both.")
        return 1
    size = os.path.getsize(a)
    print("PASS: both copies of Apply-Bundle.ps1 are identical (%s bytes, sha256 %s)"
          % (size, ha[:16]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
