#!/usr/bin/env python3
"""
THE TYPED-HASH GATE (v130.59, BUG-213).

On 2026-12-01 I gave the player a paste block and he got:

    HASH MISMATCH -- got d38bccf760226eff7685077bc75454b4eabf04571ffd69882efce874decebfd1

**That was the correct hash of the correct file.** The string I typed as the expected value was 62 characters
instead of 64 -- I had dropped a `c` -- so the check compared a real hash against a broken literal and told him his
download was corrupt. It was not. The download was perfect; my literal was the fault.

This is the worst class of delivery error in the project, because it is *indistinguishable from a real failure* and
it makes the player distrust a check that is working correctly. He has now spent a round on a hash I mistyped.

Two things are needed, and a rule is neither:
  1. a literal that is validated the moment it is written -- sha256 is exactly 64 hex characters, and 62 is not a
     near miss, it is a different kind of thing;
  2. the hash PRINTED FROM THE FILE rather than typed from memory, in every handover, so there is nothing to mistype.

USAGE  python3 tools/check_hash_literals.py
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCAN_DIRS = ["orders", "docs", "tools"]
SCAN_EXT = {".md", ".ps1", ".py", ".txt"}

# a sha256 literal: a run of 32-64 hex characters that is not part of a longer token
CANDIDATE = re.compile(r"(?<![0-9a-fA-F])([0-9a-fA-F]{32,64})(?![0-9a-fA-F])")


def main():
    problems = []
    checked = 0
    for d in SCAN_DIRS:
        base = os.path.join(ROOT, d)
        for dirpath, _, filenames in os.walk(base):
            for name in filenames:
                if os.path.splitext(name)[1].lower() not in SCAN_EXT:
                    continue
                path = os.path.join(dirpath, name)
                rel = os.path.relpath(path, ROOT)
                with open(path, encoding="utf-8", errors="replace") as fh:
                    lines = fh.read().splitlines()
                for n, line in enumerate(lines, 1):
                    for m in CANDIDATE.finditer(line):
                        tok = m.group(1)
                        checked += 1
                        # a sha256 is 64; md5 32; sha1 40. Anything between 41 and 63 is a mistyped sha256.
                        if 41 <= len(tok) <= 63:
                            problems.append("%s:%d has a %d-character hex string (%s...) -- a sha256 is exactly 64, "
                                            "so this is a mistyped literal, and a check built on it will reject a "
                                            "correct file" % (rel, n, len(tok), tok[:16]))

    if problems:
        for p in problems:
            print("FAIL: " + p)
        print("\n%d problem(s). Print the hash from the file; do not type it." % len(problems))
        return 1

    print("PASS: no mistyped hex literals in %d hash(es) seen across %s" % (checked, ", ".join(SCAN_DIRS)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
