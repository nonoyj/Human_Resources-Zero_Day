#!/usr/bin/env python3
"""HR//0D -- write the Unity import settings for the RUNTIME art mirror.

WHY THIS FILE EXISTS (BUG-045, BUG-046)

Unity's import settings for an asset live in `<asset>.meta`. When the file is missing, Unity generates it
with its DEFAULTS on import, and the defaults are wrong for this game in two separate ways:

  * A PNG's default textureType is **Default**, not **Sprite**. `Resources.Load<Sprite>(...)` then returns
    null and every sprite in the game is invisible -- with no error at all.
  * Read/Write Enabled is **off** by default, so any `GetPixels32()` throws.

Committing the .meta files is the only way a fresh clone imports the art correctly, because Unity never runs
python and the import settings are not in the commit otherwise. That is the same lesson as BUG-044
(`Resources/Art` was gitignored) and BUG-045 (no atlas .meta): **a build input that lives in an uncommitted
file is not a build input.**

    python tools/art/write_unity_metas.py          # write missing .meta, and REPAIR stale slices
    python tools/art/write_unity_metas.py --check  # report only, exit 1 if anything needs writing

BUG-075 (2026-11-28): THE STALE SLICE. v118 resized menu/monitor_stack.png (112x96 -> 76x66) and
menu/window.png (104x132 -> 88x160). The PNGs were regenerated, the .meta files were NOT, and Unity then
tried to build the OLD sub-sprite rects on the NEW texture:

    "monitor_stack_0 not generated because the rect lies (partially) outside of texture"

Two separate causes, and both had to be fixed here:

  * the MIRROR metas (Assets/Resources/Art/Kit) are now rewritten whenever the PNG's size no longer matches
    the size the meta implies -- the meta does not store the size, so the size is recorded in this script's
    own table (art/kit/unity_sprites.json is the manifest, and Unity's slicing is per-file);
  * the SOURCE folder (Assets/Art/Kit) had NO committed .meta files at all, so on any machine that had
    imported the art once, Unity kept .meta files on disk that matched the OLD sizes and the old slicing.
    Every published PNG now gets a .meta in the source folder as well, and one that disagrees is replaced.

The guid is derived from the asset's repo path, so re-running this never churns the repository and never
breaks a reference that Unity has already resolved.
"""
from __future__ import annotations

import argparse
import json
import os
import sys
import uuid

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
MIRROR = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Art', 'Kit')
SOURCE = os.path.join(ROOT, 'unity', 'Assets', 'Art', 'Kit')       # where publish_to_unity.py copies the kit

