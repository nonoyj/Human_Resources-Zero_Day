#!/usr/bin/env python3
"""
THE ONE-SOURCE GATE (v130.55, BUG-197).

This project's most common defect is one number with two owners:

  BUG-187  the glass measured 35 columns, InboxRules declared 25  (measurement vs constant)
  BUG-193  two copies of Apply-Bundle.ps1, fixes in one          (two files, one artifact)
  BUG-196  SheetCount and MailLines each computed the row budget  (two functions, one sum)
  BUG-197  ReadingLine was fixed and DeskBootstrap kept its own copy of the arithmetic, so the
           player's desk plate still read "INBOX 0/2" after the fix was verified by a gate

The last one is the reason this file exists. A gate proved `ReadingLine` correct while the SCREEN printed a
different number, because the screen never called it. Gates that test the helper do not test the surface.

WHAT IT CHECKS
    A game-side expression that recomputes a rule the Rules layer already exposes. The list below is explicit
    rather than clever: each entry is a regex, the rule it must not be re-written for, and the function to call
    instead. Add an entry when a rule gains a second home.

Deliberately narrow. A gate that cries wolf gets deleted -- that is written down in docs/90 after the CS0103
scanner was thrown away for 38 false positives.
"""
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = os.path.join(REPO, "unity", "Assets", "Scripts")

# (regex that spots the re-implementation, rule name, what to call instead)
RULES = [
    (re.compile(r"Count\s*-\s*\w*\.?Unanswered|Count\s*-\s*d\.Unanswered"),
     "the number of emails still to answer",
     "InboxRules.ReadingLine(day), which is the ONE definition of that number"),
    (re.compile(r"\brows\s*-\s*1\s*-\s*1\s*-\s*AnswerRowsReserved"),
     "the mail's content-row budget",
     "InboxRules.MailContentRows(rows), which the painter and SheetCount both call"),
]


def strip_noise(text):
    """Drop comments and string literals -- a rule quoted in a comment is documentation, not a defect."""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    text = re.sub(r"//[^\n]*", "", text)
    text = re.sub(r'"(?:[^"\\]|\\.)*"', '""', text)
    return text


def main(argv):
    files = []
    for root, dirs, names in os.walk(GAME):
        for n in names:
            if n.endswith(".cs"):
                files.append(os.path.join(root, n))
    if not files:
        print("no game source found")
        return 1

    bad = []
    for path in sorted(files):
        with open(path, encoding="utf-8-sig") as fh:
            text = fh.read()
        if "Rules/" in path.replace(os.sep, "/"):
            continue                     # the Rules layer is where the definitions live
        code = strip_noise(text)
        for pattern, rule, instead in RULES:
            for m in pattern.finditer(code):
                line = code[:m.start()].count("\n") + 1
                bad.append((os.path.relpath(path, REPO), line, rule, instead))

    for where, line, rule, instead in bad:
        print("%s:%d  ReimplementedRule  this recomputes %s. Call %s." % (where, line, rule, instead))

    if bad:
        print("\nFAIL: %d re-implementation(s) of a rule the Rules layer already owns. A fix applied to the "
              "definition does not reach a copy of it -- that is BUG-197, where a gate proved the helper "
              "correct while the screen printed the old number." % len(bad))
        return 1

    print("PASS: no game-side file re-implements a rule the Rules layer owns (%d rule(s) watched, %d file(s))"
          % (len(RULES), len(files)))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
