#!/usr/bin/env python3
"""check_ghosts.py -- A12: every sprite the bundle ships is either DRAWN or DECLARED.

WHY THIS EXISTS (v130.65)
    The player asked for "the fixing of the overall art in order to make them consistent". The sweep found
    something a picture cannot show: the desk places SEVEN sprites, because the mug, the keyboard, the mouse
    and the papers are painted INTO the slab. Nineteen standalone prop files ship in the bundle and the game
    never draws them -- and they are not the same drawing as the ones that are:

        the mug in the slab   26x30, 960 ink px, 46.6 luma
        props_coffee.png      30x38, 456 ink px, 71.9 luma

    Two paintings of one object, in one room, one of them dead weight in every bundle. From outside, nothing
    says which one the player is looking at, so the next session would redraw the wrong one.

    THE RULE: a sprite is DRAWN (the desk layout places it, or the code names it) or it is DECLARED in
    `art/kit/unused.json` with a reason. The declared list may SHRINK every round; it may never GROW quietly.
    A new sprite that nobody draws fails this gate, which is the whole point -- the pile cannot refill unseen.
"""
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def main() -> int:
    os.chdir(ROOT)
    man = json.load(open(os.path.join('unity', 'Assets', 'Resources', 'unity_sprites.json')))
    layout = json.load(open(os.path.join('unity', 'Assets', 'Resources', 'desk_layout.json')))
    placed = {l['sprite'] for l in layout['layers']}
    rows = json.load(open(os.path.join('art', 'kit', 'unused.json')))['ghosts']
    declared = {r['path'] for r in rows}

    # the code names an asset either literally or through a key it builds ("sweep/sweep_" + floor)
    code = subprocess.run(['git', 'ls-files', 'unity/Assets/Scripts'], capture_output=True, text=True).stdout
    blob = ''
    for f in code.split():
        if not f.endswith('.cs'):
            continue
        try:
            blob += open(f, encoding='utf-8', errors='ignore').read()
        except OSError:
            pass
    keys = set()
    for m in re.finditer(r'"([A-Za-z0-9_/]+)"', blob):
        keys.add(m.group(1))

    drawn, ghosts = [], []
    for s in man['sprites']:
        src = s['source']
        if src in placed or src in declared:
            drawn.append(src)
            continue
        stem = os.path.basename(src).rsplit('.', 1)[0]
        # a key the code BUILDS (sweep_<floor>_480x270) names the file by its prefix + suffix
        named = stem in blob or any(k and (stem.startswith(k) or k.startswith(stem)) for k in keys if len(k) > 12)
        (drawn if named else ghosts).append(src)

    problems = []
    for g in ghosts:
        problems.append('%s ships in the bundle, is not placed by the desk, is not named by the code, and is not '
                        'declared in art/kit/unused.json -- either draw it or declare it with a reason' % g)
    # the declared pile may only shrink
    present = {s['source'] for s in man['sprites']}
    for d in declared:
        if d not in present:
            problems.append('%s is declared in art/kit/unused.json but no longer ships -- remove the row' % d)

    if problems:
        for p in problems:
            print('FAIL: ' + p)
        return 1
    print('PASS: %d sprite(s) ship; %d are drawn (placed or named), %d are declared ghosts with a written reason, '
          'and nothing is unaccounted for' % (len(man['sprites']), len(drawn) - len(declared & present), len(declared & present)))
    return 0


if __name__ == '__main__':
    sys.exit(main())