# Font atlases are read pixel-by-pixel by the runtime, so they are NOT sprites and must stay readable.
# Assets the game reads PIXELS from, not just draws. SweepView composites a floor's room art into the
# walk's page texture, so those three have to be Read/Write Enabled or the walk shows text over a flat
# fill (2026-11-27). The glyph atlas has always needed it.
READABLE = (
    'fonts/monitor_font_5x7.png',
    # THE WALK'S FLOORS -- THE WHOLE FOLDER, NOT A LIST OF NAMES (v130.68, BUG-241).
    #
    # In v130.67 I added the records room and the server room and named only the three old floors here, so
    # `Art/Kit` (authoring) got `isReadable: 1` from somewhere else while `Resources/Art/Kit` (the copy Unity
    # actually loads) did not. The player's console, on the round that shipped it:
    #
    #   SweepView: floor art is not Read/Write Enabled, so the walk cannot use it.
    #
    # -- and the walk's floors were blank. The comment below in this same file already says exactly this
    # about the MENU: a hand-kept list drifts. So the sweep is not a list any more: every 480x270 room the
    # painter draws is a floor the walk blits, and a sixth floor will be readable the day it is drawn.
    'sweep/',
    # THE FRONT DOOR'S ROOM (v119.4, BUG-082). MenuView does not DRAW these eight sprites -- it BLITS them
    # into one 480x270 buffer with GetPixels32, lights that buffer, and draws the result. Read/Write off
    # means GetPixels32 throws, MenuView swallows the throw, and the room comes up empty: the menu's text
    # floating in the middle of the desk scene, which is exactly the screenshot the player sent.
    # Keep this list and ArtKitImporter.MenuRoomSprites() and MenuLayout's blit order in step; a test
    # (ManifestBridgeTests.CheckTheMenuRoomIsReadable) fails if they drift apart.
    'Art/Kit/menu/shell.png',
    'Art/Kit/menu/window.png',
    'Art/Kit/menu/window_day.png',
    'Art/Kit/menu/window_dusk.png',
    'Art/Kit/menu/window_night.png',
    'Art/Kit/menu/monitor_stack.png',
    'Art/Kit/menu/crt.png',
    'Art/Kit/menu/server.png',
    'Art/Kit/menu/desk.png',
    'Art/Kit/menu/lamp.png',
    'Art/Kit/menu/glow.png',
    'Art/Kit/menu/lamp_glow.png',          # v130.11: the lamp's own halo, read by Glow() with GetPixels32
    'Art/Kit/menu/glow_lamp.png',
    'Art/Kit/menu/glow_tube.png',
    'Art/Kit/menu/glow_window.png',
    # THE DESK'S OWN ROOM (v120, request E). ScreenLight is the desk's monitor as a LIGHT: it captures the
    # room's pixels, projects the tube's pool down onto the desk, lifts the props that face the glass and
    # pushes the desk behind them down its ramp. Every one of those needs the room readable. Without it the
    # tube logs "the background is not readable" and the monitor stays a dark decal -- which is exactly what
    # the player reported. The three corruption stages are covered because RoomLighting swaps between them.
    'Art/Kit/backgrounds/office_L0.png',
    'Art/Kit/backgrounds/office_L1.png',
    'Art/Kit/backgrounds/office_L2.png',
    # The gameplay day/dusk/night stages are separate M0 paintings. RoomLighting swaps them while
    # ScreenLight re-bakes their pixels, so each source must remain readable in both import roots.
    'Art/Kit/backgrounds/office_M0_day.png',
    'Art/Kit/backgrounds/office_M0_dusk.png',
    'Art/Kit/backgrounds/office_M0_night.png',
    'Art/Kit/desk/desk_foreground.png',
    # THE THREE THE WARNING WAS ABOUT (v127, the player's console). ScreenLight lights EVERY layer of the
    # layout, and the log said so out loud on the player's machine:
    #
    #   [HR//0D] ScreenLight cannot read 'monitor', so the tube will not light it.
    #   [HR//0D] ScreenLight cannot read 'monitor_stand', ...
    #   [HR//0D] ScreenLight cannot read 'document', ...
    #
    # The desk's props were never on this list: only the room and the desk's front lip were. So the tube lit
    # the ROOM and could not touch the monitor, its arm or the papers on it -- the desk under the glass stayed
    # dark while the wall behind it brightened, which is exactly what the player described, three rounds
    # running, as "it lights the back, not the desk". The rule this round: EVERY sprite the desk layout names
    # is a sprite a light pass will want to read, so the list is checked against the layout by a test
    # (ManifestBridgeTests.CheckEveryDeskLayerIsReadable) instead of being maintained by hope.
    'Art/Kit/desk/monitor_small.png',
    'Art/Kit/desk/monitor_M.png',
    'Art/Kit/desk/monitor_stand.png',
    'Art/Kit/desk/monitor_stand_M.png',
    'Art/Kit/desk/document_small.png',
    'Art/Kit/desk/foreground_M.png',
    'Art/Kit/backgrounds/office_M0.png',
    # the desk's props, painted this round (v127): the coffee, the keyboard, the mouse, the clipboard, the
    # junk under the desk. All of them sit in the tube's pool, so all of them must be readable.
    'Art/Kit/desk/props_coffee.png',
    'Art/Kit/desk/props_keyboard.png',
    'Art/Kit/desk/props_mouse.png',
    'Art/Kit/desk/props_clipboard.png',
    'Art/Kit/desk/props_junk.png',
    'Art/Kit/desk/props_papers.png',
    # the slab (v127): the wood surface is its own layer now, and it is the surface the tube's light lands
    # ON -- the exact sprite the player's "it lights the back, not the desk" complaint was about.
    'Art/Kit/desk/desk_slab_M.png',
    'Art/Kit/desk/props_desk_M.png',
    # monitor_M was redrawn 200x143 from the menu's CRT (v128)
    'Art/Kit/desk/monitor_M.png',
    # the lamp (v130): a second light source standing on the desk. The tube's pass walks every static layer
    # of the layout, so a lamp in the layout must be readable or the pass silently skips it.
    'Art/Kit/desk/lamp_M.png',
)


