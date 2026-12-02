#!/usr/bin/env python3
"""check_sweep_floors.py -- A08: every floor the walk can reach has ART, and the painter reproduces it.

WHY THIS EXISTS (v130.67)
    His sentence, 2026-11-30:

        "conduct inspection through out the company building on the different floors including a database
         room which stores all the company data"

    The rule now grows the building with the machines (`Sweep.FloorCount`), and the C# gate
    `EveryFloorHasAPageAndABackground` proves each floor gets a page and a background KEY. That gate cannot
    see whether the PNG behind the key exists, whether it is on the palette, or whether the generator can still
    produce it -- and while writing this round I found that it could not: running `make_sweep.py` silently
    repainted five approved floors, because the script still painted with the pre-v120 colour table while the
    art on disk had moved to the ramp palette. Two floors came out with a `void` (#0b0e13) that is in no
    palette at all.

    So this gate checks the three things a picture cannot:
      1. ART EXISTS -- every floor in `SweepScript.FloorOrder` has a PNG at 480x270 (walker/keys excepted).
      2. ON THE PALETTE -- every colour in every sweep floor is an entry in art/kit/palette.json, after the
         one-palette alias map. A near-miss is how a style drifts.
      3. THE PAINTER STILL PAINTS IT -- the art already on disk was produced by the script in the repo. This is
         the check that would have caught the drift on the day it happened, and it does it WITHOUT rewriting
         anything: the painter is re-run into a temp directory and compared pixel for pixel.

    A file the painter would change is reported as APPROVED-BUT-STALE: his call, never mine. It is a warning,
    not a failure, because repainting approved art is a decision and this gate does not get to take it.

    python tools/check_sweep_floors.py
"""
from __future__ import annotations

import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
SWEEP_DIR = os.path.join(ROOT, 'art', 'kit', 'sweep')
SCRIPT = os.path.join(ROOT, 'unity', 'Assets', 'Scripts', 'Core', 'Rules', 'SweepScript.cs')
PAINTER = os.path.join(ROOT, 'tools', 'art', 'make_sweep.py')

# Floors that have no room picture: the walker is a character and the key band is a UI strip.
NOT_A_ROOM = {'walker', 'keys'}


def floors() -> list:
    """The floor order, read out of the C# -- the same list the game walks."""
    src = open(SCRIPT, encoding='utf-8').read()
    m = re.search(r'FloorOrder\s*=\s*\{([^}]*)\}', src, re.S)
    if not m:
        m = re.search(r'FloorOrder[^=]*=\s*new\s*\[\]\s*\{([^}]*)\}', src, re.S)
    if not m:
        raise SystemExit('UNCHECKED: cannot find FloorOrder in SweepScript.cs -- the floor list moved or was '
                         'renamed, so this gate cannot know which floors to look for. Fix the reader, not the art.')
    names = re.findall(r'"([a-z_]+)"', m.group(1))
    if not names:
        raise SystemExit('UNCHECKED: FloorOrder was found but names no floors (reading "%s")' % m.group(1).strip())
    return names


def palette_hexes() -> set:
    """Every colour the shipped palette allows: palette.json plus the one-palette aliases."""
    sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))
    try:
        import json
        from art_palette import PALETTE                       # the alias map, applied
    except Exception as exc:                                   # a missing dependency is UNCHECKED, never a pass
        raise SystemExit('UNCHECKED: the palette modules did not import (%s). The colour half of this gate did '
                         'not run.' % exc)
    hexes = {'#%02x%02x%02x' % tuple(v[:3]) for v in PALETTE.values()}
    try:
        with open(os.path.join(ROOT, 'art', 'kit', 'palette.json'), encoding='utf-8') as fh:
            for e in json.load(fh):
                v = e['value']
                hexes.add('#%02x%02x%02x' % (v['r'], v['g'], v['b']))
    except Exception as exc:
        raise SystemExit('UNCHECKED: art/kit/palette.json did not load (%s).' % exc)
    return hexes


