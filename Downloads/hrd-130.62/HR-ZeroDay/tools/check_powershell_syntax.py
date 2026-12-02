#!/usr/bin/env python3
"""
HR//0D -- does every .ps1 file actually PARSE?

WHY THIS EXISTS (v126)
    For eight rounds the art gate reported green while never running: a stray `if (-not $SkipCompile) {`
    at line ~95 (present since defc45c) left a `try` without its `catch`, and PowerShell -- which parses the
    WHOLE file before it runs a single line -- refused to load it. Every "the gate passed" in those rounds was
    a claim about a file that no interpreter had ever accepted.

    The first version of this tool counted braces and looked for `try`/`catch` with a regex. It caught that
    bug, but a brace count is not a parse: it cannot see a `}` that closes the wrong block, an unterminated
    here-string, or a `function` that swallowed the rest of the file. It now asks PowerShell itself, via
    System.Management.Automation.Language.Parser -- the same parser the player's box uses -- when pwsh is
    available, and falls back to the honest brace check (clearly labelled FALLBACK) when it is not.

    FALLBACK is not a pass. It says so, and exits 2, so nothing downstream can quote it as green.

USAGE
    python3 tools/check_powershell_syntax.py            # all of scripts/*.ps1 + *.ps1
    python3 tools/check_powershell_syntax.py FILE ...   # just these
    PWSH=/tmp/pwsh/pwsh python3 tools/check_powershell_syntax.py

    v130.9 NOTE (bug found by this round): the fallback had two false failures and would never print PASS on a
    box without pwsh -- it looked for the `catch` INSIDE the try block (it belongs after the closing brace,
    at depth 0), and its string stripper knew @'..'@ but not @".."@, so every here-string full of YAML braces
    read as an unclosed `{`. Both are fixed; the fallback now reports balance only, as its label says. It went
    unnoticed because every earlier round had pwsh on the path.

EXIT
    0  PowerShell parsed every file.     1  at least one file does not parse.
    2  no pwsh found and the fallback check ran (NOT a pass, NOT a failure).
"""

import glob
import os
import re
import shutil
import subprocess
import sys
import tempfile

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

PARSER_PS1 = r"""
$errs = $null; $toks = $null
foreach ($p in $args) {
  $errs = $null
  $null = [System.Management.Automation.Language.Parser]::ParseFile($p, [ref]$toks, [ref]$errs)
  if ($errs -and $errs.Count) {
    foreach ($e in $errs) { '{0}|{1}|{2}|{3}' -f $p, $e.Extent.StartLineNumber, $e.ErrorId, $e.Message }
  } else { '{0}|OK' -f $p }
}
"""


def find_pwsh():
    # v130.60: the sandbox's own copy lives under the snapshot-excluded toolchain dir, the same place dotnet
    # lives, so a round no longer has an excuse to quote the brace check as a green.
    for cand in (os.environ.get("PWSH"), "pwsh", "powershell", "/tmp/pwsh/pwsh",
                 os.path.join(os.path.expanduser("~"), ".local", "pwsh", "pwsh")):
        if not cand:
            continue
        path = shutil.which(cand) or (cand if os.path.isfile(cand) else None)
        if path:
            return path
    return None


def parse_with_pwsh(pwsh, files):
    """Returns [(path, line, id, message)]; an OK file yields (path, 0, 'OK', '')."""
    script = os.path.join(tempfile.mkdtemp(), "parse.ps1")
    with open(script, "w", encoding="utf-8-sig") as fh:
        fh.write(PARSER_PS1)
    cmd = [pwsh, "-NoLogo", "-NoProfile", "-NonInteractive", "-File", script] + files
    out = subprocess.run(cmd, capture_output=True, text=True, timeout=600).stdout
    rows = []
    for line in out.splitlines():
        line = line.rstrip()
        if not line or "|" not in line:
            continue
        parts = line.rsplit("|", 3)
        if len(parts) == 2 and parts[1] == "OK":
            rows.append((parts[0], 0, "OK", ""))
        elif len(parts) == 4:
            rows.append((parts[0], int(parts[1]), parts[2], parts[3]))
        # anything else is pwsh chatter, not a result
    return rows


