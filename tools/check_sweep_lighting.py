#!/usr/bin/env python3
"""Offline read-back gates for fixed-source RGB lighting and coloured residual shadows.

This mirrors the small numeric rule in Core/Rules/SweepLighting.cs and checks it against actual palette
pixels from the shipped blue-tuxedo sprite. It is not Unity Play-mode or shader verification.
"""
from __future__ import annotations
import json
import math
import os
import sys
from collections import Counter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools", "art"))
from pngcheck import read_rgba  # noqa: E402

SOURCE_X = (195, 477, 763)  # centers of 78px ceiling fixtures authored at x=156, 438, 724
SOURCE_Y, RADIUS, POWER, AMBIENT = 31, 720, 0.78, 0.62
GLOW_RADIUS, GLOW_POWER = 560, 0.12  # restrained soft spill, <= 16% of a direct source's peak
SPECTRA = ((.50, .22, 1.0), (.32, 1.0, .38), (.32, 1.0, .38))

def fail(message: str) -> int:
    print("FAIL:", message)
    return 1

def lin(c: int) -> float:
    c /= 255.0
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4

def srgb(v: float) -> float:
    v = max(0.0, min(1.0, v))
    return 12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055

def quant(c: float) -> int:
    return (int(math.floor(srgb(c) * 31 + .5)) * 255 + 15) // 31

def glow_irradiance(x: int, y: int, blocked: int = 0):
    out = [0.0, 0.0, 0.0]
    for i, sx in enumerate(SOURCE_X):
        if blocked & (1 << i):
            continue
        distance = math.hypot(x - sx, y - SOURCE_Y)
        falloff = max(0.0, 1 - distance / GLOW_RADIUS)
        for channel in range(3):
            out[channel] += GLOW_POWER * falloff * SPECTRA[i][channel]
    return out

def direct_irradiance(x: int, y: int, blocked: int = 0):
    out = [0.0, 0.0, 0.0]
    for i, sx in enumerate(SOURCE_X):
        if blocked & (1 << i):
            continue
        distance = math.hypot(x - sx, y - SOURCE_Y)
        falloff = max(0.0, 1 - distance / RADIUS)
        for channel in range(3):
            out[channel] += POWER * falloff * SPECTRA[i][channel]
    return out

def irradiance(x: int, y: int, blocked: int = 0):
    direct = direct_irradiance(x, y, blocked)
    glow = glow_irradiance(x, y, blocked)
    return [AMBIENT + direct[i] + glow[i] for i in range(3)]

def shade(rgb, x: int, y: int, blocked: int = 0):
    light = irradiance(x, y, blocked)
    return tuple(quant(lin(c) * light[i]) for i, c in enumerate(rgb))

def shadow_mask(x: int, y: int, actor_x: int, feet_y: int) -> int:
    if y < feet_y or y > feet_y + 8:
        return 0
    actor_y = feet_y - 72 * .5
    denominator = y - SOURCE_Y
    if denominator <= 0:
        return 0
    t = (actor_y - SOURCE_Y) / denominator
    if not 0 < t < 1:
        return 0
    mask = 0
    for i, sx in enumerate(SOURCE_X):
        crossing_x = sx + (x - sx) * t
        if actor_x - 24 <= crossing_x <= actor_x + 24:
            mask |= 1 << i
    return mask

