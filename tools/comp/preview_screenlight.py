#!/usr/bin/env python3
"""HR//0D -- the tube's light, as a picture, on the twin render.

WHY THIS EXISTS (v120)
    `ScreenLight.cs` bakes the monitor's light into the room sprite in Unity, using only operations the
    palette allows: walk a pixel UP its own ramp, dither the fraction, and push the shadow side DOWN. That
    is a rule, not an image -- so this script applies the *same rule* to the same composition
    `tools/comp/twin_desk.py` renders, offline, at 3x, where it can be looked at without opening Unity.

    If the picture and the game disagree, the RULE is wrong, not the picture. Keep them in step:
    `python3 tools/comp/preview_screenlight.py --state on --out /tmp/tube_on.png`

    The numbers are the ones in ScreenLight.cs and MenuLayout.MonitorLight():
        rx = glassRx * (1.15 + 0.55 * level)     the ellipse is ~2.3x the tube wide at full
        ry = glassRy * (0.80 + 0.30 * level)
        cy = glassY + 26                         biased DOWN onto the desk
        desk rows are lit at 1.0, wall rows at 0.55
        shadows run to the RIGHT of each prop (the monitor is on the left), length = height * 0.55
"""
from __future__ import annotations

import argparse
import os
import sys

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

import json                                # noqa: E402
# THE PALETTE THE GAME ACTUALLY LIGHTS WITH. This preview imported make_art_kit.PALETTE -- 24 legacy
# keys (void, panel, line, amber...) that share almost no colour with the menu's room -- so `up` came back
# EMPTY and every "lit" pixel stayed exactly where it was. The preview then reported a flat +0.0 everywhere
# and I spent a round looking for a bug in the light instead of in the table it was reading.
# PaletteLadder.Ensure() reads Resources/palette.json, so this does too.
_PAL = json.load(open(os.path.join(ROOT, 'art', 'kit', 'palette.json')))
PALETTE = {e['key']: (e['value']['r'], e['value']['g'], e['value']['b']) for e in _PAL}
from twin_desk import render, load        # noqa: E402  (sys.path is fixed by twin_desk itself)

# THE SAME NUMBERS AS ScreenLight.cs. They were the pre-move left-hand set (206 / 91,140,116,98) and that is
# why this preview never showed the bug the player was reporting: both copies of the rule were wrong together.
DESK_ROW = 170          # v129: the desk's far edge (make_desk_room.DESK_ROW)
# monitor_M (200x143) at canvas x266, top row 43: glass 20,9,175,116 in sprite terms, so its centre
# is x 266+20+87 = 373, y 43+9+58 = 110, half-size 88x58.
GLASS_X, GLASS_Y, GLASS_RX, GLASS_RY = 364, 118, 88, 58
PROJECT_Y = 205        # on the wood in front of the tube, never on the wall (ScreenLight.ProjectY)

# the props that stand on the desk: (left, width, top, height). Same list as ScreenLight.Props.
# canvas rects of the four props, from make_desk_room.desk_slab_sprite
# v129: cup x34, forms x96, keyboard x262, mouse x352 (the coffee swapped with the keyboard/mouse);
# tops are canvas rows -- 176 for the three small props, 172 for the mouse.
# v130.9 (BUG-051): measured off desk_slab_M.png, not off the layout's prop list -- the mug is x21..46.
PROPS = [(21, 26, 170, 30), (96, 63, 176, 29), (262, 84, 176, 20), (356, 14, 172, 17)]

