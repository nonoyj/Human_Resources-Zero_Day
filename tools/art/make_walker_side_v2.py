#!/usr/bin/env python3
"""SUIT WALKER v2 -- correct 1:7.5 proportion, black void face."""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL = {k: tuple(v[:3]) for k,v in ONE.items()}
OUT = os.path.join(os.path.dirname(__file__), '..','..','art','kit','sweep')
W,H,FRAMES = 64,96,4
def put(img,x,y,k):
    if 0<=x<img.width and 0<=y<img.height and k in PAL: img.load()[x,y]=PAL[k]+(255,)
def rect(img,x0,y0,x1,y1,k):
    c=PAL.get(k,(255,0,255))+(255,); px=img.load()
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)): px[x,y]=c
def oval(img,ox,oy,rw,rh,fill,line):
    f=PAL[fill]+(255,); L=PAL[line]+(255,); px=img.load()
    for dy in range(rh):
        for dx in range(rw):
            nx=(dx-rw/2)/(rw/2); ny=(dy-rh/2)/(rh/2)
            d2=nx*nx+ny*ny
            if d2<=1.0:
                px[ox+dx,oy+dy]= L if d2>0.78 else f

def draw(img, ox, fi):
    bobs=[0,1,0,-1]; arms=[-5,0,5,0]; legs=[7,3,-7,-3]
    bob=bobs[fi]; arm=arms[fi]; lead=legs[fi]; back=-lead
    # H=96, head 13px (96/7.5~13), neck 4, torso 30, legs 32, feet 6 = 85 + margins
    # Adjusted compact: head 16x18, body fills rest
    hx,hy=ox+22, 4+bob; hw,hh=16,18
    oval(img, hx, hy, hw, hh, 'void','line')
    # nose 2px forward
    put(img,hx+hw-1, hy+hh//2,'void'); put(img,hx+hw, hy+hh//2,'void')
    put(img,hx+hw, hy+hh//2+1,'void')
    # ear notch
    put(img,hx+4, hy+hh//2,'skin_1'); put(img,hx+4, hy+hh//2+1,'skin_1')
    # neck + collar
    ny=hy+hh
    rect(img, ox+28,ny,ox+34,ny+3,'skin_1')
    rect(img, ox+24,ny+2,ox+40,ny+3,'paper')
    rect(img, ox+30,ny+3,ox+31,ny+14,'ink') # tie
    # torso -- jacket squared shoulders
    ty=ny+4; th=28
    rect(img, ox+16,ty,ox+44,ty+th,'steel_1')
    rect(img, ox+16,ty,ox+44,ty+1,'steel_3') # shoulder highlight
    rect(img, ox+24,ty+3,ox+28,ty+9,'paper') # lapel shirt
    # button + pocket
    put(img,ox+30,ty+12,'line'); put(img,ox+30,ty+14,'line')
    put(img,ox+37,ty+8,'linehi'); put(img,ox+38,ty+8,'linehi')
    # jacket edges
    rect(img,ox+16,ty,ox+16,ty+th,'line'); rect(img,ox+44,ty,ox+44,ty+th,'line')
    rect(img,ox+16,ty+th,ox+44,ty+th,'line')
    # arm -- sleeve
    ax=ox+15+arm; ay=ty+5; aw,ah=8,22
    rect(img,ax,ay,ax+aw,ay+ah,'steel_0')
    rect(img,ax+aw,ay,ax+aw,ay+ah,'line')
    # hand + cuff
    rect(img,ax+1,ay+ah,ax+6,ay+ah+5,'skin_1')
    rect(img,ax+1,ay+ah,ax+6,ay+ah,'paper')
    # legs
    lt=ty+th
    lb=ox+26+back; rect(img,lb,lt,lb+9,lt+26,'wall_0') # back darker
    ll=ox+22+lead; rect(img,ll,lt,ll+10,lt+26,'wall_1')
    put(img,ox+31,lt+2,'wall_0')
    # shoes -- long toe side-view
    sy=lt+26
    rect(img,lb-2,sy,lb+10,sy+4,'ink'); rect(img,lb-2,sy,lb+10,sy,'line')
    rect(img,ll-2,sy,ll+13,sy+4,'ink'); rect(img,ll-2,sy,ll+13,sy,'line')
    rect(img,ll+8,sy+1,ll+11,sy+2,'wall_1')

sheet_w, sheet_h = W*FRAMES, H
bg = Image.new('RGBA',(sheet_w,sheet_h), PAL['wall_0']+(255,))
for i in range(FRAMES): draw(bg, i*W, i)
# wall_0 -> transparent
px=bg.load(); bg_rgb=PAL['wall_0']
for y in range(sheet_h):
    for x in range(sheet_w):
        r,g,b,a=px[x,y]
        if (r,g,b)==bg_rgb: px[x,y]=(0,0,0,0)
out=os.path.normpath(OUT)
bg.save(os.path.join(out,'sweep_walker_side_64x96.png'))
for i in range(FRAMES):
    bg.crop((i*W,0,(i+1)*W,H)).save(os.path.join(out, f'sweep_walker_side_f{i}.png'))
print(f"wrote sweep_walker_side 256x96 + 4 frames")
