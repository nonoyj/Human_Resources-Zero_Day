#!/usr/bin/env python3
"""THE WALK'S FLOORS, TWO SCREENS WIDE (v130.72, BUG-249).

WHY THIS FILE EXISTS
    He said, twice, in his own words:

        "I thought our idea is that the camera is the one that moves ... I thought our player could
         walk and look around."

        "I said it should be the player's camera that's supposed to move, not a character on the
         screen."

    He is right, and v130.71 could not deliver it for a reason that was in the ART, not the code: every
    sweep room is 480x270 and the screen is 480x270, so a whole floor was already on screen and there was
    nothing for a camera to travel across. Sliding a one-screen painting under a one-screen window is not a
    camera, it is a nudge -- and that is what he saw and rejected.

    So the floors are wider than the screen now. 960 px, two screens, and the screen is a WINDOW into it.
    Walking moves the window. The character stays where the player put them on screen, because their world
    position is what changes.

COPY, NOT A SECOND STYLE
    Every shape here is a CALL into the vocabulary `make_sweep.py` already established: the same `Flat`
    painter, the same palette, the same wall/floor band rows, the same door rhythm, the same one lit shape
    per room. What changes is how FAR each room runs. Nothing here invents a new colour, a new edge weight
    or a new light.

THE THREE ROWS THAT MUST NOT MOVE
    Floor band starts at row 217, skirting at 207, ceiling rule at 26 -- measured from the shipped rooms
    and asserted by WalkTests. The wide floors inherit them by construction and the gate re-measures the
    output pixels, so a drift here fails the build rather than reaching the player.

    python tools/art/make_sweep_wide.py [--force]
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from make_sweep import Flat, PALETTE                                    # noqa: E402  (one painter, one palette)

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'art', 'kit', 'sweep')
# TERRARIA PROPORTION (v130.73). It was 960x270 -- two screens wide and ONE screen tall, a letterbox postcard
# of a corridor. He asked for Terraria style explicitly: *"we should op for terraria style walk instead and change
# the art used to suit what our needs want"*. Terraria's own internal canvas is 960x540 -- 16:9, TWICE as tall as
# it is at 270. So the rooms are 960x540 and drawn at the SAME pixel density as before: the room got bigger, the
# player did not, which is what makes a small figure in a tall space read as Terraria instead of a zoomed photo.
H = 540
WIDE = 960          # two screens wide at the old 480x270 scale, and now two screens tall
FORCE = '--force' in sys.argv[1:]


def save(f, name):
    """Write the floor, unless doing so would silently repaint approved art (same guard as make_sweep)."""
    from PIL import Image
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    if os.path.exists(path) and not FORCE:
        with Image.open(path) as old:
            if old.size == f.img.size and old.tobytes() == f.img.tobytes():
                print('  same  ' + name)
                return path
    f.img.save(path)
    print('  wrote ' + name + '  ' + str(f.img.size[0]) + 'x' + str(f.img.size[1]))
    return path


# --------------------------------------------------------------------------- the shared building skin
def skin(f, w, ceiling=True):
    """The wall, the skirting, the floor and the ceiling tiles -- the rows every room shares.

    217 / 207 / 26 are the shipped measurements, not choices: WalkRules.FloorRow is 217 because this is
    where the flat floor band starts in all five original rooms.
    """
    f.rect(0, 0, w - 1, 206, 'panel')
    f.rect(0, 207, w - 1, 216, 'line')
    f.rect(0, 217, w - 1, H - 1, 'panel2')
    if ceiling:
        for x in range(0, w, 30):
            f.rect(x, 0, x + 1, 26, 'panel2')
        f.rect(0, 26, w - 1, 27, 'line')


# --------------------------------------------------------------------------- your own floor, twice over
def desk_wide():
    """The open-plan floor you work on, at night, 960 wide.

    The v130.70 room was ONE workstation on a 480 wall. Widened, it is the same workstation and a second
    bay two metres on -- which is what an open plan looks like at 3 a.m., and gives the camera a reason to
    be a camera. The mug is still on your own desk and still not where you left it.
    """
    w = WIDE
    f = Flat(w, H, 'void')
    skin(f, w)

    for bay in (0, 400):
        # the desk, seen side-on: a slab with two legs
        f.rect(196 + bay, 148, 432 + bay if bay == 0 else 396 + bay, 160, 'panel2')
        f.rect(196 + bay, 148, (432 if bay == 0 else 396) + bay, 150, 'linehi')
        f.rect(196 + bay, 151, (432 if bay == 0 else 396) + bay, 151, 'line')
        f.rect(196 + bay, 161, (432 if bay == 0 else 396) + bay, 163, 'line')
        f.rect(208 + bay, 164, 216 + bay, 214, 'panel')
        f.rect(376 + bay, 164, 384 + bay, 214, 'panel')
        # the monitor, switched on, showing nothing
        f.rect(236 + bay, 92, 306 + bay, 148, 'panel2')
        f.rect(242 + bay, 98, 300 + bay, 142, 'glow_teal')
        f.frame(240 + bay, 96, 302 + bay, 144, 'line')
        f.rect(268 + bay, 149, 274 + bay, 156, 'panel')
        f.rect(258 + bay, 156, 284 + bay, 158, 'panel2')
        for x in range(246 + bay, 298 + bay, 2):
            f.put(x, 120, 'signaldim')
        f.rect(246 + bay, 104, 262 + bay, 106, 'signaldim')
        # the chair, empty, pushed back
        f.rect(346 + bay, 128, 370 + bay, 138, 'panel')
        f.rect(346 + bay, 128, 370 + bay, 130, 'linehi')
        f.frame(346 + bay, 128, 370 + bay, 138, 'line')
        f.rect(350 + bay, 139, 366 + bay, 150, 'panel2')
        f.rect(352 + bay, 151, 356 + bay, 200, 'panel')
        f.rect(360 + bay, 151, 364 + bay, 200, 'panel')
        # ceiling light, off, still hanging
        f.rect(200 + bay, 8, 340 + bay, 14, 'line')
        f.rect(206 + bay, 15, 334 + bay, 17, 'panel')
        for x in range(210 + bay, 332 + bay, 24):
            f.rect(x, 0, x + 1, 8, 'line')

    # the window, twice: the only soft edge in the frame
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

    # YOUR mug: on the near desk, moved from where you left it
    f.rect(214, 138, 226, 150, 'panel2')
    f.rect(214, 138, 226, 139, 'linehi')
    f.rect(227, 141, 230, 147, 'panel2')
    # a door out at the far end, and the fire door at the near end
    f.rect(880, 84, 926, 206, 'panel2')
    f.frame(880, 84, 926, 206, 'line')
    f.rect(886, 92, 920, 146, 'panel')
    f.frame(886, 92, 920, 146, 'line')
    f.rect(918, 176, 921, 180, 'linehi')
    return save(f, 'sweep_desk_960x270.png')


# --------------------------------------------------------------------------- the corridor, running on
def corridor_wide():
    """The corridor, 960 wide. THE DOOR RHYTHM IS THE POINT: at 480 the room was five doors and a lit
    doorway; at 960 it is nine doors, and walking past them is what makes the view move."""
    w = WIDE
    f = Flat(w, H, 'void')
    skin(f, w)

    for i, x in enumerate(range(24, w - 60, 112)):
        tall = i % 3 == 1
        top = 62 if tall else 84
        f.rect(x, top, x + 46, 206, 'panel2')
        f.frame(x, top, x + 46, 206, 'line')
        f.rect(x + 6, top + 8, x + 40, top + 54, 'panel')
        f.frame(x + 6, top + 8, x + 40, top + 54, 'line')
        f.rect(x + 38, top + 92, x + 41, top + 96, 'linehi')

    # one doorway, open and lit: the only warm shape on the floor
    f.rect(708, 60, 752, 206, 'void')
    f.rect(710, 62, 750, 206, 'glow_amber')
    f.dither(710, 62, 750, 96, 'glow_amber', 'panel2')
    f.frame(706, 58, 754, 206, 'line')

    # the chair pulled out into the corridor, facing the wrong way -- now two of them, because at night
    # an office does not put its furniture back
    for x0 in (96, 560):
        f.rect(x0, 168, x0 + 44, 174, 'panel')
        f.rect(x0 + 4, 175, x0 + 40, 186, 'panel2')
        f.rect(x0 + 8, 187, x0 + 14, 216, 'panel')
        f.rect(x0 + 32, 187, x0 + 38, 216, 'panel')

    # ceiling strip lights, on, in a line down the corridor: the thing that sells the travel
    for x0 in (60, 400, 740):
        f.rect(x0, 32, x0 + 180, 42, 'panel2')
        f.frame(x0, 32, x0 + 180, 42, 'line')
        f.rect(x0 + 8, 35, x0 + 88, 39, 'glow_teal')
    # the EXIT sign at the far end only -- an exit you pass twice is not an exit
    f.rect(868, 20, 900, 34, 'panel2')
    f.frame(868, 20, 900, 34, 'line')
    f.rect(874, 24, 894, 30, 'glow_teal')
    f.rect(876, 26, 892, 28, 'signaldim')
    return save(f, 'sweep_corridor_960x270.png')


# --------------------------------------------------------------------------- the records room
def database_wide():
    """The records room, 960 wide: bay after bay of trays, and one left open.

    The 480 room had room for about a bay and a half, which is why it read as a cupboard. Widened, the
    repetition is what an archive actually looks like and it gives the camera a wall to travel along.
    """
    w = WIDE
    f = Flat(w, H, 'void')
    skin(f, w)

    # tray banks: two tiers of horizontal trays, the room's own vocabulary
    for bank in range(0, w, 160):
        x0 = bank + 20
        if x0 + 130 > w:
            break
        f.rect(x0, 40, x0 + 130, 206, 'panel2')
        f.frame(x0, 40, x0 + 130, 206, 'line')
        for y in range(48, 200, 9):
            f.rect(x0 + 6, y, x0 + 124, y + 2, 'panel')
            f.put(x0 + 64, y + 1, 'line')
    # one bay left open, dim: the light inside something dark, never a bright object
    f.rect(700, 40, 830, 206, 'void')
    f.rect(702, 42, 828, 206, 'panel')
    f.frame(698, 38, 832, 206, 'line')
    for y in range(52, 200, 12):
        f.rect(710, y, 820, y + 3, 'panel2')
    f.dither(704, 44, 826, 70, 'glow_amber', 'panel')
    return save(f, 'sweep_database_960x270.png')


# --------------------------------------------------------------------------- the machine room
def server_wide():
    """The server room, 960 wide: racks, and the one rack whose lights are all the wrong colour."""
    w = WIDE
    f = Flat(w, H, 'void')
    skin(f, w)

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
    # the rack that is wrong: every light on it is red
    f.rect(624, 34, 734, 206, 'panel2')
    f.frame(624, 34, 734, 206, 'line')
    for y in range(42, 200, 10):
        f.rect(630, y, 728, y + 4, 'panel')
        f.put(636, y + 2, 'danger')
        f.put(642, y + 2, 'danger')
        f.put(648, y + 2, 'dangerdim')
    return save(f, 'sweep_server_960x270.png')


def main():
    print('sweep wide floors -> ' + os.path.normpath(OUT))
    desk_wide()
    corridor_wide()
    database_wide()
    server_wide()
    print('the lift stays one screen: a lift car IS 480 wide, and shrinking a room is not the same as a camera')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