# ---- THE LAMP (v130.9, BUG-087) ------------------------------------------------------------------------
# The player's fourth report: "the lamp still is not hitting the objects and only its background". The
# fixture is now THREE sources with three jobs, and the numbers below are LightRig.ForDesk's, to the digit:
#   cone   (444,116) 66x46 @0.90, decays UPWARD  -- the light leaving the shade, painted on the wall. It must
#                                                  never touch the wood; it is here so the shade looks lit.
#   pool   (390,205) 120x40 @1.15              -- the wash on the wood, and the light that reaches an object
#   bounce (170,196) 300x50 @1.25              -- the fill that crosses the table to the mug and the forms
LAMP_CONE = (444, 116, 66, 46, 0.90, -0.2, -1.0)   # decays UP the wall, by direction not by brightness
LAMP_POOL = (390, 205, 120, 40, 2.00, -0.9, 1.0)
LAMP_BOUNCE = (170, 196, 300, 50, 1.15, 0.0, 1.0)
# the tube, EXACTLY AS LightRig.cs HAS IT (v130.8: 1.05 core + 0.25 spill; the 1.50/0.80 pair is the value
# v130.8 REPLACED). This line has now been wrong in both directions -- first stale at 206/24 legacy values, then
# "corrected" from memory to 1.50/0.80 in v130.64 and used to measure a desk brighter than the game ships.
TUBE_CORE = (364, 194, 118, 50, 1.05, -0.3, 1.0)
TUBE_SPILL = (364, 194, 360, 70, 0.25, -0.3, 1.0)
WINDOW = (52, 71, 116, 128, 1.95, 1.0, 0.35)
# A11 (v130.64): THE ROOM'S OWN FILL, which the desk rig never had. The menu carries two Glow sources
# (LampBounce mirrored onto the wood, and the monitor's wall glow) and that is why its WALL reads at 10.9 while
# the desk's sits at 9.1. The desk's rig has none -- `Glow` is a kind the desk never instantiates -- so no
# amount of key or pool can lift the wall rows. Shaped like a room fill: a wide, soft ellipse over the back
# wall and a second on the floor, both always on, both scaled by roomLevel.
GLOW_WALL = (240, 120, 330, 150, 1.45, 0.0, 1.0)
GLOW_FLOOR = (240, 244, 340, 46, 1.30, 0.0, -1.0)
CLOCK = (404, 40, 54, 38, 0.00, -0.4, 1.0)   # BUG-236: no clock sprite exists; the face is painted
WALL_SHARE = 0.72   # LightRig.WallShare: the share a WOOD-plane source keeps above the desk line
KEY_FADER = 0.90    # LightRig.KeyFader: a fader over the two switched sources (tube + lamp)
GLOW_WALL = (150, 118, 330, 190, 1.10)   # LightRig.GlowWall* -- the room's fill, ANCHORED AT THE WINDOW (v130.66)
GLOW_FLOOR = (240, 250, 340, 40, 0.00)   # LightRig.GlowFloor* -- named, ships at zero (measured off)
# WHICH PLANE A SOURCE LIVES ON (LightRig.LightsTheWood): the three that lie on the wood lose WALL_SHARE of
# themselves above the desk's far edge; the window, the clock and the room's fill are already on the wall.
WOOD_PLANE = ('bounce', 'tube', 'tube_spill', 'cone', 'pool')
# THE EMITTER IS NOT LIT (v130.66): the window's painted glass -- sky, moon, skyline -- takes no light, because
# it is where the room's key comes FROM. Painting it is "glazing the light source", which reads as a stain.
WINDOW_GLASS = (28, 6, 193, 149)
SHAFT = (110, 189, 140, 110, 0.90)   # LightRig: LightKind.Shaft -- the ONLY path the key takes into the room
_CANDIDATES = {}


def desk_sources(candidate):
    """`LightRig.ForDesk`, to the digit: (x, y, rx, ry, strength, kind, needs).

    `kind` is for the eye and the report; `needs` says whether a source is switched by the tube or the lamp.
    The first block is the SHIPPED rig and is not a variable: window, lamp bounce, tube core, tube spill, lamp
    cone, lamp pool, clock. Only what follows it differs between candidates.
    """
    shipped = [
        (52, 71, 116, 128, 1.95, 'window', None),
        (170, 196, 300, 50, 1.15 * KEY_FADER, 'bounce', 'lamp'),
        (364, 194, 118, 50, 1.05 * KEY_FADER, 'tube', 'tube_level'),
        (364, 194, 360, 70, 0.25 * KEY_FADER, 'tube_spill', 'tube'),
        (444, 116, 66, 46, 0.90, 'cone', 'lamp'),
        (390, 205, 120, 40, 1.60, 'pool', 'lamp'),
        (404, 40, 54, 38, 1.00, 'clock', None),
        (SHAFT[0], SHAFT[1], SHAFT[2], SHAFT[3], SHAFT[4], 'shaft', None),
        (GLOW_WALL[0], GLOW_WALL[1], GLOW_WALL[2], GLOW_WALL[3], GLOW_WALL[4], 'glow_wall', None),
        (GLOW_FLOOR[0], GLOW_FLOOR[1], GLOW_FLOOR[2], GLOW_FLOOR[3], GLOW_FLOOR[4], 'glow_floor', None),
    ]
    if candidate in _CANDIDATES:
        return shipped + _CANDIDATES[candidate]
    return shipped


LEVELS = 3              # LightRig.Levels -- the renderer's ceiling. Stated here because it is the bug:
                        # every switch has to leave the desk BELOW 3 or a second light cannot be seen.


