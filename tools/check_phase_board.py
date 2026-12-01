#!/usr/bin/env python3
"""
THE BOARD-YOU-CAN-COUNT GATE (v130.60, docs/98 finding R7).

`orders/05-phases.md` is read at the top of every round. On 2026-12-01 the run-through found it could not be
counted: the bar strings were honest (P1's ten cells really do carry nine hashes) but the tick lists beneath
them disagreed with the bars in two phases, TWO phases had no step list at all, and P8 listed eleven steps
while its bar claimed ten. 55 of 74 steps could be checked; 19 existed as a number and nowhere else.

A board that cannot be counted is a board that cannot be trusted, and this one is printed in every reply.

WHAT IT CHECKS, in this order
    1. all eight phases P1..P8 are present in the table, once each;
    2. every bar string is exactly ten cells of `#` and `.`;
    3. the fraction printed next to a bar equals the hashes in that bar;
    4. if a phase has a numbered step list, the ticked count equals the bar's number -- and if it does not have
       one, the gate SAYS SO and lists the phase, rather than passing it silently.

Rule 4 is deliberately split: a phase with no step list FAILS, because "9/10" with nothing behind it is the
exact fault this gate exists for. Writing the list is the fix, not lowering the bar.
"""
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BOARD = os.path.join(REPO, "orders", "05-phases.md")

PHASES = ["P1", "P2", "P3", "P4", "P5", "P6", "P7", "P8"]


def read(path):
    with open(path, encoding="utf-8-sig") as fh:
        return fh.read()


def main(argv):
    if not os.path.isfile(BOARD):
        print("FAIL: orders/05-phases.md is missing -- the board is the one file every reply prints")
        return 1
    text = read(BOARD)
    problems = []

    # ---- 1. the table, and every bar ------------------------------------------------
    bars = {}
    for line in text.splitlines():
        m = re.match(r"\|\s*(P\d)\s*\|(.*)$", line)
        if not m:
            continue
        pid = m.group(1)
        if pid in bars:
            problems.append(pid + " appears twice in the board table")
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        bar = None
        for c in cells:
            b = re.search(r"\[([#.]+)\]", c)
            if b:
                bar = b.group(1)
                frac = re.search(r"(\d+)\s*/\s*(\d+)", c)
                break
        if bar is None:
            problems.append(pid + " has no bar string '[...]' -- the bar is the count")
            continue
        if len(bar) != 10:
            problems.append(pid + " bar is " + str(len(bar)) + " cells, not 10: [" + bar + "]")
        hashes = bar.count("#")
        if bar.count("#") + bar.count(".") != len(bar):
            problems.append(pid + " bar carries a character that is neither '#' nor '.': [" + bar + "]")
        stated = None
        if frac:
            stated = int(frac.group(1))
            total = int(frac.group(2))
            if total < stated:
                problems.append(pid + " fractions " + str(stated) + "/" + str(total) + " -- more done than exist")
            if stated != hashes:
                problems.append(pid + " says " + str(stated) + " but its bar carries " + str(hashes) + " hashes: ["
                                + bar + "]")
        bars[pid] = (hashes, stated)

    for pid in PHASES:
        if pid not in bars:
            problems.append(pid + " is missing from the board table -- there are eight phases and always have been")

    # ---- 2. the step lists ----------------------------------------------------------
    for pid in PHASES:
        # A phase may legitimately have two sections that start "## P5 ..." -- the analysis and the step list.
        # The list is the one that carries checkboxes, so take the LONGEST list found in any section that starts
        # with the phase id. (v130.60: the first version read only the first section and missed the list.)
        items = []
        for m in re.finditer(r"^## " + pid + r"[ \n][^\n]*\n(.*?)(?=^## |\Z)", text, re.M | re.S):
            found = re.findall(r"^\s*\d+\.\s+\[( |x|X)\]", m.group(1), re.M)
            if len(found) > len(items):
                items = found
        if not items:
            if pid in bars and bars[pid][0] > 0:
                problems.append(pid + " claims " + str(bars[pid][0]) + " step(s) done and publishes NO step "
                                "list -- the number cannot be checked (docs/98 Part 5)")
            continue
        ticked = sum(1 for s in items if s.lower() == "x")
        if pid in bars and ticked != bars[pid][0]:
            problems.append(pid + " ticks " + str(ticked) + " of " + str(len(items)) + " steps but its bar says "
                            + str(bars[pid][0]))

    if problems:
        print("FAIL: the phase board does not add up -- " + str(len(problems)) + " problem(s)")
        for p in problems:
            print("  BOARD  " + p)
        return 1

    total = sum(b[0] for b in bars.values())
    print("PASS: eight phases, every bar is ten cells, every fraction matches its bar, and every phase that "
          "claims progress publishes the steps behind it")
    print("       " + ", ".join(pid + " " + str(bars[pid][0]) + " done" for pid in PHASES))
    print("       " + str(total) + " of 80 bar cells filled -- and every one of them is now a ticked step below")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
