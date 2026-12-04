#!/usr/bin/env python3
"""Generate a four-frame, transparent 64x96 side-view suited walker.

Research target: adult stylized 1:7.5 head-height proportion (12.8px per head in 96px
height), jacket shoulder-to-hip ~2.5 heads, leg upper/lower near 2 heads each.
Pixel art uses 13px head, 30px jacket, 23px upper leg, 20px lower leg, 4px shoe, and 2px neck.
Canvas accounting: 1 top +13 head +2 neck +30 torso +2 belt +23 upper leg
+1 knee +20 lower leg +4 shoe =96. Torso remains a documented front-width hybrid
(24->22px) for legibility of the suit details at 64x96; limbs remain side-profile.
"""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..','..','art','kit','sweep'))
W,H,FRAMES=64,96,4

def put(im,x,y,k):
    if 0<=x<im.width and 0<=y<im.height:
        im.putpixel((x,y),PAL[k]+(255,))
def rect(im,x0,y0,x1,y1,k):
    if x1<x0 or y1<y0: return
    im.paste(PAL[k]+(255,), (x0,y0,x1+1,y1+1))
def oval(im,x0,y0,w,h,fill,edge):
    for dy in range(h):
        for dx in range(w):
            nx=(dx-(w-1)/2)/((w-1)/2); ny=(dy-(h-1)/2)/((h-1)/2)
            if nx*nx+ny*ny<=1:
                k=edge if nx*nx+ny*ny>=.72 else fill
                put(im,x0+dx,y0+dy,k)

def draw(im,ox,fi):
    bob=(0,1,0,-1)[fi]
    arm=(-4,0,4,0)[fi]
    stride=(5,2,-5,-2)[fi]
    cy=ox+32
    # Side-profile head: 11x14, facing right; visible ear at rear, tiny nose/eye at front.
    hy=1+bob
    oval(im,cy-5,hy,11,13,'void','line')
    put(im,cy-5,hy+6,'skin_2')                # single rear ear notch; no eye or mouth
    # Neck and shirt collar; neck directly joins chin and shoulder line.
    ny=hy+13
    rect(im,cy-2,ny,cy+2,ny+1,'skin_1')
    put(im,cy-3,ny+2,'paper'); put(im,cy-2,ny+2,'paper')
    put(im,cy+3,ny+2,'paper'); put(im,cy+2,ny+2,'paper')
    # Jacket: shoulder line flat; 4px taper over the last rows to the waist. 30px shoulder-to-hip.
    tx0=cy-12; tx1=cy+11; ty=16
    rect(im,tx0,ty,tx1,ty+23,'steel_1')
    rect(im,tx0,ty,tx1,ty,'steel_3')
    rect(im,tx0,ty,tx0,ty+23,'line'); rect(im,tx1,ty,tx1,ty+23,'line')
    for dy in range(6):
        inset=1 if dy<3 else 2
        y=ty+24+dy
        rect(im,tx0+inset,y,tx1-inset,y,'steel_1')
        put(im,tx0+inset,y,'line'); put(im,tx1-inset,y,'line')
    rect(im,tx0+2,ty+29,tx1-2,ty+29,'line')
    # Lapels, shirt and tie; restrained silhouette detail.
    rect(im,cy-2,ty+3,cy-1,ty+6,'paper'); rect(im,cy+1,ty+3,cy+2,ty+6,'paper')
    rect(im,cy,ty+7,cy+1,ty+17,'ink')
    put(im,tx1-5,ty+10,'linehi'); put(im,tx1-4,ty+10,'linehi')
    # Far arm is slightly darker and behind torso, upper arm->elbow->wrist, cuff and hand.
    ax=tx0-3
    rect(im,ax,ty+7,ax+3,ty+19,'steel_0'); rect(im,ax+3,ty+7,ax+3,ty+19,'line')
    ex=ax+(1 if arm>0 else -1 if arm<0 else 0)
    rect(im,ex,ty+19,ex+3,ty+27,'steel_0'); rect(im,ex+3,ty+19,ex+3,ty+27,'line')
    rect(im,ex,ty+26,ex+3,ty+27,'paper')
    rect(im,ex+1,ty+28,ex+2,ty+31,'skin_1')
    # Belt at the waist, before the two articulated legs.
    rect(im,cy-11,46,cy+10,47,'ink')
    # Walk contact cycle: long upper thigh (~2 heads), knee joint, lower shin and foot.
    back_dx=-stride; lead_dx=stride
    legs=[(cy-10+back_dx,'wall_0',-1 if back_dx<0 else 0,False),
          (cy+1+lead_dx,'wall_1',1 if lead_dx<0 else 0,True)]
    for lx,color,bend,is_front in legs:
        # Upper leg 23px, hip y=48 through knee y=70.
        rect(im,lx,48,lx+7,70,color)
        rect(im,lx,48,lx,70,'line')
        rect(im,lx+7,48,lx+7,70,'line')
        # One-pixel knee joint line, then a 20px lower leg to ankle.
        kx=lx+bend
        rect(im,kx,71,kx+7,71,'line')
        rect(im,kx,72,kx+7,91,color)
        rect(im,kx,72,kx,91,'line')
        rect(im,kx+7,72,kx+7,91,'line')
        # 4px sole; toe points in travel-facing direction (right).
        shoe_x=kx-1
        shoe_end=kx+(9 if is_front else 8)
        rect(im,shoe_x,92,shoe_end,95,'ink')
        rect(im,shoe_x,92,shoe_end,92,'line')
        put(im,kx+3,93,'wall_1')

os.makedirs(OUT,exist_ok=True)
# Transparent canvas; never color-key a legitimate dark trouser color away.
sheet=Image.new('RGBA',(W*FRAMES,H),(0,0,0,0))
for i in range(FRAMES): draw(sheet,i*W,i)
sheet.save(os.path.join(OUT,'sweep_walker_side_64x96.png'))
print('wrote transparent v7: 11x13 head (~1/7.5); 30 torso; 23+20 legs; 4px shoes; 4 frames')
