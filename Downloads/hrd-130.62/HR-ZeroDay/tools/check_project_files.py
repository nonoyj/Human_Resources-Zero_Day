#!/usr/bin/env python3
"""
HR//0D -- do the project files LOAD?

WHY THIS EXISTS (v130.51, BUG-184)
    An XML comment in `tools/CoreTests/CoreTests.csproj` contained two hyphens in a row:

        <!-- ... compiled by the Core glob above -- listing it again is CS2002 ... -->

    An XML comment may not contain `--`. MSBuild therefore refused to load the project at all:

        CoreTests.csproj(95,104): error MSB4025: The project file could not be loaded.
        An XML comment cannot contain '--'

    The test runner could not start, so **the whole gate suite was unreachable**, and every other gate in
    the repo was green the entire time -- because not one of them ever tried to LOAD the file that lists the
    tests. The player found it, in the first console that actually ran `dotnet`.

    That is the same shape as every bug this project keeps paying for: the check was about the CONTENT and
    never about whether the thing could be OPENED. A comment is not code, so no compiler saw it.

WHAT IT CHECKS
    1. Every `.csproj` and every `.props`/`.targets` file is well-formed XML.
    2. No XML comment contains `--` or ends with `-` (the two MSB4025 shapes), reported with line and column.
    3. Every `.asmdef` is well-formed JSON (Unity refuses the assembly if it is not).
    4. Every `<Compile Include="...">` and `<None Include="...">` path that points inside the repo EXISTS on
       disk -- a listed-but-missing file is CS2001 with no useful name in the message.

USAGE
    python3 tools/check_powershell_syntax.py     # unrelated, kept for the shared strip_code helper
    python3 tools/check_project_files.py         # this file
    exit 0 = every project file loads and every path it lists is real
"""

import glob
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def project_files():
    out = []
    for pat in ("**/*.csproj", "**/*.props", "**/*.targets", "**/*.asmdef"):
        for p in glob.glob(os.path.join(REPO, pat), recursive=True):
            if os.sep + ".git" + os.sep in p:
                continue
            out.append(p)
    return sorted(set(out))


def comment_rows(path, text):
    """The MSB4025 shapes, reported exactly as MSBuild would count them."""
    rows = []
    for m in re.finditer(r"<!--(.*?)-->", text, re.S):
        body = m.group(1)
        start_line = text[: m.start()].count("\n") + 1
        for i, ch in enumerate(body):
            if ch == "-" and i + 1 < len(body) and body[i + 1] == "-":
                line = start_line + body[:i].count("\n")
                line_start = text.rfind("\n", 0, m.start() + 4 + i) + 1
                col = m.start() + 4 + i - line_start + 1
                rows.append((path, line, col, "CommentHasDoubleHyphen",
                             "an XML comment may not contain two hyphens in a row (MSB4025); "
                             "use a comma, a semicolon, or a single dash"))
                break
        if body.endswith("-"):
            line = start_line + body[: len(body) - 1].count("\n")
            rows.append((path, line, 0, "CommentEndsWithHyphen",
                         "an XML comment may not end with a hyphen (MSB4025)"))
    return rows


def included_paths(path, text):
    rows = []
    for m in re.finditer(r'<(?:Compile|None|Content|EmbeddedResource)\s+Include="([^"]+)"', text):
        rel = m.group(1)
        if "$(" in rel or "*" in rel or "?" in rel:
            continue
        if os.path.isabs(rel) or re.match(r"^[A-Za-z]:", rel):
            continue
        target = os.path.normpath(os.path.join(os.path.dirname(path), rel.replace("\\", "/")))
        if not os.path.exists(target):
            rows.append((path, text[: m.start()].count("\n") + 1, 0, "IncludeMissing",
                         "this file is listed but is not on disk: " + rel))
    return rows



# ----------------------------------------------------------------------------------------------
# THE UNCOMPILED TEST RULE (v130.54, BUG-194).
#
# `CoreTests.csproj` sets <EnableDefaultCompileItems>false</EnableDefaultCompileItems> and then lists every
# test file by hand. So a test file that exists on disk and is NOT in that list is never compiled: it cannot
# fail, it cannot pass, and it will not appear in the runner's output. Writing `MailScreenTests.cs` in v130.54
# and remembering to add it is exactly the kind of remembering that BUG-185 already proved this project
# cannot do.
#
# A gate nobody runs is worse than no gate: it makes the round FEEL covered.
def uncompiled_test_rows(path, text):
    import re
    if not path.endswith("CoreTests.csproj"):
        return []
    base = os.path.dirname(path)
    try:
        tree = ET.fromstring(text)
    except ET.ParseError:
        return []
    listed = set()
    for node in tree.iter():
        if node.tag.endswith("Compile") and node.get("Include"):
            inc = node.get("Include").replace("\\", "/")
            if any(ch in inc for ch in "*?"):
                continue                     # a glob: covered, nothing to compare
            listed.add(os.path.normpath(os.path.join(base, inc)))
    rows = []
    for name in sorted(os.listdir(base)):
        if not name.endswith(".cs"):
            continue
        full = os.path.normpath(os.path.join(base, name))
        if full in listed:
            continue
        # only test-shaped files matter; a helper compiled via the Core glob is legitimately absent
        with open(full, encoding="utf-8-sig") as fh:
            body = fh.read(4000)
        if "static IEnumerable<string> Run" not in body and "static IEnumerable<string> RunAll" not in body:
            continue
        rows.append((path, 1, 0, "TestFileNotCompiled",
                     "%s defines a Run()/RunAll() gate suite but is NOT in this project's <Compile> list, so it "
                     "is never built and never run. Add <Compile Include=\"%s\" />." % (name, name)))
    return rows

def main(argv):
    files = [os.path.abspath(a) for a in argv] if argv else project_files()
    if not files:
        print("no project files found")
        return 1

    rows = []
    checked_xml = checked_json = 0
    for path in files:
        with open(path, encoding="utf-8-sig") as fh:
            text = fh.read()
        if path.endswith(".asmdef"):
            checked_json += 1
            try:
                json.loads(text)
            except Exception as exc:
                rows.append((path, getattr(exc, "lineno", 0) or 0, 0, "AsmdefNotJson",
                             "Unity will refuse this assembly definition: " + str(exc)))
            continue
        checked_xml += 1
        try:
            ET.fromstring(text)
        except ET.ParseError as exc:
            rows.append((path, exc.position[0], exc.position[1], "NotWellFormedXml",
                         "MSBuild cannot load this file, so every test it lists is unreachable: " + str(exc)))
            continue
        rows.extend(comment_rows(path, text))
        rows.extend(included_paths(path, text))
        rows.extend(uncompiled_test_rows(path, text))

    for path, line, col, err_id, msg in rows:
        where = "%s:%d" % (os.path.relpath(path, REPO), line)
        if col:
            where += ":%d" % col
        print("%s  %s  %s" % (where, err_id, msg))

    if rows:
        print("\nFAIL: %d problem(s) in the project files -- a project file that does not load makes every "
              "gate it runs unreachable, and nothing else in this repo would notice." % len(rows))
        return 1

    print("PASS: %d XML project file(s) load and list only existing paths, %d .asmdef file(s) are valid JSON"
          % (checked_xml, checked_json))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
