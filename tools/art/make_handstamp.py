#!/usr/bin/env python3
"""Generate compact, palette-bound side-view wooden hand stamps for verdict feedback."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'art' / 'kit' / 'stamps'
P = {
    'outline': (20, 16, 12, 255),
    'shadow': (46, 28, 17, 255),
    'wood': (76, 55, 34, 255),
    'wood_hi': (110, 91, 59, 255),
    'wood_light': (153, 142, 104, 255),
    'brass': (106, 84, 44, 255),
    'brass_hi': (153, 142, 104, 255),
    'rubber': (28, 34, 36, 255),
    'rubber_hi': (64, 75, 76, 255),
    'approve': (24, 224, 176, 255),
    'reject': (194, 58, 81, 255),
    'white': (242, 232, 213, 255),
}


def build(verdict: str) -> Image.Image:
    im = Image.new('RGBA', (40, 56), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ink = P['approve'] if verdict == 'approve' else P['reject']
    # Single-pixel contact shadow and rubber die; the plate reads as the working end.
    d.rectangle((3, 49, 36, 53), fill=P['outline'])
    d.rectangle((4, 48, 35, 51), fill=P['rubber'])
    d.rectangle((5, 48, 34, 49), fill=P['rubber_hi'])
    d.rectangle((7, 50, 32, 50), fill=ink)
    # Wooden platen body, with bevel, right-side shade and one top-facing specular.
    d.rectangle((2, 37, 37, 47), fill=P['outline'])
    d.rectangle((3, 37, 36, 45), fill=P['wood'])
    d.rectangle((4, 38, 35, 40), fill=P['wood_hi'])
    d.rectangle((4, 41, 34, 44), fill=P['wood'])
    d.rectangle((35, 39, 36, 45), fill=P['shadow'])
    d.rectangle((4, 46, 35, 47), fill=P['wood_light'])
    # Brass collar joining handle to platen.
    d.rectangle((12, 32, 27, 37), fill=P['outline'])
    d.rectangle((13, 32, 26, 36), fill=P['brass'])
    d.rectangle((14, 32, 25, 33), fill=P['brass_hi'])
    d.rectangle((13, 36, 26, 36), fill=P['shadow'])
    # Tapered turned-wood stem.
    d.polygon([(15, 13), (24, 13), (27, 32), (12, 32)], fill=P['outline'])
    d.polygon([(16, 14), (23, 14), (25, 30), (14, 30)], fill=P['wood'])
    d.polygon([(17, 15), (20, 15), (19, 28), (16, 28)], fill=P['wood_hi'])
    d.line((17, 16, 17, 27), fill=P['wood_light'])
    d.line((24, 18, 25, 29), fill=P['shadow'])
    # Rounded palm knob, squared pixel facets rather than smooth vector curves.
    d.rectangle((14, 3, 25, 9), fill=P['outline'])
    d.rectangle((12, 5, 27, 11), fill=P['outline'])
    d.rectangle((14, 4, 25, 10), fill=P['wood'])
    d.rectangle((13, 6, 26, 10), fill=P['wood_hi'])
    d.rectangle((15, 4, 23, 5), fill=P['wood_light'])
    d.rectangle((24, 6, 25, 9), fill=P['shadow'])
    # Small brass cap, centered on the handle top.
    d.rectangle((17, 1, 22, 3), fill=P['brass'])
    d.rectangle((18, 1, 21, 1), fill=P['brass_hi'])
    # Verdict mark on the outward-facing wooden side: redundant shape + color cue.
    if verdict == 'approve':
        d.line((17, 42, 19, 44), fill=P['outline'], width=2)
        d.line((19, 44, 23, 40), fill=P['outline'], width=2)
        d.line((17, 41, 19, 43), fill=P['white'], width=1)
        d.line((19, 43, 23, 39), fill=P['white'], width=1)
    else:
        d.line((17, 40, 23, 45), fill=P['outline'], width=2)
        d.line((23, 40, 17, 45), fill=P['outline'], width=2)
        d.line((18, 40, 22, 44), fill=P['white'], width=1)
        d.line((22, 40, 18, 44), fill=P['white'], width=1)
    return im


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for verdict in ('approve', 'reject'):
        path = OUT / f'handstamp_{verdict}.png'
        build(verdict).save(path, optimize=False)
        print(f'WROTE {path.relative_to(ROOT)} 40x56')

if __name__ == '__main__':
    main()
