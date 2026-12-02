#!/usr/bin/env python3
"""HR//0D after-hours sweep art -- the one place the game changes style on purpose.

docs/16-after-hours-sweep.md #6 decides the contrast:

    main game   painterly bust, dither ramps, rim light
    sweep       FLAT side-on room, 2-tone fills, hard 1 px edges, tiny (~16 px) characters,
                neon-cyan key caps along the bottom, caption bar

So this generator is deliberately the opposite of painterly.py: no ramps, no dither, no rim light. Two
tones per mass and a 1 px edge. Palette is still locked -- every pixel is an existing palette entry.

    python tools/art/make_sweep.py
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

try:
    from PIL import Image
except ImportError:                                                   # pragma: no cover
    print('Pillow is required to regenerate sweep art (pip install pillow)')
    raise SystemExit(2)

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'art', 'kit', 'sweep')

# ------------------------------------------------------------------------------------- THE PALETTE
#
# ONE PALETTE (v120, docs: tools/art/art_palette.py). This file used to carry its own 24-colour dict -- the
# pre-v120 flat project colours -- while the floors on disk had been repainted onto the unified ramp palette.
# The result was that running this generator SILENTLY REPAINTED five floors that nobody asked it to touch: the
# committed desk was seven colours on palette.json and the regenerated one was eight, with `void` (#0b0e13) an
# entry the palette does not have. Found on 2026-11-25 by diffing HEAD's own art against HEAD's own generator,
# which did not match either -- so the art was right and the script had drifted.
#
# The keys below are unchanged, so not one line of drawing code moved. Only where the colours come FROM:
# `art/kit/palette.json` -- the file that actually ships (publish_to_unity.py copies it to Resources/palette.json,
# and MonitorScreenView tints from it at runtime) and the file the committed floors were painted with.
from art_palette import PALETTE as _ONE_PALETTE        # noqa: E402  (one author, two names)

# `void` is the one key that needs saying out loud. art_palette deliberately keeps `void` as the game's TRUE
# black (#040507) and refuses to file it under a ramp; the committed sweep floors paint their background with
# the frame's darkest ramp step, `wall_0` (#0e0e16). So the sweep's background is wall_0 -- named here rather
# than reached by luck, and the ONLY difference between this table and the one-palette table.
BACKGROUND = 'wall_0'

SWEEP_KEYS = (
    'void', 'panel', 'panel2', 'line', 'linehi', 'muted', 'textdim', 'text', 'white', 'signal',
    'signaldim', 'warn', 'orange', 'danger', 'dangerdim', 'synth', 'synthdim', 'ok', 'paperdim',
    'paper', 'ink', 'glow_teal', 'glow_amber', 'glow_red',
)

PALETTE = {'void': tuple(_ONE_PALETTE[BACKGROUND][:3])}
for _k in SWEEP_KEYS:
    if _k == 'void':
        continue
    if _k not in _ONE_PALETTE:
        print('make_sweep: the one palette has no entry for "' + _k + '" -- the sweep would paint a colour '
              'that is nowhere in palette.json. Refusing to draw.')
        raise SystemExit(3)
    PALETTE[_k] = tuple(_ONE_PALETTE[_k][:3])

W, H = 480, 270

FORCE = '--force' in sys.argv[1:]
_FORCE = FORCE


class Flat:
    """Two-tone flat painter: fill, 1 px edge, no gradients. The whole point of the sweep look."""

    def __init__(self, w, h, bg):
        self.img = Image.new('RGBA', (w, h), PALETTE[bg] + (255,))
        self.px = self.img.load()
        self.w, self.h = w, h

    def put(self, x, y, key):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = PALETTE[key] + (255,)

    def rect(self, x0, y0, x1, y1, key):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, key)

    def frame(self, x0, y0, x1, y1, key):
        """A 1 px edge -- the only "line work" this style allows."""
        for x in range(x0, x1 + 1):
            self.put(x, y0, key)
            self.put(x, y1, key)
        for y in range(y0, y1 + 1):
            self.put(x0, y, key)
            self.put(x1, y, key)

    def dither(self, x0, y0, x1, y1, a, b):
        """A 50% checker of two existing entries -- the only gradient this style allows."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, a if (x + y) & 1 else b)

    def save(self, name, force=_FORCE):
        """Write the floor -- unless doing so would SILENTLY REPAINT art that is already approved.

        THE GUARD, and why it is here (2026-11-25). The sweep's palette drifted from the rest of the game:
        `desk` and `corridor` on disk are painted with the v120 ramp palette, while `lift`, `walker` and `keys`
        still carry three pre-migration colours (`warn` #ffd166, `ink` #2e1c11, `signal` #18e0b0). Running this
        generator used to rewrite all five without a word -- which is how the desk silently became an eight-colour
        image with a `void` that is in no palette. A generator that can quietly restyle approved art is a
        generator that will.

        So: if the file exists and the pixels would CHANGE, the new image goes to `<name>.proposed.png` and the
        run says so. Nothing on disk moves until someone looks at both and passes --force.
        """
        os.makedirs(OUT, exist_ok=True)
        path = os.path.join(OUT, name)
        if os.path.exists(path) and not force:
            with Image.open(path) as old:
                if old.mode != self.img.mode or old.size != self.img.size or old.tobytes() != self.img.tobytes():
                    prop = path[:-4] + '.proposed.png'
                    self.img.save(prop)
                    print('  HELD  ' + name + ' -- repainting it would change pixels already approved.')
                    print('        the new one is at ' + os.path.basename(prop) + '; compare the two, then re-run with --force to accept it.')
                    return prop
        self.img.save(path)
        return path


