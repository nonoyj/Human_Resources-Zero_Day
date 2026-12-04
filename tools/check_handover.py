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
    ("a printed plan, before anything runs (BUG-220)", "$PLAN"),
    ("read-only mode", "switch]$Check"),
    ("zip header check", "0x50"),
    ("build-exit check", "$LASTEXITCODE"),
    ("build-number proof", "BuildVersion"),
    # BUG-221: printing the plan made the missing step visible; only re-creating the launcher from the bundle
    # makes it GO AWAY. Without this, every round is checked by last round's script.
    ("re-creates itself from the bundle", "-Recreated"),
]


# BUG-222: a launcher that only works on Windows cannot be TESTED, and what cannot be tested is not checked.
# Three assumptions have each broken a run: an environment variable that is empty off Windows, a backslash path
# handed to a native program, and a hardcoded user folder. All three are mechanical and all three are refused here.
PORTABILITY = [
    (r"\$env:TEMP", "$env:TEMP is empty outside Windows -- ask [System.IO.Path]::GetTempPath() instead"),
    (r"\$env:USERPROFILE\\Downloads", "a hardcoded \\Downloads path -- use [Environment]::GetFolderPath('UserProfile')"),
    (r"-project\s+tools\\", "a backslash path handed to dotnet -- native programs want tools/CoreTests"),
    (r"dotnet\s+build\s+-c\s+Release\s+tools\\", "a backslash path handed to dotnet build"),
    # BUG-223: off Windows 'UserProfile' is empty, Join-Path '<empty>' 'Downloads' is the literal /Downloads, and
    # the apply died with "Access to the path '/Downloads' is denied" -- with the correct archive, already verified.
    # A working folder must be DERIVED from the zip and PROVED to exist before it is used.
    (r"Join-Path\s*\(\s*Join-Path\s*\(\s*\[Environment\]::GetFolderPath",
     "a Downloads path built from an unproved user folder -- ask Get-WorkDir, which creates it and tests it (BUG-223)"),
]

# BUG-226 / BUG-227: the launcher must find the repo itself, and its cannot-find message must not fail.
REQUIRED_FIND = [
    ("finds the repo instead of assuming the player's current folder (BUG-226)", "function Find-Repo"),
    ("tells him where it looked when it cannot find the repo (BUG-226)", "I cannot find your HR-ZeroDay folder"),
    ("offers the one variable that fixes it (BUG-226)", "HR0D_ROOT"),
]

REQUIRED_CHOICE = [
    # BUG-231: two zips in Downloads and the launcher silently installs the newest -- while printing a sha256 it
    # never compares to anything. A superseded bundle must not be picked in silence.
    ("names every bundle when there is more than one (BUG-231)", "more than one bundle is in that folder"),
    ("announces the folder it will change, in colour (BUG-229)", "the repo this run will change"),
]

REQUIRED_WORKDIR = [
    ("derives a working folder and creates it (BUG-223)", "function Get-WorkDir"),
    ("refuses to continue when no folder is writable (BUG-223)", "no writable working folder"),
]

PLAN_ENTRIES = 10          # BUG-220: the plan must LIST the work, not merely mention a variable