def unity_guid(asset_rel_path: str) -> str:
    """Stable, deterministic: the same asset always gets the same guid."""
    return uuid.uuid5(uuid.NAMESPACE_URL, 'hr0d/' + asset_rel_path.replace('\\', '/')).hex


# WHY textureCompression: 0 IS ON EVERY META (v130.13, BUG-092)
#     Unity's TextureImporterCompression enum is 0 = Uncompressed, 1 = Compressed, 2 = CompressedHQ,
#     3 = CompressedLQ, and THAT KEY is what the importer reads. It was absent from all 373 PNG metas
#     while `textureFormat: 1` (RGBA32) sat next to it looking like it said the same thing. It does not:
#     with the key absent Unity falls back to the default, and block compression (DXT/BC) palettises --
#     every colour in a 4x4 block is mapped onto a small set of endpoints. A FLAT quad keeps its exact RGB;
#     a DITHERED surface comes back a few units off on every channel.
#     The room's desk art is dithered almost everywhere, so the mug, the papers and the wood lost their
#     exact palette colours, and the light -- which moves a pixel only when its RGB is EXACTLY a palette
#     step -- silently stopped being able to light them. The keyboard's keys are flat blocks, so they
#     survived, which is exactly what the player's console line reported:
#         Objects: mug (no ink of its own reached), keyboard 100% of 1010 px, papers (no ink reached)
#     Do not "simplify" this away: textureFormat is the storage format, textureCompression is the decision.
def slice_block(rects) -> tuple:
    """
    The `sprites:` list and the `internalIDToNameTable` for a Multiple-mode sheet, or ('[]', '[]') when the
    texture is a Single sprite.

    WHY THIS EXISTS (BUG-151). The manifest says 14 applicant strips are `spriteMode: Multiple` with four
    192x216 rects, and DeskSceneBuilder loads them with Resources.LoadAll<Sprite>(path) + [0]. But every meta
    this writer produced said `spriteMode: 1` with `sprites: []`, so Unity imported those strips as ONE
    768x216 sprite with no slices. LoadAll then returned either nothing (the player's black Game view:
    "sprite not found at Resources/Art/Kit/applicants/app_human_solid_a_192x216") or one whole-strip sprite.
    The gate could not catch it because a Single sprite is a legal, loading, drawable sprite -- it is just the
    wrong one, and nothing was comparing the meta against the manifest.

    Only the SCRIPTED path can name an asset: nothing outside the editor can invent a fileID, so the ids are
    derived from the slice index (21300000 + n) and the name table maps them back.
    """
    if not rects:
        return '[]', '[]'
    ids = [(21300000 + i, r['name']) for i, r in enumerate(rects)]
    table = '\n'.join(
        '  - first:\n      {0}: {1}\n    second: {2}'.format(i, 21300000 + i, n) for i, n in ids)
    rows = []
    for i, r in enumerate(rects):
        x, y, w, h = r['rect']
        rows.append(
            '    - serializedVersion: 2\n'
            '      name: {name}\n'
            '      rect:\n        serializedVersion: 2\n        x: {x}\n        y: {y}\n'
            '        width: {w}\n        height: {h}\n'
            '      alignment: 0\n'
            '      pivot: {{x: 0.5, y: 0.5}}\n'
            '      border: {{x: 0, y: 0, z: 0, w: 0}}\n'
            '      outline: []\n'
            '      physicsShape: []\n'
            '      tessellationDetail: 0\n'
            '      bones: []\n'
            '      spriteID: {sid}\n'
            '      internalID: {iid}\n'
            '      vertices: []\n'
            '      indices: []\n'
            '      edges: []\n'
            '      weights: []\n'.format(name=r['name'], x=x, y=y, w=w, h=h,
                                         sid=str(i + 1).zfill(32), iid=21300000 + i))
    return '\n' + ''.join(rows), '\n' + table


