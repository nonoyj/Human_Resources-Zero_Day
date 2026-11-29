#!/usr/bin/env python3
"""
preview_lamp_props.py -- what the LAMP does to each PROP, at the pixels the prop is drawn on.

WHY THIS EXISTS (v130.10, BUG-088)
    Four rounds of "the lamp lights everything except the objects". Every gate we had measured the LIGHT
    VALUE the rule computes (ramp steps at a point), and every one of them was green while the player kept
    looking at objects that did not change. The gap between those two facts is one sentence:

        a ramp step the pixel cannot take is not a light.

    ScreenLight lifts a pixel by walking it up its own material (PaletteLadder.Up). If the pixel is already
    at the TOP of its ladder, the walk lands on nothing and the pixel does not move -- no matter what the
    rig says. `steel_2` is the top of steel, and the keyboard's whole top face is `steel_2`.

    So this tool applies the rig AND the ladder to the real slab sprite and crops each prop, lamp off over
    lamp on. It answers the only question that matters: does the object's own pixel change.

USAGE
    python tools/comp/preview_lamp_props.py --out art/preview/v130.10-props.png
Exit: 0 always (it is a picture, not a gate). The gate is tools/CoreTests/LightingTests.cs.
"""
from __future__ import annotations

import argparse
import json
import os
import sys

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'comp'))

# the rig, to the digit, from LightRig.ForDesk (see preview_screenlight.py for the same table)
WINDOW = (52, 71, 116, 128, 1.95)
CLOCK = (404, 40, 54, 38, 1.00)
TUBE_CORE = (364, 194, 118, 50, 1.05)
TUBE_SPILL = (364, 194, 360, 70, 0.25)
LAMP_CONE = (444, 116, 66, 46, 0.90)
LAMP_POOL = (390, 205, 120, 40, 2.00)
LAMP_BOUNCE = (170, 196, 300, 50, 1.15)
LEVELS = 3
DESK_ROW = 170

PROPS = [('coffee', 21, 26, 170, 30), ('forms', 96, 63, 176, 29),
         ('keyboard', 262, 84, 176, 20), ('mouse', 356, 14, 172, 17)]


def contribution(src, x, y):
    cx, cy, rx, ry, strength = src[:5]
    dx = (x - cx) / rx
    dy = (y - cy) / ry
    d = dx * dx + dy * dy
    return 0.0 if d >= 1.0 else strength * (1.0 - d) ** 0.5


def light_at(x, y, tube, lamp):
    total = contribution(WINDOW, x, y) + contribution(CLOCK, x, y)
    if tube:
        total += contribution(TUBE_CORE, x, y) + contribution(TUBE_SPILL, x, y)
    if lamp:
        total += contribution(LAMP_CONE, x, y) + contribution(LAMP_POOL, x, y) + contribution(LAMP_BOUNCE, x, y)
    if total <= 0:
        return 0
    return min(LEVELS, int(total))


def ladder():
    """The same chain PaletteLadder builds: MenuLayout.Ramps pairs, then followed."""
    pal = {e['key']: (e['value']['r'], e['value']['g'], e['value']['b'])
           for e in json.load(open(os.path.join(ROOT, 'art', 'kit', 'palette.json')))}
    up = {}
    for a, b in (('wall_0', 'wall_1'), ('wall_1', 'wall_2'), ('wall_2', 'wall_3'),
                 ('wood_0', 'wood_1'), ('wood_1', 'wood_2'), ('wood_2', 'wood_3'), ('wood_3', 'wood_4'),
                 ('steel_0', 'steel_1'), ('steel_1', 'steel_2'), ('steel_2', 'steel_3'),
                 ('key_0', 'key_1'), ('key_1', 'key_2'), ('key_2', 'key_3'),
                 ('mouse_0', 'mouse_1'), ('mouse_1', 'mouse_2'), ('mouse_2', 'mouse_3'),
                 ('paper_0', 'paper_1'),
                 ('paper_1', 'paper_2'), ('paper_2', 'paper_3'),
                 ('cup_0', 'cup_1'), ('cup_1', 'cup_2'), ('cup_2', 'cup_3')):
        if a in pal and b in pal:
            up[pal[a]] = pal[b]
    return up, {v: k for k, v in pal.items()}