def ramps():
    """The SAME ladder PaletteLadder.cs builds at runtime: `material_N` -> `material_N+1`.

    NOT a luminance guess. Sorting the palette by brightness and pairing neighbours is what turned an
    orange into a gold and a blue-grey into a cream -- a cold material lit with a warm one is exactly the
    mistake the palette gate exists to stop. The relationship is authored in the names, so it is read from
    the names. A key that does not parse ('brass', 'stamp') has no step, which is correct: nothing lights it.
    """
    by_key = dict(PALETTE)
    up, down = {}, {}
    for key, rgb in by_key.items():
        cut = key.rfind('_')
        if cut <= 0:
            continue
        n = key[cut + 1:]
        if not n.isdigit():
            continue
        nxt = '%s_%d' % (key[:cut], int(n) + 1)
        if nxt in by_key:
            up[rgb] = by_key[nxt]
            down[by_key[nxt]] = rgb
    return up, down


def _contribution(src, x, y):
    """One LightSource, exactly as LightRig.LightSource.Contribution computes it.

    NOTE the shape of the tuple: (x, y, rx, ry, strength, dirX, dirY). dirX/dirY are the SHADOW direction --
    they say which way a prop's shadow stretches, never how bright the light is. An earlier draft of this file
    read them as "floor" and "fade" and multiplied the lamp's cone by -1.0, which is a preview that darkens
    what the game brightens. Nothing in the tuple scales the light except `strength`.
    """
    cx, cy, rx, ry, strength = src[0], src[1], src[2], src[3], src[4]
    dx = (x - cx) / rx
    dy = (y - cy) / ry
    d = dx * dx + dy * dy
    if d >= 1.0:
        return 0.0
    return strength * (1.0 - d) ** 0.5


# WHICH SOURCES LIE ON THE WOOD'S PLANE -- LightRig.LightsTheWood, by name. Written as a set of the tuples
# themselves so a source cannot be on the wood in one place and on the wall in another.
def _is_wood(src):
    return src in (TUBE_CORE, TUBE_SPILL, LAMP_POOL, LAMP_BOUNCE)


def inside_shaft(x, y):
    """LightRig.InsideShaft -- a TRAPEZOID from the sill, not a halo around the frame."""
    if y < 149:
        return False
    half = 82 + (y - 149) * 55 // 100
    return abs(x - 110) <= half


def _at(src, x, y):
    """`_contribution` WITH THE PLANE RULE APPLIED, exactly as LightRig.SumAt does it.

    The twin used to omit this entirely: it lit the WALL with the full strength of the tube's pool and the
    lamp's bounce, which LightRig discounts to WallShare (0.72) above the desk line. Every wall number this
    preview printed before v130.66 was up to 39% too bright, which is why a fill that measures 0.30 in the rig
    still painted visible patches here.
    """
    c = _contribution(src, x, y)
    if c <= 0.0:
        return 0.0
    if y < DESK_ROW + 2 and _is_wood(src):
        c *= WALL_SHARE
    return c


def steps_at(x, y, tube, lamp):
    """LightRig.LightAt: every source ADDS, then one floor and one clamp to LEVELS."""
    # v130.66: the GLOW sources were missing from this sum, so the twin lit the room with six of the rig's
    # eight and the picture could never show the room fill -- the same class of fault as BUG-232 (a twin
    # reciting numbers instead of reading them). All eight, in ForDesk's order.
    if WINDOW_GLASS[0] <= x <= WINDOW_GLASS[2] and WINDOW_GLASS[1] <= y <= WINDOW_GLASS[3]:
        return 0                      # LightRig.SumAt: the emitter is not lit (v130.66)
    # LightRig.SumAt: what comes THROUGH THE GLASS travels the shaft; a practical lights where it stands.
    shaft_ok = inside_shaft(x, y)
    total = _at(SHAFT, x, y)
    if shaft_ok:
        total += _at(WINDOW, x, y) + _at(GLOW_WALL, x, y) + _at(GLOW_FLOOR, x, y)
    total += _at(CLOCK, x, y)
    if tube:
        total += _at(TUBE_CORE, x, y) + _at(TUBE_SPILL, x, y)
    if lamp:
        total += _at(LAMP_CONE, x, y) + _at(LAMP_POOL, x, y) + _at(LAMP_BOUNCE, x, y)
    if total <= 0.0:
        return 0
    return min(LEVELS, int(total))


