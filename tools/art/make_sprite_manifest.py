#!/usr/bin/env python3
"""
Builds art/kit/unity_sprites.json -- the one list of truth for getting the real sprites into Unity.

Every PNG under art/kit is described here with exactly the import settings it needs, so the Unity
Editor menu (HR//0D > Import Art Kit) and the offline twin renderer read the SAME data. If the two
ever disagree, this file is wrong -- not the art.

    python tools/art/make_sprite_manifest.py           # write the manifest
    python tools/art/make_sprite_manifest.py --verify   # check the manifest still matches disk
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngcheck import read_rgba  # noqa: E402

# Pillow is for DRAWING art. VERIFYING it must never need a pip install: on the player's machine it is not
# installed, and a gate that dies on ModuleNotFoundError reports "the art is broken" when the truth is
# "Pillow is not here" (BUG-037, and BUG-016 before it). The size of a PNG is in its IHDR header -- 24 bytes
# past the signature -- so read that, and only reach for Pillow if something ever needs a real decode.
try:
    from PIL import Image  # noqa: E402
except Exception:            # noqa: BLE001 -- any import failure just means "no Pillow", not "broken art"
    Image = None


def _need_pillow(what: str):
    """Exit 3 -- the gate's own 'I could not even start' code, distinct from 'the art is wrong' (1)."""
    if Image is None:
        print(f'needs Pillow to {what}. Nothing is known to be wrong with the art.')
        print('    fix: python -m pip install pillow')
        raise SystemExit(3)


def png_size(path: str):
    """(width, height) from the PNG header. No Pillow, no decode, no pip."""
    with open(path, 'rb') as fh:
        head = fh.read(33)
    if not head.startswith(b'\x89PNG\r\n\x1a\n') or head[12:16] != b'IHDR':
        raise SystemExit(f'{path}: not a PNG')
    return int.from_bytes(head[16:20], 'big'), int.from_bytes(head[20:24], 'big')

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
KIT = os.path.join(ROOT, 'art', 'kit')
OUT = os.path.join(KIT, 'unity_sprites.json')

# ---------------------------------------------------------------- rules
# Folder-specific import behaviour. `slice` turns a strip into named sub-sprites.
RULES = {
    'applicants': dict(ppu=16, svc='Multiple', cell=(192, 216), frames=4, kind='applicant'),
    'portraits':  dict(ppu=16, svc='Single', kind='portrait'),
    'ui':         dict(ppu=16, svc='Single', kind='ui', nine_slice=8),
    'icons':      dict(ppu=16, svc='Single', kind='icon'),
    'stamps':     dict(ppu=16, svc='Single', kind='stamp'),
    'desk':       dict(ppu=16, svc='Single', kind='desk'),
    'backgrounds': dict(ppu=16, svc='Single', kind='background'),
    # the FRONT DOOR room (v115): the six pieces MenuView.BuildRoom() blits. Point-filtered, no
    # compression, no mipmaps -- one sprite pixel must be one screen pixel or the pixel art dies.
    'menu':       dict(ppu=16, svc='Single', kind='menu'),
    # wear overlays: full-screen, drawn ON TOP of the room at the same pixels-per-unit as the
    # background, so the two align exactly when both are spawned at 0,0.
    'fx':         dict(ppu=16, svc='Single', kind='fx'),
    'fonts':      dict(ppu=16, svc='Single', kind='font'),
    # after-hours sweep: flat style on purpose (docs/16 #6). Ships at 480x270 like the backgrounds.
    'sweep':      dict(ppu=16, svc='Single', kind='sweep'),   # glyph atlas; composited at runtime, not sliced
}