# ------------------------------------------------------------------ fallback: balance only
def strip_code(text):
    """Blank comments and string CONTENTS, keeping newlines, so braces inside them cannot vote."""
    out = []
    i, n = 0, len(text)
    in_block = in_line = in_single = in_double = in_here = False
    here_tag = None
    while i < n:
        ch = text[i]
        two = text[i:i + 2]
        if in_here:
            # BOTH here-string forms (v130.9). PowerShell has @' ... '@ and @" ... "@; this stripper only knew
            # the single-quoted one, so the body of every @" ... "@ -- full of `{` and `}` in YAML and JSON --
            # was read as CODE and reported as an unclosed brace. A false FAIL on a correct script is the worst
            # kind of gate: it teaches you to ignore the gate.
            close = "'@" if (here_tag or "@'") == "@'" else '"@'
            m = re.match(r"\n\s*" + re.escape(close), text[i - 1:])
            if m:
                out.append("\n" * text[i - 1:i - 1 + len(m.group(0))].count("\n"))
                i = i - 1 + len(m.group(0))
                in_here = False
                continue
            out.append("\n" if ch == "\n" else " ")
            i += 1
            continue
        if in_block:
            if two == "#>":
                in_block = False
                i += 2
                continue
            out.append("\n" if ch == "\n" else " ")
            i += 1
            continue
        if in_line:
            if ch == "\n":
                in_line = False
                out.append("\n")
            else:
                out.append(" ")
            i += 1
            continue
        if in_single:
            if ch == "'":
                in_single = False
                out.append("'")
            else:
                out.append("\n" if ch == "\n" else " ")
            i += 1
            continue
        if in_double:
            if ch == '"':
                in_double = False
                out.append('"')
            elif ch == "`" and i + 1 < n:
                out.append("  ")
                i += 2
                continue
            else:
                out.append("\n" if ch == "\n" else " ")
            i += 1
            continue
        # not inside anything
        if two == "<#":
            in_block = True
            out.append("  ")
            i += 2
            continue
        if ch == "#":
            in_line = True
            out.append(" ")
            i += 1
            continue
        if two == "@'" or two == '@"':
            in_here, here_tag = True, two
            out.append("  ")
            i += 2
            continue
        if ch == "'":
            in_single = True
            out.append("'")
            i += 1
            continue
        if ch == '"':
            in_double = True
            out.append('"')
            i += 1
            continue
        out.append(ch)
        i += 1
    return "".join(out)


OPEN = {"{": "}", "(": ")", "[": "]"}
CLOSE = {v: k for k, v in OPEN.items()}


def fallback_check(path):
    with open(path, encoding="utf-8-sig") as fh:
        code = strip_code(fh.read())
    rows = []
    stack = []
    line = 1
    for ch in code:
        if ch == "\n":
            line += 1
        elif ch in OPEN:
            stack.append((ch, line))
        elif ch in CLOSE:
            if not stack:
                rows.append((path, line, "StrayClose", "stray '%s' with nothing open" % ch))
            elif stack[-1][0] != CLOSE[ch]:
                o, ol = stack.pop()
                rows.append((path, line, "Mismatch",
                             "'%s' closes a '%s' opened on line %d" % (ch, o, ol)))
            else:
                stack.pop()
    for o, ol in stack:
        rows.append((path, ol, "Unclosed", "'%s' opened here is never closed" % o))
    # every `try` needs a catch or a finally to go with it.
    #
    # v130.9: this used to look for the catch at depth 1 -- i.e. INSIDE the try block -- which is not where a
    # catch lives. `try { ... } catch { ... }` puts the catch after the try block's closing brace, at depth 0.
    # The check therefore reported every single honest try/catch in the repo as a structural error, and on a
    # box without pwsh (no real parser) the gate could never print PASS at all.
    for m in re.finditer(r"\btry\b\s*\{", code):
        depth, i, found = 0, m.end() - 1, False
        while i < len(code):
            if code[i] == "{":
                depth += 1
            elif code[i] == "}" and depth > 0:
                depth -= 1
                if depth == 0:
                    # step over whitespace only, so `} catch {` and `}\ncatch {` both count
                    j = i + 1
                    while j < len(code) and code[j] in " \t\r\n;":
                        j += 1
                    if re.match(r"(catch|finally)\b", code[j:]):
                        found = True
                        break
            i += 1
        if not found:
            rows.append((path, code[:m.start()].count("\n") + 1, "MissingCatchOrFinally",
                         "this try has no catch or finally"))
    return rows


