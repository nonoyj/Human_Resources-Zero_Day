#!/usr/bin/env python3
"""SUIT WALKER v4 -- anatomical polish (keeps v3 1/7.5 numbers, fixes silhouette)."""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','..','art','kit','sweep')
W,H,FRAMES=64,96,4
def put(img,x,y,k):
    if 0<=x<img.width and 0<=y<img.height and k in PAL: img.load()[x,y]=PAL[k]+(255,)
def rect(img,x0,y0,x1,y1,k):
    if k not in PAL: return
    c=PAL[k]+(255,); px=img.load()
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)): px[x,y]=c
def oval(img,ox,oy,rw,rh,fill,edge):
    px=img.load(); f=PAL[fill]+(255,); e=PAL[edge]+(255,)
    for dy in range(rh):
        for dx in range(rw):
            nx=(dx-rw/2)/(rw/2); ny=(dy-rh/2)/(rh/2)
            d2=nx*nx+ny*ny
            if d2<=1.0: px[ox+dx,oy+dy]= e if d2>0.82 else f
def draw(img, ox, fi):
    bobs=[0,1,0,-1]; arms=[-5,0,5,0]; leads=[5,3,-5,-3]
    bob=bobs[fi]; arm=arms[fi]; lead=leads[fi]; back=-lead
    # HEAD 11x14 at y2
    hw,hh=11,14
    hx=ox+26; hy=2+(1 if bob==1 else -1 if bob==-1 else 0)
    oval(img, hx, hy, hw, hh,'void','line')
    put(img,hx+hw-1, hy+hh//2-1,'void'); put(img,hx+hw, hy+hh//2-1,'void')
    put(img,hx+hw, hy+hh//2,'void'); put(img,hx+hw-1, hy+hh//2,'void')
    put(img,hx+3, hy+5,'skin_1'); put(img,hx+3, hy+6,'skin_1')
    # neck
    nx=ox+29; ny=hy+hh; rect(img,nx,ny,nx+5,ny+3,'skin_1')
    rect(img,nx-2,ny+3,nx+7,ny+3,'paper')
    # TORSO tapered: shoulders 28 -> waist 26 (2px taper each side, 4 rows)
    ty=ny+4; th=30; tw_top=28; tw_bot=26
    tx_top=ox+32 - tw_top//2; tx_bot=ox+32 - tw_bot//2
    # fill flat shoulders then taper
    rect(img, tx_top, ty, tx_top+tw_top-1, ty+th-6,'steel_1')
    # tapered lower 5 rows
    for dy in range(5):
        x0=tx_top+ dy//2  # inset 1 every 2 rows
        x1=tx_top+tw_top-1 - dy//2
        y=ty+th-5+dy
        rect(img, x0, y, x1, y,'steel_1')
    # shoulder highlight + seams
    rect(img, tx_top, ty, tx_top+tw_top-1, ty,'steel_3')
    rect(img, tx_top, ty, tx_top, ty+th-1,'line'); rect(img, tx_top+tw_top-1, ty, tx_top+tw_top-1, ty+th-1,'line')
    rect(img, tx_bot, ty+th-1, tx_bot+tw_bot-1, ty+th-1,'line')
    # lapel/tie
    rect(img, ox+30, ty+4, ox+31, ty+7,'paper')
    rect(img, ox+32, ty+4, ox+32, ty+7,'paper')
    rect(img, ox+31, ty+8, ox+32, ty+16,'ink')
    put(img,ox+30, ty+14,'line'); put(img,ox+33, ty+14,'line')
    put(img,tx_top+tw_top-8, ty+11,'linehi'); put(img,tx_top+tw_top-7, ty+11,'linehi')
    # ARM one visible: thickness 6, upper 13 forearm 13
    ax=tx_top-1 + arm; ay=ty+6; aw=6; ah=13
    rect(img, ax, ay, ax+aw-1, ay+ah-1,'steel_0')
    rect(img, ax+aw-1, ay, ax+aw-1, ay+ah-1,'line')
    # forearm slightly forward with swing
    fx=ax+ (1 if arm>0 else -1 if arm<0 else 0)
    fy=ay+ah-1
    rect(img, fx, fy, fx+5, fy+12,'steel_0')
    rect(img, fx+5, fy, fx+5, fy+12,'line')
    rect(img, fx, fy+11, fx+5, fy+12,'paper') # cuff 2
    rect(img, fx+1, fy+13, fx+4, fy+16,'skin_1')
    # LEGS hip->knee 20 knee->foot 20, straight trousers 9w, stride 5 (gap ~6)
    hy2=ty+th; hip_w=22; hx0=ox+32-hip_w//2
    rect(img, hx0, hy2, hx0+hip_w-1, hy2+1,'ink') # belt 2
    # back leg darker, behind 1px inset
    bx=hx0+1 + back
    rect(img, bx, hy2+2, bx+8, hy2+2+18,'wall_0')
    # knee line
    rect(img, bx+2, hy2+21, bx+6, hy2+21,'line')
    rect(img, bx+( -1 if back<0 else 0), hy2+22, bx+8+( -1 if back<0 else 0), hy2+40,'wall_0')
    rect(img, bx+8+( -1 if back<0 else 0), hy2+2, bx+8+( -1 if back<0 else 0), hy2+40,'line')
    # lead leg front
    lx=hx0+12 + lead
    rect(img, lx, hy2+2, lx+8, hy2+20,'wall_1')
    rect(img, lx+2, hy2+21, lx+6, hy2+21,'line')
    rect(img, lx+(1 if lead<0 else 0), hy2+22, lx+8+(1 if lead<0 else 0), hy2+40,'wall_1')
    rect(img, lx+8+(1 if lead<0 else 0), hy2+2, lx+8+(1 if lead<0 else 0), hy2+40,'line')
    put(img, ox+31, hy2+5,'wall_0') # crotch
    # SHOES 10-12 long flat
    sy=hy2+41
    bend_b=-1 if back<0 else 0; bend_l=1 if lead<0 else 0
    rect(img, bx+bend_b-1, sy, bx+bend_b+7, sy+3,'ink')
    rect(img, bx+bend_b-1, sy, bx+bend_b+7, sy,'line')
    rect(img, bx+bend_b+2, sy+1, bx+bend_b+5, sy+1,'wall_1')
    rect(img, lx+bend_l-1, sy, lx+bend_l+10, sy+3,'ink')
    rect(img, lx+bend_l-1, sy, lx+bend_l+10, sy,'line')
    rect(img, lx+bend_l+4, sy+1, lx+bend_l+7, sy+1,'wall_1')

import os as _os
out=_os.path.normpath(OUT)
_os.makedirs(out, exist_ok=True)
sheet=Image.new('RGBA',(W*FRAMES,H), PAL['wall_0']+(255,))
for i in range(FRAMES): draw(sheet, i*W, i)
px=sheet.load(); bg=PAL['wall_0']
for y in range(sheet.height):
    for x in range(sheet.width):
        if px[x,y][:3]==bg: px[x,y]=(0,0,0,0)
sheet.save(_os.path.join(out,'sweep_walker_side_64x96.png'))
print('wrote v4 256x96 head 11x14 torso tapered legs stride 5 arm swing 5')
