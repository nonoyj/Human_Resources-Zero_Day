#!/usr/bin/env python3
"""SIDE-VIEW 2D OFFICE -- true side cutaway (v130.75 test candidate)

Replaces flat front-wall rooms with platformer side-view.
Floor at y=460 (FloorRow), ceiling beams above, back wall with windows,
desks as side silhouettes, elevator shaft on right wall.
Same palette, same Flat painter -- copy not resemblance.

All 960x540, floor band 460..540 is walkable ground.
"""
from PIL import Image
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from art_palette import PALETTE as ONE
PAL={k:tuple(v[:3]) for k,v in ONE.items()}
OUT=os.path.join(os.path.dirname(__file__), '..','..','art','kit','sweep')
W,H=960,540
FLOOR_Y=460
CEIL_Y=24

def put(img,x,y,k):
    if 0<=x<img.width and 0<=y<img.height and k in PAL: img.load()[x,y]=PAL[k]+(255,)
def rect(img,x0,y0,x1,y1,k):
    if k not in PAL: return
    c=PAL[k]+(255,); px=img.load()
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)): px[x,y]=c
def frame(img,x0,y0,x1,y1,k):
    rect(img,x0,y0,x1,y0,k); rect(img,x0,y1,x1,y1,k)
    rect(img,x0,y0,x0,y1,k); rect(img,x1,y0,x1,y1,k)
def dither(img,x0,y0,x1,y1,a,b):
    px=img.load(); ca=PAL[a]+(255,); cb=PAL[b]+(255,)
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)):
            px[x,y]= ca if (x+y)&1 else cb

def base_room(bg='wall_1'):
    img=Image.new('RGBA',(W,H), PAL[bg]+(255,))
    # ceiling beams
    rect(img,0,0,W-1,CEIL_Y,'panel')
    for x in range(0,W,82):
        rect(img,x,CEIL_Y,x+12,CEIL_Y+8,'line')
        rect(img,x,CEIL_Y+8,x+12,CEIL_Y+10,'panel2')
    rect(img,0,CEIL_Y+10,W-1,CEIL_Y+11,'line')
    # back wall
    rect(img,0,CEIL_Y+12,W-1,FLOOR_Y,'panel2')
    # windows -- side-view office has tall windows on back wall
    for wx in (80, 340, 600, 820):
        if wx+90 > W: continue
        rect(img,wx, 60, wx+90, 180, 'void')
        frame(img,wx,60,wx+90,180,'line')
        # mullion
        rect(img,wx+44,60,wx+46,180,'line')
        rect(img,wx,118,wx+90,120,'line')
        # city glow inside
        dither(img,wx+4,64,wx+42,90,'void','panel')
        dither(img,wx+48,64,wx+86,90,'void','panel')
        for bx,by in ((wx+10,100),(wx+30,96),(wx+60,102)):
            put(img,bx,by,'glow_amber'); put(img,bx+1,by,'glow_amber')
        # sill highlight
        rect(img,wx,180,wx+90,182,'linehi')
    # floor platform
    rect(img,0,FLOOR_Y,W-1,H-1,'floor_1')
    rect(img,0,FLOOR_Y,W-1,FLOOR_Y+2,'line')
    rect(img,0,FLOOR_Y+2,W-1,FLOOR_Y+3,'linehi')
    # floor planks detail
    for x in range(0,W,44):
        rect(img,x,FLOOR_Y+8,x, H-1,'floor_0')
    # baseboard
    rect(img,0,FLOOR_Y-6,W-1,FLOOR_Y-1,'panel')
    rect(img,0,FLOOR_Y-1,W-1,FLOOR_Y,'line')
    return img

def desk_side(img, x):
    """Side-view desk: long top + legs, monitor facing viewer (front-on is okay -- Papers Please does this)"""
    dx=x; dy=FLOOR_Y-54
    # desk top
    rect(img,dx,dy,dx+86,dy+6,'wood_2')
    rect(img,dx,dy,dx+86,dy+1,'wood_3')
    rect(img,dx,dy+6,dx+86,dy+7,'line')
    # legs
    rect(img,dx+6,dy+7,dx+12,FLOOR_Y-1,'wood_1')
    rect(img,dx+74,dy+7,dx+80,FLOOR_Y-1,'wood_1')
    # monitor on desk -- seen side-angle: thin bezel + glowing front
    rect(img,dx+22,dy-22,dx+52,dy,'panel2')
    frame(img,dx+22,dy-22,dx+52,dy,'line')
    rect(img,dx+26,dy-18,dx+48,dy-4,'scr_0')
    rect(img,dx+28,dy-16,dx+46,dy-6,'glow_teal')
    # keyboard
    rect(img,dx+10,dy+2,dx+36,dy+5,'key_1')
    # chair -- side view, back + seat
    rect(img,dx+58,dy-14,dx+64,FLOOR_Y-20,'panel') # back
    rect(img,dx+58,FLOOR_Y-20,dx+82,FLOOR_Y-10,'panel2') # seat
    rect(img,dx+60,FLOOR_Y-10,dx+64,FLOOR_Y-1,'panel')
    rect(img,dx+78,FLOOR_Y-10,dx+82,FLOOR_Y-1,'panel')

