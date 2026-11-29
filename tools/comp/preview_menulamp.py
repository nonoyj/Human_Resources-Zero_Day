#!/usr/bin/env python3
"""
preview_menulamp.py -- what the MENU's lamp actually changes, in the player's nouns, as a count and a picture.

WHY THIS EXISTS (v130.10, BUG-089)
    "Menu lamp still lights up background instead of desk space." The front door's light is a DIFFERENT rule
    from the desk's (MenuLayout.Lights() + MenuView.Light()) and the tool that draws the front-door reference
    (make_menu_composite.py) carried its own, two-rounds-stale copy of it, so every reference picture showed
    the lamp lighting the wall after the game itself had been changed. THIS tool drives its source list and
    its ladder straight out of make_menu_composite, which is now mirrored from MenuLayout, so there is one
    table and not three.

TWO MEASUREMENTS, AND THE SECOND IS THE ONE THAT MATTERS
    1. TOTAL LIFT. Every lit pixel in the room, which is the window + the tube + the lamp added up. Useless
       for judging the lamp: most of the wall is the window's, and counting it is how a previous round
       convinced itself the lamp was fine.
    2. THE LAMP'S DIFFERENCE. The same room with the lamp and without it, pixel by pixel: only what CHANGES
       is the lamp's. That is the number quoted in the round report, and the only one worth quoting.

USAGE
    python tools/comp/preview_menulamp.py --report
    python tools/comp/preview_menulamp.py            # writes art/preview/v130.12-menu-lamp.png
"""
from __future__ import annotations

import argparse
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

from PIL import Image, ImageDraw  # noqa: E402

import make_menu_composite as mc  # noqa: E402
import make_menu_room as mr  # noqa: E402          # the glow sprite is generated there

W, H = 480, 270
DESK_Y, DESK_TOP = 150, 176
GLASS = (130, 22, 228, 152)                # MenuLayout.GlassX/Y/W/H: the GLASS is a source, never a surface
GLASS_BOX = (GLASS[0], GLASS[1], GLASS[0] + GLASS[2], GLASS[1] + GLASS[3])
BAND_T, BAND_B = 148, 224                          # the desk band, for the 4x strip at the top
FIXTURE = (420, 62, 478, 194)              # menu/lamp.png 56x132 at (422,62) plus a px of slack
MAX_LIFT = 1          # MenuLayout.MaxLift: one step per source
MAX_TOTAL_LIFT = 2    # MenuLayout.MaxTotalLift: two where sources overlap


def _sources(lamps_on: bool, tube_on: bool = True):
    """The shipped source list, minus the two lamp entries when the lamp is off."""
    out = []
    for t in mc.LIGHTS:
        is_lamp = mc.is_lamp_light(t)
        is_tube = t[1] == mc.GLASS_Y + mc.GLASS_H // 2
        if not lamps_on and is_lamp:
            continue
        if not tube_on and is_tube:
            continue
        out.append(t)
    return out