# ---------------------------------------------------------------- the three floors
def desk():
    """The interview room at night, side-on and flat. Nobody in it. The monitor is still on."""
    f = Flat(W, H, 'void')
    # back wall: two flat masses, split by a hard horizontal line at picture-rail height
    f.rect(0, 0, W - 1, 196, 'panel')
    f.rect(0, 196, W - 1, 214, 'panel2')                    # skirting
    f.put(0, 196, 'line')
    for x in range(0, W, 1):
        f.put(x, 195, 'line')
    # floor, flat, with a single seam to sell depth
    f.rect(0, 215, W - 1, H - 1, 'panel2')
    for x in range(0, W, 40):
        f.rect(x, 216, x, H - 1, 'panel')
    # window: night city, dithered glow (the only soft edge in the frame)
    f.rect(56, 44, 190, 132, 'void')
    f.frame(54, 42, 192, 134, 'line')
    f.dither(58, 60, 188, 96, 'void', 'panel')
    for (bx, bw, bh) in ((70, 14, 44), (96, 18, 58), (124, 12, 36), (150, 20, 50), (176, 10, 30)):
        f.rect(bx, 130 - bh, bx + bw, 132, 'panel')
    for (bx, by) in ((74, 96), (100, 88), (128, 106), (156, 92), (180, 110)):
        f.put(bx, by, 'glow_amber')
        f.put(bx + 1, by, 'glow_amber')
    f.rect(56, 44, 190, 46, 'linehi')                        # the top of the frame catches moonlight
    # the desk, seen side-on: a slab with two legs
    f.rect(196, 148, 432, 160, 'panel2')
    f.rect(196, 148, 432, 150, 'linehi')
    f.rect(196, 151, 432, 151, 'line')
    f.rect(196, 161, 432, 163, 'line')
    f.rect(208, 164, 216, 214, 'panel')
    f.rect(412, 164, 420, 214, 'panel')
    # the monitor, switched on, showing nothing
    f.rect(236, 92, 306, 148, 'panel2')
    f.rect(242, 98, 300, 142, 'glow_teal')
    f.frame(240, 96, 302, 144, 'line')
    f.rect(268, 149, 274, 156, 'panel')                     # stand
    f.rect(258, 156, 284, 158, 'panel2')
    for x in range(246, 298, 2):                            # one dead scanline, dithered
        f.put(x, 120, 'signaldim')
    f.rect(246, 104, 262, 106, 'signaldim')                  # a cursor block, left on
    # the interview chair, empty, facing the desk
    f.rect(346, 128, 406, 138, 'panel')                     # back
    f.rect(346, 128, 406, 130, 'linehi')
    f.frame(346, 128, 406, 138, 'line')
    f.rect(352, 139, 400, 150, 'panel2')                    # seat
    f.rect(356, 151, 362, 200, 'panel')
    f.rect(392, 151, 398, 200, 'panel')
    f.rect(350, 200, 404, 204, 'line')                      # base
    # the mug, on the desk, moved from where you left it
    f.rect(214, 138, 226, 150, 'panel2')
    f.rect(214, 138, 226, 139, 'linehi')
    f.rect(227, 141, 230, 147, 'panel2')
    # ceiling light, off, still hanging
    f.rect(200, 8, 340, 14, 'line')
    f.rect(206, 15, 334, 17, 'panel')
    for x in range(210, 332, 24):
        f.rect(x, 0, x + 1, 8, 'line')
    return f.save('sweep_desk_480x270.png')


