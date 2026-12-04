#!/usr/bin/env python3
"""SUIT WALKER v3 -- anatomically correct 1:7.5 side-profile.

Fixes v2 audit (head +2px tall, +5px wide; torso -6px; legs -11px):

Research canon for H=96 (64w) at 7.5 heads:
  Head 1h = 12.8 -> 13-14 incl. chin, oval 11wx14h (1.27 tall)
  Neck 0.5h = 3-4
  Torso (shoulder->hip) 2.5h = 32 (jacket to hip, not thigh)
  Hip->knee 2h = 20-22, Knee->foot 2h = 20-22, Shoe 5-6 long toe 12
  Shoulder flat, suit = steel ramp + ink, no taper trousers.

Reference: Loomis 1:7.5-8, Pixelolog walk, Terraria 1.5 walker-width/s.

Validates against palette.json -- off-palette warned.
"""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','..','art','kit','sweep')
W,H,FRAMES=64,96,6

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
    leg_lead=[8, 4,-8,-4]  # forward leg x offset
    bob=bobs[fi]; arm=arm_sw[fi]; lead=leg_lead[fi]; back=-lead

    # ---- ANATOMY ANCHORS (all y top-down) ----
    # canvas 96: top margin 2, head 14, neck 3, torso 30, legs 42 (20+22 incl shoe 5), bottom margin 2 = 95-96
    head_w,head_h=11,14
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
    rect(img, nx-2, neck_top+neck_h-1, nx+neck_w+1, neck_top+neck_h,'paper')
    put(img, ox+31, neck_top+neck_h,'paper'); put(img, ox+32, neck_top+neck_h,'paper')

    torso_top=neck_top+neck_h
    torso_h=30  # shoulder -> hip, jacket ends at hip (research: shorter = longer legs)
    torso_w=30  # flat shoulder line 30 > waist 26
    tx=ox+32 - torso_w//2
    # jacket body -- steel ramp, highlight shoulder
    rect(img, tx, torso_top, tx+torso_w-1, torso_top+torso_h-1,'steel_1')
    rect(img, tx, torso_top, tx+torso_w-1, torso_top+1,'steel_3')  # top edge light
    rect(img, tx, torso_top+2, tx+1, torso_top+torso_h-1,'line')    # left seam
    rect(img, tx+torso_w-2, torso_top+2, tx+torso_w-1, torso_top+torso_h-1,'line')  # right seam
    rect(img, tx, torso_top+torso_h-1, tx+torso_w-1, torso_top+torso_h-1,'line')    # hem = hip line
    # lapel + shirt triangle (shows suit, not shirt)
    rect(img, ox+32-4, torso_top+3, ox+32-1, torso_top+7,'paper')
    rect(img, ox+32-5, torso_top+3, ox+32-4, torso_top+4,'paper')  # notch
    # tie 2px ink centre
    rect(img, ox+31, torso_top+4, ox+32, torso_top+14,'ink')
    # button
    put(img, ox+30, torso_top+13,'line'); put(img, ox+33, torso_top+13,'line')
    # pocket + linehi (research palette)
    rect(img, tx+torso_w-9, torso_top+10, tx+torso_w-5, torso_top+11,'line')
    put(img, tx+torso_w-6, torso_top+9,'linehi')

    # ---- ARM (one visible side-on, thickness 7, shoulder->elbow 14, elbow->wrist 14) ----
    # Shoulder point at torso top +4, arm swings -6..+6
    ax=tx -2 + arm  # left side sleeve origin (viewer's left is figure's side)
    ay=torso_top+5
    aw,ah=7,14
    # upper arm
    rect(img, ax, ay, ax+aw-1, ay+ah-1,'steel_0')
    rect(img, ax+aw-1, ay, ax+aw-1, ay+ah-1,'line')
    # forearm offset slightly with swing (elbow bend illusion: when back, shows behind torso)
    fx=ax+1 if arm<0 else ax
    fy=ay+ah-2
    fa_h=13
    rect(img, fx, fy, fx+6, fy+fa_h-1,'steel_0')
    rect(img, fx+6, fy, fx+6, fy+fa_h-1,'line')
    # cuff white 2px
    rect(img, fx, fy+fa_h-2, fx+6, fy+fa_h-1,'paper')
    # hand 4x6 skin block, aligned to forearm
    rect(img, fx+1, fy+fa_h, fx+4, fy+fa_h+4,'skin_1')
    rect(img, fx+1, fy+fa_h+4, fx+4, fy+fa_h+4,'line')

    # ---- LEGS (anatomy: hip->knee 20, knee->ankle 20, anatomically straight trousers, 1px back-leg offset) ----
    hip_y=torso_top+torso_h
    hip_w=24  # trousers waist narrower than shoulders (suit silhouette)
    hx0=ox+32 - hip_w//2
    # waist line (belt)
    rect(img, hx0, hip_y, hx0+hip_w-1, hip_y+1,'ink')

    # Back leg (darker wall_0, behind, 1px inset to show occlusion)
    bx=hx0+2 + back
    by=hip_y+2
    # upper leg
    rect(img, bx, by, bx+8, by+18,'wall_0')
    # knee line (horizontal crease, not bend break -- side view knee is faint line, bent leg shifts x)
    put(img,bx+4, by+19,'line'); put(img,bx+5, by+19,'line')
    # lower leg (shift for bent when back: -2)
    bend = -2 if back<0 else 0
    rect(img, bx+bend, by+20, bx+8+bend, by+38,'wall_0')
    rect(img, bx+8+bend, by+2, bx+8+bend, by+38,'line')  # outer seam

    # Lead leg (wall_1, front)
    lx=hx0+13 + lead  # offset so stride 16px total gap shows knee separation
    ly=hip_y+2
    rect(img, lx, ly, lx+8, ly+18,'wall_1')
    put(img,lx+4, ly+19,'line'); put(img,lx+5, ly+19,'line')
    bend2 = 2 if lead<0 else 0  # when leg back, shin angles
    rect(img, lx+bend2, ly+20, lx+8+bend2, ly+38,'wall_1')
    rect(img, lx+8+bend2, ly+2, lx+8+bend2, ly+38,'line')

    # crotch fold 2px
    put(img, ox+32-1, hip_y+4,'wall_0'); put(img, ox+32, hip_y+5,'wall_1')

    # ---- SHOES side-view long toe 12x4, flat, ink with highlight ----
    sy=by+39  # ankle
    # back shoe (shorter, behind -- toe 10)
    rect(img, bx+bend-2, sy, bx+bend+8, sy+3,'ink')
    rect(img, bx+bend-2, sy, bx+bend+8, sy,'line')
    rect(img, bx+bend+4, sy+1, bx+bend+6, sy+1,'wall_1')  # highlight
    # lead shoe (full 12, front overlaps)
    rect(img, lx+bend2-2, sy, lx+bend2+10, sy+3,'ink')
    rect(img, lx+bend2-2, sy, lx+bend2+10, sy,'line')
    rect(img, lx+bend2+5, sy+1, lx+bend2+8, sy+1,'wall_1')
    # sole 1px line
    rect(img, lx+bend2-2, sy+3, lx+bend2+10, sy+3,'line')

