#!/usr/bin/env python3
"""check_asks.py -- the player's asked-for list is INTACT and still carries states.

WHY THIS EXISTS
    On 2026-11-30 the player read the handover and found four of his own requests missing from it: the day's
    emails, the after-shift walk with floors and a database room, the between-interview fork, and real attacks
    with hinted puzzles. Every one of them had been asked for in an earlier round. None of them had a home.

    docs/95-THE-ASKED-FOR-LIST.md is that home. This gate makes the file impossible to lose quietly:

      * it must exist, and it must be big enough to be the real list (not a stub);
      * every row must start with an ID of the form A<digits> and carry one of the six allowed STATE words;
      * the row count may go UP, never down -- a delivered row keeps its row and changes its state;
      * every row must name its evidence: a path (`docs/`, `tools/`, `content/`, `unity/`) or the word
        `unproven` -- "DONE" with nothing behind it is not a state this project accepts;
      * the four requests he named on 2026-11-30 must be present by ID and must still be listed as open
        (A07, A08, A09, A10) until they are DONE.

USAGE
    python tools/check_asks.py

EXIT CODES
    0  the list is intact
    1  the list is missing, gutted, or a row has lost its state or its evidence
"""
from __future__ import annotations

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PATH = os.path.join(ROOT, 'docs', '95-THE-ASKED-FOR-LIST.md')

# The floor was the row count on the day the file was written. A row may be added freely; one may never be
# subtracted, because the only reason to subtract a row is to forget a request.
MIN_ROWS = 31

STATES = ('DONE', 'PARTLY', 'BUILT-UNSEEN', 'DESIGNED', 'NOT STARTED', 'BLOCKED', 'SUPERSEDED')

# The four the player found missing. They must be in the file; they must also still be open, which is checked
# by refusing to let them read DONE until a human edits this line deliberately.
MUST_BE_OPEN = ('A07', 'A08', 'A09', 'A10')

EVIDENCE = ('docs/', 'tools/', 'content/', 'unity/', 'orders/', 'art/', 'unproven')

ROW = re.compile(r'^\|\s*\**?(A\d{2})\**?\s*\|')


def main() -> int:
    if not os.path.isfile(PATH):
        print('FAIL: docs/95-THE-ASKED-FOR-LIST.md is gone. It is the player\'s own list of what he asked for;')
        print('      restore it from git. Four of its rows were lost from the handover once already.')
        return 1

    text = open(PATH, encoding='utf-8', errors='replace').read()
    if len(text) < 6000:
        print('FAIL: the asked-for list is %d chars, under the 6000 floor -- it has been gutted.' % len(text))
        return 1
    if 'A07' not in text or 'database room' not in text:
        print('FAIL: the list no longer describes the emails / database-room requests.')
        return 1

    problems = []
    rows = 0
    seen = set()
    for lineno, line in enumerate(text.splitlines(), 1):
        m = ROW.match(line)
        if not m:
            continue
        rows += 1
        ident = m.group(1)
        seen.add(ident)
        cells = [c.strip() for c in line.strip().strip('|').split('|')]
        if len(cells) < 3:
            problems.append('line %d (%s): fewer than three columns, so it carries no state' % (lineno, ident))
            continue
        state_cell = cells[2]
        if not any(s in state_cell for s in STATES):
            problems.append('line %d (%s): no state word (one of %s), so nobody can tell what happened to it'
                            % (lineno, ident, ', '.join(STATES)))
        if not any(e in line for e in EVIDENCE):
            problems.append('line %d (%s): no evidence -- it names no file and does not say unproven'
                            % (lineno, ident))
        if ident in MUST_BE_OPEN and 'DONE' == state_cell.strip().strip('*')[:4]:
            problems.append('line %d (%s): reads DONE, but it is one of the four requests that went missing. '
                            'If it really is finished, remove it from MUST_BE_OPEN in check_asks.py deliberately.'
                            % (lineno, ident))

    if rows < MIN_ROWS:
        problems.append('%d rows, under the %d floor -- rows have been removed. A finished request keeps its row '
                        'and changes state; it is never deleted.' % (rows, MIN_ROWS))
    for ident in MUST_BE_OPEN:
        if ident not in seen:
            problems.append('%s is missing from the list entirely.' % ident)

    if problems:
        for p in problems:
            print('  ASK  ' + p)
        print('FAIL: %d problem(s) in the asked-for list' % len(problems))
        return 1

    open_rows = sum(1 for line in text.splitlines() if ROW.match(line) and
                    not any(state in line.split('|')[3] for state in ('DONE', 'SUPERSEDED')))
    print('PASS: %d asked-for rows intact, %d of them still open, every row names a state and an evidence path'
          % (rows, open_rows))
    return 0


if __name__ == '__main__':
    sys.exit(main())
