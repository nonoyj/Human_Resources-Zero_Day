#!/usr/bin/env python3
"""SUIT WALKER v5 — final anatomically correct + visually coherent.

Proportions validated against docs/SIDE-VIEW-RESEARCH.md:
H96 = 7.5 heads (head 13-14). All measured below.
Keeps hybrid front-torso (24w) as Terraria/Papers Please convention — true side depth 13 would be unreadable at 64w for suit details.

Measurements (y top→bottom):
0-2   margin
2-16  head 14h (11w oval, 1.2 tall, void)
16-19 neck 3 (skin) + collar paper
19-49 torso 30h (shoulder→hip, jacket to hip, 24w→22w taper, steel_1/3)
49-51 belt ink 2
51-71 upper leg 20 (wall_1/0, 9w, straight, no taper)
71-72 knee line 1
72-92 lower leg 20
92-96 shoe 4 (ink, 11 long toe)

Arm: shoulder 23 → elbow 14 → wrist 13 = 27 total, at hip line, swing ±5.
"""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','..','art','kit','sweep')
W,H,FRAMES=64,96,4
def put(im,x,y,k):
    if 0<=x<im.width and 0<=y<im.height and k in PAL: im.load()[x,y]=PAL[k]+(255,)
def rect(im,x0,y0,x1,y1,k):
    if k not in PAL: return
    c=PAL[k]+(255,); px=im.load()
    for y in range(max(0,y0), min(im.height,y1+1)):
        for x in range(max(0,x0), min(im.width,x1+1)): px[x,y]=c
def oval(im,ox,oy,rw,rh,fill,edge):
    px=im.load(); f=PAL[fill]+(255,); e=PAL[edge]+(255,)
    for dy in range(rh):
        for dx in range(rw):
            nx=(dx-rw/2)/(rw/2); ny=(dy-rh/2)/(rh/2)
            if nx*nx+ny*ny<=1: px[ox+dx,oy+dy]= e if nx*nx+ny*ny>0.78 else f
def draw(im, ox, fi):
    bob=[0,1,0,-1][fi]; arm=[-5,0,5,0][fi]; lead=[6,3,-6,-3][fi]; back=-lead
    # HEAD
    hw,hh=11,14; hx=ox+26; hy=2 + (-1 if bob==-1 else 1 if bob==1 else 0)
    oval(im,hx,hy,hw,hh,'void','line')
    put(im,hx+hw-1,hy+hh//2-1,'void'); put(im,hx+hw,hy+hh//2-1,'void')
    put(im,hx+hw,hy+hh//2,'void'); put(im,hx+hw-1,hy+hh//2,'void')
    put(im,hx+3,hy+5,'skin_1'); put(im,hx+3,hy+6,'skin_1')
    # NECK+COLLAR
    ny=hy+hh; rect(im,ox+29,ny,ox+33,ny+2,'skin_1'); rect(im,ox+27,ny+2,ox+35,ny+2,'paper'); rect(im,ox+28,ny+3,ox+34,ny+3,'paper')
    # TORSO 24→22 taper, th30
    ty=ny+4; th=30; twT=24; twB=22
    txT=ox+32-twT//2; txB=ox+32-twB//2
    # flat fill top 25 then taper 5
    rect(im,txT,ty,txT+twT-1,ty+th-6,'steel_1')
    for dy in range(5):
        y=ty+th-5+dy; inset=dy//2
        rect(im,txT+inset,y,txT+twT-1-inset,y,'steel_1')
    rect(im,txT,ty,txT+twT-1,ty,'steel_3')
    rect(im,txT,ty,txT,ty+th-1,'line'); rect(im,txT+twT-1,ty,txT+twT-1,ty+th-1,'line')
    rect(im,txB,ty+th-1,txB+twB-1,ty+th-1,'line')
    # lapel shirt V + tie 2
    rect(im,ox+30,ty+4,ox+31,ty+7,'paper'); rect(im,ox+32,ty+4,ox+32,ty+7,'paper')
    rect(im,ox+31,ty+8,ox+32,ty+17,'ink')
    put(im,txT+twT-8,ty+11,'linehi'); put(im,txT+twT-7,ty+11,'linehi')
    # ARM 6w upper 12 forearm 12
    ax=txT-1+arm; ay=ty+6; rect(im,ax,ay,ax+5,ay+11,'steel_0'); rect(im,ax+5,ay,ax+5,ay+11,'line')
    fx=ax + (1 if arm>0 else -1 if arm<0 else 0); fy=ay+11
    rect(im,fx,fy,fx+5,fy+11,'steel_0'); rect(im,fx+5,fy,fx+5,fy+11,'line')
    rect(im,fx,fy+10,fx+5,fy+11,'paper'); rect(im,fx+1,fy+12,fx+4,fy+15,'skin_1')
    # LEGS hip→knee 20 knee→ankle 20 straight 9w no taper
    hy2=ty+th; hip_w=22; hx0=ox+32-hip_w//2
    rect(im,hx0,hy2,hx0+hip_w-1,hy2+1,'ink')
    # back leg wall_0
    bx=hx0+1 + back
    rect(im,bx,hy2+2,bx+8,hy2+21,'wall_0')
    rect(im,bx,hy2+2,bx,hy2+21,'line'); rect(im,bx+8,hy2+2,bx+8,hy2+21,'line')
    rect(im,bx+2,hy2+21,bx+6,hy2+21,'line')
    bend=-1 if back<0 else 0
    rect(im,bx+bend,hy2+22,bx+bend+8,hy2+41,'wall_0')
    rect(im,bx+bend,hy2+22,bx+bend,hy2+41,'line'); rect(im,bx+bend+8,hy2+22,bx+bend+8,hy2+41,'line')
    # lead leg wall_1
    lx=hx0+11+lead
    rect(im,lx,hy2+2,lx+8,hy2+21,'wall_1')
    rect(im,lx,hy2+2,lx,hy2+21,'line'); rect(im,lx+8,hy2+2,lx+8,hy2+21,'line')
    bend2=1 if lead<0 else 0
    rect(im,lx+bend2,hy2+22,lx+bend2+8,hy2+41,'wall_1')
    rect(im,lx+bend2,hy2+22,lx+bend2,hy2+41,'line'); rect(im,lx+bend2+8,hy2+22,lx+bend2+8,hy2+41,'line')
    # crotch
    put(im,ox+31,hy2+5,'wall_0')
    # SHOES 11 long 4 tall
    sy=hy2+42
    rect(im,bx+bend-1,sy,bx+bend+7,sy+3,'ink'); rect(im,bx+bend-1,sy,bx+bend+7,sy,'line'); put(im,bx+bend+3,sy+1,'wall_1')
    rect(im,lx+bend2-1,sy,lx+bend2+9,sy+3,'ink'); rect(im,lx+bend2-1,sy,lx+bend2+9,sy,'line'); put(im,lx+bend2+4,sy+1,'wall_1')

out=os.path.normpath(OUT); os.makedirs(out,exist_ok=True)
sheet=Image.new('RGBA',(W*FRAMES,H), PAL['wall_0']+(255,))
for i in range(FRAMES): draw(sheet,i*W,i)
px=sheet.load(); bg=PAL['wall_0']
for y in range(sheet.height):
    for x in range(sheet.width):
        if px[x,y][:3]==bg: px[x,y]=(0,0,0,0)
sheet.save(os.path.join(out,'sweep_walker_side_64x96.png'))
print('wrote final v5 11x14 head 30 torso 40 legs stride 6')
