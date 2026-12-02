#!/usr/bin/env python3
"""
HR//0D -- a method may not declare the same local twice (CS0128).

WHY THIS EXISTS (v130.51, BUG-185)
    Six compile errors reached the player because no gate in this repo compiles anything. One of them was:

        RuntimeStateDump.cs(198): error CS0128: A local variable or function named 'glassView' is already
        defined in this scope

    The new code declared `glassView` at the top of `Dump()` and an older block declared `glassView` again
    eighty lines later, in the same method. No parser here noticed, because it is perfectly valid syntax.

    This is NOT a compiler and must never be described as one. It is one narrow rule, brace-matched per
    method body, and it is run against a planted copy of its own bug before it ships (see the negative
    control in the header of the commit that added it).

WHAT IT DOES
    For every .cs file given (default: all of unity/Assets/Scripts and tools/CoreTests), find each method-ish
    block by brace matching, then look for a second declaration of a name already declared in that block at
    its own top level. Prints file:line, both lines, and exits 1 if any are found.
"""
import re, sys, os
os.chdir(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

def methods(src):
    """yield (name, line, body) for each method-ish block in a C# file, by brace matching."""
    for m in re.finditer(r"(?:public|private|protected|internal|static|sealed|override|virtual|async|\s)+[\w<>\[\],\.\? ]+\s+(\w+)\s*\([^;{]*\)\s*(?:where[^{]*)?\{", src):
        depth, i = 0, m.end()-1
        while i < len(src):
            if src[i] == '{': depth += 1
            elif src[i] == '}':
                depth -= 1
                if depth == 0: break
            i += 1
        yield m.group(1), src[:m.start()].count("\n")+1, src[m.end():i]

problems = 0
if not sys.argv[1:]:
    sys.argv = [sys.argv[0]] + sorted(
        os.path.join(r, fn)
        for base in ("unity/Assets/Scripts", "tools/CoreTests")
        for r, d, fs in os.walk(base) for fn in fs if fn.endswith(".cs"))
for f in sys.argv[1:]:
    src = open(f, encoding="utf-8").read()
    for name, line, body in methods(src):
        # locals declared in THIS body at its top level only (depth 1 relative to the body)
        depth = 0; seen = {}
        for ln, text in enumerate(body.split("\n"), line+1):
            stripped = text.strip()
            # only count declarations that start the statement, and only at body depth
            if depth == 0:
                m = re.match(r"(?:var|[A-Za-z_][\w<>\[\],\.\?]*)\s+([a-zA-Z_]\w*)\s*=", stripped)
                if m and not stripped.startswith(("return","if","else","for","foreach","while","using","//")):
                    nm = m.group(1)
                    if nm in seen:
                        print(f"  {f}:{ln}  CS0128  method '{name}()' declares '{nm}' twice (first at line {seen[nm]})")
                        problems += 1
                    else:
                        seen[nm] = ln
            depth += text.count("{") - text.count("}")
print(f"{problems} duplicate local(s)")
sys.exit(1 if problems else 0)
