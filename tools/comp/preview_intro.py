#!/usr/bin/env python3
"""
preview_intro.py -- render the intro card exactly as IntroView paints it.

This is a TWIN, not an illustration. It mirrors

    unity/Assets/Scripts/Game/Interaction/IntroView.cs   (card rect, padding, pitch, rows)
    unity/Assets/Scripts/Core/Rules/IntroScriptRules.cs  (wrap, line composition, caps)
    content/intro/intro_01.json                          (the actual beats the game will show)

and it fails loudly if the shipping script breaks a rule the game enforces (too long, unpaintable, over the
25 s silent-fallback or 32 s voiced budget, or with a missing/hash-mismatched clip). If a beat reads badly here,
it reads badly in Unity.

    python tools/comp/preview_intro.py                  # every beat, in order
    python tools/comp/preview_intro.py --zoom 2 --out intro_2x.png
    python tools/comp/preview_intro.py --check           # verify only, write nothing
"""
from __future__ import annotations
import argparse, hashlib, json, os, re, sys, wave

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KIT = os.path.join(ROOT, 'art', 'kit')
SCRIPT = os.path.join(ROOT, 'content', 'intro', 'intro_01.json')
sys.path.insert(0, os.path.join(ROOT, 'tools', 'art'))

try:
    from PIL import Image, ImageDraw
    HAVE_PIL = True
except ImportError:
    Image = None
    HAVE_PIL = False

# ---- mirrored from MonitorScreen (5x7 atlas) ------------------------------------------------
GLYPH_W, GLYPH_H, LETTER_GAP, LINE_GAP = 5, 7, 2, 3
ROW_STEP = GLYPH_H + LINE_GAP
# ---- mirrored from IntroView ----------------------------------------------------------------
PAGE_W, PAGE_H = 480, 270
CARD_X, CARD_Y, CARD_W, CARD_H = 40, 60, 400, 150
PAD_X, PAD_Y = 12, 12
COLS = 56
# ---- mirrored from IntroScriptRules ---------------------------------------------------------
TEXT_CHARS, MAX_BEATS = 90, 8
MAX_TOTAL_SILENT, MAX_TOTAL_VOICED, MAX_AUDIO_HOLD = 25.0, 32.0, 12.0
PUNCT = " !\"#%&'()*+,-./0123456789:;<=>?_[]~"


def paintable(s: str) -> bool:
    return all(('A' <= c <= 'Z') or c in PUNCT for c in s)


def unpaintable(s: str, rects=None):
    """Characters with no route to a glyph: not in the atlas, and no lower-case form in it either."""
    if rects is None:
        return sorted({c for c in s if not paintable(c)}) if not paintable(s) else []
    return sorted({c for c in s if c not in rects and c.upper() not in rects})


def load_metrics():
    """The atlas's JSON only -- no Pillow, so `--check` can prove every beat is paintable on any machine."""
    with open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.json'), encoding='utf-8') as fh:
        metrics = json.load(fh)
    return {g['ch']: (g['x'], g['y']) for g in metrics['glyphs']}


def load_font():
    import make_art_kit
    pal = {k: (v[0], v[1], v[2], 255) for k, v in make_art_kit.PALETTE.items()}
    atlas = Image.open(os.path.join(KIT, 'fonts', 'monitor_font_5x7.png')).convert('RGBA')
    return pal, atlas, load_metrics()


def draw_text(img, rects, atlas, pal, x0, y0, text, colour_key):
    ink = pal.get(colour_key, pal['text'])
    pen = x0
    for ch in text:
        o = rects.get(ch) or rects.get(ch.upper())
        if o:
            g = atlas.crop((o[0], o[1], o[0] + GLYPH_W, o[1] + GLYPH_H))
            img.paste(Image.new('RGBA', (GLYPH_W, GLYPH_H), ink), (pen, y0), g)
        pen += GLYPH_W + LETTER_GAP


def wrap(text, cols=COLS):
    out, line = [], ''
    for word in text.split(' '):
        if not word:
            continue
        if not line:
            line = word
        elif len(line) + 1 + len(word) <= cols:
            line += ' ' + word
        else:
            out.append(line)
            line = word
    if line:
        out.append(line)
    return out


def load_beats():
    with open(SCRIPT, encoding='utf-8') as fh:
        data = json.load(fh)
    return data.get('beats', [])


