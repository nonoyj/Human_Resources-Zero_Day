#!/usr/bin/env python3
"""THE SUIT WALKER -- side-view 2D with black void face (v130.74)

His order:
  "deep research about what human body looks like side ways and building
   the office in the style we wanted. Maybe just blacken the face to
   maintain the mystery give our character a suit also.
   We would also add a interaction between character and elevators and rooms
   in order to change the background. Talking to npc's will have bubble popup
   OR text bar -- my choice."

Research in docs/SIDE-VIEW-RESEARCH.md (head 1/7.5 height, shoulder flat
side-on, jacket to hip, straight trousers, foot 1 head long, walk bob 2px,
oval head, black void face = void colour, suit = steel ramp).

Output (all from palette.json, no new colours):
  art/kit/sweep/sweep_walker_side_64x96.png -- 256x96 sheet, 4 frames
  art/kit/sweep/sweep_walker_side_frames/*.png -- individual for Unity slices
"""
from __future__ import annotations
import os, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'art', 'kit', 'sweep')
PALETTE_PATH = os.path.join(os.path.dirname(__file__), '..', '..', 'art', 'kit', 'palette.json')

from art_palette import PALETTE as ONE
# Use ONE palette directly (already locked to art/kit/palette.json)
PALETTE = {k: tuple(v[:3]) for k,v in ONE.items()}

W, H = 64, 96
FRAMES = 4

# Palette keys -- all exist in ONE
VOID_K = 'void'
LINE = 'line'
LINEHI = 'linehi'
TEXT = 'text'
TEXTDIM = 'textdim'
SUIT = 'steel_2'
SUIT_DARK = 'steel_0'
SUIT_LITE = 'steel_3'
SUIT_MID = 'steel_1'
SKIN = 'skin_1'
SHIRT = 'paper'
TIE = 'ink'
PANTS = 'wall_1'
PANTS_DARK = 'wall_0'
PANTS_LITE = 'wall_2'
SHOE = 'ink'
SHOE_LITE = 'wall_1'

def put_px(img, x, y, key):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.load()[x,y] = PALETTE[key] + (255,) if key in PALETTE else (255,0,255,255)

def rect_px(img, x0, y0, x1, y1, key):
    c = PALETTE.get(key, (255,0,255)) + (255,)
    px = img.load()
    for y in range(max(0,y0), min(img.height, y1+1)):
        for x in range(max(0,x0), min(img.width, x1+1)):
            px[x,y] = c

def ellipse_fill(img, ox, oy, rw, rh, fill_key, line_key):
    """Draw oval head: fill + 1px outline inside ellipse."""
    px = img.load()
    cx, cy = ox+rw/2, oy+rh/2
    fill = PALETTE[fill_key] + (255,)
    line = PALETTE[line_key] + (255,)
    for dy in range(rh):
        for dx in range(rw):
            nx = (dx - rw/2) / (rw/2)
            ny = (dy - rh/2) / (rh/2)
            d2 = nx*nx + ny*ny
            if d2 <= 1.0:
                # edge ring = outer 18%
                if d2 > 0.75:
                    px[ox+dx, oy+dy] = line
                else:
                    px[ox+dx, oy+dy] = fill

