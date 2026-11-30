#!/usr/bin/env python3
"""
preview_help.py -- render the help page exactly as HelpPage.Draw will, on the desk it covers.

Mirrors HelpPage (12,12 456x246 paper, 8 px pad, 2x cells) and HelpCopy.Pages() from
unity/Assets/Scripts/Game/Desk/HelpPage.cs. If a line does not fit here, it does not fit in Unity --
which is the check that was missing when the player reported "I can't click help" (BUG-112: the flag
existed, the painter did not).

    python tools/comp/preview_help.py             -> art/kit/reference/help_preview.png   (page 1)
    python tools/comp/preview_help.py --page 2
"""
from __future__ import annotations
import argparse, json, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KIT = os.path.join(ROOT, 'art', 'kit')

from PIL import Image

GLYPH_W, GLYPH_H, LETTER_GAP, LINE_GAP = 5, 7, 2, 3
SCALE = 2
CELL_W = (GLYPH_W + LETTER_GAP) * SCALE          # 14
CELL_H = (GLYPH_H + LINE_GAP) * SCALE            # 20
PAGE_X, PAGE_Y, PAGE_W, PAGE_H = 12, 12, 456, 246
PAD = 8
COLS = (PAGE_W - 2 * PAD) // CELL_W              # 31
ROWS = (PAGE_H - 2 * PAD) // CELL_H              # 11 by geometry; the page prints 10 (the band owns the 11th)

# HelpCopy.Pages(), kept in lockstep by tools/check_help_copy.py -- this render is only evidence if it
# prints THE SAME LINES the game prints.
PAGES = [
    ["FINDING THINGS", "",
     "L OR THE LETTER PLATE OPENS THE", "COVER LETTER, READ FLAG STAMP.", "",
     "TAB: THE ALERTS BOARD. THERE IS", "NO EMAIL HERE. THE INBOX IS THE", "BOARD IN THE WALL BEHIND YOU.",
     "H OR THE PLATE: THIS PAGE"],
    ["THE DESK", "",
     "A APPROVE  S REJECT  C CONTAIN", "C NEEDS A SCAN TAKEN FIRST.",
     "F MONITOR   K LAMP   TAP BOTH", "1 2 3 4 5 TICK A LETTER FLAG", "",
     "A TAP IS DOWN AND UP IN ONE", "PLACE. A HOLD NEVER STAMPS.",
     ],
]
HEADINGS = {"FINDING THINGS", "THE DESK", "READING THE PERSON", "LEAVING"}


def load():
    with open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.json'), encoding='utf-8') as fh:
        metrics = json.load(fh)
    # the palette the GAME reads, not a second copy of it (the letter preview's own lesson, BUG-046)
    with open(os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'palette.json'), encoding='utf-8') as fh:
        entries = json.load(fh)
    pal = {}
    for e in entries:
        k, v = e['key'], e['value']
        if k not in pal:
            pal[k] = (v['r'], v['g'], v['b'], 255)
    return metrics, pal


