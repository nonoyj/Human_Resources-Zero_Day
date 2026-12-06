#!/usr/bin/env python3
"""Specific art contract for v151's generated handled-stamp pair."""
from __future__ import annotations
import json
import os
import sys
ROOT=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..'))
sys.path.insert(0,os.path.join(ROOT,'tools','art'))
from pngcheck import read_rgba

manifest=json.load(open(os.path.join(ROOT,'art/kit/unity_sprites.json'),encoding='utf-8'))
palette={row['key']:tuple(row['value'][c] for c in ('r','g','b','a')) for row in json.load(open(os.path.join(ROOT,'art/kit/palette.json'),encoding='utf-8'))}
by_source={row['source']:row for row in manifest['sprites']}
problems=[]
for verdict, key in (('approve','signal'),('reject','red_2')):
    rel=f'art/kit/stamps/handstamp_{verdict}.png'
    path=os.path.join(ROOT,rel)
    if not os.path.isfile(path):
        problems.append(f'{rel} missing'); continue
    w,h,pixels=read_rgba(path)
    if (w,h)!=(40,56): problems.append(f'{rel} size is {w}x{h}, expected 40x56')
    row=by_source.get(rel)
    if not row: problems.append(f'{rel} is absent from unity_sprites.json')
    elif (row.get('width'),row.get('height'),row.get('kind'))!=(40,56,'stamp'):
        problems.append(f'{rel} manifest entry disagrees on size/kind')
    ink=[p for p in pixels if p[3]]
    if len(ink)<300: problems.append(f'{rel} silhouette is too sparse ({len(ink)} opaque px)')
    accent=palette.get(key)
    if accent and not any(tuple(p)==accent for p in pixels):
        problems.append(f'{rel} does not use palette accent {key}')
    # Distinct top handle and lower platen regions must be present in the alpha silhouette.
    if not any(p[3] for y in range(0,16) for p in pixels[y*w:(y+1)*w]):
        problems.append(f'{rel} has no upper handle pixels')
    if not any(p[3] for y in range(36,56) for p in pixels[y*w:(y+1)*w]):
        problems.append(f'{rel} has no lower block/die pixels')
if problems:
    for p in problems: print('FAIL:',p)
    sys.exit(1)
print('PASS: APPROVE and REJECT handled-stamp sprites are 40x56, palette-bound, manifest-declared, and contain handle + platen/die')