def bake(img, tube, lamp):
    up, _ = ladder()
    out = img.copy()
    px, src = out.load(), img.load()
    w, h = out.size
    for y in range(h):
        cy = y + DESK_ROW
        for x in range(w):
            n = light_at(x, cy, tube, lamp)
            if n <= 0:
                continue
            c = src[x, y]
            for _ in range(n):
                if c not in up:
                    break
                c = up[c]
            px[x, y] = c
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=os.path.join(ROOT, 'art', 'preview', 'v130.10-props.png'))
    ap.add_argument('--zoom', type=int, default=8)
    args = ap.parse_args()

    slab = Image.open(os.path.join(ROOT, 'art', 'kit', 'desk', 'desk_slab_M.png')).convert('RGB')
    off = bake(slab, True, False)     # tube on, lamp off
    on = bake(slab, True, True)       # both on
    up, key_of = ladder()

    z = args.zoom
    pad = 6
    cells = []
    moved_total = 0
    print('prop        pixels  moved by the lamp   why the rest cannot')
    for name, x, w, top, h in PROPS:
        y0 = top - DESK_ROW
        box = (x, y0, x + w, y0 + h)
        a = off.crop(box)
        b = on.crop(box)
        moved = frozen = 0
        frozen_keys = {}
        for yy in range(a.height):
            for xx in range(a.width):
                if a.getpixel((xx, yy)) != b.getpixel((xx, yy)):
                    moved += 1
                else:
                    k = key_of.get(a.getpixel((xx, yy)), 'offpalette')
                    if a.getpixel((xx, yy)) in up:
                        pass
                    else:
                        frozen += 1
                        frozen_keys[k] = frozen_keys.get(k, 0) + 1
        moved_total += moved
        worst = sorted(frozen_keys.items(), key=lambda t: -t[1])[:2]
        print('  %-9s %4d px   %4d moved (%2d%%)   at the top of its ladder: %s'
              % (name, a.width * a.height, moved, round(100.0 * moved / (a.width * a.height)),
                 ', '.join('%s x%d' % (k, n) for k, n in worst) or '-'))
        cells.append((name, a, b))

    # FOUR PROPS, ONE SHEET, NOTHING CLIPPED. The first version sized the canvas from the tallest cell and
    # then stacked four of them, so three props fell off the bottom of the picture -- a preview that shows
    # one object out of four is the same mistake as a gate that measures one. Width is the widest prop;
    # height is the SUM of what is actually pasted.
    cw = max(c[1].width for c in cells) * z + pad * 3
    ch = sum(c[1].height * z * 2 + pad * 4 + 24 for c in cells) + pad
    sheet = Image.new('RGB', (cw, ch), (12, 14, 18))
    d = ImageDraw.Draw(sheet)
    ypos = pad
    for name, a, b in cells:
        big_a = a.resize((a.width * z, a.height * z), Image.NEAREST)
        big_b = b.resize((b.width * z, b.height * z), Image.NEAREST)
        d.text((pad, ypos), name.upper() + '  lamp OFF', fill=(150, 170, 190))
        ypos += 12
        sheet.paste(big_a, (pad, ypos))
        ypos += big_a.height + pad
        d.text((pad, ypos), name.upper() + '  lamp ON', fill=(230, 190, 120))
        ypos += 12
        sheet.paste(big_b, (pad, ypos))
        ypos += big_b.height + pad * 2
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    sheet.save(args.out)
    print('\nwrote %s  (lamp moves %d px across the four props)' % (args.out, moved_total))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