def sprite_meta(guid: str, ppu: int = 16, readable: bool = False, rects=None) -> str:
    sprites, table = slice_block(rects)
    mode = 2 if rects else 1
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: {table}
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
  isReadable: {1 if readable else 0}
  streamingMipmaps: 0
  wrapMode: 1
  filterMode: 0
  aniso: 1
  maxTextureSize: 2048
  textureCompression: 0
  textureFormat: 1
  compressionQuality: 50
  compressionLevel: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
  spriteMode: {mode}
  spriteExtrude: 0
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spritePixelsToUnits: {ppu}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  spriteSheet:
    serializedVersion: 2
    sprites: {sprites}
    outline: []
    physicsShape: []
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def texture_meta(guid: str) -> str:
    """Plain Texture2D, readable -- the glyph atlases."""
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 1
  streamingMipmaps: 0
  wrapMode: 1
  filterMode: 0
  aniso: 1
  maxTextureSize: 2048
  textureCompression: 0
  textureFormat: 1
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
  spriteMode: 0
  spritePixelsToUnits: 16
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 0
  textureShape: 1
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def audio_meta(guid: str) -> str:
    """Import settings for a generated sound (v105).

    Unity's defaults for a WAV are actually close to right, but three of them are wrong for sounds that are
    played dozens of times a session on a phone:
        * forceToMono     -- leave OFF: the files are already mono; forcing adds nothing and can re-encode
        * loadType        -- DecompressOnLoad for short cues (a stamp must not decompress at the moment the
                             player presses A), Streaming for the two long beds
        * preloadAudioData-- ON: the cue has to be in memory before the first press, not after it
    Compression is PCM, so the file plays as generated: no Vorbis smearing on a 50 ms transient.
    """
    return f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 24000
    compressionFormat: 1
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def expected_sizes() -> dict:
    """
    path (relative to art/kit) -> (width, height), read from the PNGs themselves. The meta does not record a
    size, so the ONLY durable way to know a meta is stale is to compare the sprite rects it declares against
    the texture it is attached to. Everything this project publishes is a Single sprite, so a meta with
    `spriteMode: 1` and an empty `sprites: []` is correct for ANY size -- and a meta with slices is stale by
    definition, because nothing in this repository generates slices for a menu sprite.
    """
    from pngcheck import read_rgba                    # no PIL needed, same as the art gate
    sizes = {}
    kit = os.path.join(ROOT, 'art', 'kit')
    for dirpath, _dirs, files in os.walk(kit):
        for name in files:
            if not name.endswith('.png'):
                continue
            full = os.path.join(dirpath, name)
            try:
                w, h, _px = read_rgba(full)
            except Exception:
                continue
            sizes[os.path.relpath(full, kit).replace('\\', '/')] = (w, h)
    return sizes


def stale_reason(meta_text: str, want_slices=None) -> str:
    """
    Why a .meta cannot be trusted, or '' when it is fine.

    v130.39, BUG-151: this used to demand Single for everything, which is how 14 applicant strips ended up
    imported as one 768x216 sprite with no slices while the manifest and the game wanted four. The rule is now
    "the meta has to agree with the MANIFEST": Multiple with N slices where the manifest says Multiple, Single
    everywhere else. `want_slices` is None for a file the manifest does not call Multiple.
    """
    mode = mode_of(meta_text)
    if want_slices:
        if mode != 2:
            return 'the manifest says Multiple and it is imported %s' % ('Single' if mode == 1 else 'mode %d' % mode)
        if slices_of(meta_text) != len(want_slices):
            return 'it has %d slices, the manifest names %d' % (slices_of(meta_text), len(want_slices))
    else:
        if mode != 1:
            return 'SpriteMode is %d, not Single' % mode
        if 'sprites:\n    - ' in meta_text:
            return 'it declares sub-sprite slices the manifest does not have'
    if 'textureType: 8' not in meta_text:
        return 'textureType is not Sprite'
    # v130.41, BUG-155. `textureCompression: 0` is the TOP-LEVEL default and Unity 6 ignores it for a sprite:
    # the per-platform list is what ships. Without an override there, the player's editor block-compresses
    # every sprite, the dither drifts off the palette, and the light -- which is an EXACT rgb lookup -- skips
    # every pixel it drifted on. This is the difference between a gate that reads a file and a gate that
    # knows what the importer does with it.
    if 'platformSettings:' not in meta_text:
        return 'no per-platform override: Unity will block-compress it (textureCompression: 0 alone is not enough)'
    return ''


def is_atlas(rel: str) -> bool:
    """The glyph atlas is the one readable asset that is NOT a sprite -- the runtime reads it as a Texture2D."""
    return 'fonts/monitor_font_5x7' in rel


def readable_meta(guid: str, rel: str, rects=None) -> str:
    """
    A readable asset that is still a SPRITE (v119.4, BUG-082). The game blits these with GetPixels32, but it
    may also draw them as sprites -- so the readable flag is ADDED to the sprite import settings rather than
    replacing them with a plain Texture import. Only the glyph atlas is a non-sprite.
    """
    return texture_meta(guid) if is_atlas(rel) else sprite_meta(guid, readable=True, rects=rects)