def render(page_index=0, on_desk=True):
    metrics, pal = load()
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    rects = {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}
    W, H = (480, 270) if on_desk else (PAGE_W, PAGE_H)
    ox, oy = (PAGE_X, PAGE_Y) if on_desk else (0, 0)
    img = Image.new('RGBA', (W, H), pal['void'])
    if on_desk:
        desk = Image.open(os.path.join(KIT, 'reference', 'twin_desk_human_solid_a_f0_L0.png')).convert('RGBA')
        img.paste(desk.resize((W, H), Image.LANCZOS), (0, 0))
    # the paper and its frame
    paper, frame = pal['paper'], pal['line']
    px = img.load()
    for y in range(oy, oy + PAGE_H):
        for x in range(ox, ox + PAGE_W):
            edge = x in (ox, ox + PAGE_W - 1) or y in (oy, oy + PAGE_H - 1)
            px[x, y] = frame if edge else paper
    lines = list(PAGES[page_index])
    # v130.32 (BUG-127): the sheet number rides the heading, exactly as HelpPage.Headline builds it
    number = '%d/%d' % (page_index + 1, len(PAGES))
    lines[0] = lines[0] + ' ' * max(1, COLS - len(lines[0]) - len(number)) + number
    if len(lines) > ROWS:
        raise SystemExit('page %d has %d lines, the paper prints %d' % (page_index + 1, len(lines), ROWS))
    y = oy + PAD
    for line in lines:
        ink = pal['paperdim'] if line in HEADINGS else pal['ink']
        x = ox + PAD
        for ch in line[:COLS]:
            o = rects.get(ch) or rects.get(ch.upper())
            if o:
                g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
                g = g.resize((GLYPH_W * SCALE, GLYPH_H * SCALE), Image.NEAREST)
                img.paste(Image.new('RGBA', (GLYPH_W * SCALE, GLYPH_H * SCALE), ink), (x, y), g)
            x += CELL_W
        y += CELL_H
    # the pads the HUD draws on the page: NEXT live before the last page, PREV live after the first
    draw_pad(img, pal, TURN_NEXT_X, TURN_Y, "NEXT", page_index < len(PAGES) - 1)
    draw_pad(img, pal, TURN_PREV_X, TURN_Y, "PREV", page_index > 0)
    draw_pad(img, pal, 268, TURN_Y, "CLOSE", True, w=40)   # BandFor("CLOSE") = 40, on the 232 band
    return img


# ---- THE PAGE'S OWN TURN PADS (v130.30, BUG-116), in the rects HudRules.Objects() uses. The page printed
# "A PREV  D NEXT" and only the keys reached page 2; the render has to show what the HUD now draws on it, or the
# picture would flatter the code. TurnW/H 32x12 at TurnY 240, NextX 392, PrevX 428 -- dead (grey fill, dim ink)
# where the turn is not legal, which is exactly how the HUD paints a pad that cannot act.
# v130.32 (BUG-127): the band is 26 px tall, not 12 -- the 2x copy row that used to sit above it is gone, and
# the pads are the size a thumb needs. HudRules.ControlRow.Y/H and FlagW are the source; these mirror them.
TURN_W, TURN_H, TURN_Y = 74, 26, 232
TURN_NEXT_X, TURN_PREV_X = 390, 312           # NEXT right-most from x 464


def draw_pad(img, pal, x, y, label, live, w=None):
    px = img.load()
    if w is None:
        w = TURN_W
    fill = pal['steel_2'] if live else pal['steel_0']   # HudRules.FillKey: live = steel_2, dead = steel_0
    ink = pal['white'] if live else pal['steel_3']      # HudRules.InkKey: live = white, dead = steel_3
    for yy in range(y, y + TURN_H):
        for xx in range(x, x + w):
            edge = xx in (x, x + w - 1) or yy in (y, y + TURN_H - 1)
            px[xx, yy] = pal['line'] if edge else fill
    # the label, centred at 1x through the same atlas the page uses
    metrics, _ = load()
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    rects = {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}
    label_px = len(label) * (GLYPH_W + LETTER_GAP) - LETTER_GAP
    cx = x + (w - label_px) // 2
    cy = y + (TURN_H - GLYPH_H) // 2
    for ch in label:
        o = rects.get(ch)
        if o:
            g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
            img.paste(Image.new('RGBA', (GLYPH_W, GLYPH_H), ink), (cx, cy), g)
        cx += GLYPH_W + LETTER_GAP


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--page', type=int, default=1)
    ap.add_argument('--zoom', type=int, default=3)
    ap.add_argument('--out', default='help_preview.png')
    a = ap.parse_args()
    for i, page in enumerate(PAGES):
        for line in page:
            if len(line) > COLS:
                raise SystemExit('page %d: %d columns > %d: %r' % (i + 1, len(line), COLS, line))
    img = render(a.page - 1)
    dest = os.path.join(KIT, 'reference', a.out)
    img.resize((img.width * a.zoom, img.height * a.zoom), Image.NEAREST).convert('RGB').save(dest)
    print('wrote', os.path.relpath(dest, ROOT), '(%dx%d @ %dx)' % (img.width, img.height, a.zoom))


if __name__ == '__main__':
    raise SystemExit(main())
