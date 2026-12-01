#!/usr/bin/env python3
"""
THE STALE-BINARY GATE (v130.56, BUG-203).

On 2026-12-01 the player's run printed:

    Build failed with 5 error(s) and 1 warning(s) in 9.5s
    [FAIL] build failed -- paste the FIRST line containing 'error CS'
    ...
    ALL TESTS PASSED

Both lines are true and together they are a lie. `dotnet run --no-build` does not care that the build
failed: it executes whatever binary is already in bin/, which was the PREVIOUS round's. So the suite
passed, about old code, and the very next line of output said the build had failed.

That is the third time in one session a green result described the wrong code (BUG-197's plate gate,
BUG-198's build number, and this). The pattern is always the same: a pass that is not attached to the
artifact it claims to describe.

THE RULE: nobody runs `dotnet run` in a script here unless the build's exit code was checked first and
the run is chained to it. This gate refuses a handover script that breaks it.

USAGE  python3 tools/check_gate_runner.py [files...]   (default: orders/*.ps1)
"""
import glob
import os
import re
import sys


def main(argv):
    files = argv or sorted(glob.glob("orders/*.ps1"))
    if not files:
        print("PASS: no handover scripts to check")
        return 0

    problems = []
    for path in files:
        with open(path, encoding="utf-8-sig", errors="replace") as fh:
            lines = fh.read().splitlines()
        in_block = False
        for i, line in enumerate(lines):
            stripped = line.lstrip()
            # A COMMENT IS NOT A COMMAND. Two versions of this gate failed on the word "dotnet run" inside
            # explanation text -- the second time inside a <# ... #> block comment, which the first fix did
            # not track. Same mistake the whole round is about: checking the wrong surface.
            if not in_block and stripped.startswith("<#"):
                in_block = True
            if in_block:
                if "#>" in stripped:
                    in_block = False
                continue
            if stripped.startswith("#") or stripped.startswith("//"):
                continue
            if "dotnet run" not in line:
                continue
            # walk back for the guard
            window = "\n".join(lines[max(0, i - 25):i])
            guarded = ("LASTEXITCODE" in window) or ("exit " in window and "dotnet build" in window)
            if not guarded:
                problems.append("%s:%d runs dotnet without checking the build's exit code first -- "
                                "a failed build still leaves an OLD binary in bin/, and the run will "
                                "report PASS about code that was never compiled"
                                % (os.path.basename(path), i + 1))

    for p in problems:
        print("FAIL: " + p)
    if problems:
        print("\n%d problem(s). Chain the run to the build:  dotnet build ...; if ($LASTEXITCODE -ne 0) { exit }"
              % len(problems))
        return 1

    print("PASS: every dotnet run in %d handover script(s) is behind a checked build" % len(files))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