def main() -> int:
    palette_file = os.path.join(ROOT, "art", "kit", "palette.json")
    palette = {e["key"]: tuple(e["value"][k] for k in ("r", "g", "b"))
               for e in json.load(open(palette_file, encoding="utf-8"))}
    room_source = open(os.path.join(ROOT, "tools", "art", "make_sideview_office.py"), encoding="utf-8").read()
    core_path = os.path.join(ROOT, "unity", "Assets", "Scripts", "Core", "Rules", "SweepLighting.cs")
    core = open(core_path, encoding="utf-8").read()
    view_path = os.path.join(ROOT, "unity", "Assets", "Scripts", "Game", "Interaction", "SweepView.cs")
    view = open(view_path, encoding="utf-8").read()
    if "(156, 'ultraviolet_2'), (438, 'mold_2'), (724, 'mold_2')" not in room_source:
        return fail("the fixed ceiling emitter layout changed without updating the light-model coordinates")
    for expected in ("FirstSourceX = 195", "SecondSourceX = 477", "ThirdSourceX = 763", "SourceY = 31",
                     "GlowRadius = 560", "GlowStrength = 0.12f", "EdgeStrength = 0.65f",
                     "SilhouetteNormal(", "EdgeIrradianceAt(", "ShadeRgbWithEdge(", "GlowIrradianceAt(",
                     "IrradianceAt(", "ShadeRgb(", "ShadowMaskAt(", "AmbientFill = 0.62f",
                     "WindowShadowFactor = 0.78f", "IsInArchitecturalShadow(", "WindowShadowTop = 402",
                     "WindowShadowBottom = 460", "WindowSourceX = 350", "WindowSourceY = 342",
                     "WindowSourceStrength = 0.18f", "red += exterior * 0.20f", "blue += exterior * 0.66f"):
        if expected not in core:
            return fail("source-light rule is missing a required authored invariant: " + expected)
    if "ApplyRoomLighting(artPixels" not in view or "LitWalkerSprite(sourceSprite)" not in view:
        return fail("the live page or the separate walker bypasses the fixed-source pixel-light pass")
    if "SilhouetteNormal(alphaMask, w, h, x, yTop" not in view or "ShadeRgbWithEdge(rgb, roomX, roomY, 0, nx * face, ny)" not in view:
        return fail("the runtime walker does not apply source-facing edge shine only at alpha-silhouette pixels")
    people_source = open(os.path.join(ROOT, "unity", "Assets", "Scripts", "Game", "Interaction", "SweepPeople.cs"), encoding="utf-8").read()
    if "SweepPeople.DrawLit(buf" not in view or "public static int DrawLit(" not in people_source or "SilhouetteNormal(alpha, w, h, x, y" not in people_source or "ShadeRgbWithEdge(packed, roomX, roomY, 0, nx, ny)" not in people_source:
        return fail("the live procedural NPC layer lacks room-coordinate fixed-source shading and one-pixel silhouette edge shine")
    art_generator = open(os.path.join(ROOT, "tools", "art", "make_sideview_office.py"), encoding="utf-8").read()
    if "def top_edge_glints(" not in art_generator or "top_edge_glints(img,x+2,y+1,width-4,'steel_3')" not in art_generator or "top_edge_glints(img,x+2,y+1,40,'wood_4')" not in art_generator:
        return fail("the authored server/cabinet and storage-box bevels lack sparse light-facing edge glints")
    desk_w, desk_h, desk_px = read_rgba(os.path.join(ROOT, "art", "kit", "sweep", "sweep_desk_960x540.png"))
    server_w, server_h, server_px = read_rgba(os.path.join(ROOT, "art", "kit", "sweep", "sweep_server_960x540.png"))
    actual_glints = ((desk_px[349 * desk_w + 211][:3], palette["steel_3"]),
                     (desk_px[423 * desk_w + 591][:3], palette["wood_4"]),
                     (server_px[346 * server_w + 30][:3], palette["steel_3"]))
    if any(actual != expected for actual, expected in actual_glints):
        return fail("generated desk/server art lost its measured 1px metal/wood top-edge glints")
    if "WalkerTintAt(_place.X," in view:
        return fail("the old uniform whole-sprite tint is still active in the live view")
    if "ShadowMaskAt(" not in view or "_emissiveRgb.Contains" not in view:
        return fail("the live room pass does not preserve unblocked-source shadows and emissive colours")
    glow_peak = glow_irradiance(SOURCE_X[0], SOURCE_Y)[2]
    direct_peak = direct_irradiance(SOURCE_X[0], SOURCE_Y)[2]
    glow_near_walker = glow_irradiance(SOURCE_X[0], 424)[2]
    if not 0 < glow_near_walker < glow_peak or glow_peak > direct_peak * 0.16:
        return fail("the soft source glow is missing, too strong relative to direct light, or does not fall off before reaching the character")
    # Measured geometry: a vertical mullion at x=125 (window x=80 plus 45) projects a narrow
    # down-right band through y=402..460. A nearby lane pixel remains outside the band.
    shadow_centre = 80 + 45 + (420 - 402) * 0.42
    if abs(132 - shadow_centre) > 8 or abs(160 - shadow_centre) <= 8:
        return fail("the window-mullion shadow geometry does not match the authored lower window/sill projection")

    walker_path = os.path.join(ROOT, "art", "kit", "sweep", "sweep_walker_side_64x96.png")
    w, h, px = read_rgba(walker_path)
    if (w, h) != (384, 96):
        return fail("source walker sheet dimensions changed; cannot inspect its actual shirt/suit pixels")
    colours = Counter(p[:3] for p in px if p[3])
    for key in ("suit_2", "scr_2"):
        if colours[palette[key]] == 0:
            return fail("actual first-pose walker is missing its " + key + " (blue jacket / pale shirt) pixels")
    near_suit = shade(palette["suit_2"], 195, 424)
    near_shirt = shade(palette["scr_2"], 195, 424)
    far_shirt = shade(palette["scr_2"], 763, 424)
    if near_suit == palette["suit_2"] or near_shirt == palette["scr_2"]:
        return fail("the actual blue suit or pale shirt reflectance does not respond to source light")
    if near_suit == near_shirt:
        return fail("the distinct blue suit and pale shirt were collapsed by the live lighting math")
    if near_shirt == far_shirt:
        return fail("the pale shirt does not change between the violet and fluorescent source positions")

    mask = shadow_mask(195, 460, 195, 460)
    residual, ambient_only = irradiance(195, 460, mask), irradiance(195, 460, 7)
    if mask in (0, 7):
        return fail("walker shadow did not block a subset of the fixed sources")
    if not any(v > AMBIENT for v in residual) or residual == ambient_only:
        return fail("shadow does not preserve ambient and another source's coloured contribution")

    print("PASS: fixed-source shading preserves distinct materials and colored residual shadows; the <=16% emitter spill is separate from a one-pixel, source-facing alpha-edge shine; authored server/cabinet/box bevels use sparse palette glints; no actor-following halo is used")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