# ---------------------------------------------------------------------------------------------
# BUG-181 (v130.51): A FUNCTION MAY NOT BE NAMED AFTER THE PROGRAM IT CALLS.
#
#     function Git {
#         $out = & git @GitArgs 2>&1 ...      <- `& git` finds THIS function. Recursion. CallDepthOverflow.
#     }
#
# PowerShell resolves a command name by looking for a function, alias, or cmdlet BEFORE a native program on
# the PATH. Naming a wrapper after its program is therefore not a style question, it is an infinite loop that
# surfaces as "The script failed due to call depth overflow" in the player's console -- a message that names
# neither the function nor the program.
#
# This scan is cheap, it does not need pwsh, and it catches the exact shape that got through: a function whose
# body calls the same bare word it is named.
# The only shape that can recurse is an EXPLICIT invocation of the same word inside the function body:
#     & git ...        or        git.exe ...
# A plain `Git 'push' ...` at top level is a call to the function and is exactly what we want, so it is not
# flagged. The body is found by brace matching from the function's own `{`, not by "everything until the next
# function" -- the first cut of this scan did the latter and blamed twenty innocent functions for the calls
# that came after them.
def _function_bodies(code):
    for m in re.finditer(r"\bfunction\s+([A-Za-z_][\w-]*)\s*(?:\([^)]*\))?\s*\{", code, re.I):
        depth = 0
        i = m.end() - 1
        while i < len(code):
            if code[i] == "{":
                depth += 1
            elif code[i] == "}":
                depth -= 1
                if depth == 0:
                    break
            i += 1
        yield m.group(1), code[m.end():i], code[:m.start()].count("\n") + 1


def name_collisions(path):
    with open(path, encoding="utf-8-sig") as fh:
        code = strip_code(fh.read())
    rows = []
    for name, body, line in _function_bodies(code):
        if len(name) < 2:
            continue
        pat = r"&\s*" + re.escape(name) + r"(?:\.exe)?\b|\b" + re.escape(name) + r"\.exe\b"
        if re.search(pat, body, re.I):
            rows.append((path, line, "SelfCall",
                         "function '%s' invokes '%s' inside its own body -- PowerShell resolves a function "
                         "before a native program, so this recurses until the stack dies. Rename the wrapper "
                         "(Invoke-%s) or call the program by full path." % (name, name, name)))
    return rows


# ----------------------------------------------------------------------------------------------
# THE FIRST-CONTACT RULE (BUG-182, v130.51). The script a player runs to REPORT STATE must be
# read-only and wrapper-free, so that an error in its output cannot be attributed to it. Three
# rounds were lost to errors in wrappers the player had been told to run.
READONLY_PREFIXES = ("VERIFY-", "CHECK-", "REPORT-")


def readonly_violations(path):
    name = os.path.basename(path)
    if not name.upper().startswith(READONLY_PREFIXES):
        return []
    with open(path, encoding="utf-8-sig") as fh:
        code = strip_code(fh.read())
    rows = []
    for m in re.finditer(r"\bfunction\s+([A-Za-z_][\w-]*)", code, re.I):
        rows.append((path, code[:m.start()].count("\n") + 1, "ReadOnlyDefinesFunction",
                     "a first-contact script defines function '%s' -- if it fails, nobody can tell whether the "
                     "fault is the machine or the wrapper. Read-only scripts call programs directly." % m.group(1)))
    for m in re.finditer(r"(?m)^\s*&\s*(\S+)", code):
        rows.append((path, code[:m.start()].count("\n") + 1, "ReadOnlyInvokesWithAmpersand",
                     "a first-contact script invokes '& %s' -- use the bare command so the error text names the "
                     "program, not a wrapper." % m.group(1)))
    return rows


# ----------------------------------------------------------------------------------------------
# THE MULTI-LINE CAPTURE RULE (BUG-192, v130.53).
#
# `Invoke-Git` (and every helper built on ProcessStartInfo) returns the program's ENTIRE standard output
# as a SINGLE string. A caller that then iterates it as a list of lines is iterating one thing, and
# Join-Path on that thing produces a path containing newlines -- `Test-Path` then throws
# "Illegal characters in path" instead of failing quietly, which is how the apply script died two steps
# before its result block on 2026-12-01.
#
# It is a latent bug that hides on a tidy tree: with ONE changed file, `$rel.Trim()` makes the blob look
# like a path because there is nothing after the newline. Rehearsals on clean copies passed for rounds.
#
# The rule is narrow on purpose -- it only flags a capture that is used as a per-line value without a
# `-split` -- so it does not cry wolf about string concatenation.
def unsplit_capture_violations(path):
    with open(path, encoding="utf-8-sig") as fh:
        raw = fh.read()
    code = strip_code(raw)
    rows = []

    # helper names whose output is a single multi-line string
    multiline_helpers = set()
    for m in re.finditer(r"function\s+(Invoke-[A-Za-z0-9_-]+)", code, re.I):
        multiline_helpers.add(m.group(1))
    if not multiline_helpers:
        return rows

    for helper in sorted(multiline_helpers):
        # capture into a variable, with or without @( ) around it
        pat = re.compile(
            r"(?m)^[ \t]*\$(\w+)\s*=\s*(?:@\()?\s*" + re.escape(helper) +
            r"\b[^\n]*")
        for m in pat.finditer(code):
            line_no = code[:m.start()].count("\n") + 1
            stmt = m.group(0)
            if "-split" in stmt:
                continue
            var = m.group(1)
            # does anything downstream treat $var as a per-item path?
            downstream = re.search(
                r"Join-Path[^\n]*\$" + re.escape(var) + r"\b|"
                r"foreach\s*\(\s*\$\w+\s+in\s+\$" + re.escape(var) + r"\b|"
                r"\$" + re.escape(var) + r"\s*\|\s*Where-Object",
                code[m.end():m.end() + 4000])
            if downstream:
                rows.append((path, line_no, "UnsplitMultiLineCapture",
                             "$%s captures %s output without -split, then uses it per-item. %s returns the "
                             "whole standard output as ONE string, so this builds a path containing a "
                             "newline and Test-Path throws 'Illegal characters in path'. Add "
                             "-split \"`n\" before the pipeline (BUG-192)." % (var, helper, helper)))
    return rows


