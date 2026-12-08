#!/usr/bin/env python3
"""
tools/comp/preview_hud.py -- OUR HUD, drawn over the desk, next to a diagram of the reference.

WHY THIS EXISTS (v130.14, the That's Not My Neighbor study)
    The player asked for the reference studied so its layout can inform the HUD. A mood board is not a
    study. This draws the ACTUAL rectangles from Core/Rules/HudRules.cs over the ACTUAL desk art, so
    every observation in the write-up is a measurement on our screen rather than an opinion about theirs.

WHAT IT DRAWS
    left panel    the desk, with every HUD object's rect filled at 40% and labelled
    right panel   the SAME rects as a flat diagram, with the reference's five zones marked, so the
                  two compositions can be compared without the art arguing for either one

USAGE
    python tools/comp/preview_hud.py                      # writes art/preview/hud-map.png
    python tools/comp/preview_hud.py --zones              # also outline the reference's zones
"""
from __future__ import annotations

import argparse
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

from PIL import Image, ImageDraw  # noqa: E402

W, H = 480, 270

# ---- HudRules.cs, verbatim. Keep in step; a drift here is a lie about our own screen. ------------
CANVAS = (480, 270)
MIDDLE = (120, 40, 380, 230)          # x0, y0, x1, y1 -- must stay empty
READ = (8, 6)                          # ReadX, ReadY1 (painted text, no plate)
GREET = (6, 4, 112, 20)                 # greeting chip -- name + role wrapped inside it
PAUSE_MENU = (8, 54, 56, 20)            # v173: below STAFF, clear of later-painted readings
STAFF = (8, 28, 74, 20)
PLATE = (6, 26, 74, 16)                # legacy shift plate reference
BOARD = (372, 6, 102, 30)
# The four physical openables now share a 316x38 apron fascia below the authored front lip.
# These are their actual HudRules hit rectangles, not the former tabletop placements.
OPENABLES = {
    'LETTER folder': (164, 232, 74, 34),
    'INBOX tray': (242, 232, 74, 34),
    'ALERTS console': (320, 232, 74, 34),
    'HELP manual': (398, 232, 74, 34),
}
CONTROL_RAIL = (160, 230, 316, 38)
FLAGS = (6, 46, 18, 13, 2)             # x, y0, w, h, gap -- five of them
STAMP = (240, 74, 24)                  # y, w, h
APPROVE_X, REJECT_X = 6, 86
CONTAIN = (6, 212, 74, 20)              # v130.16: x, y, w, h -- its own strip above the stamps
# v130.19: the night's card is a full-screen panel, so the arrow that dismisses it is drawn ON the card
NIGHT = (10, 10, 460, 250)             # CardX/Y/W/H
PAGE = (14, 14, 452, 242)
ANSWER = (20, 122, 446, 26, 6)         # x, y0, w, h, gap
ALARM_AT = (370, 226, 88, 24)
CONTINUE = (20, 226, 88, 24)

# The reference's zones, read off That's Not My Neighbor's office screen (the doorman's desk):
#   the SECURITY WINDOW owns the middle and it is BIG; everything else is margin furniture.
REF = {
    'window':      (150, 12, 310, 200),   # the panel the visitor stands in
    'hatch':       (240, 200, 130, 26),   # papers slide through, under the window
    'document':    (150, 205, 150, 46),   # where the ID/form land on the desk
    'left rail':   (0, 0, 140, 210),      # phone, red button, calendar, DDD card
    'right rail':  (330, 0, 150, 200),    # floor folders, door buttons
}


def objects(state='desk'):
    """(name, x, y, w, h) for the objects HudRules draws, in draw order."""
    out = []
    out.append(('GREETING CHIP  name + role, wrapped', GREET[0], GREET[1], GREET[2], GREET[3]))
    out.append(('SHIFT PLATE  day/subject/name', PLATE[0], PLATE[1], PLATE[2], PLATE[3]))
    out.append(('SECURITY BOARD  5 pips + band + score', BOARD[0], BOARD[1], BOARD[2], BOARD[3]))
    out.append(('STAFF', STAFF[0], STAFF[1], STAFF[2], STAFF[3]))
    out.append(('MENU', PAUSE_MENU[0], PAUSE_MENU[1], PAUSE_MENU[2], PAUSE_MENU[3]))
    if state == 'desk':
        x, y, w, h = CONTROL_RAIL
        out.append(('APRON RAIL', x, y, w, h))
        for name, (ox, oy, ow, oh) in OPENABLES.items():
            out.append((name, ox, oy, ow, oh))
    if state == 'letter':
        x, y0, w, h, gap = FLAGS
        for i in range(5):
            out.append(('FLAG %d' % (i + 1), x, y0 + i * (h + gap), w, h))
    out.append(('CONTAIN  (dead until evidence)', CONTAIN[0], CONTAIN[1], CONTAIN[2], CONTAIN[3]))
    out.append(('APPROVE', APPROVE_X, STAMP[0], STAMP[1], STAMP[2]))
    out.append(('REJECT', REJECT_X, STAMP[0], STAMP[1], STAMP[2]))
    out.append(('CONTINUE / NEXT', CONTINUE[0], CONTINUE[1], CONTINUE[2], CONTINUE[3]))
    return out