def draw_interaction(img, ox, reaching):
    """A quiet two-pose reach: anticipate with a bent elbow, then extend the hand toward the nearby object."""
    draw_frame(img, ox, 0)
    torso_top=22
    # Forearm is drawn across the near side of the suit so it reads above the torso, never as a detached arm.
    if not reaching:
        rect(img,ox+38,torso_top+4,ox+43,torso_top+10,'steel_0')
        rect(img,ox+42,torso_top+9,ox+49,torso_top+12,'steel_0')
        rect(img,ox+48,torso_top+9,ox+49,torso_top+12,'line')
        rect(img,ox+47,torso_top+12,ox+50,torso_top+15,'skin_1')
    else:
        rect(img,ox+38,torso_top+3,ox+43,torso_top+8,'steel_0')
        rect(img,ox+42,torso_top+6,ox+54,torso_top+9,'steel_0')
        rect(img,ox+42,torso_top+6,ox+54,torso_top+6,'line')
        rect(img,ox+53,torso_top+7,ox+57,torso_top+10,'skin_1')
        put(img,ox+56,torso_top+7,'line')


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
    print(f"wrote sweep_walker_side {W*FRAMES}x{H}, 4 walk + 2 interaction poses, head 11x14 (1/7.5)")
    return 0
if __name__=='__main__': raise SystemExit(main())