def _lift_field(sources):
    """The lift MenuView.Light() computes at every pixel: a sum of elliptical falloffs, then floor + 2x2 dither."""
    field = [[0.0] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            total = 0.0
            for (lx, ly, rx, ry, falloff, strength) in sources:
                dx, dy = (x - lx) / rx, (y - ly) / ry
                r = (dx * dx + dy * dy) ** 0.5
                if r >= 1.0:
                    continue
                total += ((1.0 - r) ** falloff) * strength
            add = int(total)
            frac = total - add
            pat = (x & 1) + ((y & 1) << 1)
            if frac > 0.62:
                add += 1
            elif frac > 0.30 and pat < 2:
                add += 1
            field[y][x] = min(add, MAX_TOTAL_LIFT)
    return field


def _walk(up, c, steps):
    """N steps up the surface's own ramp, stopping at the top. Returns None at the top (nothing left to light)."""
    if steps <= 0:
        return None
    for _ in range(steps):
        nxt = up.get(c)
        if nxt is None:
            return None
        c = nxt
    return c


_GLOW = None


def _glow(lamp=False):
    """menu/glow.png (cold only) and menu/lamp_glow.png (the lamp's cast), as the game loads them."""
    global _GLOW
    if _GLOW is None:
        _GLOW = (mr.glow(lamp=False).load(), mr.lamp_glow().load())
    return _GLOW[1] if lamp else _GLOW[0]


# MenuLayout.GlowRamp, weakest first. Indices 3..5 are the lamp's warm bands and 7 is its hot specular.
GLOW_RAMP = ['teal_2', 'cyan_0', 'cyan_1', 'amber_1', 'amber_2', 'amber_3', 'cyan_2', 'amber_4']
GLOW_WARM = (3, 4, 5, 7)


def glow_pass(px, lamp_on: bool):
    """
    MenuView.Glow(): the third pass, and until v130.11 this tool did not model it at all -- so every picture it
    drew and every number it printed described a room with two light passes when the game runs three.

    The layer is a STRENGTH map: each glow pixel ranks in GlowRamp, and the rank says how far to lift the
    surface UNDER it along that surface's own ramp. Rank >= 6 is EMISSIVE and is painted as-is.

    It also never asked whether the lamp was on: the warm bands were baked into the sprite, so switching the
    lamp off left its halo burning on the wall and the wood. That is half of "the lamp lights the table side but
    not the objects" -- the half that DOES light the table side, and could not be switched off.
    """
    g = _glow(lamp=False)
    gl = _glow(lamp=True)
    palette = mc.PALETTE
    up = {}
    for a, b in mc.RAMPS:
        if a in palette and b in palette:
            up.setdefault(palette[a], palette[b])
    strength = {}
    for i, k in enumerate(GLOW_RAMP):
        if k in palette:
            strength.setdefault(palette[k], i)
    layers = [(g, True)] + ([(gl, False)] if lamp_on else [])   # layer, and whether it survives the lamp switch
    for y in range(H):
        for x in range(W):
            c = px[x, y]
            if c[3] == 0:
                continue
            if GLASS_BOX[0] <= x < GLASS_BOX[2] and GLASS_BOX[1] <= y < GLASS_BOX[3]:
                continue                                    # never wash the tube
            _paint_glow_at(px, palette, up, strength, layers, x, y)


def glow_pass(px, lamp_on: bool):
    """
    MenuView.Glow(), all of it: TWO layers now (v130.11). `menu/glow` is the cold map the window and the tubes
    own; `menu/lamp_glow` is the lamp's cast and it is only composited while the lamp is on. Each pixel is a
    STRENGTH -- its rank in GlowRamp -- and the rank says how far to lift the surface under it along that
    surface's own ramp; rank >= 6 is emissive and is painted as-is.
    """
    palette = mc.PALETTE
    up = {}
    for a, b in mc.RAMPS:
        if a in palette and b in palette:
            up.setdefault(palette[a], palette[b])
    strength = {}
    for i, k in enumerate(GLOW_RAMP):
        if k in palette:
            strength.setdefault(palette[k], i)

    layers = [_glow(lamp=False)]
    if lamp_on:
        layers.append(_glow(lamp=True))

    for layer in layers:
        for y in range(H):
            for x in range(W):
                c = px[x, y]
                if c[3] == 0:
                    continue
                if GLASS_BOX[0] <= x < GLASS_BOX[2] and GLASS_BOX[1] <= y < GLASS_BOX[3]:
                    continue                                # never wash the tube
                gc = layer[x, y]
                if not gc[3]:
                    continue
                rank = strength.get(gc[:3])
                if rank is None:
                    continue
                now = c[:3]
                if rank >= 6:
                    px[x, y] = gc[:3] + (255,)               # emissive: a specular is painted
                    continue
                steps = 1 if rank in (0, 3) else 2
                for _ in range(steps):
                    nxt = up.get(now)
                    if nxt is None:
                        break
                    now = nxt
                px[x, y] = now + (255,)


def build(lamp_on: bool):
    img = mc.compose().convert('RGBA')
    px = img.load()
    up = {}
    for a, b in mc.RAMPS:
        if a in mc.PALETTE and b in mc.PALETTE:
            up.setdefault(mc.PALETTE[a], mc.PALETTE[b])
    field = _lift_field(_sources(lamp_on))
    for y in range(H):
        for x in range(W):
            c = px[x, y]
            if c[3] == 0:
                continue
            if GLASS_BOX[0] <= x < GLASS_BOX[2] and GLASS_BOX[1] <= y < GLASS_BOX[3]:
                continue                                   # the tube's glass is a SOURCE, not a surface
            if mc.LAMP_INK[y * W + x]:
                continue                                   # ...and so is the lamp's INK (not its box)
            lit = _walk(up, c[:3], field[y][x])
            if lit is None:
                continue
            px[x, y] = lit + (255,)
    glow_pass(px, lamp_on)                                  # ...and the glow, exactly as BuildRoom does
    return img.convert('RGB')


def bands(off, on):
    """Where the difference between the two pictures falls, in the nouns the player uses."""
    a, b = off.load(), on.load()
    key = {v: k for k, v in mc.PALETTE.items()}
    out = {'the wood of the desk': 0, 'the desk items (mug, keyboard, mouse, papers)': 0,
           'the rail behind the desk': 0, 'the wall': 0, 'the lamp itself': 0}
    for y in range(H):
        for x in range(W):
            if a[x, y] == b[x, y]:
                continue
            k = key.get(a[x, y], '?')
            if mc.LAMP_INK[y * W + x]:
                out['the lamp itself'] += 1        # by INK: the box also holds the papers and the rail
            elif y >= DESK_TOP and k.startswith('wood'):
                out['the wood of the desk'] += 1
            elif y >= DESK_TOP:
                out['the desk items (mug, keyboard, mouse, papers)'] += 1
            elif y >= DESK_Y:
                out['the rail behind the desk'] += 1
            else:
                out['the wall'] += 1
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=os.path.join(ROOT, 'art', 'preview', 'v130.12-menu-lamp.png'))
    ap.add_argument('--report', action='store_true')
    args = ap.parse_args()

    off = build(False)
    on = build(True)
    land = bands(off, on)
    total = sum(land.values())
    print('MENU: the LAMP ALONE changes %d px of the room' % total)
    for k in ('the wood of the desk', 'the desk items (mug, keyboard, mouse, papers)',
              'the rail behind the desk', 'the wall', 'the lamp itself'):
        v = land[k]
        print('   %-46s %5d  (%2d%%)' % (k, v, round(100.0 * v / max(1, total))))
    if args.report:
        return 0
    sheet = Image.new('RGB', (W, H * 2 + 8), (255, 0, 255))
    sheet.paste(off, (0, 0))
    sheet.paste(on, (0, H + 8))
    d = ImageDraw.Draw(sheet)
    d.text((6, H + 2), 'MENU  top: LAMP OFF   bottom: LAMP ON   (the tube is on in both)', fill=(235, 235, 235))
    del d
    # The player judges this at the scale he plays at, but a 1x lamp is a 30 px fixture and a whole-step
    # prop lift is ~12 of 255 -- both are judgements his eye cannot make on a downscaled screenshot. Crop
    # the desk band at 4x and put it UNDER the two full panels, so the sheet answers "can I see it" as
    # well as "does the room look right".
    band = Image.new('RGB', (W, (BAND_B - BAND_T) * 2 + 8), (255, 0, 255))
    band.paste(off.crop((0, BAND_T, W, BAND_B)), (0, 0))
    band.paste(on.crop((0, BAND_T, W, BAND_B)), (0, BAND_B - BAND_T + 8))
    band = band.resize((band.width * 4, band.height * 4), Image.NEAREST)
    sheet.paste(band, (0, 0))
    full = Image.new('RGB', (W * 2, H * 4 + 8), (255, 0, 255))
    full.paste(off.resize((W * 2, H * 2), Image.NEAREST), (0, 0))
    full.paste(on.resize((W * 2, H * 2), Image.NEAREST), (0, H * 2 + 8))
    out = Image.new('RGB', (max(band.width, full.width), band.height + full.height + 8), (255, 0, 255))
    out.paste(band, (0, 0))
    out.paste(full, (0, band.height + 8))
    out.save(args.out)
    print('wrote %s' % args.out)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
