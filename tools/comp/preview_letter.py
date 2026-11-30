#!/usr/bin/env python3
"""
preview_letter.py -- render the full-screen letter page exactly as LetterView will.

Mirrors LetterLayout.Wrap / LetterPaginator / LetterPage.ToLines from
unity/Assets/Scripts/Game/Desk/LetterView.cs. If this looks wrong here, it will look wrong in Unity.

    python tools/comp/preview_letter.py
    python tools/comp/preview_letter.py --scam --zoom 3 --out letter_scam.png
"""
from __future__ import annotations
import argparse, json, os, random, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KIT = os.path.join(ROOT, 'art', 'kit')
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

try:
    from PIL import Image
    HAVE_PIL = True
except ImportError:
    Image = None
    HAVE_PIL = False

GLYPH_W, GLYPH_H, LETTER_GAP, LINE_GAP = 5, 7, 2, 3
MARGIN, INSET = 12, 8
# v130.27 (BUG-109): the page is printed at 2x, because it is drawn 1:1 on a 480x270 canvas while the CRT
# gets its 1x raster scaled up by the camera. 14 px per cell, 20 px per line, 31 columns, 11 rows.
SCALE = 2
CELL_W = (GLYPH_W + LETTER_GAP) * SCALE                        # 14
CELL_H = (GLYPH_H + LINE_GAP) * SCALE                          # 20
PAGE_W, PAGE_H = 480 - 2 * MARGIN, 270 - 2 * MARGIN           # 456 x 246 paper
TEXT_W, TEXT_H = PAGE_W - 2 * INSET, PAGE_H - 2 * INSET       # 440 x 230 text area
# v130.32 (BUG-128): the page's line is 29 cells -- the paper's 31 less nothing gained, because the pen now starts
# three cells in (LetterLayout.Cols = 29, PROSE_LEFT = 55). The spine's gutter is drawn, not printed.
COLS = 28
BODY_ROWS, TOTAL_ROWS = 5, 10
# v130.32 (BUG-128): the prose starts AFTER the flag spine, on a cell boundary. LetterLayout.PROSE_LEFT.
PROSE_CELLS = 3

CLEAN = ("Dear Ms Santos,\n\nWe reviewed your application for the data entry post and would like to "
         "invite you for an interview on Monday at nine in the morning. Please bring one government "
         "identification card.\n\nWe look forward to meeting you.")
# A one-page letter: the shape most applicants get, and the only one that shows the sign-off row.
SHORT = ("Dear Hiring Team,\n\nI am applying for the data entry post. Six years of records work.\n\nThank you.")
SCAM = ("Dear Sir/Madam,\n\nYour application was selected immediately. To activate your slot you must "
        "pay a processing fee of 500 pesos and send a deposit today. This offer expires in two hours, "
        "so reply now or lose the position. Training starts the same day with no further review of your "
        "documents or your references.")


def wrap(text, cols=COLS):
    out = []
    for para in text.replace('\r\n', '\n').split('\n'):
        if not para:
            out.append(''); continue
        line = ''
        for word in para.split(' '):
            if not word: continue
            if not line: line = word
            elif len(line) + 1 + len(word) <= cols: line += ' ' + word
            else: out.append(line); line = word
            while len(line) > cols:
                out.append(line[:cols - 1] + '~'); line = line[cols - 1:]
        if line: out.append(line)
    return out


def page_lines(body, title, signature='Regards, Northstar Logistics', page=1, pages=1):
    """Mirrors LetterPage.ToLines: title, RULE (with the sheet number), body, sign-off, flag prompt.

    v130.32 (BUG-127): there is no copy row. The old one printed "CLOSE PREV NEXT n/m" at 2x, one row above
    three 1x pads, and the player pressed the words. The sheet number moved to the rule's right end.
    """
    rule = '-' * COLS
    if pages > 1:
        num = '%d/%d' % (page, pages)
        rule = '-' * max(0, COLS - len(num) - 1) + ' ' + num
    lines = [(title, 'warn'), (rule, 'line')]
    lines += [(l, 'text') for l in body]
    if signature:                                   # a gap, then the sign-off, under the prose
        if len(lines) + 2 <= TOTAL_ROWS - 2:
            lines.append(('', 'text'))
        lines.append((signature, 'textdim'))
    wanted = TOTAL_ROWS - 2
    while len(lines) < wanted:
        lines.append(('', 'text'))
    lines.append(('> FLAG WHAT IS WRONG', 'warn'))
    return lines


