#!/usr/bin/env python3
"""
THE VERSION-THAT-LIES GATE (v130.56, BUG-198).

`RuntimeStateDump.BuildVersion` is the ONLY claim about provenance the player can read from inside the running
game. Its own comment says it is "bumped with every bundle that changes behaviour, because the dump is evidence
and evidence that misstates its own provenance is worse than no evidence."

It was not bumped. It read "130.51" through v130.55 -- five rounds -- and the consequence arrived on 2026-12-01:
the player's test output contained

    PASS  the state dump reads its own build number (130.51)

while he was running v130.55's gates. That line is how we can PROVE which code he ran, and for five rounds it
proved nothing. An earlier version of the same fault cost a whole round ("THIS LINE SAID 130.45 IN A v130.47
BUILD" -- the comment above the constant).

WHAT IT CHECKS
    BuildVersion must equal the round the ledger (`docs/92`, "Last updated") calls current. If the ledger says
    v130.56 and the constant says 130.51, this fails and names both.
"""
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DUMP = os.path.join(REPO, "unity", "Assets", "Scripts", "Game", "Interaction", "RuntimeStateDump.cs")
LEDGER = os.path.join(REPO, "docs", "92-THE-LEDGER.md")


def main(argv):
    if not os.path.isfile(DUMP):
        print("FAIL: no RuntimeStateDump.cs -- the dump is the player's only provenance reading")
        return 1
    with open(DUMP, encoding="utf-8-sig") as fh:
        src = fh.read()
    m = re.search(r'BuildVersion\s*=\s*"([0-9.]+)"', src)
    if not m:
        print("FAIL: BuildVersion is missing or unreadable in RuntimeStateDump.cs")
        return 1
    build = m.group(1)

    ledger = "?"
    if os.path.isfile(LEDGER):
        with open(LEDGER, encoding="utf-8-sig") as fh:
            lm = re.search(r"\*\*Last updated:\*\*\s*v([0-9.]+)", fh.read())
        if lm:
            ledger = lm.group(1)

    if ledger == "?":
        print("FAIL: docs/92 has no 'Last updated: v<version>' line, so there is nothing to check against")
        return 1

    if build != ledger:
        print("FAIL: the running game calls itself %s while this repo's ledger calls the round %s." % (build, ledger))
        print("      The dump is the player's only way to prove WHICH code he ran. On 2026-12-01 his output said")
        print("      '(130.51)' while he was running v130.55 -- five rounds of provenance that proved nothing.")
        print("      Bump BuildVersion in unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs.")
        return 1

    print("PASS: the running game calls itself %s, and the ledger calls this round v%s" % (build, ledger))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