def sprite_entry_walkerside(path: str, folder: str) -> dict:
    """384x96 side suit walker: four locomotion poses plus prepare/reach interaction poses."""
    rel = os.path.relpath(path, ROOT).replace('\\', '/')
    w, h, _pixels = read_rgba(path)
    if (w, h) != (384, 96):
        raise SystemExit(f'{rel}: walker strip must be 384x96, got {w}x{h}')
    names = ['sweep_walker_side_f0', 'sweep_walker_side_f1', 'sweep_walker_side_f2',
             'sweep_walker_side_f3', 'sweep_walker_side_prepare', 'sweep_walker_side_reach']
    return {
        'source': rel,
        'assetPath': 'Assets/Art/Kit/' + rel.split('art/kit/', 1)[1],
        'width': w, 'height': h, 'ppu': 16,
        'spriteMode': 'Multiple', 'kind': 'sweep', 'sha256_16': digest(path),
        'import': {'textureType': 'Sprite','filterMode': 'Point','compression': 'None','mipmaps': False,'alphaIsTransparency': True,'meshType': 'FullRect','wrapMode': 'Clamp'},
        'sprites': [{'name': names[i], 'rect': [i*64, 0, 64, 96]} for i in range(6)],
    }

# Screens use these names in code. Keep them stable -- the twin and the scene builder both read them.
IDLE_FRAME_ORDER = ['neutral', 'breathe', 'breathe_fidget', 'blink']


def digest(path: str) -> str:
    with open(path, 'rb') as fh:
        return hashlib.sha256(fh.read()).hexdigest()[:16]