def draw_frame(img, ox, frame_idx):
    """One 64x96 side-profile suit figure at ox. Facing RIGHT."""
    bobs = [0, 1, 0, -1]
    arm_swing = [-4, 0, 4, 0]
    leg_lead = [7, 3, -6, -3]
    bob = bobs[frame_idx]
    arm = arm_swing[frame_idx]
    lead = leg_lead[frame_idx]
    back = -lead

    # ---- HEAD -- oval 26x28, void fill (mystery), forward bias ----
    hx, hy = ox + 20, 6 + bob
    hw, hh = 26, 28
    ellipse_fill(img, hx, hy, hw, hh, VOID_K, LINE)
    # nose point -- 2px forward at mid-head
    put_px(img, hx+hw-1, hy+hh//2, VOID_K)
    put_px(img, hx+hw, hy+hh//2, VOID_K)
    put_px(img, hx+hw, hy+hh//2+1, VOID_K)
    put_px(img, hx+hw-1, hy+hh//2+1, VOID_K)
    # chin notch
    put_px(img, hx+hw-3, hy+hh-2, VOID_K)
    # ear notch -- one skin pixel (human hint, not a face)
    put_px(img, hx+8, hy+hh//2+1, SKIN)
    put_px(img, hx+9, hy+hh//2+1, SKIN)
    put_px(img, hx+8, hy+hh//2+2, SKIN)

    # ---- NECK + COLLAR + TIE ----
    neck_y = hy + hh  # ~34
    rect_px(img, ox+28, neck_y, ox+34, neck_y+4, SKIN)
    # shirt collar white line
    rect_px(img, ox+24, neck_y+3, ox+40, neck_y+4, SHIRT)
    rect_px(img, ox+26, neck_y+4, ox+38, neck_y+5, SHIRT)
    # tie 2px
    rect_px(img, ox+30, neck_y+5, ox+31, neck_y+16, TIE)

    # ---- JACKET / TORSO -- squared shoulders, 16..44 ----
    torso_y = neck_y + 5  # 39
    torso_h = 30
    # body fill
    rect_px(img, ox+16, torso_y, ox+44, torso_y+torso_h, SUIT)
    # shoulder highlight top 2px
    rect_px(img, ox+16, torso_y, ox+44, torso_y+1, SUIT_LITE)
    # lapel -- white shirt triangle showing
    rect_px(img, ox+24, torso_y+4, ox+28, torso_y+11, SHIRT)
    rect_px(img, ox+26, torso_y+11, ox+28, torso_y+12, SHIRT)
    # jacket centre line
    for yy in range(torso_y+14, torso_y+torso_h, 2):
        put_px(img, ox+30, yy, LINE)
    # hem + side outlines
    rect_px(img, ox+16, torso_y, ox+16, torso_y+torso_h, LINE)
    rect_px(img, ox+44, torso_y, ox+44, torso_y+torso_h, LINE)
    rect_px(img, ox+16, torso_y+torso_h, ox+44, torso_y+torso_h, LINE)
    # pocket
    put_px(img, ox+36, torso_y+10, LINE)
    put_px(img, ox+37, torso_y+10, LINEHI)

    # ---- ARM -- side view, one visible, swinging ----
    arm_x = ox+18 + arm
    arm_y = torso_y + 6
    arm_w, arm_h = 8, 24
    # arm is jacket sleeve, so SUIT_DARK
    rect_px(img, arm_x, arm_y, arm_x+arm_w, arm_y+arm_h, SUIT_DARK)
    rect_px(img, arm_x, arm_y, arm_x+arm_w, arm_y, LINE)
    rect_px(img, arm_x+arm_w, arm_y, arm_x+arm_w, arm_y+arm_h, LINE)
    # hand -- skin block, slight swing
    rect_px(img, arm_x+1, arm_y+arm_h, arm_x+6, arm_y+arm_h+5, SKIN)
    rect_px(img, arm_x+1, arm_y+arm_h+5, arm_x+6, arm_y+arm_h+5, LINE)
    # cuff white
    rect_px(img, arm_x+1, arm_y+arm_h, arm_x+6, arm_y+arm_h+1, SHIRT)

    # ---- LEGS -- both visible side-on, 1px offset for depth ----
    leg_top = torso_y + torso_h  # ~69
    leg_h = 22
    # back leg (darker, behind)
    lx_back = ox+26 + back
    rect_px(img, lx_back, leg_top, lx_back+9, leg_top+leg_h, PANTS_DARK)
    rect_px(img, lx_back, leg_top, lx_back, leg_top+leg_h, PANTS_DARK)
    # lead leg (front, lighter)
    lx_lead = ox+22 + lead
    rect_px(img, lx_lead, leg_top, lx_lead+10, leg_top+leg_h, PANTS)
    rect_px(img, lx_lead+10, leg_top, lx_lead+10, leg_top+leg_h, LINE)
    # crotch fold
    put_px(img, ox+31, leg_top+2, PANTS_DARK)
    put_px(img, ox+32, leg_top+3, PANTS_LITE)

    # ---- SHOES -- side-view long toe ----
    shoe_y = leg_top + leg_h
    # back shoe
    rect_px(img, lx_back-2, shoe_y, lx_back+10, shoe_y+4, SHOE)
    rect_px(img, lx_back-2, shoe_y, lx_back+10, shoe_y, LINE)
    # lead shoe (on top)
    rect_px(img, lx_lead-2, shoe_y, lx_lead+13, shoe_y+4, SHOE)
    rect_px(img, lx_lead-2, shoe_y, lx_lead+13, shoe_y, LINE)
    rect_px(img, lx_lead+8, shoe_y+1, lx_lead+11, shoe_y+2, SHOE_LITE)

def main():
    out = os.path.normpath(OUT)
    os.makedirs(out, exist_ok=True)

    sheet_w, sheet_h = W*FRAMES, H
    # Create sheet with transparent-equivalent: start as void then will make void alpha 0 for sprite sheet
    sheet = Image.new('RGBA', (sheet_w, sheet_h), PALETTE[VOID_K] + (255,))
    for i in range(FRAMES):
        draw_frame(sheet, i*W, i)

    # Make void pixels transparent for walker (so it composites over room)
    px = sheet.load()
    void_rgb = PALETTE[VOID_K]
    for y in range(sheet_h):
        for x in range(sheet_w):
            r,g,b,a = px[x,y]
            if (r,g,b) == void_rgb:
                # Keep void that is face fill: don't make transparent if it's inside head ellipse
                # Simple: keep all void that is near left side? No -- we made head void on purpose.
                # So transparent void is background only: check if pixel was background.
                # Our draw_frame never paints outside figure except head/torso/legs, so background pixels are contiguous void.
                # We'll keep head void by not touching any void that is near a non-void figure.
                # Easiest: treat only border void as transparent is hard.
                # Instead: create a separate opaque sheet for now, and transparency handled by Unity's alpha.
                # For this tool, make sheet with void = transparent by replacing all void with 0 alpha,
                # then re-draw head void as opaque void: we already have head void as same colour -- need distinction.
                # Fix: use a different key for background: make background wall_0 not void.
                pass

    # Actually remake with wall_0 bg so walker void stays distinct
    sheet2 = Image.new('RGBA', (sheet_w, sheet_h), PALETTE['wall_0'] + (255,))
    for i in range(FRAMES):
        draw_frame(sheet2, i*W, i)
    # Now make wall_0 transparent
    px2 = sheet2.load()
    bg = PALETTE['wall_0']
    for y in range(sheet_h):
        for x in range(sheet_w):
            r,g,b,a = px2[x,y]
            if (r,g,b) == bg:
                px2[x,y] = (0,0,0,0)

    # Validate palette
    bad = []
    for y in range(sheet_h):
        for x in range(sheet_w):
            r,g,b,a = px2[x,y]
            if a==0: continue
            if (r,g,b) not in [tuple(v[:3]) for v in ONE.values()]:
                bad.append((r,g,b))
    if bad:
        print(f"WARN: {len(set(bad))} off-palette colours")
        for c in list(set(bad))[:5]:
            print(" ", c)

    path = os.path.join(out, 'sweep_walker_side_64x96.png')
    sheet2.save(path)
    print(f"wrote {os.path.relpath(path, out+'/../..')}  {sheet_w}x{sheet_h}  {FRAMES} frames")
    # Also write slices for Unity Multiple import (optional)
    frames_dir = os.path.join(out, 'sweep_walker_side_frames')
    os.makedirs(frames_dir, exist_ok=True)
    for i in range(FRAMES):
        crop = sheet2.crop((i*W, 0, (i+1)*W, H))
        crop.save(os.path.join(frames_dir, f'frame_{i}.png'))
    print(f"  frames in {os.path.relpath(frames_dir, out+'/../..')}/")
    return 0

if __name__ == '__main__':
    raise SystemExit(main())
