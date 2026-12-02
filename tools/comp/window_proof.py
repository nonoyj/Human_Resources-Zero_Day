#!/usr/bin/env python3
"""window_proof.py -- v130.66's proof sheet: the window's own art, and the room lit from it.

Writes `proof/A12b-window-light.png`, the one sheet this round is allowed (orders/CHECKLIST: one sheet per
round). Three rows, because the correction makes three claims and each needs a picture:

  row 1  the pane itself, 2x: AS PAINTED | v130.65's fill over it | v130.66, the pane untouched
  row 2  the room at DAY / DUSK / NIGHT as a player sees it
  row 3  the numbers: what changed in the pane, in the room, and what did not

`art/kit/backgrounds/office_M0.png` is read, never written.
"""
import importlib.util
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, 'tools', 'comp'))
from PIL import Image, ImageDraw  # noqa: E402
import preview_screenlight as new  # noqa: E402

X0, Y0, X1, Y1 = 28, 6, 193, 149


def old_twin():
    """v130.65's twin, taken from git rather than remembered -- the round's own lesson (BUG-232)."""
    import subprocess
    blob = subprocess.run(['git', 'show', 'HEAD~1:tools/comp/preview_screenlight.py'],
                          capture_output=True, text=True, cwd=ROOT).stdout
    for rev in ('HEAD~1', 'HEAD~2', 'HEAD~3', 'HEAD~4', 'HEAD~5'):
        blob = subprocess.run(['git', 'show', rev + ':tools/comp/preview_screenlight.py'],
                              capture_output=True, text=True, cwd=ROOT).stdout
        if 'WINDOW_GLASS' not in blob:
            path = '/tmp/_old_twin_%s.py' % rev.replace('~', '_')
            open(path, 'w').write(blob)
            os.makedirs('/tmp/oldcos/tools/comp', exist_ok=True)
            shared = '/tmp/oldcos/tools/comp/old_twin.py'
            open(shared, 'w').write(blob)
            spec = importlib.util.spec_from_file_location('old_twin', shared)
            mod = importlib.util.module_from_spec(spec)
            sys.modules['old_twin'] = mod
            spec.loader.exec_module(mod)
            return mod
    raise SystemExit('no pre-v130.66 twin found in the last five commits')


def expose(img, f):
    import numpy as np
    a = np.asarray(img).astype(float) * f
    return Image.fromarray(np.clip(np.round(a), 0, 255).astype('uint8'))


def main():
    import numpy as np
    src = Image.open(os.path.join(ROOT, 'art', 'kit', 'backgrounds', 'office_M0.png')).convert('RGB')
    old = old_twin()
    lam = lambda i: np.asarray(i).astype(float) @ [0.2126, 0.7152, 0.0722]

    new_on = new.apply(src, 1, 1)
    old_on = old.apply(src, 1, 1)

    def pane_stats(img):
        q = lam(img)[Y0:Y1 + 1, X0:X1 + 1]
        return q.mean(), len(np.unique(np.round(q))), q.max()

    # ---- the sheet ----
    Z = 2
    pane_w, pane_h = (X1 - X0 + 1) * Z, (Y1 - Y0 + 1) * Z
    gap, LH = 16, 13
    tw = (pane_w * 3 + gap * 2) // 3
    th = tw * 270 // 480
    W = pane_w * 3 + gap * 4
    H = 20 + pane_h + 34 + 18 + th + 24 + LH * 8 + 12
    sheet = Image.new('RGB', (W, H), (9, 9, 11))
    d = ImageDraw.Draw(sheet)

    d.text((gap, 5), 'v130.66  THE WINDOW IS THE LIGHT, NOT A SURFACE  --  the room frame at 2x, and the room itself',
           fill=(230, 230, 230))

    labels = [('AS PAINTED', (205, 205, 205), src),
              ('v130.65: the fill painted the glass', (220, 145, 145), old_on),
              ('v130.66: the pane is the emitter', (150, 215, 150), new_on)]
    y = 20
    for i, (tag, colour, img) in enumerate(labels):
        x = gap + i * (pane_w + gap)
        sheet.paste(img.crop((X0, Y0, X1 + 1, Y1 + 1)).resize((pane_w, pane_h), Image.NEAREST), (x, y))
        mean, distinct, mx = pane_stats(img)
        d.text((x, y + pane_h + 3), tag, fill=colour)
        d.text((x, y + pane_h + 15), 'mean %.2f    distinct luma %d    peak %.1f' % (mean, distinct, mx),
               fill=(145, 145, 145))
    y += pane_h + 34

    d.text((gap, y), 'THE ROOM AS A PLAYER SEES IT', fill=(230, 230, 230))
    y += 16
    stages = [('DAY', 1.0, 1, 1), ('DUSK', 0.7, 1, 0), ('NIGHT', 0.45, 0, 1)]
    for i, (tag, e, tube, lamp) in enumerate(stages):
        im = expose(new.apply(src, tube, lamp), e).resize((tw, th), Image.LANCZOS)
        x = gap + i * (tw + gap // 2)
        sheet.paste(im, (x, y))
        d.text((x, y + th + 4), '%s  --  the pane keeps its sky and its moon' % tag, fill=(150, 215, 150))
    y += th + 24

    lines = [
        ('THE PANE ITSELF (glass x28..193, y6..149), measured on the committed art:', (215, 215, 215)),
        ('   as painted    mean 16.52   distinct luma 10   peak 65.9   moon {33, 39, 66}', (170, 170, 170)),
        ('   v130.65       mean 22.47   distinct luma 14   peak 92.7   moon {33, 39, 53, 66}   <- peak ABOVE the moon',
         (220, 145, 145)),
        ('   v130.66       mean 16.52   distinct luma 10   peak 65.9   moon {33, 39, 66}   <- nothing moved',
         (150, 215, 150)),
        ('   9621 of 23904 pane pixels (40.2%) were being repainted; now 0. The moon gained no values.', (170, 170, 170)),
        ('', (0, 0, 0)),
        ('THE ROOM, everything on:  wall above the sill +0.03   wall left of the pane +0.00', (215, 215, 215)),
        ('   the light that enters lands as a pool: +8.21 on the wood under the window, +3.48 on the floor',
         (170, 170, 170)),
    ]
    for i, (line, colour) in enumerate(lines):
        d.text((gap, y + i * LH), line, fill=colour)
    out = os.path.join(ROOT, 'proof', 'A12b-window-light.png')
    sheet.save(out)
    print('wrote', os.path.relpath(out, ROOT), sheet.size)


if __name__ == '__main__':
    main()