def apply(img: Image.Image, tube: float, lamp: float, dither=True, skip=None) -> Image.Image:
    """The offline twin of ScreenLight's bake, v130.9: N lights, one palette step each.

    `tube` and `lamp` are 0..1 levels (the two things the player can switch), not the old single `level`.
    The old signature is why this preview could never show the lamp bug: it had ONE light in it, so every
    picture it produced was a picture of the tube. Now a switch is a picture.
    """
    out = img.convert('RGB').copy()
    px = out.load()
    w, h = out.size
    up, down = ramps()
    tube_on, lamp_on = tube >= 0.5, lamp >= 0.5
    for y in range(h):
        for x in range(w):
            if skip is not None and skip[0] <= x < skip[2] and skip[1] <= y < skip[3]:
                continue                      # the applicant: drawn, never lit
            if WINDOW_GLASS[0] <= x <= WINDOW_GLASS[2] and WINDOW_GLASS[1] <= y <= WINDOW_GLASS[3]:
                continue                      # the window: the emitter, kept exactly as painted
            n = steps_at(x, y, tube_on, lamp_on)
            # the fractional part is a 1-in-32 dither, exactly as the renderer draws it -- without it a
            # brightness under one whole step is invisible (BUG-053), which is how four rounds of "nothing
            # changed" happened with the math under it being right.
            frac = 0.0
            if lamp_on:
                frac += _contribution(LAMP_POOL, x, y) + _contribution(LAMP_BOUNCE, x, y)
            if tube_on:
                frac += _contribution(TUBE_CORE, x, y) + _contribution(TUBE_SPILL, x, y)
            frac -= n
            if dither and frac > 0.62 and n < LEVELS:
                n += 1
            elif dither and frac > 0.30 and ((x + y) & 1) == 0 and n < LEVELS:
                n += 1
            if n <= 0:
                continue
            c = px[x, y]
            for _ in range(n):
                if c not in up:
                    break
                c = up[c]
            if c != px[x, y]:
                px[x, y] = c
    # shadows: to the LEFT of each prop (the tube is on the RIGHT since composition N). The lamp is on the
    # right too, so a prop's shadow is the same shape whether the tube or the lamp is casting it.
    cast = max(tube, lamp)
    for (pxt, pw, ptop, ph) in PROPS:
        length = int(ph * 0.55 * cast)
        for i in range(length):
            x = pxt - length + i
            if x < 0 or x >= w:
                continue
            k = 1.0 - i / max(1, length)
            if k < 0.35:
                continue
            for y in range(DESK_ROW, min(h, DESK_ROW + ph)):
                if k < 0.7 and ((x + y) & 1):
                    continue
                c = px[x, y]
                if c in down:
                    px[x, y] = down[c]
    return out


def applicant_rect(layout):
    """The applicant's canvas rect (left, top, right, bottom), from the layout the game builds from."""
    layers = layout['layers'] if isinstance(layout, dict) else layout.layers
    for layer in layers:
        get = layer.get if isinstance(layer, dict) else (lambda k, d=None: getattr(layer, k, d))
        if get('id') != 'applicant':
            continue
        anchor = get('anchor'); w = get('w'); h = get('h')
        if h is None:                       # the applicant layer carries no size: read the cell from the strip
            img = Image.open(os.path.join(ROOT, get('sprite')))
            cells = len(get('animator', {}).get('frames') or [1])
            h = img.height // cells
            w = img.width // cells
        return (anchor[0], 270 - (anchor[1] + h), anchor[0] + w, 270 - anchor[1])
    return None


