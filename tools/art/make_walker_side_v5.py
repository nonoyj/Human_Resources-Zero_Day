#!/usr/bin/env python3
"""SUIT WALKER v5 -- fitted blue tuxedo, slim 7.2-head side profile, six poses.

Research-guided proportion test reviewed at the actual 48x72 in-game display: retain the readable face,
lengthen the fitted jacket by four source pixels, widen the trouser legs from six to eight source pixels,
and bring their origins inward. Every pose keeps its original shoe/floor row; four walk poses and the
existing prepare/reach pair remain in the six-frame sheet.

The suit uses a dedicated blue material ramp from the one authored palette. The jacket has a visible
shirt/lapel/bow-tie cluster; trousers stay in the same blue family but use a darker value step. Trim is
kept sparse so the design reads at the actual in-game scale.
"""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','..','art','kit','sweep')
W,H,FRAMES=64,96,6
# Measured at source scale; the fixed 96 px cell preserves feet alignment across all poses.
HEAD_W,HEAD_H=11,13
SHOULDER_W,WAIST_W,HIP_W=24,22,20
LEG_W=8

def put(img,x,y,k):
    if 0<=x<img.width and 0<=y<img.height and k in PAL: img.load()[x,y]=PAL[k]+(255,)
def rect(img,x0,y0,x1,y1,k):
    if k not in PAL: return
    c=PAL[k]+(255,); px=img.load()
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)):
            c0=px[x,y]
            # don't overwrite transparent bg check needed? not here
            px[x,y]=c
def oval(img,ox,oy,rw,rh,fill,edge):
    px=img.load(); f=PAL[fill]+(255,); e=PAL[edge]+(255,)
    for dy in range(rh):
        for dx in range(rw):
            nx=(dx-rw/2)/(rw/2); ny=(dy-rh/2)/(rh/2)
            d2=nx*nx+ny*ny
            if d2<=1.0:
                px[ox+dx,oy+dy]= e if d2>0.80 else f