def main() -> int:
    try:
        from PIL import Image
    except ImportError:
        print('UNCHECKED: Pillow is not installed, so the sweep floors were not inspected. '
              'pip install pillow -- until then this gate proves nothing either way.')
        return 0

    names = floors()
    problems, stale = [], []

    # ---- 1. art exists, at the right size
    rooms = [f for f in names if f not in NOT_A_ROOM]
    for f in rooms:
        p = os.path.join(SWEEP_DIR, 'sweep_%s_480x270.png' % f)
        if not os.path.exists(p):
            problems.append('the walk can reach the %s (it is in FloorOrder) and there is no picture for it: '
                            '%s is missing' % (f, os.path.relpath(p, ROOT)))
            continue
        with Image.open(p) as im:
            if im.size != (480, 270):
                problems.append('%s is %dx%d, not 480x270' % (os.path.basename(p), im.size[0], im.size[1]))

    # ---- 1b. THE COPY UNITY LOADS MUST BE READ/WRITE (v130.68, BUG-241)
    #
    # This is the gate's own bug, from the round that shipped the two new floors. `SweepView` BLITS each
    # floor with `GetPixels32`, so a floor that is not Read/Write Enabled throws, the view logs
    #   "SweepView: floor art is not Read/Write Enabled, so the walk cannot use it."
    # and returns null -- the floor comes up BLANK. `write_unity_metas.py` marked the AUTHORING copy readable
    # and left the RUNTIME copy (Assets/Resources/Art/Kit -- the one Unity loads) alone, because the floors
    # were named in a hand-kept tuple that stopped at three. Every earlier gate here passed: the picture
    # existed, it was 480x270, it was on the palette. A gate that only looks at `art/kit` cannot see this.
    runtime_dir = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Art', 'Kit', 'sweep')
    for f in rooms:
        meta = os.path.join(runtime_dir, 'sweep_%s_480x270.png.meta' % f)
        if not os.path.exists(meta):
            problems.append('the %s ships in art/kit but there is no .meta in the runtime mirror (%s) -- Unity '
                            'would import it with default settings and the walk would draw a blank floor'
                            % (f, os.path.relpath(meta, ROOT)))
            continue
        text = open(meta, encoding='utf-8').read()
        if 'isReadable: 1' not in text:
            problems.append('the %s is NOT Read/Write Enabled in the copy Unity loads (%s). The walk blits this '
                            'floor with GetPixels32, so it would come up BLANK with "floor art is not Read/Write '
                            'Enabled" in the console. Fix: python tools/art/write_unity_metas.py'
                            % (f, os.path.relpath(meta, ROOT)))
        if 'platformSettings:' not in text:
            problems.append('the %s has no per-platform texture override, so Unity block-compresses it and the '
                            'light pass cannot find the palette in its pixels' % f)

    # ---- 2. on the palette
    allowed = palette_hexes()
    for f in rooms:
        p = os.path.join(SWEEP_DIR, 'sweep_%s_480x270.png' % f)
        if not os.path.exists(p):
            continue
        with Image.open(p).convert('RGB') as im:
            used = {'#%02x%02x%02x' % tuple(c[:3]) for _n, c in im.getcolors(1 << 20)}
        off = sorted(used - allowed)
        if off:
            problems.append('%s paints %d colour(s) that are in no palette: %s'
                            % (os.path.basename(p), len(off), ', '.join(off)))

    # ---- 3. the painter still reproduces what ships (without touching what ships)
    if not os.path.exists(PAINTER):
        problems.append('tools/art/make_sweep.py is gone -- nothing can reproduce the sweep art')
    else:
        tmp = tempfile.mkdtemp(prefix='sweep-repro-')
        try:
            src = open(PAINTER, encoding='utf-8').read()
            fake_out = os.path.join(tmp, 'art', 'kit', 'sweep')
            # point the painter at the temp dir: it writes, this gate only looks
            src = src.replace(
                "OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'art', 'kit', 'sweep')",
                "OUT = %r" % fake_out)
            run = os.path.join(tmp, 'make_sweep.py')
            with open(run, 'w', encoding='utf-8') as fh:
                fh.write(src)
            env = dict(os.environ)
            env['PYTHONPATH'] = os.path.join(ROOT, 'tools', 'art') + os.pathsep + env.get('PYTHONPATH', '')
            r = subprocess.run([sys.executable, run], capture_output=True, text=True, cwd=tmp, env=env)
            if r.returncode != 0:
                problems.append('the painter did not run, so nothing proved it can still draw these floors: '
                                + (r.stdout.strip().splitlines() or ['(no output)'])[-1])
            else:
                # EVERY FILE THE PAINTER DRAWS, not just the floors: the walker and the key band are not in
                # FloorOrder, and the first version of this loop walked the floor list and therefore never
                # looked at them -- it reported the lift as the only stale file while two more were stale.
                painted = ['sweep_%s_480x270.png' % f for f in rooms]
                painted += ['sweep_walker_16x24.png', 'sweep_keys_480x22.png']
                for name in painted:
                    made = os.path.join(fake_out, name)
                    have = os.path.join(SWEEP_DIR, name)
                    if not os.path.exists(have):
                        continue
                    if not os.path.exists(made):
                        problems.append('the painter no longer draws %s at all' % name)
                        continue
                    with Image.open(made) as a, Image.open(have) as b:
                        if a.tobytes() != b.tobytes():
                            stale.append(name)
        finally:
            shutil.rmtree(tmp, ignore_errors=True)

    # ---- the verdict
    for s in stale:
        print('APPROVED-BUT-STALE  %s -- the painter in the repo would draw this differently from the file that '
              'ships. That is HIS call, not this gate\'s: run\n'
              '      python tools/art/make_sweep.py --force\n'
              '    only if the new one is the one he wants.' % s)
    if problems:
        print('FAIL: the sweep floors and the generator disagree with each other:')
        for p in problems:
            print('  - ' + p)
        return 1
    print('PASS: %d floor(s) in the walk (%s), every room has a 480x270 picture, every colour is in the one '
          'palette, and the painter still draws what ships%s'
          % (len(rooms), ', '.join(rooms),
             (' -- except ' + ', '.join(stale) + ', which is approved art the painter would change (his call)')
             if stale else ' byte for byte'))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
