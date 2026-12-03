#!/usr/bin/env python3
"""THE WALK'S FLOORS, TERRARIA PROPORTION (v130.73) -- 960 x 540.

HIS WORDS, WHICH ARE THE WHOLE REASON THIS FILE EXISTS
    "As I said, we should op for terraria style walk instead and change the art used to suit what our needs want
     because this is becoming bad and we'll get stuck here instead later on. Terraria style movement will be
     easier for you as well."

    He is right, and the measurements say why the last three rounds could not work:

        v130.70  rooms 480x270, screen 480x270   -> camera travel 0      "a character moving on the screen"
        v130.71  same art, a slide of 76 px      -> a nudge he saw through
        v130.72  rooms 960x270                   -> travel 480, but the room is a LETTERBOX: one screen tall,
                                                    no ceiling to look up at, nowhere to fall, nothing above you

    Terraria's own internal canvas is 960x540 -- 16:9, twice 270. That is not a coincidence, it is the proportion
    a side-on walk wants: sky above, floor below, a small figure between them. So the rooms are 960x540 and the
    pixel density does not change: the ROOM got bigger, the player did not.

WHAT CHANGED IN THE DRAWING, AND WHAT DID NOT
    The rows still start at the same place -- floor band at 217, skirting 207, ceiling rule 26 -- because the
    player's feet, the doors and the desks all live in the top 270 px of the canvas, exactly where they were, at
    exactly the scale he has already approved. What is NEW is the 270 px BELOW the old floor line: a second
    basement level of structure (cable trays, plant, the underside of the building), which is what you fall
    toward and what gives a camera something to follow on the vertical axis.

    That is the one decision worth arguing about, so here it is plainly: I did not repaint the upper storey,
    because that art is the art he signed off twice. I painted the half of the building that did not exist.

    python tools/art/make_sweep_terraria.py
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from make_sweep import Flat                                    # noqa: E402  (one painter, one palette)
from make_sweep_wide import skin, save                         # noqa: E402  (one building skin, one writer)

H = 540
WIDE = 960
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'art', 'kit', 'sweep')

# THE FLOOR LINE, and the two bands under it. Measured from the v130.72 rooms, unchanged on purpose.
FLOOR = 217
SKIRT = 207
CEIL = 26


def undercroft(f, w, plant_at=0):
    """THE LEVEL BELOW THE FLOOR (v130.73). The 270 px that did not exist before.

    This is not decoration: it is the reason the room is 16:9. A side-on walk with a camera needs something below
    the player to reveal when they drop, and something above to reveal when they climb. The undercroft is drawn in
    the corridor's own vocabulary -- panel masses, a 1 px line, one dim light -- so it belongs to the building and
    not to a new style. No new palettes, no gradients, no glow.
    """
    # the slab the floor rests on: a hard line, then a deep mass
    f.rect(0, FLOOR + 52, w - 1, H - 1, 'void')
    f.rect(0, FLOOR + 52, w - 1, FLOOR + 55, 'line')
    # cable trays running the length of the building, two depths
    for y, key in ((FLOOR + 78, 'panel'), (FLOOR + 150, 'panel')):
        f.rect(0, y, w - 1, y + 5, key)
        f.rect(0, y + 5, w - 1, y + 5, 'line')
        for x in range(20, w, 46):
            f.rect(x, y, x + 1, y + 5, 'linehi')
    # services: a run of pipes, one of them warm
    for i, x in enumerate(range(60, w, 120)):
        f.rect(x, FLOOR + 96, x + 5, FLOOR + 148, 'panel2')
        f.rect(x, FLOOR + 96, x + 5, FLOOR + 97, 'linehi')
    # the plant: two chunky boxes with a lit strip, so the basement has scale
    for x in (plant_at or 148, (plant_at or 148) + 520):
        f.rect(x, FLOOR + 104, x + 96, FLOOR + 176, 'panel2')
        f.frame(x, FLOOR + 104, x + 96, FLOOR + 176, 'line')
        f.rect(x + 12, FLOOR + 118, x + 84, FLOOR + 124, 'glow_teal')
        f.rect(x + 12, FLOOR + 136, x + 50, FLOOR + 140, 'signaldim')
    # ONE dim warm light in the undercroft, and the floor it lands on
    f.rect(0, FLOOR + 190, w - 1, FLOOR + 191, 'line')
    f.dither(300, FLOOR + 176, 620, FLOOR + 190, 'panel', 'panel2')
    # the underside: nothing. The darkest step, so the room has a bottom.


def ceiling(f, w):
    """THE CEILING THE OLD ROOMS DID NOT HAVE (v130.73). At 960x540 there is room above the picture rail for the
    building's bones -- beams, ducting, a dead strip light -- and that is what the camera reveals when the player
    jumps or climbs. Drawn above row 26, which the shipped rooms left as flat pane."""
    f.rect(0, 0, w - 1, 12, 'void')
    for x in range(0, w, 24):
        f.rect(x, 0, x + 6, 12, 'panel')
    for x in range(0, w, 84):                      # beams, deeper than the tiles
        f.rect(x, 12, x + 10, CEIL, 'panel2')
        f.rect(x + 10, 12, x + 10, CEIL, 'line')
    f.rect(0, CEIL, w - 1, CEIL + 1, 'line')       # the picture rail: unchanged from the shipped rooms


def terraria(f, w, kind):
    """The shared 16:9 build: ceiling, the shipped storey, and the new undercroft. `kind` picks the plant."""
    ceiling(f, w)
    skin(f, w, ceiling=False)                      # wall, skirting, floor -- the rows that must not move
    undercroft(f, w, plant_at=148 if kind != 'database' else 420)


def desk_960x540():
    """Your own floor, 16:9. Same two workstations as v130.72, now with a building above and below them."""
    w = WIDE
    f = Flat(w, H, 'void')
    terraria(f, w, 'desk')
    for bay in (0, 400):
        f.rect(196 + bay, 148, (432 if bay == 0 else 396) + bay, 160, 'panel2')
        f.rect(196 + bay, 148, (432 if bay == 0 else 396) + bay, 150, 'linehi')
        f.rect(196 + bay, 151, (432 if bay == 0 else 396) + bay, 151, 'line')
        f.rect(196 + bay, 161, (432 if bay == 0 else 396) + bay, 163, 'line')
        f.rect(208 + bay, 164, 216 + bay, 214, 'panel')
        f.rect(376 + bay, 164, 384 + bay, 214, 'panel')
        f.rect(236 + bay, 92, 306 + bay, 148, 'panel2')
        f.rect(242 + bay, 98, 300 + bay, 142, 'glow_teal')
        f.frame(240 + bay, 96, 302 + bay, 144, 'line')
        f.rect(268 + bay, 149, 274 + bay, 156, 'panel')
        f.rect(258 + bay, 156, 284 + bay, 158, 'panel2')
        for x in range(246 + bay, 298 + bay, 2):
            f.put(x, 120, 'signaldim')
        f.rect(246 + bay, 104, 262 + bay, 106, 'signaldim')
        f.rect(346 + bay, 128, 370 + bay, 138, 'panel')
        f.rect(346 + bay, 128, 370 + bay, 130, 'linehi')
        f.frame(346 + bay, 128, 370 + bay, 138, 'line')
        f.rect(350 + bay, 139, 366 + bay, 150, 'panel2')
        f.rect(352 + bay, 151, 356 + bay, 200, 'panel')
        f.rect(360 + bay, 151, 364 + bay, 200, 'panel')
        f.rect(200 + bay, 8, 340 + bay, 14, 'line')
        f.rect(206 + bay, 15, 334 + bay, 17, 'panel')
    for bay in (0, 400):
        f.rect(56 + bay, 44, 190 + bay, 132, 'void')
        f.frame(54 + bay, 42, 192 + bay, 134, 'line')
        f.dither(58 + bay, 60, 188 + bay, 96, 'void', 'panel')
        for (bx, bw, bh) in ((70, 14, 44), (96, 18, 58), (124, 12, 36), (150, 20, 50), (176, 10, 30)):
            f.rect(bx + bay, 130 - bh, bx + bw + bay, 132, 'panel')
        for (bx, by) in ((74, 96), (100, 88), (128, 106), (156, 92), (180, 110)):
            f.put(bx + bay, by, 'glow_amber')
            f.put(bx + 1 + bay, by, 'glow_amber')
        f.rect(56 + bay, 44, 190 + bay, 46, 'linehi')
    f.rect(214, 138, 226, 150, 'panel2')
    f.rect(214, 138, 226, 139, 'linehi')
    f.rect(227, 141, 230, 147, 'panel2')
    f.rect(880, 84, 926, 206, 'panel2')
    f.frame(880, 84, 926, 206, 'line')
    f.rect(886, 92, 920, 146, 'panel')
    f.frame(886, 92, 920, 146, 'line')
    f.rect(918, 176, 921, 180, 'linehi')
    return save(f, 'sweep_desk_960x540.png')


def corridor_960x540():
    w = WIDE
    f = Flat(w, H, 'void')
    terraria(f, w, 'corridor')
    for i, x in enumerate(range(24, w - 60, 112)):
        tall = i % 3 == 1
        top = 62 if tall else 84
        f.rect(x, top, x + 46, 206, 'panel2')
        f.frame(x, top, x + 46, 206, 'line')
        f.rect(x + 6, top + 8, x + 40, top + 54, 'panel')
        f.frame(x + 6, top + 8, x + 40, top + 54, 'line')
        f.rect(x + 38, top + 92, x + 41, top + 96, 'linehi')
    f.rect(708, 60, 752, 206, 'void')
    f.rect(710, 62, 750, 206, 'glow_amber')
    f.dither(710, 62, 750, 96, 'glow_amber', 'panel2')
    f.frame(706, 58, 754, 206, 'line')
    for x0 in (96, 560):
        f.rect(x0, 168, x0 + 44, 174, 'panel')
        f.rect(x0 + 4, 175, x0 + 40, 186, 'panel2')
        f.rect(x0 + 8, 187, x0 + 14, 216, 'panel')
        f.rect(x0 + 32, 187, x0 + 38, 216, 'panel')
    for x0 in (60, 400, 740):
        f.rect(x0, 32, x0 + 180, 42, 'panel2')
        f.frame(x0, 32, x0 + 180, 42, 'line')
        f.rect(x0 + 8, 35, x0 + 88, 39, 'glow_teal')
    f.rect(868, 20, 900, 34, 'panel2')
    f.frame(868, 20, 900, 34, 'line')
    f.rect(874, 24, 894, 30, 'glow_teal')
    f.rect(876, 26, 892, 28, 'signaldim')
    return save(f, 'sweep_corridor_960x540.png')


def database_960x540():
    w = WIDE
    f = Flat(w, H, 'void')
    terraria(f, w, 'database')
    for bank in range(0, w, 160):
        x0 = bank + 20
        if x0 + 130 > w:
            break
        f.rect(x0, 40, x0 + 130, 206, 'panel2')
        f.frame(x0, 40, x0 + 130, 206, 'line')
        for y in range(48, 200, 9):
            f.rect(x0 + 6, y, x0 + 124, y + 2, 'panel')
            f.put(x0 + 64, y + 1, 'line')
    f.rect(700, 40, 830, 206, 'void')
    f.rect(702, 42, 828, 206, 'panel')
    f.frame(698, 38, 832, 206, 'line')
    for y in range(52, 200, 12):
        f.rect(710, y, 820, y + 3, 'panel2')
    f.dither(704, 44, 826, 70, 'glow_amber', 'panel')
    return save(f, 'sweep_database_960x540.png')


def server_960x540():
    w = WIDE
    f = Flat(w, H, 'void')
    terraria(f, w, 'server')
    for rack in range(0, w, 150):
        x0 = rack + 24
        if x0 + 110 > w:
            break
        f.rect(x0, 34, x0 + 110, 206, 'panel2')
        f.frame(x0, 34, x0 + 110, 206, 'line')
        for y in range(42, 200, 10):
            f.rect(x0 + 6, y, x0 + 104, y + 4, 'panel')
            f.put(x0 + 12, y + 2, 'glow_teal')
            f.put(x0 + 18, y + 2, 'signaldim')
    f.rect(624, 34, 734, 206, 'panel2')
    f.frame(624, 34, 734, 206, 'line')
    for y in range(42, 200, 10):
        f.rect(630, y, 728, y + 4, 'panel')
        f.put(636, y + 2, 'danger')
        f.put(642, y + 2, 'danger')
        f.put(648, y + 2, 'dangerdim')
    return save(f, 'sweep_server_960x540.png')


def main():
    print('sweep terraria floors 960x540 -> ' + os.path.normpath(OUT))
    desk_960x540()
    corridor_960x540()
    database_960x540()
    server_960x540()
    print('the lift stays 480x270: a lift car IS one screen, and a car is the one room with no sky above it')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