def repair(rel_under_assets: str, meta_path: str, readable: bool, dry: bool, want_slices=None) -> str:
    """Rewrite one .meta if it is stale. Returns a short label, or '' when nothing was needed."""
    text = open(meta_path, encoding='utf-8').read()
    if readable:
        # Readability is the requirement, and a readable sprite is still a sprite: the only thing that can be
        # wrong with a readable asset is that it is not readable (or that it was flattened to a plain texture
        # by an earlier run of this script -- which is a real bug, so it is repaired too).
        #
        # v130.41, BUG-155: AND "READABLE" IS NOT "CORRECT". This branch returned early for any readable
        # sprite, which is why 36 readable metas -- the whole room, the sweep art, the atlas -- kept shipping
        # without a per-platform override and arrived in the player's editor block-compressed. Readable is one
        # requirement; uncompressed is the other; this now requires both.
        if 'platformSettings:' not in text:
            if dry:
                return 'no per-platform override: Unity will block-compress it'
            guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')]
            guid = guid[0] if guid else unity_guid(rel_under_assets)
            with open(meta_path, 'w', encoding='utf-8') as fh:
                fh.write(readable_meta(guid, rel_under_assets, want_slices))
            return 'no per-platform override: Unity will block-compress it'
        if is_atlas(rel_under_assets):
            if ('isReadable: 1' in text and 'textureType: 0' in text and
                    'spriteMode: 0' in text and 'platformSettings:' in text):
                return ''
            why = 'the glyph atlas must remain a readable Texture2D'
        else:
            why = stale_reason(text, want_slices)
            if 'isReadable: 1' in text and not why:
                return ''
            if 'isReadable: 1' not in text and not why:
                why = 'not readable, but the game reads its pixels'
        if dry:
            return why
        guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')]
        guid = guid[0] if guid else unity_guid(rel_under_assets)
        with open(meta_path, 'w', encoding='utf-8') as fh:
            fh.write(readable_meta(guid, rel_under_assets, want_slices))
        return why
    why = stale_reason(text, want_slices)
    if not why:
        return ''
    if dry:
        return why
    guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')]
    guid = guid[0] if guid else unity_guid(rel_under_assets)
    with open(meta_path, 'w', encoding='utf-8') as fh:
        fh.write(sprite_meta(guid, readable=('isReadable: 1' in text), rects=want_slices))
    return why


def script_metas(dry: bool) -> list:
    """A .cs under Assets with no committed .meta gets one, with a STABLE guid (v130.69, BUG-243).

    WHY: `RepoShapeTests.EverySourceFileUnderAssetsHasAMeta` fails the build when a new source file ships
    without its .meta, and it caught PuzzleRules.cs the round it was written -- which is the gate working. But
    nothing in the toolchain MADE the file, so the only way to satisfy it was to hand-write a 12-line YAML file
    with a guid invented at the keyboard, which is how two machines end up with two different projects.

    Same rule as the PNGs, one line down: the guid is uuid5 of the asset's path, so it is the same everywhere and
    on every machine, and re-running this never changes an existing one.
    """
    notes = []
    assets = os.path.join(ROOT, 'unity', 'Assets')
    if not os.path.isdir(assets):
        return notes
    for dirpath, dirs, files in os.walk(assets):
        dirs[:] = [d for d in sorted(dirs) if not d.startswith('.')]
        for name in sorted(files):
            if not name.endswith('.cs'):
                continue
            path = os.path.join(dirpath, name)
            meta_path = path + '.meta'
            if os.path.isfile(meta_path):
                continue
            rel = os.path.relpath(path, os.path.join(ROOT, 'unity')).replace('\\', '/')
            notes.append(('MISSING  ' if dry else 'wrote    ') + rel + '  (.cs with no .meta)')
            if dry:
                continue
            with open(meta_path, 'w', encoding='utf-8') as fh:
                fh.write(SCRIPT_META % unity_guid(rel))
    return notes