def check(beats, rects=None):
    problems = []
    if not beats:
        problems.append('the intro has no beats (the desk will start immediately)')
    if len(beats) > MAX_BEATS:
        problems.append('%d beats -- more than %d is not an intro' % (len(beats), MAX_BEATS))
    voiced = any(b.get('audio') for b in beats)
    total = 0.0
    silent_total = 0.0
    for i, b in enumerate(beats, 1):
        text = (b.get('text') or '').strip().upper()
        speaker = (b.get('speaker') or '').strip().upper()
        hold = b.get('hold') or 2.4
        runtime_hold = min(max(hold, 0.5), 8.0)
        duration = 0.0
        audio = b.get('audio')
        if audio:
            prefix = 'Content/intro/audio/'
            stem = audio[len(prefix):] if audio.startswith(prefix) else ''
            if not re.fullmatch(r'[A-Za-z0-9_-]+', stem):
                problems.append('beat %d audio must be a safe Resources path without extension under %s' % (i, prefix))
            else:
                clip_path = os.path.join(ROOT, 'content', 'intro', 'audio', stem + '.wav')
                if not os.path.isfile(clip_path):
                    problems.append('beat %d audio file is missing: %s' % (i, clip_path))
                else:
                    with open(clip_path, 'rb') as fh:
                        digest = hashlib.sha256(fh.read()).hexdigest()
                    expected_hash = (b.get('audioSha256') or '').lower()
                    if not re.fullmatch(r'[0-9a-f]{64}', expected_hash):
                        problems.append('beat %d audioSha256 must be a 64-character SHA-256 digest' % i)
                    elif digest != expected_hash:
                        problems.append('beat %d audioSha256 does not match the WAV' % i)
                    try:
                        with wave.open(clip_path, 'rb') as wav:
                            duration = wav.getnframes() / float(wav.getframerate())
                        if duration > MAX_AUDIO_HOLD:
                            problems.append('beat %d audio is %.2fs, over the %.0fs per-beat cap'
                                            % (i, duration, MAX_AUDIO_HOLD))
                    except (wave.Error, EOFError, OSError, ZeroDivisionError):
                        problems.append('beat %d audio is not a readable WAV' % i)
        silent_total += runtime_hold
        total += max(runtime_hold, min(duration, MAX_AUDIO_HOLD))
        if not text:
            problems.append('beat %d has no text' % i)
            continue
        if len(text) > TEXT_CHARS:
            problems.append('beat %d is %d chars (max %d) -- the game will drop it'
                            % (i, len(text), TEXT_CHARS))
        # BUG-136 (v130.34): the atlas, not a guessed punctuation set, is the truth.
        bad = unpaintable(text, rects)
        if bad:
            problems.append('beat %d has characters the atlas cannot draw: %r' % (i, bad))
        if speaker and unpaintable(speaker, rects):
            problems.append('beat %d speaker has characters the atlas cannot draw' % i)
        if hold < 0.5 or hold > 8:
            problems.append('beat %d holds %.1fs -- clamped to 0.5..8' % (i, hold))
        line = (speaker + ': ' + text) if speaker else text
        rows = wrap(line)
        if CARD_Y + PAD_Y + (2 + len(rows)) * ROW_STEP > CARD_Y + CARD_H - PAD_Y - GLYPH_H:
            problems.append('beat %d needs %d rows -- it will not fit the card' % (i, len(rows)))
    if voiced and silent_total > MAX_TOTAL_SILENT:
        problems.append('the silent fallback runs %.1fs, over the %.0fs silent budget'
                        % (silent_total, MAX_TOTAL_SILENT))
    cap = MAX_TOTAL_VOICED if voiced else MAX_TOTAL_SILENT
    if total > cap:
        problems.append('the intro runs %.1fs, over the %.0fs %s budget'
                        % (total, cap, 'voiced' if voiced else 'silent'))
    return problems, total


def render(beats, pal, atlas, rects):
    shots = []
    for i, b in enumerate(beats):
        img = Image.new('RGBA', (PAGE_W, PAGE_H), pal['void'])
        d = ImageDraw.Draw(img)
        # the card, exactly as IntroView draws it: void fill, 1 px line border
        d.rectangle([CARD_X, CARD_Y, CARD_X + CARD_W - 1, CARD_Y + CARD_H - 1],
                    fill=pal['void'], outline=pal['line'])

        text = (b.get('text') or '').strip().upper()
        speaker = (b.get('speaker') or '').strip().upper()
        line = (speaker + ': ' + text) if speaker else text
        rows = ['HUMAN RESOURCES // ZERO DAY', '']
        rows += wrap(line)[:6]

        y = CARD_Y + PAD_Y
        for r, row in enumerate(rows):
            draw_text(img, rects, atlas, pal, CARD_X + PAD_X, y, row, 'signal' if r == 0 else 'text')
            y += ROW_STEP

        # the prompt is pinned to the card's bottom edge, exactly as IntroView pins it
        draw_text(img, rects, atlas, pal, CARD_X + PAD_X, CARD_Y + CARD_H - PAD_Y - GLYPH_H,
                  'BEAT %d / %d     [SPACE] NEXT   [X] SKIP' % (i + 1, len(beats)), 'textdim')
        shots.append(img)
    return shots


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--zoom', type=int, default=2)
    ap.add_argument('--out', default=None)
    ap.add_argument('--check', action='store_true')
    a = ap.parse_args()
    if not HAVE_PIL and not a.check:
        print('Pillow required to render the sheet'); return 2

    beats = load_beats()
    problems, total = check(beats, load_metrics())

    if a.check:
        if problems:
            print('FAIL: the intro script cannot be shown as written:')
            for p in problems:
                print('  - ' + p)
            return 1
        print('PASS: the intro script is showable: %d beats, %.1fs, all rows fit the card'
              % (len(beats), total))
        return 0

    if problems:
        print('WARNING: the game will change this script:')
        for p in problems:
            print('  - ' + p)

    pal, atlas, rects = load_font()
    shots = render(beats, pal, atlas, rects)
    sheet = Image.new('RGBA', (PAGE_W, PAGE_H * len(shots) + 6 * (len(shots) - 1)), pal['void'])
    for i, shot in enumerate(shots):
        sheet.alpha_composite(shot, (0, i * (PAGE_H + 6)))
    out = a.out or os.path.join(KIT, 'reference', 'intro_beats_%dx.png' % a.zoom)
    if a.zoom != 1:
        sheet = sheet.resize((sheet.width * a.zoom, sheet.height * a.zoom), Image.NEAREST)
    sheet.save(out)
    print('wrote %s (%dx%d @ %dx)' % (os.path.relpath(out, ROOT), PAGE_W, PAGE_H * len(shots), a.zoom))
    print('  %d beats, %.1fs total' % (len(beats), total))
    return 0


if __name__ == '__main__':
    sys.exit(main())