def elevator_shaft(img, x):
    ex=x; ey=FLOOR_Y-140
    rect(img,ex-2,ey,ex+70,FLOOR_Y,'panel')
    frame(img,ex-2,ey,ex+70,FLOOR_Y,'line')
    # doors closed -- brushed steel with centre seam
    rect(img,ex,ey+4,ex+68,FLOOR_Y-2,'steel_1')
    rect(img,ex+34,ey+4,ex+35,FLOOR_Y-2,'line')
    rect(img,ex+2,ey+6,ex+30,ey+8,'steel_3') # highlight
    rect(img,ex+38,ey+6,ex+66,ey+8,'steel_3')
    # call button
    rect(img,ex-14,FLOOR_Y-80,ex-4,FLOOR_Y-60,'panel2')
    frame(img,ex-14,FLOOR_Y-80,ex-4,FLOOR_Y-60,'line')
    put(img,ex-11,FLOOR_Y-72,'glow_amber'); put(img,ex-10,FLOOR_Y-71,'warn')
    # floor indicator above
    rect(img,ex+12,ey-16,ex+58,ey-2,'void')
    frame(img,ex+12,ey-16,ex+58,ey-2,'line')
    # lit floor number (corruption hint -- warmer higher floors)
    if '_database' in getattr(img,'_name',''):
        rect(img,ex+28,ey-12,ex+42,ey-6,'glow_amber')
    elif '_server' in getattr(img,'_name',''):
        rect(img,ex+26,ey-12,ex+44,ey-6,'danger')

def fire_exit(img, x):
    """The desk floor ends at a fire exit, not a lift that does not exist on this floor."""
    top=FLOOR_Y-140
    rect(img,x-2,top,x+70,FLOOR_Y,'panel')
    frame(img,x-2,top,x+70,FLOOR_Y,'line')
    rect(img,x,top+3,x+68,FLOOR_Y-2,'wood_1')
    rect(img,x+5,top+8,x+63,FLOOR_Y-40,'panel2')
    frame(img,x+5,top+8,x+63,FLOOR_Y-40,'line')
    # panic bar and warm exit marker, both readable as hardware rather than a lift control
    rect(img,x+18,FLOOR_Y-62,x+60,FLOOR_Y-57,'steel_3')
    rect(img,x+18,FLOOR_Y-64,x+60,FLOOR_Y-63,'line')
    rect(img,x+10,top-18,x+58,top-4,'panel')
    frame(img,x+10,top-18,x+58,top-4,'line')
    rect(img,x+15,top-14,x+53,top-8,'glow_red')


def make_desk():
    img=base_room('wall_1')
    img._name='desk'
    for xd in (40, 260, 480, 680):
        desk_side(img,xd)
    fire_exit(img,880)
    img.save(os.path.join(OUT,'sweep_desk_960x540.png'))
    print("wrote desk 960x540")

def make_corridor():
    img=base_room('wall_1')
    img._name='corridor'
    # corridor: fewer desks, more doors along back wall
    for xd in (60, 700):
        desk_side(img,xd)
    # hallway doors -- side view doors set into back wall
    for dx in (180, 360, 540):
        rect(img,dx,FLOOR_Y-120,dx+52,FLOOR_Y,'panel2')
        frame(img,dx,FLOOR_Y-120,dx+52,FLOOR_Y,'line')
        rect(img,dx+6,FLOOR_Y-110,dx+46,FLOOR_Y-40,'panel')
        frame(img,dx+6,FLOOR_Y-110,dx+46,FLOOR_Y-40,'line')
        put(img,dx+40,FLOOR_Y-80,'linehi') # handle
        # room number
        rect(img,dx+12,FLOOR_Y-116,dx+40,FLOOR_Y-112,'void')
    elevator_shaft(img,880)
    # also stairs down at left
    # stairs icon -- simple zigzag
    for i in range(5):
        rect(img, 12+i*8, FLOOR_Y- (i+1)*8, 12+(i+1)*8, FLOOR_Y- i*8, 'panel')
    img.save(os.path.join(OUT,'sweep_corridor_960x540.png'))
    print("wrote corridor")

def make_database():
    img=base_room('panel2')
    img._name='database'
    # database: no desks, server racks / trays along back
    for bx in range(20, 700, 160):
        x0=bx
        rect(img,x0, FLOOR_Y-180, x0+120, FLOOR_Y,'panel')
        frame(img,x0, FLOOR_Y-180, x0+120, FLOOR_Y,'line')
        for y in range(FLOOR_Y-170, FLOOR_Y-10, 10):
            rect(img,x0+6,y,x0+114,y+6,'steel_1')
            put(img,x0+10,y+2,'glow_teal')
        # bay divider
        rect(img,x0+118, FLOOR_Y-180, x0+120, FLOOR_Y,'line')
    # open bay lit amber
    rect(img,700, FLOOR_Y-180, 820, FLOOR_Y,'void')
    rect(img,702, FLOOR_Y-178, 818, FLOOR_Y-2,'glow_amber')
    for y in range(FLOOR_Y-170, FLOOR_Y-20,10):
        rect(img,708,y,812,y+6,'panel2')
    frame(img,700,FLOOR_Y-180,820,FLOOR_Y,'line')
    elevator_shaft(img,880)
    img.save(os.path.join(OUT,'sweep_database_960x540.png'))
    print("wrote database")

