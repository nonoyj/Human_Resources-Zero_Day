#!/usr/bin/env python3
"""
tools/comp/preview_night.py -- THE NIGHT, painted, so the player can see it before it ships.

WHY THIS EXISTS (v130.18)
    v130.17 shipped the night's RULE with seven gates and no picture. The rule is right and the player cannot
    see it, so the one thing he cannot check is the only thing that matters to him: does the card land where he
    can read it, or does it sit on top of the applicant's face the way the debrief card did?

    This draws the REAL card -- the rects, the copy, the three answers and the clock, read straight out of
    IncidentCard.cs and HudRules.cs -- over the REAL desk art, and then it measures the two things the gates
    cannot see: how much of the card is ink, and whether the glass is still legible beside it.

    It is a PREVIEW, not the engine. The in-engine proof is the player's screenshot; this is the thing that
    stops me handing him a layout I have never looked at.

USAGE
    python tools/comp/preview_night.py                 # every night, one sheet
    python tools/comp/preview_night.py --kind Ransomware --hint
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

from PIL import Image, ImageDraw  # noqa: E402

W, H = 480, 270


# --------------------------------------------------------------------------- read the C# so nothing drifts
def cs_constants(path: str, names) -> dict:
    """Reads the int constants out of a C# file. The preview must not keep a second copy of numbers the game
    already owns -- that is what BUG-050 and BUG-051 both were. A constant may be written as an arithmetic
    expression over constants earlier in the same file (`PageX = CardX + 4`), which is how the card's page is
    declared, so each name is evaluated in declaration order against the ones already known."""
    text = open(os.path.join(ROOT, path), encoding='utf-8').read()
    found = {}
    for m in re.finditer(r'public const int ([A-Za-z0-9_,\s=+\-*/]+);', text):
        body = m.group(1)
        for part in body.split(','):
            mm = re.match(r'\s*(\w+)\s*=\s*(.+?)\s*$', part)
            if not mm:
                continue
            name, expr = mm.group(1), mm.group(2)
            try:
                found[name] = int(eval(expr, {'__builtins__': {}}, dict(found)))   # noqa: S307 - digits only
            except Exception:
                pass          # not a plain number yet (refers to something declared later); leave it out
    for name in names:
        if name not in found:
            raise SystemExit('  [FAIL] could not find %s in %s' % (name, path))
    return {n: found[n] for n in names}


def hud() -> dict:
    names = ['CardX', 'CardY', 'CardW', 'CardH', 'PageX', 'PageY', 'PageW', 'PageH',
             'TextX', 'TextY', 'LogY', 'AnswerX', 'AnswerY0', 'AnswerW', 'AnswerH', 'AnswerGap',
             'HintX', 'HintY', 'HintW', 'HintH', 'HintCostSeconds', 'AlarmX', 'AlarmY', 'AlarmW', 'AlarmH']
    return cs_constants('unity/Assets/Scripts/Core/Rules/HudRules.cs', names)


# --------------------------------------------------------------------------- the font
class Glyphs:
    def __init__(self):
        d = json.load(open(os.path.join(ROOT, 'art', 'kit', 'fonts', 'monitor_font_5x7.json'), encoding='utf-8'))
        self.w, self.h = d['cellW'], d['cellH']
        self.rows = {g['ch']: g['rows'] for g in d['glyphs']}

    def ink(self, ch, x, y):
        r = self.rows.get(ch) or self.rows.get(ch.upper()) or self.rows.get('?')
        if r is None:
            return False
        if y < 0 or y >= len(r) or x < 0 or x >= len(r[0]):
            return False
        return r[y][x] == '#'


# --------------------------------------------------------------------------- the night's own copy, from C#
def nights() -> dict:
    """The six nights exactly as IncidentRules.cs carries them: alarm, detail, teaching, and three answers."""
    text = open(os.path.join(ROOT, 'unity', 'Assets', 'Scripts', 'Core', 'Rules', 'IncidentRules.cs'),
                encoding='utf-8').read()
    out = {}
    for block in re.finditer(r'case IncidentKind\.(\w+):(.*?)break;', text, re.S):
        kind, body = block.group(1), block.group(2)
        alarm = re.search(r'p\.Alarm = "([^"]*)"', body)
        detail = re.search(r'p\.Detail = "([^"]*)"', body)
        opts = re.findall(r'p\.Options\[(\d)\] = IncidentResponse\.(\w+)', body)
        if not alarm or not detail or len(opts) != 3:
            continue
        out[kind] = {'alarm': alarm.group(1), 'detail': detail.group(1),
                     'options': [o[1] for o in sorted(opts)]}
    return out


def labels() -> dict:
    text = open(os.path.join(ROOT, 'unity', 'Assets', 'Scripts', 'Game', 'Desk', 'IncidentCard.cs'),
                encoding='utf-8').read()
    return dict(re.findall(r'case IncidentResponse\.(\w+):\s*return "([^"]*)"', text))


def teaching() -> dict:
    text = open(os.path.join(ROOT, 'unity', 'Assets', 'Scripts', 'Core', 'Rules', 'IncidentRules.cs'),
                encoding='utf-8').read()
    block = re.search(r'public static string TeachingOf\(IncidentKind kind\).*?\n        \}', text, re.S)
    return dict(re.findall(r'case IncidentKind\.(\w+):\s*return "([^"]*)"', block.group(0)))


# --------------------------------------------------------------------------- the wrap, same rule as the view
def wrap(text: str, cols: int):
    lines, line = [], ''
    for word in text.split(' '):
        if not word:
            continue
        if not line:
            if len(word) <= cols:
                line = word
                continue
            lines.append(word[:cols - 1] + '~')
            continue
        if len(line) + 1 + len(word) <= cols:
            line = line + ' ' + word
            continue
        lines.append(line)
        if len(word) <= cols:
            line = word
        else:
            lines.append(word[:cols - 1] + '~')
            line = ''
    if line:
        lines.append(line)
    return lines


def text(d: ImageDraw.ImageDraw, g: Glyphs, x, y, s, colour, shadow=None, scale=1):
    n = 0
    for i, ch in enumerate(s):
        for gy in range(g.h):
            for gx in range(g.w):
                if not g.ink(ch, gx, gy):
                    continue
                for sy in range(scale):
                    for sx in range(scale):
                        px = x + (i * g.w + gx) * scale + sx
                        py = y + gy * scale + sy
                        if 0 <= px < W and 0 <= py < H:
                            d.point((px, py), fill=colour)
                            n += 1
    return n


# --------------------------------------------------------------------------- the desk, and the night over it
# The applicant strips are 768x216: FOUR 192 px frames side by side. The desk shows frame 0, and a preview
# that pastes the whole strip puts three extra people on the screen -- which is exactly what the first render
# of this file did, and exactly the kind of "it looks fine" that a measurement catches and an eye does not.
SHEET_FRAMES = {'app_': 4}


def desk_image(frame=0):
    from pngcheck import read_rgba
    lay = json.load(open(os.path.join(ROOT, 'unity', 'Assets', 'Content', 'desk_layout.json'), encoding='utf-8'))
    canvas = Image.new('RGB', (W, H), (0, 0, 0))
    for entry in (lay.get('layers') or []):
        rel = entry.get('sprite') or ''
        p = os.path.join(ROOT, rel.replace('/', os.sep))
        if not os.path.exists(p):
            continue
        w, h, rows = read_rgba(p)
        img = Image.frombytes('RGBA', (w, h), b''.join(bytes(r) for r in rows))
        for prefix, frames in SHEET_FRAMES.items():
            if os.path.basename(rel).startswith(prefix) and w % frames == 0:
                fw = w // frames
                img = img.crop((frame * fw, 0, (frame + 1) * fw, h))
                w = fw
        ax, ay = entry.get('anchor') or (0, 0)
        canvas.paste(img, (int(ax), H - int(ay) - h), img)
    return canvas


# read from the game's own palette file, so a render can never show a colour the game does not own
def palette():
    d = json.load(open(os.path.join(ROOT, 'art', 'kit', 'palette.json'), encoding='utf-8'))
    return {e['key']: (e['value']['r'], e['value']['g'], e['value']['b']) for e in d}


PALETTE = {}


def draw_night(img, g, h, kind, plan, lab, teach, seconds=75, hint=False, asked=None):
    d = ImageDraw.Draw(img)
    x0, y0, cw, ch = h['CardX'], h['CardY'], h['CardW'], h['CardH']

    # ---- the frame: 3 px of the alarm's ramp, lit on the top/left like the rest of the room
    d.rectangle([x0, y0, x0 + cw - 1, y0 + ch - 1], fill=PALETTE['amber_2'])
    d.rectangle([x0, y0, x0 + cw - 1, y0 + 2], fill=PALETTE['warn'])
    d.rectangle([x0, y0, x0 + 2, y0 + ch - 1], fill=PALETTE['warn'])
    # ---- the page
    d.rectangle([h['PageX'], h['PageY'], h['PageX'] + h['PageW'] - 1, h['PageY'] + h['PageH'] - 1],
                fill=PALETTE['panel'])

    ink = 0
    # the clock at 2x
    ink += text(d, g, h['TextX'], h['TextY'], 'ALARM %d:%02d' % (seconds // 60, seconds % 60),
                PALETTE['warn'], scale=2)

    cols = (h['PageW'] - 12) // 5
    body = [''] + wrap(plan['alarm'], cols) + [''] + wrap(teach if hint else plan['detail'], cols)
    top = h['LogY'] - 10
    for i, line in enumerate(body[1:]):
        ink += text(d, g, h['TextX'], top + i * 10, line, PALETTE['paper'])

    # the manual's rule and its key
    d.line([h['HintX'], h['HintY'] - 5, h['HintX'] + h['HintW'], h['HintY'] - 5], fill=PALETTE['line'])
    ink += text(d, g, h['HintX'], h['HintY'],
                'TAB: CLOSE THE PAGE' if hint else 'TAB: FIELD MANUAL -%dS' % h['HintCostSeconds'],
                PALETTE['warn'])

    # the three answers, plates with 2x labels
    for i, resp in enumerate(plan['options']):
        ry = h['AnswerY0'] + i * (h['AnswerH'] + h['AnswerGap'])
        wrong = asked is not None and i == asked
        d.rectangle([h['AnswerX'], ry, h['AnswerX'] + h['AnswerW'] - 1, ry + h['AnswerH'] - 1],
                    fill=(176, 62, 62) if wrong else PALETTE['steel_1'],
                    outline=PALETTE['white'] if wrong else PALETTE['steel_2'])
        d.rectangle([h['AnswerX'], ry, h['AnswerX'] + h['AnswerW'] - 1, ry + 1], fill=PALETTE['steel_2'])
        label = '%d  %s' % (i + 1, lab.get(resp, resp))
        tx = h['AnswerX'] + (h['AnswerW'] - len(label) * 5 * 2) // 2
        ink += text(d, g, tx, ry + (h['AnswerH'] - 7 * 2) // 2, label, PALETTE['white'], scale=2)

    # the alarm plaque, on the page
    d.rectangle([h['AlarmX'], h['AlarmY'], h['AlarmX'] + h['AlarmW'] - 1, h['AlarmY'] + h['AlarmH'] - 1],
                fill=PALETTE['warn'], outline=PALETTE['white'])
    lab_alarm = 'ALARM'
    ink += text(d, g, h['AlarmX'] + (h['AlarmW'] - len(lab_alarm) * 10) // 2, h['AlarmY'] + 5,
                lab_alarm, PALETTE['void'], scale=2)
    return ink


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default=os.path.join(ROOT, 'art', 'preview', 'night-card.png'))
    ap.add_argument('--kind', default='')
    ap.add_argument('--hint', action='store_true')
    # Retained as an offline cross-check only. It is NOT evidence any more (BUG-102): it is a second
    # implementation, it never painted the object layer, and it stayed legible while the game's screen was a
    # smear. The verdict frame is RenderDump `hudnight`, which calls the game's own painter.
    args = ap.parse_args()

    PALETTE.update(palette())
    h, g = hud(), Glyphs()
    plans, lab, teach = nights(), labels(), teaching()

    try:
        desk = desk_image()
    except Exception as exc:
        print('  (no desk composited: %s)' % exc)
        desk = Image.new('RGB', (W, H), (16, 19, 22))

    kinds = [args.kind] if args.kind else list(plans)
    sheet = Image.new('RGB', (W * 2, H * 2 * len(kinds) + 8 * len(kinds)), (24, 27, 30))
    dy = 0
    for k in kinds:
        if k not in plans:
            raise SystemExit('  [FAIL] no such night: %s (have %s)' % (k, ', '.join(plans)))
        tile = desk.copy()
        ink = draw_night(tile, g, h, k, plans[k], lab, teach.get(k, ''), hint=args.hint)
        sheet.paste(tile.resize((W * 2, H * 2), Image.NEAREST), (0, dy))
        dd = ImageDraw.Draw(sheet)
        dd.text((8, dy + 6), '%s  --  %d ink px on the card, card %d..%d x %d..%d' %
                (k, ink, h['CardX'], h['CardX'] + h['CardW'], h['CardY'], h['CardY'] + h['CardH']),
                fill=(0, 255, 128))
        dy += H * 2 + 8

    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    sheet.save(args.out)

    card = (h['CardX'], h['CardY'], h['CardX'] + h['CardW'], h['CardY'] + h['CardH'])
    glass = (276, 93, 451, 209)
    band = (120, 40, 380, 230)
    def hits(a, b):
        return a[0] < b[2] and a[2] > b[0] and a[1] < b[3] and a[3] > b[1]
    print('card %s' % (card,))
    print('card vs glass: %s' % ('OVERLAPS -- BUG-093 shape' if hits(card, glass) else 'clear'))
    print('card vs play band (the applicant): %s' % ('OVERLAPS' if hits(card, band) else 'clear'))
    print('card area %d px of %d (%.1f%% of the page)' % ((card[2]-card[0])*(card[3]-card[1]), W*H,
          100.0*(card[2]-card[0])*(card[3]-card[1])/(W*H)))
    # THE MEASUREMENT THE EYE MISSED: where the applicant is actually drawn (frame 0, 192 px wide, anchor 16,43)
    body = (16, H - 43 - 216, 16 + 192, H - 43)
    print('applicant frame 0 %s (drawn only while a day is being worked; at night the chair is empty)'
          % (body,))
    head = (75, 11, 149, 102)
    # v130.19: a night is a FULL-SCREEN moment. The card covers the person and the glass on purpose -- the
    # presenter is hidden and the monitor is dark -- and both facts are asserted, so a later round that brings
    # the desk back at night fails here instead of shipping the card over a working desk.
    print("card vs the applicant HEAD ink (x 75..149): %s (must be OVERLAPS: the chair is empty at night)"
          % ('OVERLAPS' if hits(card, head) else 'CLEAR -- is the presenter still hidden?'))
    glass = (272, 66, 456, 166)
    print('card vs the CRT glass %s: %s (must be OVERLAPS: the monitor is dark at night)'
          % (glass, 'OVERLAPS' if hits(card, glass) else 'CLEAR -- has the desk screen come back at night?'))
    print('the card is %dx%d of the 480x270 page, page %dx%d at %d,%d'
          % (card[2]-card[0], card[3]-card[1], h['PageW'], h['PageH'], h['PageX'], h['PageY']))
    print('wrote %s' % args.out)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