def corridor():
    """A corridor is the same wall repeating. Flat bands, one doorway with the light on."""
    f = Flat(W, H, 'void')
    f.rect(0, 0, W - 1, 206, 'panel')
    f.rect(0, 207, W - 1, 216, 'line')                      # skirting
    f.rect(0, 217, W - 1, H - 1, 'panel2')                  # floor
    # ceiling tiles receding: wider gaps as they approach
    for i, x in enumerate(range(0, W, 30)):
        f.rect(x, 0, x + 1, 26, 'panel2')
    f.rect(0, 26, W - 1, 27, 'line')
    # doors: every third one is a staff door (taller)
    for i, x in enumerate(range(24, W, 112)):
        tall = i % 3 == 1
        top = 62 if tall else 84
        f.rect(x, top, x + 46, 206, 'panel2')
        f.frame(x, top, x + 46, 206, 'line')
        f.rect(x + 6, top + 8, x + 40, top + 54, 'panel')    # the door's inset panel
        f.frame(x + 6, top + 8, x + 40, top + 54, 'line')
        f.rect(x + 38, top + 92, x + 41, top + 96, 'linehi') # handle
    # one doorway is open and lit: the only warm shape on the floor
    f.rect(248, 60, 292, 206, 'void')
    f.rect(250, 62, 290, 206, 'glow_amber')
    f.dither(250, 62, 290, 96, 'glow_amber', 'panel2')       # light falling out of the top of the door
    f.frame(246, 58, 294, 206, 'line')
    # a chair, pulled out into the corridor, facing the wrong way
    f.rect(96, 168, 140, 174, 'panel')
    f.rect(100, 175, 136, 186, 'panel2')
    f.rect(104, 187, 110, 216, 'panel')
    f.rect(128, 187, 134, 216, 'panel')
    # a ceiling strip light, on, one panel out
    f.rect(150, 32, 330, 42, 'panel2')
    f.frame(150, 32, 330, 42, 'line')
    f.rect(158, 35, 238, 39, 'glow_teal')
    f.rect(268, 20, 300, 34, 'panel2')                      # EXIT sign
    f.frame(268, 20, 300, 34, 'line')
    f.rect(274, 24, 294, 30, 'glow_teal')
    f.rect(276, 26, 292, 28, 'signaldim')
    f.put(300, 37, 'line')
    return f.save('sweep_corridor_480x270.png')


