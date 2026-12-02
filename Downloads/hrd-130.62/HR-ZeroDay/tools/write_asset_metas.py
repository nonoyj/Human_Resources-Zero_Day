#!/usr/bin/env python3
"""HR//0D -- .meta files for SCRIPT and DATA assets, so a fresh clone is the same project.

WHY THIS FILE EXISTS (v130.41)

The art has had committed .meta files since BUG-045. The 117 .cs, .asmdef and .json files under
unity/Assets never did, and that is not cosmetic: inside a generated .unity file every object is
`m_Script: {fileID: 11500000, guid: <the script's guid>, type: 3}`, and that guid exists nowhere except in
the script's .meta. Unity invents a guid the first time it imports a script -- and invents a DIFFERENT one on
a different machine, in a different order, with a different project name.

Desk.unity is built from code (HR//0D > Setup Project), so the repo never ships a scene and the wrong guid
never had a committed file to disagree with. What it did have is a failure mode that is invisible until it
happens: any prefab, any .asset, any serialized reference baked against a guid that a fresh clone does not
reproduce is a component that comes back as "Missing (Mono Script)". This tool removes the coin flip.

    python tools/write_asset_metas.py           # write the missing ones
    python tools/write_asset_metas.py --check   # report only, exit 1 if anything is missing

The guid is derived from the asset's repo path (md5 of 'hr0d:' + path), so it is stable across machines, it
never changes for an existing asset, and a deleted .meta can be regenerated exactly.
"""
from __future__ import annotations

import argparse
import hashlib
import os
import sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
ASSETS = os.path.join(ROOT, 'unity', 'Assets')

# The importer block Unity writes for each kind we ship. Anything else under Assets is not ours to touch:
# the PNGs and .wav files are handled by write_unity_metas.py, which knows about sprites and readability.
BODIES = {
    '.cs': ('MonoImporter',
            '  externalObjects: {}\n'
            '  serializedVersion: 2\n'
            '  defaultReferences: []\n'
            '  executionOrder: 0\n'
            '  icon: {instanceID: 0}\n'
            '  userData: \n'
            '  assetBundleName: \n'
            '  assetBundleVariant: \n'),
    '.asmdef': ('AssemblyDefinitionImporter',
                '  externalObjects: {}\n'
                '  userData: \n'
                '  assetBundleName: \n'
                '  assetBundleVariant: \n'),
    '.json': ('TextScriptImporter',
              '  externalObjects: {}\n'
              '  userData: \n'
              '  assetBundleName: \n'
              '  assetBundleVariant: \n'),
}


def guid_for(rel_under_unity: str) -> str:
    return hashlib.md5(('hr0d:' + rel_under_unity).encode('utf-8')).hexdigest()


def meta_text(rel_under_unity: str, ext: str) -> str:
    importer, body = BODIES[ext]
    return ('fileFormatVersion: 2\nguid: %s\n%s:\n%s' % (guid_for(rel_under_unity), importer, body))


def wanted():
    """(path, rel_under_unity, ext) for every script/data asset under Assets that needs a meta."""
    out = []
    for dirpath, _dirs, files in os.walk(ASSETS):
        for name in sorted(files):
            if name.startswith('.') or name.endswith('.meta'):
                continue
            ext = os.path.splitext(name)[1].lower()
            if ext not in BODIES:
                continue
            path = os.path.join(dirpath, name)
            rel = os.path.relpath(path, os.path.join(ROOT, 'unity')).replace('\\', '/')
            out.append((path, rel, ext))
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--check', action='store_true')
    args = ap.parse_args()

    if not os.path.isdir(ASSETS):
        print('FAIL: %s is missing' % ASSETS)
        return 1

    missing, wrong = [], []
    for path, rel, ext in wanted():
        meta = path + '.meta'
        if not os.path.isfile(meta):
            missing.append(rel)
            continue
        # A meta that already exists keeps ITS guid -- rewriting it would break every baked reference, which
        # is the exact thing this file exists to prevent. Only the missing ones are written.
        text = open(meta, encoding='utf-8').read()
        if 'guid: ' not in text:
            wrong.append(rel)

    if args.check:
        if missing or wrong:
            print('FAIL: %d script/data asset(s) have no usable .meta -- a fresh clone will import them with '
                  'NEW guids, and every reference baked against the old ones comes back as Missing (Mono '
                  'Script):' % (len(missing) + len(wrong)))
            for rel in (missing + wrong)[:10]:
                print('   ', rel)
            print('  run: python tools/write_asset_metas.py')
            return 1
        print('PASS: all %d script/data assets under Assets have a .meta with a stable guid' % len(wanted()))
        return 0

    for _path, rel, ext in wanted():
        path = os.path.join(ROOT, 'unity', rel)
        meta = path + '.meta'
        if os.path.isfile(meta):
            continue
        with open(meta, 'w', encoding='utf-8', newline='\n') as fh:
            fh.write(meta_text(rel, ext))
        print('wrote    ' + os.path.relpath(meta, ROOT))
    if not missing:
        print('nothing to write: %d script/data assets already have a .meta' % len(wanted()))
    return 0


if __name__ == '__main__':
    sys.exit(main())