def desk_image():
    from pngcheck import read_rgba
    import json
    lay = json.load(open(os.path.join(ROOT, 'unity', 'Assets', 'Content', 'desk_layout.json')))
    canvas = Image.new('RGB', (W, H), (0, 0, 0))
    layers = lay.get('layers') or lay.get('order') or []
    # the layout is y-UP with anchors at the BOTTOM-left; PIL is y-down. flip on the way in.
    for entry in layers:
        rel = entry.get('sprite') or ''
        p = os.path.join(ROOT, rel.replace('/', os.sep))
        if not os.path.exists(p):
            continue
        w, h, rows = read_rgba(p)                 # pngcheck returns rows of RGBA bytes
        img = Image.frombytes('RGBA', (w, h), b''.join(bytes(r) for r in rows))
        ax, ay = entry.get('anchor') or (0, 0)
        canvas.paste(img, (int(ax), H - int(ay) - h), img)
    return canvas


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=os.path.join(ROOT, 'art', 'preview', 'hud-map.png'))
    ap.add_argument('--state', default='desk', choices=['desk', 'letter'])
    ap.add_argument('--zones', action='store_true')
    args = ap.parse_args()

    try:
        desk = desk_image()
    except Exception as exc:                                   # no art/layout: draw the map alone
        print('  (no desk composited: %s)' % exc)
        desk = Image.new('RGB', (W, H), (16, 19, 22))

    sheet = Image.new('RGB', (W * 2, H * 3 + 8), (24, 27, 30))
    sheet.paste(desk.resize((W * 2, H * 2), Image.NEAREST), (0, 0))
    d = ImageDraw.Draw(sheet, 'RGBA')

    total = 0
    for name, x, y, w, h in objects(args.state):
        total += w * h
        for k in (2,):                                          # 2x scale on the art panel
            d.rectangle([x * k, y * k, (x + w) * k - 1, (y + h) * k - 1],
                        fill=(255, 0, 255, 46), outline=(255, 0, 255, 255))
        d.text((x * 2 + 3, y * 2 + 2), name.split('  ')[0], fill=(255, 255, 255))

    # the empty middle band
    m = MIDDLE
    d.rectangle([m[0] * 2, m[1] * 2, m[2] * 2, m[3] * 2], outline=(0, 255, 128, 200))
    d.text((m[0] * 2 + 4, m[1] * 2 + 4), 'THE MIDDLE BAND -- must stay empty', fill=(0, 255, 128))

    if args.zones:
        for z, (x, y, w, h) in REF.items():
            d.rectangle([x * 2, y * 2, (x + w) * 2, (y + h) * 2], outline=(0, 200, 255, 220))
            d.text((x * 2 + 6, y * 2 + 6), z.upper(), fill=(0, 200, 255))

    # flat diagram: our objects only, at 1x, on the bottom strip
    dia = Image.new('RGB', (W, H), (18, 21, 24))
    dd = ImageDraw.Draw(dia)
    dd.rectangle([MIDDLE[0], MIDDLE[1], MIDDLE[2], MIDDLE[3]], outline=(0, 120, 70))
    for name, x, y, w, h in objects(args.state):
        dd.rectangle([x, y, x + w, y + h], fill=(120, 60, 140), outline=(255, 0, 255))
    if args.zones:
        for z, (x, y, w, h) in REF.items():
            dd.rectangle([x, y, x + w, y + h], outline=(0, 150, 200))
    sheet.paste(dia, (0, H * 2 + 8))

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    sheet.save(args.out)
    print('screen area covered by HUD objects: %d of %d px (%.1f%%)'
          % (total, W * H, 100.0 * total / (W * H)))
    print('middle band %s is empty of objects: %s'
          % (MIDDLE, all(not (x < MIDDLE[2] and x + w > MIDDLE[0] and y < MIDDLE[3] and y + h > MIDDLE[1])
                         for _, x, y, w, h in objects(args.state))))
    print('wrote %s' % args.out)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