def lift():
    """The lift, holding on your floor. Doors open. The button is lit from the inside."""
    f = Flat(W, H, 'void')
    f.rect(0, 0, W - 1, 200, 'panel')
    f.rect(0, 201, W - 1, 216, 'line')
    f.rect(0, 217, W - 1, H - 1, 'panel2')
    # the frame around the doors
    f.rect(112, 30, 368, 216, 'panel2')
    f.frame(110, 28, 370, 216, 'line')
    # the car itself: open, empty, lit from nowhere
    f.rect(124, 42, 356, 216, 'void')
    f.rect(126, 44, 354, 216, 'glow_amber')
    f.dither(126, 44, 354, 120, 'glow_amber', 'panel2')      # light coming down the back wall
    f.frame(122, 40, 358, 216, 'line')
    # the back wall of the car, and a mirror that shows the corridor behind you
    f.rect(190, 60, 290, 130, 'panel2')
    f.frame(188, 58, 292, 132, 'line')
    f.dither(192, 62, 288, 128, 'panel2', 'panel')
    f.rect(236, 132, 244, 216, 'panel')                      # handrail post
    # the two doors, slid apart
    f.rect(112, 36, 130, 216, 'panel2')
    f.frame(112, 36, 130, 216, 'line')
    f.rect(350, 36, 368, 216, 'panel2')
    f.frame(350, 36, 368, 216, 'line')
    # floor indicator: 5, and an arrow pointing at the floor you are on
    f.rect(206, 8, 274, 26, 'void')
    f.frame(204, 6, 276, 28, 'line')
    f.rect(224, 12, 234, 14, 'warn')                        # the "5", blocky
    f.rect(232, 12, 234, 19, 'warn')
    f.rect(224, 17, 234, 19, 'warn')
    f.rect(224, 17, 226, 19, 'warn')
    f.rect(238, 12, 244, 18, 'glow_amber')                   # a lit arrow, down
    f.rect(240, 18, 242, 22, 'glow_amber')
    # the call button, outside, lit from the inside of the car
    f.rect(64, 96, 84, 116, 'panel2')
    f.frame(62, 94, 86, 118, 'line')
    f.rect(70, 102, 78, 110, 'glow_amber')
    f.put(74, 106, 'warn')
    return f.save('sweep_lift_480x270.png')


# ---------------------------------------------------------------- A08 (v130.67): two more floors
#
# HIS SENTENCE: "conduct inspection through out the company building on the different floors including a
# database room which stores all the company data". Two new places, drawn in the SAME Flat painter and from the
# SAME palette as the corridor -- copy is a call (orders/01), so these reuse `Flat` and the corridor's own
# vocabulary (panel wall, 1 px line, one lit shape per room) rather than inventing a second style.


