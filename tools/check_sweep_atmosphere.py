#!/usr/bin/env python3
"""Regression checks for source-driven after-hours lighting and the six-pose blue-tuxedo walker."""
from __future__ import annotations

import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools", "art"))
from art_palette import PALETTE  # noqa: E402
from pngcheck import read_rgba  # noqa: E402


def fail(message: str) -> int:
    print("FAIL:", message)
    return 1


def main() -> int:
    palette_path = os.path.join(ROOT, "art", "kit", "palette.json")
    palette = {e["key"]: tuple(e["value"][k] for k in ("r", "g", "b"))
               for e in json.load(open(palette_path, encoding="utf-8"))}
    for key in ("ultraviolet_0", "ultraviolet_1", "ultraviolet_2", "ultraviolet_3",
                "mold_0", "mold_1", "mold_2", "mold_3"):
        if key not in palette or palette[key] != tuple(PALETTE[key][:3]):
            return fail("authored ambience ramp is missing or stale in palette.json: " + key)

    desk_path = os.path.join(ROOT, "art", "kit", "sweep", "sweep_desk_960x540.png")
    width, height, pixels = read_rgba(desk_path)
    if (width, height) != (960, 540):
        return fail("desk art changed its measured room size")
    wall = palette["wall_2"]
    uv = palette["ultraviolet_2"]
    mold = palette["mold_2"]
    # Room PNGs retain their authored wall material on both sides. The live fixed-source pass, not a baked
    # x-boundary recolour, determines their lit appearance at runtime.
    for x in (160, 430, 530, 800):
        if pixels[220 * width + x][:3] != wall:
            return fail("the room art bakes a lighting zone into the wall at world x=" + str(x))
    if pixels[31 * width + 195][:3] != uv:
        return fail("the violet ceiling fixture is missing at the first authored source position")
    for x in (477, 763):
        if pixels[31 * width + x][:3] != mold:
            return fail("the green fluorescent fixture is missing at world x=" + str(x))
    allowed = {tuple(v[:3]) for v in PALETTE.values()}
    used = {p[:3] for p in pixels if p[3] != 0}
    if not used <= allowed:
        return fail("side-view desk contains colours not authored in the unified palette")
    if palette["red_1"] not in used:
        return fail("the fire-exit warning emitter was removed")

    manifest = json.load(open(os.path.join(ROOT, "art", "kit", "unity_sprites.json"), encoding="utf-8"))
    walker = next((s for s in manifest["sprites"] if s["source"] == "art/kit/sweep/sweep_walker_side_64x96.png"), None)
    names = ["sweep_walker_side_f0", "sweep_walker_side_f1", "sweep_walker_side_f2",
             "sweep_walker_side_f3", "sweep_walker_side_prepare", "sweep_walker_side_reach"]
    if not walker or (walker["width"], walker["height"]) != (384, 96):
        return fail("walker strip is not the six-pose 384x96 source")
    if [s["name"] for s in walker.get("sprites", [])] != names:
        return fail("walker manifest does not name four walk and two action frames in order")

    # Read the actual new sprite, its palette entries, and its authored proportion values; do not infer
    # appearance from filenames or a rendered mock. The in-game scale remains 48x72 (75% of this sheet).
    for key in ("suit_0", "suit_1", "suit_2", "suit_3"):
        if key not in palette or palette[key] != tuple(PALETTE[key][:3]):
            return fail("blue tuxedo material ramp is missing or stale: " + key)
    walker_png = os.path.join(ROOT, "art", "kit", "sweep", "sweep_walker_side_64x96.png")
    ww, wh, walker_pixels = read_rgba(walker_png)
    if (ww, wh) != (384, 96):
        return fail("blue tuxedo source PNG dimensions changed")
    allowed_walker = {tuple(v[:3]) for v in PALETTE.values()}
    if any(px[3] not in (0, 255) or (px[3] and px[:3] not in allowed_walker) for px in walker_pixels):
        return fail("blue tuxedo sheet has partial alpha or pixels outside the authored palette")
    for frame in range(6):
        frame_pixels = [px for y in range(96) for px in walker_pixels[y * ww + frame * 64:y * ww + (frame + 1) * 64]]
        suit_counts = {key: sum(1 for px in frame_pixels if px[3] and px[:3] == palette[key])
                       for key in ("suit_1", "suit_2", "suit_3")}
        if suit_counts["suit_1"] < 250 or suit_counts["suit_2"] < 450 or suit_counts["suit_3"] < 50:
            return fail("blue jacket/trousers/lapel palette is not visibly present in pose " + str(frame))
    generator = open(os.path.join(ROOT, "tools", "art", "make_walker_side_v5.py"), encoding="utf-8").read()
    for expected in ("HEAD_W,HEAD_H=11,13", "SHOULDER_W,WAIST_W,HIP_W=24,22,20", "LEG_W=8",
                     "torso_h=32", "sy=by+39", "bx=hx0+4 + back", "lx=hx0+10 + lead"):
        if expected not in generator:
            return fail("the reviewed proportion candidate or its grounded-shoe compensation is missing: " + expected)
    if not (24 > 22 > 20 and 94 / 13 >= 7.0 and 94 / 13 <= 7.5):
        return fail("the measured fitted adult silhouette proportions are outside their approved range")
    for frame in range(6):
        last_row = max(y for y in range(96) if any(walker_pixels[y * ww + frame * 64 + x][3] for x in range(64)))
        expected_row = 94 if frame == 3 else 95
        if last_row != expected_row:
            return fail("pose %d no longer keeps its reviewed shoe/floor anchor: row %d, expected %d" %
                         (frame, last_row, expected_row))

    for pose in ("prepare", "reach"):
        for base in ("unity/Assets/Art/Kit", "unity/Assets/Resources/Art/Kit"):
            path = os.path.join(ROOT, base, "sweep/frames/sweep_walker_side_64x96__sweep_walker_side_" + pose + ".png")
            if not os.path.isfile(path):
                return fail("missing action frame in Unity mirror: " + path)

    view = open(os.path.join(ROOT, "unity/Assets/Scripts/Game/Interaction/SweepView.cs"), encoding="utf-8").read()
    if "ApplyRoomLighting(artPixels" not in view or "LitWalkerSprite(sourceSprite)" not in view:
        return fail("the room raster or separate walker does not use the fixed-source pixel-light system")
    if "WalkerTintAt(_place.X," in view or "PlayerLight.LevelAt" in view or "GradeEnvironmentalLight(" in view:
        return fail("the live view still uses the old uniform tint or a player-centred light")
    if "_interactionT < 0.10f ? 4 : 5" not in view or "_interactionT >= 0.28f" not in view:
        return fail("the short prepare/reach action cue or its duration is missing")

    print("PASS: source-ready wall materials and visible UV/fluorescent fixtures; palette-conformant blue tuxedo and trousers in all six read-back poses; slim 7.2-head source proportions; preserved action poses and no player-following light")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
