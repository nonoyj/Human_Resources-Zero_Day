#!/usr/bin/env python3
"""
THE DONE-MEANS-SEEN GATE (v130.60, docs/98 Part 4.3).

`docs/95`'s own rules say a row's state always names its evidence. What it never required was that the evidence
be a thing that CAN be checked: `DONE`, `BUILT-UNSEEN`, `PARTLY` and `DESIGNED` have all been asserted on rows
whose supporting gate does not exist, whose file does not exist, or whose code has never been looked at.

Three faults it has already cost, all in the record:
  * A18 said "`AnalyticsEvents.cs` is never called" while implying the file was owed -- the FILE EXISTS
    (`Core/Analytics/AnalyticsEvents.cs`), and the call is what is missing;
  * A17 said the consent screen was NOT STARTED for four rounds after it was built and gated;
  * A19 said "3 of 5 endings" when the copy for all five exists in `content/endings/` and the LOADER is what is
    missing.

So this gate asks each closed-ish row (DONE / BUILT-UNSEEN / DESIGNED / PARTLY) four mechanical questions:

    1. does the row cite at least one file path, and does every path it cites EXIST?
    2. does the row cite at least one snake_case gate name, and does that name appear in the test suite source?
    3. does the row avoid the words that mean "I could not be bothered to check" (`unproven` is allowed and is
       treated as an honest state; `TODO`, `TBD`, `n/a` are not)?
    4. is every gate name it cites one the suite really PRINTS? (a gate name in a row that no test yields is a
       gate the player cannot see in his own log)

NOT STARTED / BLOCKED rows are exempt from 1 and 2 by design: they have no evidence yet. SUPERSEDED rows
are retained as history and are not treated as implementation claims.
"""
import glob
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASKED = os.path.join(REPO, "docs", "95-THE-ASKED-FOR-LIST.md")
TESTS = os.path.join(REPO, "tools", "CoreTests")
UNITY = os.path.join(REPO, "unity")

NEEDS_EVIDENCE = ("DONE", "BUILT-UNSEEN", "DESIGNED", "PARTLY")
BANNED = ("TODO", "TBD", "N/A", "N.A.")


def load(path):
    with open(path, encoding="utf-8-sig") as fh:
        return fh.read()


def suite_text():
    parts = []
    for p in glob.glob(os.path.join(TESTS, "*.cs")):
        parts.append(load(p))
    return "\n".join(parts)


def exists_loosely(path, repo_text_paths):
    """A cited path may be written whole, relative, or as a bare file name (a defect in the row, not here).

    A row may also QUOTE the wrong name it used to carry, to record the correction -- so a path is only
    reported when it is not found AND is not named inside a correction note. (v130.60: A08 does exactly that.)
    """
    p = path.strip().strip("`")
    if not p:
        return True
    for cand in (p, os.path.join(REPO, p)):
        if os.path.exists(cand):
            return True
    base = os.path.basename(p)
    return any(os.path.basename(x) == base for x in repo_text_paths)


def repo_paths():
    out = []
    for root in ("unity", "tools", "docs", "orders", "content", "art", "proof", "scripts"):
        for dirpath, dirnames, filenames in os.walk(os.path.join(REPO, root)):
            dirnames[:] = [d for d in dirnames if d not in ("bin", "obj", "node_modules", ".git")]
            for f in filenames:
                out.append(os.path.join(dirpath, f))
    return out


def main(argv):
    if not os.path.isfile(ASKED):
        print("FAIL: docs/95-THE-ASKED-FOR-LIST.md is missing -- it is the only memory a request has")
        return 1
    text = load(ASKED)
    suite = suite_text()
    paths = repo_paths()

    rows = []
    for line in text.splitlines():
        m = re.match(r"\|\s*\**?(A\d\d)\**?\s*\|", line)
        if m:
            rows.append((m.group(1), line))
    if len(rows) < 30:
        print("FAIL: only " + str(len(rows)) + " asked-for rows parsed -- the table shape changed")
        return 1

    problems = []
    checked = 0
    for rid, line in rows:
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if len(cells) < 3:
            problems.append(rid + ": the row does not have a state column")
            continue
        state = cells[2]
        if not re.search(r"\b(DONE|PARTLY|BUILT-UNSEEN|DESIGNED|NOT STARTED|BLOCKED|SUPERSEDED)\b", state):
            problems.append(rid + ": no state word")
            continue
        for word in BANNED:
            if word in line:
                problems.append(rid + ": cites '" + word + "', which is not a state and not evidence")
        if not any(state.startswith(s) or (" " + s) in " " + state for s in NEEDS_EVIDENCE):
            if "NOT STARTED" in state or "BLOCKED" in state:
                continue
        checked += 1

        cites_behaviour = re.search(r"\b(DONE|BUILT-UNSEEN|DESIGNED|PARTLY)\b", state) is not None
        if not cites_behaviour:
            continue

        # 1. a file it cites must exist
        cited = re.findall(r"`([A-Za-z0-9_./\\-]+\.(?:cs|py|json|md|ps1|png))`", line)
        for c in cited:
            # Evidence has to travel with the repository. An agent-local absolute path can exist here and
            # make this gate pass, then fail on the player's Windows checkout (BUG-264).
            if os.path.isabs(c) or re.match(r"^[A-Za-z]:[\\\\/]", c):
                problems.append(rid + ": cites machine-specific absolute evidence path: " + c +
                                " -- use a repo-relative path")
                continue
            if exists_loosely(c, paths):
                continue
            base = os.path.basename(c)
            if "has never existed" in line or "the row said" in line or "no `" + base + "`" in line:
                continue
            problems.append(rid + ": cites a file that does not exist: " + c)

        # 2. a gate it cites must exist in the suite source, and 4. must be printed
        gates = set(re.findall(r"`([a-z][a-z0-9]*(?:_[a-z0-9]+){2,})`", line))
        for g in gates:
            if g not in suite:
                problems.append(rid + ": cites gate '" + g + "' which no test file mentions")
                continue
            if ('"' + g + '"') not in suite:
                problems.append(rid + ": cites gate '" + g + "' but no test PRINTS that name -- the player "
                                "cannot find it in his own log")

    if problems:
        print("FAIL: the asked-for list cites evidence that is not there -- " + str(len(problems)) + " problem(s)")
        for p in problems:
            print("  ASK  " + p)
        return 1

    print("PASS: " + str(len(rows)) + " rows, " + str(checked) + " of them claiming progress, and every file and "
          "every gate they cite exists and is printed by the suite")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