def database():
    """The records room: the company's data, as a long bank of trays.

    FIRST ATTEMPT, AND WHY IT WAS THROWN AWAY (kept here so nobody redraws it): I drew tall narrow cabinets
    with framed panels, which is the CORRIDOR's door, to the pixel -- same width, same frame, same single lit
    rectangle. Two floors the player cannot tell apart is not a floor, it is a wall. There was also a "hanging
    sign" that floated in the middle of the room like a UI element pasted into the scene, and the open cabinet
    was a saturated brown slab: a bright OBJECT, where the picture needs LIGHT inside something dark.

    So the vocabulary changed, not the palette: this room is horizontal (trays), the corridor is vertical
    (doors). The one light is a bay left open, and it is dim -- glow_amber at its lowest step, with the trays
    still readable inside it, because a lit thing that loses its shape is a highlight, and he does not want
    highlights.
    """
    f = Flat(W, H, 'void')
    f.rect(0, 0, W - 1, 206, 'panel')
    f.rect(0, 207, W - 1, 216, 'line')
    f.rect(0, 217, W - 1, H - 1, 'panel2')
    for x in range(0, W, 30):
        f.rect(x, 0, x + 1, 26, 'panel2')
    f.rect(0, 26, W - 1, 27, 'line')

    # THE BANK: trays stacked horizontally across the whole wall -- read as data at a glance, and nothing like
    # a door. Each tray is a dark slot with a lit front edge on its left, which is what a rack of drives looks
    # like from the side.
    top, bot = 54, 200
    f.rect(8, top - 6, W - 9, top - 4, 'panel2')            # the bank's cap rail
    f.frame(6, top - 8, W - 7, bot, 'line')
    for i, y in enumerate(range(top, bot - 6, 9)):
        f.rect(10, y, W - 11, y + 5, 'panel2')              # the tray
        f.rect(10, y + 5, W - 11, y + 6, 'line')            # its shadow line
        f.rect(14, y + 1, 18, y + 4, 'glow_teal')           # its activity light
    # vertical dividers every 118 px, so the bank reads as bays rather than one endless strip
    for x in range(8 + 118, W - 8, 118):
        f.rect(x, top - 6, x + 2, bot, 'line')

    # ONE BAY IS OPEN. The gap is dark, the light inside it is the lowest amber, and the trays are still drawn
    # inside it so the thing in the light keeps its shape.
    ox0, ox1 = 236, 300
    f.rect(ox0, top - 4, ox1, bot - 1, 'void')
    f.rect(ox0 + 2, top - 2, ox1 - 2, bot - 3, 'glow_amber')
    for y in range(top + 2, bot - 8, 9):
        f.rect(ox0 + 4, y, ox1 - 4, y + 4, 'panel2')
        f.rect(ox0 + 4, y + 4, ox1 - 4, y + 5, 'line')
        f.rect(ox0 + 6, y + 1, ox0 + 9, y + 3, 'warn')
    f.frame(ox0, top - 4, ox1, bot - 1, 'line')
    # the door of that bay, swung open toward the viewer: a thin dark plane, NOT a lit one
    f.rect(ox1 + 2, top - 6, ox1 + 16, bot - 2, 'panel')
    f.frame(ox1 + 2, top - 6, ox1 + 16, bot - 2, 'line')

    # the room's plate, fixed to the wall with two brackets so it is IN the room and not floating over it
    # AND THE PLATE: I changed this fill to 'panel' believing black-on-a-dark-bank reads as pasted UI, then
    # looked at the two side by side at 3x. The 'panel' version MUDDIES -- the plate stops separating from the
    # trays behind it and stops being a label. What made the first attempt look pasted was never the colour, it
    # was the plate HAVING NO FIXINGS; the two brackets above are the fix. So the fill stays 'void' and the
    # brackets stay, and the change is recorded instead of quietly kept.
    px0, px1, py0, py1 = 352, 452, 62, 78
    f.rect(px0, py0, px1, py1, 'void')
    f.frame(px0, py0, px1, py1, 'line')
    f.rect(px0 + 6, py0 - 4, px0 + 10, py0 - 1, 'linehi')   # bracket
    f.rect(px1 - 10, py0 - 4, px1 - 6, py0 - 1, 'linehi')   # bracket
    f.rect(px0 + 6, py0 + 5, px0 + 12, py0 + 11, 'glow_teal')   # a tiny rack glyph, same shape as the bank
    f.rect(px0 + 16, py0 + 4, px1 - 8, py0 + 6, 'muted')
    f.rect(px0 + 16, py0 + 9, px1 - 20, py0 + 10, 'linehi')
    f.rect(px0 + 16, py0 + 12, px1 - 30, py0 + 13, 'linehi')
    return f.save('sweep_database_480x270.png')