def sprite_entry(path: str, folder: str) -> dict:
    rel = os.path.relpath(path, ROOT).replace('\\', '/')
    rule = RULES[folder]
    w, h, _pixels = read_rgba(path)
    entry = {
        'source': rel,                                   # repo path: generators, twin renderer
        'assetPath': 'Assets/Art/Kit/' + rel.split('art/kit/', 1)[1],   # Unity path: importer

        'width': w,
        'height': h,
        'ppu': rule['ppu'],
        'spriteMode': rule['svc'],
        'kind': rule['kind'],
        'sha256_16': digest(path),
        'import': {
            'textureType': 'Sprite',
            'filterMode': 'Point',
            'compression': 'None',
            'mipmaps': False,
            'alphaIsTransparency': True,
            'meshType': 'FullRect',
            'wrapMode': 'Clamp',
        },
    }
    if rule.get('nine_slice'):
        entry['import']['border'] = [rule['nine_slice']] * 4
    if rule['svc'] == 'Multiple':
        cw, ch = rule['cell']
        if w % cw or h % ch:
            raise SystemExit(f'{rel}: size {w}x{h} does not divide into {cw}x{ch} cells')
        cells = (w // cw) * (h // ch)
        if cells != rule['frames']:
            raise SystemExit(f'{rel}: expected {rule["frames"]} cells, found {cells}')
        base = os.path.basename(path).split('_19')[0]
        if base.startswith('app_'):
            base = base[4:]                       # app_human_solid_a -> human_solid_a
        names = IDLE_FRAME_ORDER if rule['frames'] == 4 else [f'f{i}' for i in range(cells)]
        entry['sprites'] = [
            {'name': f'{base}_{names[i]}', 'rect': [i * cw, 0, cw, ch]}
            for i in range(cells)
        ]
    return entry


def whole_entry(path: str, folder: str) -> dict:
    """A single-frame sprite: no slicing, one rect, the same import settings as its folder."""
    w, h = png_size(path)
    rel = os.path.relpath(path, KIT).replace(os.sep, '/')
    sha = hashlib.sha256(open(path, 'rb').read()).hexdigest()[:16]
    name = os.path.splitext(os.path.basename(path))[0]
    return {
        'source': 'art/kit/' + rel,
        'assetPath': 'Assets/Art/Kit/' + rel,
        'width': w,
        'height': h,
        'ppu': 16,
        'spriteMode': 'Single',
        'kind': RULES[folder]['kind'],
        'sha256_16': sha,
        'import': {
            'textureType': 'Sprite',
            'filterMode': 'Point',
            'compression': 'None',
            'mipmaps': False,
            'alphaIsTransparency': True,
            'meshType': 'FullRect',
            'wrapMode': 'Clamp',
        },
        'sprites': [{'name': name, 'rect': [0, 0, w, h]}],
    }


def collect() -> dict:
    sprites = []
    for folder, rule in RULES.items():
        d = os.path.join(KIT, folder)
        if not os.path.isdir(d):
            continue
        for f in sorted(os.listdir(d)):
            if not f.lower().endswith('.png'):
                continue
            # (the single-frame bust used to be skipped here, and CoreTests rightly failed: the manifest has
            # to cover every sprite the layout draws. Both files live in this folder; the strip slices into
            # four cells, the bust is one whole-frame sprite.)
            pass
            full = os.path.join(d, f)
            # side-view walker: 384x96 strip -> 4 locomotion + 2 interaction slices, each 64x96.
            if folder == 'sweep' and f == 'sweep_walker_side_64x96.png':
                sprites.append(sprite_entry_walkerside(full, folder))
            else:
                sprites.append(whole_entry(full, folder) if f.startswith('bust_')
                               else sprite_entry(full, folder))

    reference = []
    refdir = os.path.join(KIT, 'reference')
    if os.path.isdir(refdir):
        reference = [os.path.relpath(os.path.join(refdir, f), ROOT).replace('\\', '/')
                     for f in sorted(os.listdir(refdir)) if f.lower().endswith('.png')]

    return {
        'manifestVersion': 1,
        'generatedBy': 'tools/art/make_sprite_manifest.py',
        'note': 'Import settings for every shipped sprite. Reference sheets are docs, not game art.',
        'unity': {
            'referenceResolution': [480, 270],
            'pixelsPerUnit': 16,
            'filterMode': 'Point',
            'colorSpace': 'Linear',
            'spriteAtlas': None,
            'targetFrameRate': 60,
        },
        'counts': {folder: sum(1 for s in sprites if s['source'].startswith(f'art/kit/{folder}/'))
                   for folder in RULES},
        'sprites': sprites,
        'referenceSheets': reference,
    }


def verify() -> int:
    if not os.path.isfile(OUT):
        print('FAIL: manifest missing -- run: python tools/art/make_sprite_manifest.py')
        return 1
    with open(OUT, 'r', encoding='utf-8') as fh:
        old = json.load(fh)
    new = collect()
    if old == new:
        print(f"PASS: manifest matches disk ({len(new['sprites'])} sprites, "
              f"{len(new['referenceSheets'])} reference sheets)")
        return 0
    oldbyname = {s['source']: s for s in old['sprites']}
    newbyname = {s['source']: s for s in new['sprites']}
    for p in sorted(set(newbyname) - set(oldbyname)):
        print('  MISSING from manifest:', p)
    for p in sorted(set(oldbyname) - set(newbyname)):
        print('  STALE in manifest:', p)
    for p in sorted(set(oldbyname) & set(newbyname)):
        if oldbyname[p] != newbyname[p]:
            print('  CHANGED:', p)
    print('FAIL: manifest is out of date -- re-run tools/art/make_sprite_manifest.py')
    return 1


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--verify', action='store_true')
    args = ap.parse_args()
    if args.verify:
        # v130.32: "the tool could not start here" is exit 3, which scripts/Test-ArtPipeline.ps1 turns into a
        # SKIP line. Before this, a missing Pillow surfaced as a Python traceback in the player's gate log,
        # under a green tick.
        try:
            return verify()
        except ImportError as exc:
            print('SKIP: %s -- the manifest cannot be rebuilt here (python -m pip install pillow)' % exc)
            return 3

    data = collect()
    with open(OUT, 'w', encoding='utf-8') as fh:
        json.dump(data, fh, indent=2)
        fh.write('\n')
    total = len(data['sprites'])
    print(f'wrote {os.path.relpath(OUT, ROOT)} -- {total} sprites')
    for folder, n in data['counts'].items():
        print(f'   {folder:<12} {n:>3}')
    multi = [s for s in data['sprites'] if s['spriteMode'] == 'Multiple']
    print(f'   sliced strips: {len(multi)} x {multi[0]["sprites"].__len__() if multi else 0} frames')
    return 0


if __name__ == '__main__':
    sys.exit(main())