def load():
    with open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.json'), encoding='utf-8') as fh:
        metrics = json.load(fh)
    import make_art_kit
    pal = {k: (v[0], v[1], v[2], 255) for k, v in make_art_kit.PALETTE.items()}
    return metrics, pal


# ON PAPER, the ink is dark and the stock is light. The monitor's palette colours are for a DARK tube,
# so using 'text' (near-white) on 'paper' (near-white) produced an unreadable pale page -- caught in the
# first preview render. These are the paper-side inks, and they are still palette values.
PAPER_INKS = {'text': 'ink', 'textdim': 'ink', 'paperdim': 'paperdim', 'warn': 'paperdim',
              'line': 'paperdim', 'muted': 'paperdim', 'signal': 'ink'}


def render(scam=False, short=False, title='COVER LETTER  MARIA SANTOS'):
    metrics, pal = load()
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    rects = {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}
    wrapped = wrap(SCAM if scam else SHORT if short else CLEAN)
    pages = max(1, (len(wrapped) + BODY_ROWS - 1) // BODY_ROWS)
    body = wrapped[:BODY_ROWS]
    signature = 'Regards, Northstar Logistics' if pages == 1 else None
    img = Image.new('RGBA', (PAGE_W, PAGE_H), pal['paper'])
    y = INSET
    for text, colour in page_lines(body, title, signature, 1, pages):
        if not text:
            y += CELL_H; continue
        if y + CELL_H > PAGE_H - INSET: break
        pen = INSET + PROSE_CELLS * CELL_W          # v130.32: the spine's gutter, in cells
        ink = pal.get(PAPER_INKS.get(colour, 'ink'), pal['ink'])
        for ch in text[:COLS]:
            o = rects.get(ch) or rects.get(ch.upper())
            if o:
                g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
                # nearest-neighbour, one atlas pixel -> a SCALE x SCALE block, exactly as
                # TextPanel.Paint does at the same scale
                g = g.resize((GLYPH_W * SCALE, GLYPH_H * SCALE), Image.NEAREST)
                img.paste(Image.new('RGBA', (GLYPH_W * SCALE, GLYPH_H * SCALE), ink), (pen, y), g)
            pen += CELL_W
        y += CELL_H
    # page frame on the paper stock -- 2 px, ragged on the bottom edge only (bible 6b: soft goods keep
    # torn edges, read-critical objects stay straight). Deterministic: same seed, same tear.
    from PIL import ImageDraw
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, PAGE_W - 1, PAGE_H - 1], outline=pal['ink'])
    rng = random.Random(0x5EED)
    x = 3
    while x < PAGE_W - 3:
        if rng.random() < 0.35:
            step = rng.choice((1, 2, 3))
            d.rectangle([x, PAGE_H - 3 - step, x + step - 1, PAGE_H - 2], fill=pal['paper'])
            x += step + 2
        else:
            x += 1
    return img


# ---- v130.29: THE MOBILE PADS. The numbers are HudRules' own, copied here for the render only --
# TurnY 184, TurnW 56, TurnH 16, TurnPrevX 20, TurnNextX 392, inside the page's paper.
TURN_W, TURN_H, TURN_Y = 74, 26, 232        # v130.32 (BUG-127): the band, 26 px, thumb-sized
TURN_NEXT_X, TURN_PREV_X = 390, 312           # v130.31: NEXT right-most, PREV beside it
CLOSE_X, CLOSE_W = 238, 70                    # v130.31: the exit is the row's left-most control
MARGIN_X = MARGIN
PLATE_X, PLATE_Y, PLATE_W, PLATE_H = 6, 26, 74, 16


# v130.32 (BUG-128): HudRules' own spine -- 24x20 tabs at x 14, from y 46, 4 px apart, each printing its flag.
FLAG_X, FLAG_Y0, FLAG_W, FLAG_H, FLAG_GAP = 14, 46, 24, 20, 4
FLAG_WORDS = ['MON', 'PRE', 'TEM', 'REF', 'SIG']