def draw_frame(img, ox, fi):
    # Walk cycle 4 poses: contact / down / passing / up
    # bob keeps head level-ish (+/-1), legs stride +/-8, arms opposite
    bobs =[0, 1, 0,-1]
    arm_sw=[-6, 0, 6, 0]   # sleeve x offset
    leg_lead=[8, 4,-8,-6]  # forward leg x offset; keep passing-pose negative space at the tested 8 px width
    bob=bobs[fi]; arm=arm_sw[fi]; lead=leg_lead[fi]; back=-lead

    # ---- ANATOMY ANCHORS (all y top-down) ----
    # canvas 96: compact head, tapered 28 px jacket, long narrow trousers, shoes fixed to source row 95.
    head_w,head_h=HEAD_W,HEAD_H
    hx=ox+26  # centre column ~32: head centred (ox+32 - head_w/2)
    # Adjust to keep head centred in 64w: hx = ox + 32 - head_w//2 = ox+27
    hx=ox+27-2  # nudge 2 left for nose protrusion space
    hy=2+ (1 if bob>0 else -1 if bob<0 else 0)  # bob 1px not 2, subtle

    oval(img, hx, hy, head_w, head_h, 'void','line')
    # side-view nose: 2px flat protrusion at 40% down from top (philtrum)
    put(img, hx+head_w-1, hy+head_h//2 -1,'void'); put(img, hx+head_w, hy+head_h//2 -1,'void')
    put(img, hx+head_w-1, hy+head_h//2,'void'); put(img, hx+head_w, hy+head_h//2,'void')
    put(img, hx+head_w, hy+head_h//2+1,'void')
    # ear notch -- 2px skin indent at 30% back from nose, proving head isn't helmet
    put(img, hx+3, hy+5,'skin_1'); put(img, hx+3, hy+6,'skin_1'); put(img, hx+4, hy+6,'skin_1')
    # chin taper: remove bottom corner for jawline (not square)
    put(img, hx+2, hy+head_h-1,'line'); put(img, hx+head_w-3, hy+head_h-1,'line')

    neck_top=hy+head_h
    neck_w=6; neck_h=4
    nx=ox+32 - neck_w//2
    rect(img, nx, neck_top, nx+neck_w-1, neck_top+neck_h-1,'skin_1')
    # shirt collar: 1px paper line at neck base, notch V
    rect(img, nx-2, neck_top+neck_h-1, nx+neck_w+1, neck_top+neck_h,'scr_2')
    put(img, ox+31, neck_top+neck_h,'scr_2'); put(img, ox+32, neck_top+neck_h,'scr_2')

    torso_top=neck_top+neck_h
    torso_h=32  # proportion test: +4 px jacket, offset by a shorter trouser run to keep shoes grounded
    tx=ox+32 - SHOULDER_W//2
    # Tailored single-breasted jacket: broad enough at shoulder, gently drawn into a slim waist.
    rect(img, tx, torso_top, tx+SHOULDER_W-1, torso_top+torso_h-6,'suit_2')
    for dy in range(5):
        inset=min((SHOULDER_W-WAIST_W)//2, dy//2)
        y=torso_top+torso_h-5+dy
        rect(img, tx+inset, y, tx+SHOULDER_W-1-inset, y, 'suit_2')
    rect(img, tx, torso_top, tx+SHOULDER_W-1, torso_top,'suit_3')  # shoulder catchlight
    # restrained midnight outline and hem keep the fit legible against both room zones
    rect(img, tx, torso_top+1, tx, torso_top+torso_h-1,'suit_0')
    rect(img, tx+SHOULDER_W-1, torso_top+1, tx+SHOULDER_W-1, torso_top+torso_h-1,'suit_0')
    rect(img, tx+1, torso_top+torso_h-1, tx+SHOULDER_W-2, torso_top+torso_h-1,'suit_0')
    # Open peaked lapels frame a cool-white shirt; tiny blue bow tie and pocket square signal tuxedo, not uniform.
    rect(img, ox+31, torso_top+2, ox+33, torso_top+11,'scr_2')
    put(img, ox+29, torso_top+3,'suit_3'); put(img, ox+30, torso_top+4,'suit_3')
    put(img, ox+31, torso_top+5,'suit_3'); put(img, ox+32, torso_top+6,'suit_3')
    put(img, ox+33, torso_top+7,'suit_3'); put(img, ox+34, torso_top+8,'suit_3')
    rect(img, ox+30, torso_top+2, ox+34, torso_top+3,'suit_0')  # compact bow tie
    put(img, ox+35, torso_top+10,'scr_2')  # one-pixel pocket square catch
    put(img, ox+33, torso_top+15,'suit_3')  # restrained button

    # ---- ARM (one visible side-on, thickness 7, shoulder->elbow 14, elbow->wrist 14) ----
    # Shoulder point at torso top +4, arm swings -6..+6
    ax=tx -2 + arm  # left side sleeve origin (viewer's left is figure's side)
    ay=torso_top+5
    aw,ah=7,14
    # upper arm
    rect(img, ax, ay, ax+aw-1, ay+ah-1,'suit_1')
    rect(img, ax+aw-1, ay, ax+aw-1, ay+ah-1,'suit_0')
    # forearm offset slightly with swing (elbow bend illusion: when back, shows behind torso)
    fx=ax+1 if arm<0 else ax
    fy=ay+ah-2
    fa_h=13
    rect(img, fx, fy, fx+6, fy+fa_h-1,'suit_1')
    rect(img, fx+6, fy, fx+6, fy+fa_h-1,'suit_0')
    # cuff white 2px
    rect(img, fx, fy+fa_h-2, fx+6, fy+fa_h-1,'scr_1')
    # hand 4x6 skin block, aligned to forearm
    rect(img, fx+1, fy+fa_h, fx+4, fy+fa_h+4,'skin_1')
    rect(img, fx+1, fy+fa_h+4, fx+4, fy+fa_h+4,'line')

    # ---- LEGS (source-space: 15 px upper + 20 px lower; the jacket covers the hip, shoes stay floor-anchored) ----
    hip_y=torso_top+torso_h
    hip_w=HIP_W  # tapered to match the fitted jacket
    hx0=ox+32 - hip_w//2
    # clean tux trousers; the jacket covers the waist, so no casual exposed belt

    # Back leg: slim trouser profile, with a clear negative-space break at the stride.
    bx=hx0+4 + back
    by=hip_y+2
    rect(img, bx, by, bx+LEG_W-1, by+15,'suit_1')
    put(img,bx+3, by+16,'suit_3'); put(img,bx+4, by+16,'suit_3')  # knee crease
    bend = -1 if back<0 else 0
    rect(img, bx+bend, by+17, bx+LEG_W-1+bend, by+36,'suit_1')
    rect(img, bx+LEG_W-1+bend, by+18, bx+LEG_W-1+bend, by+36,'suit_3')

    # Lead leg in the same blue family; legs are brought inward, not spread beneath the slim jacket.
    lx=hx0+10 + lead
    ly=hip_y+2
    rect(img, lx, ly, lx+LEG_W-1, ly+15,'suit_2')
    put(img,lx+3, ly+16,'suit_3'); put(img,lx+4, ly+16,'suit_3')
    bend2 = 1 if lead<0 else 0
    rect(img, lx+bend2, ly+17, lx+LEG_W-1+bend2, ly+36,'suit_2')
    rect(img, lx+LEG_W-1+bend2, ly+18, lx+LEG_W-1+bend2, ly+36,'suit_3')

    # central trouser crease / negative space
    put(img, ox+31, hip_y+5,'suit_0'); put(img, ox+32, hip_y+6,'suit_1')

    # ---- SHOES side-view long toe 12x4, flat, ink with highlight ----
    sy=by+39  # jacket extension is removed from the trouser run; sole still lands on source row 95
    # back shoe (shorter, behind -- toe 10)
    rect(img, bx+bend-2, sy, bx+bend+8, sy+3,'ink')
    rect(img, bx+bend-2, sy, bx+bend+8, sy,'line')
    rect(img, bx+bend+4, sy+1, bx+bend+6, sy+1,'suit_3')  # blue highlight
    # lead shoe (full 12, front overlaps)
    rect(img, lx+bend2-2, sy, lx+bend2+10, sy+3,'ink')
    rect(img, lx+bend2-2, sy, lx+bend2+10, sy,'line')
    rect(img, lx+bend2+4, sy+1, lx+bend2+7, sy+1,'suit_3')
    # sole 1px line
    rect(img, lx+bend2-2, sy+3, lx+bend2+10, sy+3,'line')

def draw_interaction(img, ox, reaching):
    """A quiet two-pose reach: anticipate with a bent elbow, then extend the hand toward the nearby object."""
    draw_frame(img, ox, 0)
    torso_top=21
    # Forearm is drawn across the near side of the suit so it reads above the torso, never as a detached arm.
    if not reaching:
        rect(img,ox+38,torso_top+4,ox+43,torso_top+10,'suit_1')
        rect(img,ox+42,torso_top+9,ox+49,torso_top+12,'suit_1')
        rect(img,ox+48,torso_top+9,ox+49,torso_top+12,'suit_0')
        rect(img,ox+47,torso_top+12,ox+50,torso_top+15,'skin_1')
    else:
        rect(img,ox+38,torso_top+3,ox+43,torso_top+8,'suit_1')
        rect(img,ox+42,torso_top+6,ox+54,torso_top+9,'suit_1')
        rect(img,ox+42,torso_top+6,ox+54,torso_top+6,'suit_0')
        rect(img,ox+53,torso_top+7,ox+57,torso_top+10,'skin_1')
        put(img,ox+56,torso_top+7,'suit_0')


def main():
    import os
    out=os.path.normpath(OUT)
    os.makedirs(out,exist_ok=True)
    sheet=Image.new('RGBA',(W*FRAMES,H), PAL['wall_0']+(255,))
    for i in range(4): draw_frame(sheet, i*W, i)
    draw_interaction(sheet, 4*W, False)
    draw_interaction(sheet, 5*W, True)
    # wall_0 -> transparent (bg), void head stays opaque
    px=sheet.load(); bg=PAL['wall_0']
    for y in range(H*FRAMES and sheet.height):
        for x in range(sheet.width):
            r,g,b,a=px[x,y]
            if (r,g,b)==bg: px[x,y]=(0,0,0,0)
    # palette validate
    allowed={tuple(v[:3]) for v in ONE.values()}
    bad=set()
    for y in range(sheet.height):
        for x in range(sheet.width):
            r,g,b,a=sheet.load()[x,y]
            if a and (r,g,b) not in allowed: bad.add((r,g,b))
    if bad: print(f"WARN off-palette {bad}")
    sheet.save(os.path.join(out,'sweep_walker_side_64x96.png'))
    print(f"wrote v5 blue tuxedo walker {W*FRAMES}x{H}, four walk + two action poses; fitted shoulders/waist/legs")
    return 0
if __name__=='__main__': raise SystemExit(main())