def lamp_report(tube: float, lamp: float) -> str:
    """The sentence the player has been asking for, in the same words the game's console now prints."""
    names = ('coffee', 'forms', 'keyboard', 'mouse')
    text, lit = '', 0
    for i, (pxt, pw, ptop, ph) in enumerate(PROPS):
        cx, cy = pxt + pw // 2, ptop + ph // 2
        gain = steps_at(cx, cy, tube >= 0.5, lamp >= 0.5) - steps_at(cx, cy, tube >= 0.5, False)
        if gain >= 1:
            lit += 1
        text += '%s %+d  ' % (names[i], gain)
    return '%d of %d props gain a step from the lamp (%s)' % (lit, len(PROPS), text.strip())


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--tube', choices=('on', 'idle', 'off'), default='on')
    ap.add_argument('--lamp', choices=('on', 'off'), default='on')
    ap.add_argument('--state', choices=('on', 'idle', 'off'), default=None,
                    help='v130.8 and older: sets BOTH lights at once')
    ap.add_argument('--out', default='/tmp/tube.png')
    ap.add_argument('--applicant', default='human_solid_a')
    ap.add_argument('--once', action='store_true', help='skip the side-by-side sheet')
    # A11 (v130.64): the light applied to the WHOLE frame from the wall's own row, capped at 3
    # (`ScreenLight.WallRowsShare` and `LightRig.Levels`). Wall rows take 0.55 of the light, and the room's
    # floor fill does NOT cross onto them -- so the picture can be asked what the numbers said was missing:
    # rows 120..172, where the applicant sits, are the darkest fifth of the frame.
    ap.add_argument('--wall-share', type=float, default=0.55)
    ap.add_argument('--no-room-fill', action='store_true')
    ap.add_argument('--room-fill', type=float, default=0.0,
                    help='extra uniform fill in ramp steps, the thing both candidates move')
    ap.add_argument('--tube-scale', type=float, default=1.0)
    ap.add_argument('--pool-scale', type=float, default=1.0)
    ap.add_argument('--candidate', default='shipped',
                    help='shipped | a1 (the room fill the desk never had)')
    ap.add_argument('--glow', type=float, default=0.0,
                    help='the room fill the desk rig never had (GlowWall + GlowFloor), always on')
    ap.add_argument('--cap', type=int, default=3, help='the renderer ceiling (LightRig.Levels); candidate 2 asks for 4')
    args = ap.parse_args()
    if args.state:                       # old spelling: one switch for the whole room
        args.tube = args.state
        args.lamp = 'on' if args.state != 'off' else 'off'

    _manifest, layout, by_path = load()
    base = render(layout, by_path, applicant=args.applicant)
    # THE APPLICANT IS NOT BAKED (A11, v130.64). `ScreenLight.Bind` skips the layer by name -- "the applicant is
    # ANIMATED: it must stay a sprite, so it is not part of the bake" -- and this preview used to lift him anyway,
    # so the picture it showed was lighter than the game in exactly the band the round is about. The mask below is
    # the layer's canvas rect from the same layout the game reads.
    flat = bytearray()
    for (r, g, b, a) in base.px:
        flat += bytes((r, g, b, a))
    raw = Image.frombytes('RGBA', (base.w, base.h), bytes(flat)).convert('RGB')
    tube = {'on': 1.0, 'idle': 0.45, 'off': 0.0}[args.tube]
    lamp = 1.0 if args.lamp == 'on' else 0.0

    # A11 (v130.64): THE TWIN IS THE RIG, NOT A SET OF FLAGS. Last round this file evaluated a hand-built
    # expression behind a pile of flags, and `--cap 4` made the wall DARKER because the clamp was changed
    # without the dither that reads it. That is a twin measuring itself. Now the source list below is built the
    # same way `LightRig.ForDesk` builds it -- same kinds, same centres, same strengths, same order -- and the
    # only things that can be varied are the two constants under test.
    globals()['WALL_SHARE'] = args.wall_share
    if True:
        rig_sources = desk_sources(args.candidate)
        def _steps(x, y, tube_on, lamp_on):
            total = 0.0
            for (cx, cy, rx, ry, strength, kind, needs) in rig_sources:
                if strength <= 0.0:
                    continue
                if needs == 'tube' and not tube_on:
                    continue
                if needs == 'tube_level':
                    if not tube_on:
                        continue
                    strength = strength * tube
                if needs == 'lamp' and not lamp_on:
                    continue
                dx = (x - cx) / rx
                dy = (y - cy) / ry
                d = dx * dx + dy * dy
                if d >= 1.0:
                    continue
                c = strength * (1.0 - d) ** 0.5
                # THE PLANE RULE (LightRig.SumAt): a source lying on the wood's plane keeps only WALL_SHARE of
                # itself above the desk's far edge. This is PER SOURCE and it happens BEFORE the sum -- the
                # v130.63 renderer applied one integer `/3` to the summed total, which is why a fill worth two
                # steps on the wall delivered nothing and nothing in the rig could move those rows.
                if y < DESK_ROW + 2 and kind in WOOD_PLANE:
                    c *= WALL_SHARE
                total += c
            if total <= 0.0:
                return 0
            return min(args.cap, int(total))
        globals()['steps_at'] = _steps
    skip = applicant_rect(layout)
    lit = apply(raw, tube, lamp, skip=skip)
    print(lamp_report(tube, lamp))
    # THE PICTURE HAS TO ISOLATE THE SWITCH. A side-by-side of "the room" against "the room" proves nothing
    # -- that is the shape of every round where he said "still the same". So: no lamp, then lamp.
    no_lamp = apply(raw, tube, 0.0, skip=skip)
    sheet = Image.new('RGB', (raw.width, raw.height * 2 + 4), (255, 0, 255))
    sheet.paste(no_lamp, (0, 0))
    sheet.paste(lit, (0, raw.height + 4))
    sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(args.out)
    print('wrote %s -- top: lamp OFF, bottom: lamp ON (tube %s)' % (args.out, args.tube))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