def plan_problem(src, problems):
    """The plan is printed BEFORE anything runs, and it lists real steps."""
    m = re.search(r"\$PLAN\s*=\s*@\((.*?)\n\)", src, re.S)
    if not m:
        problems.append("HANDOVER.ps1 has no $PLAN block -- a launcher must print what it will check before it "
                        "checks it, or a missing step reads as nothing to check (BUG-220)")
        return
    entries = [ln for ln in m.group(1).splitlines() if ln.strip().startswith('"')]
    if len(entries) < PLAN_ENTRIES:
        problems.append("HANDOVER.ps1's $PLAN lists only %d step(s), and at least %d are expected -- a short list "
                        "is the one signal a player has that their launcher is older than the round (BUG-220)"
                        % (len(entries), PLAN_ENTRIES))
    print_at = src.find("foreach ($line in $PLAN)")
    gates_at = src.find('Step "running the gates"')
    if print_at < 0:
        problems.append("HANDOVER.ps1 builds a $PLAN and never prints it (BUG-220)")
    elif gates_at >= 0 and print_at > gates_at:
        problems.append("HANDOVER.ps1 prints its $PLAN after the gates have run -- the plan must come first (BUG-220)")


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

        # BUG-262: a static plan entry alone is not enough; the fresh-install integration gate must be
        # both named in the printed plan and invoked by the handover after applying the bundle.
        if src.count("check_apply_fresh_install") < 2:
            problems.append("HANDOVER.ps1 must list and run check_apply_fresh_install (BUG-262)")

        for name, needle in REQUIRED_CHOICE:
            if needle not in src:
                problems.append("HANDOVER.ps1 does not do this: %s (%r is absent)" % (name, needle))

        for name, needle in REQUIRED_FIND:
            if needle not in src:
                problems.append("HANDOVER.ps1 does not do this: %s (%r is absent)" % (name, needle))

        # BUG-227: printing a path is not a place to assume an environment variable is set.
        find_code = "\n".join(l for l in src.splitlines() if not l.lstrip().startswith("#"))
        for m in re.finditer(r"Join-Path\s+\$env:USERPROFILE", find_code):
            line_no = find_code[:m.start()].count("\n") + 1
            window = "\n".join(find_code.splitlines()[max(0, line_no - 6):line_no + 1])
            if "if ($env:USERPROFILE)" not in window:
                problems.append("HANDOVER.ps1 joins a path to $env:USERPROFILE without checking it is set -- off "
                                "Windows that is a null path, and it throws inside the message that was supposed to "
                                "help (BUG-227)")
                break

        # BUG-223: the apply needs a folder it is allowed to write in, and it must PROVE that before it starts.
        for name, needle in REQUIRED_WORKDIR:
            if needle not in src:
                problems.append("HANDOVER.ps1 %s (%r is absent) -- a run must not end on a folder it never checked"
                                % (name, needle))
        # BUG-224: the parent hands over and EXITS, so a child started with -SkipApply means nothing is installed
        # at all -- on a disk a round behind, the run ends on "the code on disk calls itself <old>".
        if "-SkipApply -Recreated" in src:
            problems.append("HANDOVER.ps1 starts the re-created launcher with -SkipApply -- the parent exits at the "
                            "hand-over, so that combination installs nothing and the round never lands (BUG-224)")
        # BUG-225: Test-Path proves a path is NAMED, not that it can be written. /Downloads exists on Linux as a
        # directory at the root, is not writable, and passed the v130.62 check -- the apply then died on it. The
        # working folder must be PROBED with a real write before it is used.
        if "$work = Get-WorkDir $Zip" not in src:
            problems.append("HANDOVER.ps1 does not ask Get-WorkDir for its working folder before extracting -- a "
                            "path nobody proved must not reach Expand-Archive (BUG-223/225)")
        if "Set-Content -LiteralPath $probe" not in src:
            problems.append("HANDOVER.ps1 picks a working folder without writing a probe file into it -- an "
                            "existing folder that cannot be written passes every other check (BUG-225)")

        plan_problem(src, problems)

        # only CODE counts -- the comment above line 217 names `$env:TEMP` precisely because it was the fault.
        srccode = "\n".join(l for l in src.splitlines() if not l.lstrip().startswith("#"))
        for pattern, why in PORTABILITY:
            if re.search(pattern, srccode):
                problems.append("HANDOVER.ps1 assumes this machine: %s (BUG-222)" % why)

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
          "the plan is printed first, and every guard is present -- read-only, zip header, build exit, "
          "build number, self-replacement, and a working folder it proved")
    return 0


if __name__ == "__main__":
    sys.exit(main())