def draw_spine(canvas, metrics, pal):
    """The five flag tabs, in the rects HudRules.Objects() draws them, with their own names on them."""
    from PIL import ImageDraw
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    rects = {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}
    draw = ImageDraw.Draw(canvas)
    for i, word in enumerate(FLAG_WORDS):
        y = FLAG_Y0 + i * (FLAG_H + FLAG_GAP)
        draw.rectangle([FLAG_X, y, FLAG_X + FLAG_W - 1, y + FLAG_H - 1],
                       fill=(46, 46, 54, 255), outline=pal['line'])
        tx = FLAG_X + (FLAG_W - (len(word) * (GLYPH_W + 1) - 1)) // 2
        ty = y + (FLAG_H - GLYPH_H) // 2
        for ch in word:
            o = rects.get(ch)
            if o:
                g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
                canvas.paste(Image.new('RGBA', (GLYPH_W, GLYPH_H), pal['ink']), (tx, ty), g)
            tx += GLYPH_W + 1


def with_pads(page, metrics, pal, sheet=1, sheets=2):
    """The 480x270 canvas with the paper in it and the three pads a thumb needs, in canvas coords."""
    from PIL import ImageDraw
    canvas = Image.new('RGBA', (480, 270), (14, 14, 22, 255))
    canvas.paste(page, (MARGIN_X, MARGIN))
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    rects = {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}

    def text(x, y, word, ink):
        pen = x
        for ch in word:
            o = rects.get(ch)
            if o:
                g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
                canvas.paste(Image.new('RGBA', (GLYPH_W, GLYPH_H), ink), (pen, y), g)
            pen += GLYPH_W + 1

    def pad(x, y, w, h, label, live=True):
        fill = (58, 52, 40, 255) if live else (36, 34, 30, 255)
        ink = pal['paper'] if live else pal['paperdim']
        ImageDraw.Draw(canvas).rectangle([x, y, x + w - 1, y + h - 1], fill=fill, outline=pal['line'])
        text(x + 6, y + 4, label, ink)

    # HudRules' object Y is TOP-DOWN, the same as every other plate on the desk (PlateY 26 is the top of the
    # screen). The first draft of this preview flipped it and drew the pads over the letterhead -- the code was
    # right and the picture was lying, which is why the render is checked against the gate's own numbers.
    def top(y, h):
        return y

    pad(TURN_NEXT_X, top(TURN_Y, TURN_H), TURN_W, TURN_H, 'NEXT', live=sheet < sheets)
    pad(TURN_PREV_X, top(TURN_Y, TURN_H), TURN_W, TURN_H, 'PREV', live=sheet > 1)
    pad(CLOSE_X, top(TURN_Y, TURN_H), CLOSE_W, TURN_H, 'CLOSE FILE')   # on the band
    draw_spine(canvas, metrics, pal)                                  # v130.32: the gutter, with names on it
    return canvas


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--scam', action='store_true')
    ap.add_argument('--short', action='store_true', help='a one-page letter, so the sign-off is on the sheet')
    ap.add_argument('--zoom', type=int, default=2)
    ap.add_argument('--out', default=None,
                    help='file name under art/kit/reference; default: letter_preview.png, '
                         'letter_scam.png with --scam, letter_short.png with --short')
    ap.add_argument('--pads', action='store_true',
                    help='v130.29: draw the 480x270 canvas with the page AND its mobile pads (PREV / NEXT / CLOSE)')
    a = ap.parse_args()
    if not HAVE_PIL:
        print('Pillow required'); return 2
    img = render(scam=a.scam, short=a.short)
    if a.pads:
        metrics, pal = load()
        img = with_pads(img, metrics, pal)
    # the two default sheets are the reference renders that live in the manifest; anything else is scratch
    name = a.out or ('letter_scam.png' if a.scam else 'letter_short.png' if a.short else 'letter_preview.png')
    dest = os.path.join(KIT, 'reference', name)
    img.resize((img.width * a.zoom, img.height * a.zoom), Image.NEAREST).convert('RGB').save(dest)
    print('wrote', os.path.relpath(dest, ROOT), f'({img.width}x{img.height} @ {a.zoom}x)')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
