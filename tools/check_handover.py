#!/usr/bin/env python3
"""
THE ONE-DELIVERABLE GATE (v130.57, docs/97 Mechanism A).

By v130.57 there were SEVEN runnable scripts in orders/, five of them naming versions three rounds dead:

    110-v130.57-build-and-run.ps1   <- current
    109-v130.56-build-and-run.ps1
    108-v130.56-run-me.ps1
    RUN-v130.51.ps1
    PASTE-v130.51.ps1
    VERIFY-v130.51.ps1
    run-local.ps1

Nobody could tell which to run, including the agent that wrote them. And every round printed a NEW block into the
chat, so the thing described and the thing on disk were different objects -- which is how a fix landed in the
workspace and not in the bundle, and how the player's run reproduced compile errors that had been fixed.

This gate enforces the rule that replaced that habit:
    * exactly ONE runnable script in orders/: HANDOVER.ps1
    * HANDOVER.ps1 must not hardcode a version (it reads it from the bundle it is given)
    * HANDOVER.ps1 must carry the four guards: read-only mode, zip header check, build-exit check, build-number
      proof before any gate result

USAGE  python3 tools/check_handover.py
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORDERS = os.path.join(ROOT, "orders")
HANDOVER = os.path.join(ORDERS, "HANDOVER.ps1")

REQUIRED_GUARDS = [
    ("read-only mode", "switch]$Check"),
    ("zip header check", "0x50"),
    ("build-exit check", "$LASTEXITCODE"),
    ("build-number proof", "BuildVersion"),
]


def main():
    problems = []

    if not os.path.isfile(HANDOVER):
        problems.append("orders/HANDOVER.ps1 does not exist -- there is no single deliverable")
    else:
        with open(HANDOVER, encoding="utf-8-sig") as fh:
            src = fh.read()

        # it must not name a round. A hardcoded version is how a handover describes one round and installs another.
        literals = re.findall(r'v?130\.\d+', src)
        # comments are allowed to mention history; a double-quoted version that is not in a comment is not
        code = "\n".join(l for l in src.splitlines()
                         if not l.lstrip().startswith("#") and "<#" not in l and "#>" not in l)
        quoted = re.findall(r'"[^"]*\b130\.\d+[^"]*"', code)
        if quoted:
            problems.append("HANDOVER.ps1 hardcodes a version (%s) -- it must read the version from the bundle, "
                            "or it can name a round it is not installing" % ", ".join(quoted[:3]))

        for name, needle in REQUIRED_GUARDS:
            if needle not in src:
                problems.append("HANDOVER.ps1 is missing its %s (%r) -- see docs/97" % (name, needle))

    # every other runnable script in orders/ is a second handover waiting to be run
    others = [f for f in glob.glob(os.path.join(ORDERS, "*.ps1"))
              if os.path.basename(f) != "HANDOVER.ps1"]
    for f in others:
        problems.append("%s is a second runnable handover -- retire it into HANDOVER.ps1 or delete it; two files "
                        "that both claim to be the thing to run is exactly how the wrong one gets run"
                        % os.path.basename(f))

    for p in problems:
        print("FAIL: " + p)
    if problems:
        print("\n%d problem(s). docs/97 section 4, G1." % len(problems))
        return 1

    print("PASS: exactly one deliverable (orders/HANDOVER.ps1), it reads its version from the bundle, "
          "and all four guards are present")
    return 0


if __name__ == "__main__":
    sys.exit(main())
