#!/usr/bin/env python3
"""HR//0D -- THE ASSEMBLY GATE: does every .asmdef agree with the code inside it?

WHY THIS FILE EXISTS (BUG-157, v130.41)

The player's editor refused to enter Play mode:

    All compiler errors have to be fixed before you can enter playmode!

and the Console held 25 errors. Not one of this project's gates could have seen them, because none of them
ever read an .asmdef -- and the .asmdef is the only thing that decides whether the editor can compile the
code at all:

  * `noEngineReferences: true` removes the UnityEngine assembly from an asmdef. Any file under it that names
    a UnityEngine type then fails to compile -- in Unity, every file, as its own error. The stubs the local
    compile check uses are named UnityEngine too, so `dotnet build CompileCheck` is green on the same tree.
  * `includePlatforms: []` compiles a folder for the PLAYER. A test folder compiled for the player is the
    0xc0000005 editor crash of v130.39, and it is one empty array.
  * `references: []` on an asmdef that calls UnityEditor, NUnit or a package namespace is a missing
    assembly. Whether that resolves depends on the editor's own implicit references, so it can build on one
    machine and not the next -- which is the whole definition of the bug class this file is for.

Every one of those is a JSON field that no human re-reads and no test ever looked at. This gate reads them.

    python tools/check_asmdefs.py           # exit 1 on any disagreement
    python tools/check_asmdefs.py --list    # print each assembly and what it is allowed to use
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
SCRIPTS = os.path.join(ROOT, 'unity', 'Assets', 'Scripts')

# Namespace prefix -> the assembly that provides it. A file using one of these needs the reference.
PACKAGES = {
    'UnityEngine.InputSystem': 'Unity.InputSystem',
    'UnityEngine.Rendering.Universal': 'Unity.RenderPipelines.Universal.Runtime',
    'UnityEngine.UI': 'UnityEngine.UI',
    'UnityEngine.U2D.Animation': 'Unity.2D.Animation.Runtime',
    'UnityEngine.Tilemaps': 'UnityEngine.TilemapsModule',
    'UnityEditor.U2D.Sprites': 'Unity.2D.Sprite.Editor',
}

USING = re.compile(r'^\s*using\s+([A-Za-z_][\w.]*)\s*;', re.M)
# A conditional-compilation guard on the WRONG SIDE of the gate: any #if at the top of a file, whose symbol the
# local build does not define, makes the file invisible to it.
# (negated, symbol) for every conditional-compilation guard in a file.
GUARD = re.compile(r'^[ \t]*#[ \t]*if[ \t]+(!?)[ \t]*([A-Z_][A-Z0-9_]{2,})', re.M)


# Namespaces that must never be `using`-ed from project code, whatever package the manifest declares.
HARD_PACKAGE_PREFIXES = ('UnityEditor.U2D.Sprites', 'UnityEngine.U2D.Animation', 'UnityEngine.Tilemaps',
                         'UnityEngine.Rendering.Universal', 'UnityEngine.UI')


def hard_package_usings():
    return HARD_PACKAGE_PREFIXES


def asmdefs():
    """path -> parsed json, for every asmdef under Assets/Scripts."""
    found = {}
    for dirpath, _dirs, files in os.walk(SCRIPTS):
        for name in sorted(files):
            if not name.endswith('.asmdef'):
                continue
            path = os.path.join(dirpath, name)
            with open(path, encoding='utf-8-sig') as fh:
                found[path] = json.load(fh)
    return found


def csharp_files(directory):
    out = []
    for dirpath, _dirs, files in os.walk(directory):
        for name in sorted(files):
            if name.endswith('.cs'):
                out.append(os.path.join(dirpath, name))
    return out


def usings(path):
    with open(path, encoding='utf-8-sig') as fh:
        return set(USING.findall(fh.read()))


def owning_asmdef(path, defs):
    """The asmdef of the NEAREST enclosing directory -- the one Unity would compile the file into."""
    best = None
    for d in defs:
        base = os.path.dirname(d)
        if os.path.abspath(path).startswith(base + os.sep):
            if best is None or len(base) > len(os.path.dirname(best)):
                best = d
    return best


def demo_mode_has_explicit_editor_and_player_compiles():
    """The demo-only symbol is valid only when both matching stub targets compile it."""
    projects = (
        os.path.join(ROOT, 'tools', 'UnityStubs', 'CompileCheck.csproj'),
        os.path.join(ROOT, 'tools', 'UnityStubs', 'CompileCheckPlayer.csproj'),
    )
    for project in projects:
        if not os.path.isfile(project):
            return False
        try:
            root = ET.parse(project).getroot()
        except ET.ParseError:
            return False
        found = False
        for group in root.findall('.//{*}PropertyGroup'):
            condition = group.attrib.get('Condition', '')
            constants = group.find('{*}DefineConstants')
            if ('BuildDemoMode' in condition and 'true' in condition.lower() and constants is not None and
                    'HR0D_DEMO_MODE' in (constants.text or '')):
                found = True
        if not found:
            return False
    return True


def check(defs):
    problems = []          # (asmdef, message)
    report = []
    demo_mode_compiled = demo_mode_has_explicit_editor_and_player_compiles()

    for path, d in sorted(defs.items()):
        name = d.get('name', os.path.basename(path))
        base = os.path.dirname(path)
        files = csharp_files(base)
        # files in a sub-folder that has its OWN asmdef belong to that one, not to this one
        files = [f for f in files if owning_asmdef(f, defs) == path]
        refs = set(d.get('references', []))
        no_engine = bool(d.get('noEngineReferences', False))
        editor_only = d.get('includePlatforms', []) == ['Editor']
        allow_unity = bool(d.get('allowUnsafeCode', False))
        report.append((name, len(files), sorted(refs), no_engine, editor_only))

        for f in files:
            rel = os.path.relpath(f, ROOT).replace('\\', '/')
            text = open(f, encoding='utf-8-sig').read()
            u = usings(f)
            if no_engine and any(x == 'UnityEngine' or x.startswith('UnityEngine.') or x == 'UnityEditor'
                                 or x.startswith('UnityEditor.') for x in u):
                problems.append((rel, 'uses UnityEngine/UnityEditor but assembly "' + name +
                                 '" sets noEngineReferences: true -- every one of these is a compile error in '
                                 'the editor, and none of them is an error in the stub build'))
            # BUG-161, the one that cost a round: a file wrapped in `#if UNITY_EDITOR` compiles to NOTHING in a
            # gate that does not define that symbol, so "0 Error(s)" was a verdict about an empty file while the
            # player's editor compiled the real body and failed. Editor/ is already scoped by its asmdef; the
            # guard buys nothing and blinds the gate. The symbol IS defined in the gate now, and this rule makes
            # sure no new guard can be introduced to route around the gate's knowledge of the codebase.
            for negated, sym in GUARD.findall(text):
                # THE RULE IS "WHO COMPILES IT", NOT "WHICH SYMBOL".
                #   * inside an Editor-only assembly: no guard at all. The asmdef already scopes the folder, so a
                #     guard is redundant -- and if it names a symbol the local gate does not define, the whole
                #     file compiles to nothing here while the player's editor compiles the real body (BUG-161).
                #   * outside one: `#if UNITY_EDITOR` is legitimate and both sides compile it identically (it is
                #     how editor-only code stays out of a player build). `#if !UNITY_EDITOR`, or any symbol the
                #     gate does not define, means one side compiles the body and the other does not -- which is
                #     the same blindness pointed the other way, and it hides code from BOTH the gate and Unity.
                # Both targets are compiled now: CompileCheck.csproj defines UNITY_EDITOR, CompileCheckPlayer
                # does not and excludes Editor/ -- exactly like Unity. So an editor/player branch in a file that
                # ships to BOTH is verified on both sides and is legitimate wherever it appears.
                # What is still forbidden:
                #   * a guard inside an Editor-only assembly (the asmdef already scopes it, and the guard is how
                #     BUG-161 hid a whole file from the gate);
                #   * a guard on a symbol that NEITHER pass defines -- that code compiles nowhere and is dead or
                #     broken in a way no gate can see.
                allowed = not editor_only and (sym == 'UNITY_EDITOR' or
                                                   (sym == 'HR0D_DEMO_MODE' and demo_mode_compiled))
                if allowed:
                    continue
                if editor_only:
                    problems.append((rel, 'carries `#if ' + negated + sym + '` inside an Editor-only assembly. '
                                     'The guard hides the whole file from the local compile gate (that cost a '
                                     'round: BUG-161) and buys nothing, because the asmdef already scopes the '
                                     'folder. Remove the guard'))
                else:
                    problems.append((rel, 'is guarded by `#if ' + negated + sym + '`, and no compile pass in '
                                     'this repo defines ' + sym + ' -- that code compiles nowhere, so a green '
                                     'gate says nothing about it (BUG-161). Only symbols compiled by both explicit '
                                     'Editor/Player passes are allowed'))
            if 'UnityEditor' in u or any(x.startswith('UnityEditor.') for x in u):
                if not editor_only:
                    problems.append((rel, 'uses UnityEditor but assembly "' + name + '" has includePlatforms ' +
                                     str(d.get('includePlatforms', [])) + ' -- this compiles the editor API into '
                                     'a player build (v130.39: 0xc0000005)'))
            if 'UnityEditor.SceneManagement' in u and 'UnityEditor.SceneManagement' not in refs and not editor_only:
                problems.append((rel, 'uses UnityEditor.SceneManagement outside an Editor-only assembly'))
            # BUG-157, the rule that came out of 25 compile errors and a blocked Play mode: a `using` for a
            # PACKAGE namespace is a hard compile dependency on the player's editor. Whether it resolves there
            # cannot be proven from here, and when it does not, the editor refuses to enter Play mode and the
            # only symptom is a count. Reach package types by reflection instead (SpriteSlicer is the pattern).
            for ns in hard_package_usings():
                if ns in u:
                    problems.append((rel, 'has `using ' + ns + '` -- a hard package dependency. v130.40 shipped '
                                     'one and the player could not enter Play mode (BUG-157). Reach it by '
                                     'reflection; nothing under Assets may `using` a package namespace'))
            for ns, asm in PACKAGES.items():
                if ns in u and asm not in refs:
                    # an asmdef with allowUnsafeCode false still gets implicit engine refs; a PACKAGE does not
                    problems.append((rel, 'uses the package namespace ' + ns + ' but assembly "' + name +
                                     '" does not reference "' + asm + '" -- fine on one machine, missing on '
                                     'the next (BUG-157)'))
            if u & {'NUnit.Framework'}:
                if not editor_only:
                    problems.append((rel, 'includes NUnit outside an Editor-only assembly'))
            if u & {'System.Runtime.CompilerServices'} and not allow_unity:
                pass                                  # legal; kept as a reminder that it is not the engine
    return problems, report


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--list', action='store_true')
    args = ap.parse_args()

    defs = asmdefs()
    if not defs:
        print('FAIL: no .asmdef found under unity/Assets/Scripts -- every script would land in Assembly-CSharp')
        return 1

    problems, report = check(defs)

    if args.list:
        for name, n, refs, no_engine, editor_only in report:
            print('%-22s %3d file(s)  editor-only=%-5s engine-refs=%-5s  references=%s'
                  % (name, n, editor_only, not no_engine, ', '.join(refs) if refs else '(none)'))
        print('')

    if problems:
        print('FAIL: %d assembly definition disagreement(s) -- the editor cannot compile this tree:' % len(problems))
        for rel, why in problems[:20]:
            print('   ' + rel)
            print('      ' + why)
        return 1

    print('PASS: every .asmdef agrees with the code inside it (%d assemblies, %d file(s) checked)'
          % (len(defs), sum(n for _n, n, _r, _e, _o in report)))
    return 0


if __name__ == '__main__':
    sys.exit(main())