def make_lift():
    """A one-screen-wide elevator LANDING in side elevation, not the old front-on cab graphic."""
    img=Image.new('RGBA',(480,540), PAL['wall_1']+(255,))
    # ceiling and back wall, with a structural shaft running up beyond the crop
    rect(img,0,0,479,24,'panel')
    for x in range(0,480,80):
        rect(img,x,24,x+10,34,'line')
        rect(img,x,34,x+10,36,'panel2')
    rect(img,0,36,479,FLOOR_Y-8,'panel2')
    for x in (96,192,288):
        rect(img,x,44,x+2,FLOOR_Y-10,'panel')
        rect(img,x+4,44,x+5,FLOOR_Y-10,'line')
    # far-right shaft opening and double-panel lift doors, seen edge-on in the room's side cutaway
    rect(img,372,FLOOR_Y-140,468,FLOOR_Y-1,'panel')
    frame(img,372,FLOOR_Y-140,468,FLOOR_Y-1,'line')
    rect(img,378,FLOOR_Y-134,460,FLOOR_Y-3,'steel_1')
    rect(img,418,FLOOR_Y-132,420,FLOOR_Y-4,'line')
    rect(img,382,FLOOR_Y-130,414,FLOOR_Y-128,'steel_3')
    rect(img,424,FLOOR_Y-130,456,FLOOR_Y-128,'steel_3')
    # call plate and floor indicator sit on the wall beside the doors
    rect(img,348,FLOOR_Y-92,364,FLOOR_Y-62,'panel')
    frame(img,348,FLOOR_Y-92,364,FLOOR_Y-62,'line')
    rect(img,353,FLOOR_Y-82,359,FLOOR_Y-74,'glow_amber')
    rect(img,382,FLOOR_Y-158,430,FLOOR_Y-144,'void')
    frame(img,382,FLOOR_Y-158,430,FLOOR_Y-144,'line')
    rect(img,398,FLOOR_Y-154,414,FLOOR_Y-148,'glow_teal')
    # stair landing is visible at the opposite end, matching the WalkState stairs anchor at x=28
    for i in range(5):
        sx=12+i*8; sy=FLOOR_Y-(i+1)*8
        rect(img,sx,sy,sx+8,FLOOR_Y-i*8,'panel')
        rect(img,sx,sy,sx+8,sy+1,'linehi')
    # walkable floor: identical floor datum and finish as the four wide rooms
    rect(img,0,FLOOR_Y,479,539,'floor_1')
    rect(img,0,FLOOR_Y,479,FLOOR_Y+2,'line')
    rect(img,0,FLOOR_Y+2,479,FLOOR_Y+3,'linehi')
    for x in range(0,480,44): rect(img,x,FLOOR_Y+8,x,539,'floor_0')
    rect(img,0,FLOOR_Y-6,479,FLOOR_Y-1,'panel')
    rect(img,0,FLOOR_Y-1,479,FLOOR_Y,'line')
    img.save(os.path.join(OUT,'sweep_lift_480x540.png'))
    print("wrote lift 480x540")

def make_server():
    img=base_room('panel2')
    img._name='server'
    for bx in range(20, 760, 150):
        x0=bx
        rect(img,x0, 80, x0+110, FLOOR_Y,'panel')
        frame(img,x0,80,x0+110,FLOOR_Y,'line')
        for y in range(88, FLOOR_Y-10,12):
            rect(img,x0+6,y,x0+104,y+8,'panel2')
            put(img,x0+12,y+2,'glow_teal'); put(img,x0+18,y+2,'signaldim')
    # faulty rack red
    rect(img,624,80,734,FLOOR_Y,'panel')
    frame(img,624,80,734,FLOOR_Y,'line')
    for y in range(88,FLOOR_Y-10,12):
        rect(img,630,y,728,y+8,'panel2')
        put(img,636,y+2,'danger'); put(img,642,y+2,'danger')
    # knocked machine on floor
    rect(img,800,FLOOR_Y-30, 880, FLOOR_Y-2,'panel2')
    frame(img,800,FLOOR_Y-30,880,FLOOR_Y-2,'line')
    put(img,860,FLOOR_Y-20,'glow_red')
    elevator_shaft(img,880)
    img.save(os.path.join(OUT,'sweep_server_960x540.png'))
    print("wrote server")

def main():
    os.makedirs(OUT, exist_ok=True)
    make_desk(); make_corridor(); make_database(); make_server(); make_lift()
    print("side-view rooms done, floor at", FLOOR_Y)
    return 0
if __name__=='__main__': raise SystemExit(main())