SCRIPT_META = """fileFormatVersion: 2
guid: %s
MonoImporter:
  externalObjects: {}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def source_metas(dry: bool) -> list:
    """
    The SOURCE folder (Assets/Art/Kit) is what the player's Unity has imported since round 1. It had no
    committed metas, which is why the stale slices survived an install: Unity kept the ones it made itself.
    Every published PNG now gets a meta here too, and a stale one is replaced.

    v130.41, BUG-156: a .meta with NO asset beside it. The source folder carried metas for menu/glow_lamp,
    glow_tube and glow_window while the PNGs themselves exist only in the runtime mirror. Unity treats an
    orphan .meta as a deleted asset with a pending import and re-emits it, and this script's own gate could
    not see it because it walked PNGs and looked for THEIR metas, never metas and looked for THEIR PNGs.
    """
    notes = []
    if not os.path.isdir(SOURCE):
        return notes
    for dirpath, _dirs, files in os.walk(SOURCE):
        for name in sorted(files):
            if not name.endswith('.png.meta'):
                continue
            png = os.path.join(dirpath, name[:-5])
            if os.path.isfile(png):
                continue
            rel = os.path.relpath(os.path.join(dirpath, name), os.path.join(ROOT, 'unity')).replace('\\', '/')
            notes.append(('orphan   ' if dry else 'removed  ') + rel + '  (no PNG beside it)')
            if not dry:
                os.remove(os.path.join(dirpath, name))
    for dirpath, _dirs, files in os.walk(SOURCE):
        for name in sorted(files):
            if not name.endswith('.png'):
                continue
            path = os.path.join(dirpath, name)
            meta_path = path + '.meta'
            rel = os.path.relpath(path, os.path.join(ROOT, 'unity')).replace('\\', '/')
            if not os.path.isfile(meta_path):
                notes.append(('missing  ' if dry else 'wrote    ') + rel)
                if not dry:
                    with open(meta_path, 'w', encoding='utf-8') as fh:
                        fh.write(readable_meta(unity_guid(rel), rel))
                continue
            # BUG-082: the authoring copy gets the SAME Read/Write setting as the mirror. The game only ever
            # loads Assets/Resources, but two copies of one asset that disagree about a hard requirement is
            # how BUG-075 happened -- and ArtKitImporter now sets both, so the committed metas must match.
            want = manifest_slices().get(rel)
            why = repair(rel, meta_path, any(rel.endswith(r) for r in READABLE), dry, want)
            if why:
                notes.append(('stale    ' if dry else 'repaired ') + rel + '  (' + why + ')')
    return notes



# The TWO trees the mirror/source pair does not cover (v130.41, BUG-155):
#   unity/Assets/Resources/fonts  -- the copy the runtime loads as Resources/fonts/monitor_font_5x7
#   art/kit                       -- the repo's authoring copy of the same atlas
# Both shipped a meta with no platform override, so Unity compressed the glyph atlas and the CRT read its
# own letters through a filter. Small trees, and they were invisible because nothing walked them.
EXTRA_TREES = (
    os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'fonts'),
    os.path.join(ROOT, 'art', 'kit', 'fonts'),
)


def extra_metas(dry: bool) -> list:
    """Walk the two small trees above and give every PNG a meta that pins it uncompressed and readable."""
    notes = []
    for tree in EXTRA_TREES:
        if not os.path.isdir(tree):
            continue
        for name in sorted(os.listdir(tree)):
            if not name.endswith('.png'):
                continue
            path = os.path.join(tree, name)
            meta_path = path + '.meta'
            want = texture_meta(unity_guid(os.path.relpath(path, ROOT).replace('\\', '/')))
            if os.path.isfile(meta_path):
                text = open(meta_path, encoding='utf-8').read()
                if 'platformSettings:' in text and 'isReadable: 1' in text:
                    continue
                why = 'no per-platform override / not readable'
            else:
                text, why = '', 'no .meta at all'
            if dry:
                notes.append('missing  ' + os.path.relpath(path, ROOT) + '  (' + why + ')')
                continue
            guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')]
            if not guid:
                open(meta_path, 'w', encoding='utf-8').write(want)
            else:
                rebuilt = want.replace(unity_guid(os.path.relpath(path, ROOT).replace('\\', '/')), guid[0])
                open(meta_path, 'w', encoding='utf-8').write(rebuilt)
            notes.append('repaired ' + os.path.relpath(path, ROOT) + '  (' + why + ')')
    return notes


def manifest_slices() -> dict:
    """
    rel path under unity/ -> the four rects the manifest declares for it, for the sheets that ARE Multiple.
    Read from the MANIFEST, not from a list here: the manifest is what the game loads by, so it is the thing
    the meta has to agree with (BUG-151).
    """
    out = {}
    man = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'unity_sprites.json')
    if not os.path.isfile(man):
        return out
    try:
        data = json.load(open(man, encoding='utf-8'))
    except Exception:
        return out
    for e in data.get('sprites', []):
        if e.get('spriteMode') != 'Multiple':
            continue
        rects = [r for r in (e.get('sprites') or []) if r.get('rect')]
        if len(rects) < 2:
            continue
        ap = e.get('assetPath') or ''
        # key by BOTH copies: the source tree (Assets/Art/Kit/...) and the runtime mirror
        # (Assets/Resources/Art/Kit/...). They are two files of one asset and must agree.
        out[ap] = rects
        out['Assets/Resources/' + ap.replace('Assets/', '', 1)] = rects
    return out


def mode_of(meta_text: str) -> int:
    for line in meta_text.splitlines():
        t = line.strip()
        if t.startswith('spriteMode:'):
            try:
                return int(t.split(':', 1)[1])
            except ValueError:
                return -1
    return -1


def slices_of(meta_text: str) -> int:
    """How many named slices this meta declares."""
    n = 0
    for line in meta_text.splitlines():
        if line.strip().startswith('- serializedVersion:') and line.startswith('    - '):
            n += 1
    return n


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument('--check', action='store_true')
    args = ap.parse_args()

    if not os.path.isdir(MIRROR):
        print('FAIL: %s does not exist -- run tools/art/publish_to_unity.py first' % MIRROR)
        return 1

    repair_notes = source_metas(args.check) + extra_metas(args.check) + script_metas(args.check)
    for n in repair_notes[:12]:
        print('   ', n)
    if repair_notes and not args.check:
        print('    repaired/wrote %d source .meta file(s)' % len(repair_notes))

    want_slices = manifest_slices()
    resliced = []
    written, missing, already, fixed_readable, pinned = 0, [], 0, 0, 0
    for dirpath, _dirs, files in os.walk(MIRROR):
        for name in sorted(files):
            if name.endswith('.wav'):
                path = os.path.join(dirpath, name)
                rel = os.path.relpath(path, os.path.join(ROOT, 'unity')).replace('\\', '/')
                meta_path = path + '.meta'
                if os.path.isfile(meta_path):
                    already += 1
                    continue
                # BUG-240: `missing` means "there is a problem", and it is what decides the exit code. A .meta
                # this run just WROTE is not a problem -- but it used to be counted as one, so every delivery
                # that added art printed "FAIL write_unity_metas.py" while having done its job. Found 2026-11-25
                # when the two new sweep floors were published and the gate went red for no reason at all.
                if args.check:
                    missing.append(rel)
                    continue
                with open(meta_path, 'w', encoding='utf-8') as fh:
                    fh.write(audio_meta(unity_guid(rel)))
                written += 1
                continue
            if not name.endswith('.png'):
                continue
            path = os.path.join(dirpath, name)
            rel = os.path.relpath(path, os.path.join(ROOT, 'unity')).replace('\\', '/')
            meta_path = path + '.meta'
            # A READABLE ENTRY IS EITHER A FILE OR A FOLDER, and the difference is the trailing slash. The
            # first version of the folder rule was `rel.endswith('sweep/')`, which can never be true of a
            # '.png' -- it would have looked right and changed nothing, which is the failure mode this whole
            # bug is about. So a folder entry matches when the path CONTAINS '/<folder>/'.
            is_readable = False
            for _r in READABLE:
                if _r.endswith('/'):
                    if ('/' + _r) in rel.replace('\\', '/'):
                        is_readable = True
                        break
                elif rel.endswith(_r):
                    is_readable = True
                    break
            if os.path.isfile(meta_path):
                already += 1
                text = open(meta_path, encoding='utf-8').read()
                # BUG-151: a strip the manifest says is Multiple MUST be imported as Multiple with its
                # rects. A Single import loads as one 768x216 sprite with no slices, and the game asks
                # Resources.LoadAll for the slices -- which is his black Game view.
                want = want_slices.get(rel)
                # BUG-155: `textureCompression: 0` at the top of the meta is the DEFAULT, not the setting.
                # Unity 6 ships the per-platform list (format -1 = automatic -> block-compressed), so every
                # sprite the player's editor imported got squashed and the light's exact-rgb lookup stopped
                # finding the palette. One branch, before every other case, so nothing can route around it.
                if 'platformSettings:' not in text:
                    if args.check:
                        missing.append(rel + ' (no per-platform override -- Unity will block-compress it)')
                        continue
                    guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')][0]
                    with open(meta_path, 'w', encoding='utf-8') as fh:
                        fh.write(readable_meta(guid, rel) if is_readable
                                 else sprite_meta(guid, readable=('isReadable: 1' in text), rects=want))
                    pinned += 1
                    continue
                if is_readable and not is_atlas(rel):
                    expected_mode = 2 if want else 1
                    sprite_mode_ok = mode_of(text) == expected_mode
                    slices_ok = not want or slices_of(text) == len(want)
                    sprite_import_ok = 'textureType: 8' in text and sprite_mode_ok and slices_ok
                    if 'isReadable: 1' not in text or not sprite_import_ok:
                        why = ('not readable' if 'isReadable: 1' not in text else
                               'not imported as the manifest Sprite (%s)' %
                               ('Multiple with %d slices' % len(want) if want else 'Single'))
                        if args.check:
                            missing.append(rel + ' (' + why + ')')
                            continue
                        guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')][0]
                        with open(meta_path, 'w', encoding='utf-8') as fh:
                            fh.write(readable_meta(guid, rel, want))
                        fixed_readable += 1
                        continue
                if want:
                    # ...and the platform override, or Unity block-compresses the sheet (BUG-155).
                    if mode_of(text) == 2 and slices_of(text) == len(want) and 'platformSettings:' in text:
                        continue
                    if args.check:
                        missing.append('%s (imported as %s, needs Multiple with %d slice(s))'
                                       % (rel, 'Single' if mode_of(text) == 1 else 'mode %d' % mode_of(text), len(want)))
                        continue
                    guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')][0]
                    with open(meta_path, 'w', encoding='utf-8') as fh:
                        fh.write(sprite_meta(guid, readable=False, rects=want))
                    resliced.append(rel)
                    continue
                if (is_readable and 'isReadable: 1' in text and 'platformSettings:' in text
                        and (is_atlas(rel) or 'spriteMode: 1' in text)):
                    continue                    # readable sprite, and pinned uncompressed: nothing to do
                if stale_reason(text) and not (is_readable and 'isReadable: 1' in text):
                    why = stale_reason(text)
                    if args.check:
                        missing.append(rel + ' (' + why + ')')
                        continue
                    guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')][0]
                    with open(meta_path, 'w', encoding='utf-8') as fh:
                        fh.write(readable_meta(guid, rel))
                    fixed_readable += 1
                    continue
                if is_readable and 'isReadable: 1' not in text:
                    if args.check:
                        missing.append(rel + ' (not readable -- the game needs its pixels)')
                        continue
                    # sprite meta -> readable sprite meta, keeping the guid so nothing re-imports
                    guid = [l.split(':', 1)[1].strip() for l in text.splitlines() if l.startswith('guid:')][0]
                    open(meta_path, 'w', encoding='utf-8').write(sprite_meta(guid, readable=True))
                    fixed_readable += 1
                continue
            if args.check:                                  # BUG-240, the same false failure for a new PNG
                missing.append(rel)
                continue
            with open(meta_path, 'w', encoding='utf-8') as fh:
                fh.write(readable_meta(unity_guid(rel), rel, want) if is_readable else
                         sprite_meta(unity_guid(rel), rects=want))
            written += 1

    if pinned:
        print('%d .meta file(s) pinned uncompressed per platform (textureCompression: 0 alone is not enough)'
              % pinned)
    if fixed_readable:
        print('made %d existing sprite(s) readable for in-game compositing' % fixed_readable)
    if resliced:
        print('%d strip(s) declared Multiple with the manifest\'s own rects (they were imported as Single)'
              % len(resliced))
        for r in resliced[:4]:
            print('   ', r)

    if args.check:
        if repair_notes:
            missing.extend(n for n in repair_notes)
        if missing:
            print('FAIL: %d asset(s) have no usable .meta -- Unity would import them with the wrong '
                  'settings (no sprite, not readable):' % len(missing))
            for m in missing[:10]:
                print('   ', m)
            print('  run: python tools/art/write_unity_metas.py')
            return 1
        print('PASS: all %d runtime images have import settings' % already)
        return 0

    print('written %d, already present %d, problems %d' % (written, already, len(missing)))
    if missing:
        for m in missing[:10]:
            print('   ', m)
        return 1
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