def main(argv):
    if argv:
        files = [os.path.abspath(a) for a in argv]
    else:
        # EVERY .ps1 IN THE REPO, NOT JUST scripts/ AND THE ROOT (v130.19, BUG-099).
        #
        # This looked in exactly two places, so `orders/RUN-v<ver>.ps1` -- the one file the player actually runs,
        # typed into a console by hand -- was never parsed by any gate in any round. v130.19 shipped a RUN script
        # with its header comment never closed; Build-Bundle.ps1 verified the *name* of the file and the
        # check_powershell_syntax gate verified 17 files that did not include it, so both said PASS and the
        # player got "The terminator '#>' is missing from the multiline comment" as the whole of the round.
        #
        # Globbing the tree has a second virtue: a new script anywhere is covered by default instead of by
        # remembering to add its folder here.
        files = sorted(glob.glob(os.path.join(REPO, "**", "*.ps1"), recursive=True))
        files = [f for f in files if os.sep + ".git" + os.sep not in f]
    files = [f for f in files if os.path.isfile(f)]
    if not files:
        print("no .ps1 files found")
        return 1

    pwsh = find_pwsh()
    if pwsh:
        rows = parse_with_pwsh(pwsh, files)
        # a real parse cannot see a self-recursive wrapper: it is valid syntax and dies at run time. So this
        # scan runs on BOTH paths.
        for f in files:
            rows += name_collisions(f)
            rows += readonly_violations(f)
            rows += unsplit_capture_violations(f)
        bad = [r for r in rows if r[2] != "OK"]
        for path, line, err_id, msg in bad:
            print("%s:%d  %s  %s" % (os.path.relpath(path, REPO), line, err_id, msg))
        if bad:
            print("\nFAIL: %d PowerShell error(s) in %d file(s) -- no script with a parse error can run"
                  % (len(bad), len(files)))
            return 1
        print("PASS: %d PowerShell file(s) parsed by %s"
              % (len(files), os.path.basename(pwsh)))
        return 0

    bad = []
    for f in files:
        bad += fallback_check(f)
        bad += name_collisions(f)
        bad += readonly_violations(f)
        bad += unsplit_capture_violations(f)
    for path, line, err_id, msg in bad:
        print("%s:%d  %s  %s" % (os.path.relpath(path, REPO), line, err_id, msg))
    if bad:
        print("\nFAIL: %d structural error(s) in %d file(s) (fallback check -- no pwsh on this box)"
              % (len(bad), len(files)))
        return 1
    print("FALLBACK: %d file(s) balance and every try has a catch/finally -- NOT a parse. "
          "Install pwsh for the real check; do not quote this as green." % len(files))
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

# The repo-root Apply-Bundle.ps1 is a COPY of scripts/Apply-Bundle.ps1 that Build-Bundle.ps1 writes into the
# zip root (the launcher the player runs from Downloads). One generator, one file: if the two ever drift, the
# player's launcher is older than the code it installs -- which is what produced "this copy of the installer
# was out of date -- it updated itself and re-ran" in the v130.2 apply. Checked here so it cannot be forgotten
# by the agent, and in Test-Scripts.ps1 so it cannot be forgotten on the player's machine either.
_root = os.path.join(ROOT, 'Apply-Bundle.ps1')
_src  = os.path.join(ROOT, 'scripts', 'Apply-Bundle.ps1')
if os.path.exists(_root) and os.path.exists(_src):
    if open(_root, 'rb').read() != open(_src, 'rb').read():
        print('FAIL: Apply-Bundle.ps1 at the repo root differs from scripts/Apply-Bundle.ps1')
        print('      the root copy is generated -- run: cp scripts/Apply-Bundle.ps1 Apply-Bundle.ps1')
        sys.exit(1)