def server():
    """The server room: hotter than the records, and one machine is face down.

    The cabinets here are the OPPOSITE of the database's horizontal bank -- upright, dense with blades, each
    blade carrying two status dots. Red is used once, dimly (`dangerdim`), because the room's job is to say
    "something in here is wrong" and a bright red block would be a lamp, not a symptom.
    """
    f = Flat(W, H, 'void')
    f.rect(0, 0, W - 1, 190, 'panel')
    f.rect(0, 191, W - 1, 216, 'line')
    f.rect(0, 217, W - 1, H - 1, 'panel2')
    for x in range(0, W, 30):
        f.rect(x, 0, x + 1, 26, 'panel2')
    f.rect(0, 26, W - 1, 27, 'line')

    # the cable tray, running the length of the room above the cabinets
    f.rect(0, 34, 432, 40, 'panel2')
    f.frame(0, 34, 432, 40, 'line')
    for x in range(20, 432, 46):                            # the hangers
        f.rect(x, 28, x + 1, 34, 'line')

    for i, x in enumerate(range(18, 300, 92)):
        f.rect(x, 56, x + 70, 190, 'panel2')
        f.frame(x, 56, x + 70, 190, 'line')
        for j in range(7):
            yy = 64 + j * 18
            f.rect(x + 5, yy, x + 65, yy + 13, 'panel')
            f.frame(x + 5, yy, x + 65, yy + 13, 'line')
            f.rect(x + 9, yy + 4, x + 12, yy + 6, 'glow_teal')
            # ONE blade on the third cabinet reports a fault -- one dot, dim red, nothing else
            hot = (i == 2 and j == 5)
            f.rect(x + 15, yy + 4, x + 18, yy + 6, 'glow_red' if hot else 'glow_teal')
            for k in range(3):                              # the vent slots, so it reads as a machine
                f.rect(x + 30 + k * 8, yy + 4, x + 34 + k * 8, yy + 5, 'line')

    # the machine that is face down on the floor, its status light still on
    f.rect(318, 176, 402, 206, 'panel2')
    f.frame(316, 174, 404, 207, 'line')
    f.rect(324, 181, 396, 200, 'panel')
    f.frame(324, 181, 396, 200, 'line')
    for k in range(4):                                      # its vents, pointing the wrong way now
        f.rect(330 + k * 16, 185, 338 + k * 16, 187, 'line')
        f.rect(330 + k * 16, 191, 338 + k * 16, 193, 'line')
    f.rect(388, 185, 391, 188, 'glow_red')                  # still lit. still wrong.

    # the door out, and the corridor's own amber behind it -- the walk continues through here
    f.rect(430, 60, 470, 206, 'void')
    f.frame(428, 58, 472, 206, 'line')
    f.rect(432, 62, 468, 206, 'glow_amber')
    f.rect(432, 62, 468, 90, 'panel')                       # the top of the doorway is in shadow
    return f.save('sweep_server_480x270.png')


def walker():
    """You, at 16 px, back view, walking. Tiny on purpose: the room is the subject."""
    f = Flat(16, 24, 'void')
    for y in range(24):
        for x in range(16):
            f.put(x, y, 'void')
    f.rect(5, 2, 10, 6, 'ink')                               # head, hair from behind
    f.put(7, 4, 'line')
    f.rect(4, 7, 11, 15, 'panel2')                           # coat
    f.frame(4, 7, 11, 15, 'line')
    f.rect(4, 9, 11, 10, 'line')                             # shoulder line
    f.rect(4, 16, 6, 21, 'panel')                            # legs, one forward
    f.rect(9, 16, 11, 20, 'panel')
    f.rect(4, 22, 6, 22, 'line')
    f.rect(9, 21, 11, 21, 'line')
    # the image is composited, so the background has to be transparent
    for y in range(24):
        for x in range(16):
            if f.px[x, y][:3] == PALETTE['void']:
                f.px[x, y] = (0, 0, 0, 0)
    return f.save('sweep_walker_16x24.png')


def keys():
    """The neon key caps. The one non-diegetic UI in the game, and it exists only here."""
    f = Flat(480, 22, 'void')
    labels = ['WALK', 'LOOK', 'BACK', 'END']
    x = 8
    for i, lab in enumerate(labels):
        w = 74
        f.rect(x, 2, x + w, 19, 'glow_teal')
        f.frame(x, 2, x + w, 19, 'signal')
        # blocky glyphs: 3 px strokes, no font needed at this size
        for k in range(3):
            f.rect(x + 8 + k, 7, x + 8 + k, 14, 'signal')
            f.rect(x + 8, 7 + k * 3, x + 8 + 4, 7 + k * 3, 'signal')
        f.rect(x + 18, 7, x + 18 + len(lab) * 4, 14, 'glow_teal')
        for k, ch in enumerate(lab):
            f.rect(x + 20 + k * 4, 9, x + 21 + k * 4, 12, 'signal')
        x += w + 6
    return f.save('sweep_keys_480x22.png')


def main():
    made = [desk(), corridor(), database(), server(), lift(), walker(), keys()]
    for p in made:
        print('wrote', os.path.relpath(p, os.path.join(OUT, '..', '..', '..')))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
