#!/usr/bin/env python3
"""SIDE-VIEW 2D OFFICE -- true side cutaway (v130.76 test candidate)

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
DATABASE_RACK_HEIGHT=110
SERVER_ROOM_RACK_HEIGHT=110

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
def top_edge_glints(img,x,y,width,color):
    """Sparse 1px source-facing glints on an object's top bevel; never a halo or a full outline."""
    for start in range(4, max(4, width - 3), 18):
        rect(img, x + start, y, min(x + start + 5, x + width - 2), y, color)
def dither(img,x0,y0,x1,y1,a,b):
    px=img.load(); ca=PAL[a]+(255,); cb=PAL[b]+(255,)
    for y in range(max(0,y0), min(img.height,y1+1)):
        for x in range(max(0,x0), min(img.width,x1+1)):
            px[x,y]= ca if (x+y)&1 else cb

def ambient_fixtures(img):
    """Fixed ceiling fixtures: low violet UV tubes and stale fluorescent panels, never player-following."""
    for x, color in ((156, 'ultraviolet_2'), (438, 'mold_2'), (724, 'mold_2')):
        rect(img,x,28,x+78,34,'steel_0')
        rect(img,x+4,29,x+74,30,'steel_2')
        rect(img,x+8,31,x+70,32,color)


# Room surfaces are left in their authored material colours. The live raster pass applies the three
# fixed ceiling sources to wall, steel, floors and the walker; baked x-zone recolouring is obsolete.

def base_room(bg='wall_1'):
    img=Image.new('RGBA',(W,H), PAL[bg]+(255,))
    # ceiling beams
    rect(img,0,0,W-1,CEIL_Y,'panel')
    for x in range(0,W,82):
        rect(img,x,CEIL_Y,x+12,CEIL_Y+8,'line')
        rect(img,x,CEIL_Y+8,x+12,CEIL_Y+10,'panel2')
    rect(img,0,CEIL_Y+10,W-1,CEIL_Y+11,'line')
    ambient_fixtures(img)
    # back wall
    rect(img,0,CEIL_Y+12,W-1,FLOOR_Y,'panel2')
    # windows -- side-view office has tall windows on back wall
    for wx in (80, 340, 600, 820):
        if wx+90 > W: continue
        # Put the night glazing inside the opening camera crop (CameraY=258), not above it.
        # The same measured sill row is the start of the mullion-shadow projection in SweepLighting.
        top, bottom = 282, 402
        rect(img,wx, top, wx+90, bottom, 'void')
        frame(img,wx,top,wx+90,bottom,'line')
        # mullion and transom
        rect(img,wx+44,top,wx+46,bottom,'line')
        rect(img,wx,340,wx+90,342,'line')
        # Deep city glass: staggered neighboring towers and a restrained handful of lit office windows.
        dither(img,wx+4,top+4,wx+42,bottom-3,'void','wall_0')
        dither(img,wx+48,top+4,wx+86,bottom-3,'void','wall_0')
        for bx, tower_top, tower_w in ((wx+5,366,14),(wx+22,350,18),(wx+51,362,15),(wx+69,334,15)):
            rect(img,bx,tower_top,bx+tower_w, bottom-4,'panel')
            rect(img,bx,tower_top,bx+tower_w,tower_top+2,'panel2')
            row= tower_top+8
            while row < bottom-8:
                for lx in range(bx+3,bx+tower_w-2,6):
                    if (lx + row + wx) % 3 == 0:
                        light='glow_amber' if (lx + row) % 2 else 'ultraviolet_2'
                        rect(img,lx,row,lx+1,row+1,light)
                row += 12
        # sill highlight
        rect(img,wx,bottom,wx+90,bottom+2,'linehi')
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
    top_edge_glints(img,dx+2,dy,82,'wood_4')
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


def filing_cabinet(img, x, width=48, height=104):
    """Recognizable steel filing cabinet: plinth, separate drawers, label pulls and lock."""
    y=FLOOR_Y-height
    rect(img,x,y,x+width,y+height,'steel_0'); frame(img,x,y,x+width,y+height,'line')
    rect(img,x+3,y+3,x+width-3,y+height-3,'steel_1')
    top_edge_glints(img,x+2,y+1,width-4,'steel_3')
    for row in range(4):
        top=y+5+row*((height-12)//4)
        bottom=y+top-y+(height-12)//4-2
        rect(img,x+5,top,x+width-5,bottom,'steel_2' if row<3 else 'steel_1')
        rect(img,x+width//2-7,top+4,x+width//2+7,top+5,'linehi')
        rect(img,x+width//2-1,top+2,x+width//2+1,top+7,'brass')
    rect(img,x+2,FLOOR_Y-4,x+width-2,FLOOR_Y-1,'line')


def paper_stack(img, x, ybase=FLOOR_Y-58, sheets=7):
    """Uneven, offset paper reams; thin edge stripes and a curled top corner make sheets read as paper."""
    for i in range(sheets):
        ox=(i%3)-1
        yy=ybase-i*2
        rect(img,x+ox,yy,x+27+ox,yy+2,'paper_1')
        rect(img,x+ox,yy,x+24+ox,yy,'paper_2')
        rect(img,x+21+ox,yy,x+27+ox,yy+1,'paper_3')
    rect(img,x+3,ybase-sheets*2+2,x+15,ybase-sheets*2+2,'ink')


def storage_box(img, x, ybase=FLOOR_Y):
    """Cardboard records carton with folded flaps, a hand-hole and a legible archive label."""
    y=ybase-38
    rect(img,x,y,x+44,ybase-1,'wood_1'); frame(img,x,y,x+44,ybase-1,'wood_3')
    top_edge_glints(img,x+2,y+1,40,'wood_4')
    rect(img,x+3,y+3,x+21,y+9,'wood_2'); rect(img,x+23,y+3,x+41,y+9,'wood_2')
    rect(img,x+15,y+13,x+29,y+18,'paper_2')
    rect(img,x+17,y+14,x+27,y+15,'ink')
    rect(img,x+18,y+29,x+26,y+31,'wood_0')


def server_rack(img, x, ytop=FLOOR_Y-214, width=82, rear=False):
    """Rack cabinet with a floor-contact base; front/rear faces alternate by aisle."""
    rect(img,x,ytop,x+width,FLOOR_Y-1,'steel_0'); frame(img,x,ytop,x+width,FLOOR_Y-1,'line')
    rect(img,x+4,ytop+4,x+width-4,FLOOR_Y-5,'steel_1')
    # vertical rack rails and numbered rack units
    rect(img,x+8,ytop+7,x+10,FLOOR_Y-7,'steel_3')
    rect(img,x+width-10,ytop+7,x+width-8,FLOOR_Y-7,'steel_3')
    for y in range(ytop+10,FLOOR_Y-18,20):
        rect(img,x+12,y,x+width-12,y+13,'panel2')
        if rear:
            # rear exhaust: paired fan grilles, not glowing front-facing drive LEDs
            for gx in (x+22,x+47):
                frame(img,gx,y+2,gx+15,y+10,'steel_3')
                put(img,gx+7,y+6,'steel_0')
            put(img,x+width-17,y+4,'signaldim')
        else:
            # front intake: repeated horizontal perforation marks and a small status pair
            for sy in (y+3,y+6,y+9): rect(img,x+16,sy,x+width-20,sy,'steel_3')
            put(img,x+width-17,y+3,'signaldim')
            put(img,x+width-17,y+7,'danger' if y in (ytop+50,ytop+110) else 'muted')
        # unit number label and screw/rail markers
        rect(img,x+13,y+11,x+24,y+12,'paper_1')
        put(img,x+5,y+5,'brass'); put(img,x+width-6,y+5,'brass')
    # top exhaust/air intake cap and toe kick
    rect(img,x-2,ytop-4,x+width+2,ytop+2,'steel_2')
    top_edge_glints(img,x+2,ytop-4,width-4,'steel_3')
    rect(img,x+2,FLOOR_Y-8,x+width-2,FLOOR_Y-1,'steel_2')


def cable_tray(img, x0, x1, y):
    """Overhead cable tray and restrained bundled drops, kept off the floor circulation route."""
    rect(img,x0,y,x1,y+3,'steel_0'); rect(img,x0,y+3,x1,y+4,'steel_3')
    for x in range(x0+8,x1,18):
        put(img,x,y+1,'red_1'); put(img,x+1,y+1,'cyan_1')


def cable_drop(img, x, y0, y1):
    """A narrow service bundle links the overhead tray to a rack without spanning open floor."""
    rect(img,x,y0,x+2,y1,'steel_0')
    put(img,x,y0,'red_1'); put(img,x+1,y0,'cyan_1')


def waiting_bench(img):
    """Wall-side waiting bench with back supports and two legs planted on the floor datum."""
    rect(img,426,FLOOR_Y-26,500,FLOOR_Y-19,'steel_1')
    rect(img,430,FLOOR_Y-44,435,FLOOR_Y-26,'steel_2')
    rect(img,491,FLOOR_Y-44,496,FLOOR_Y-26,'steel_2')
    rect(img,430,FLOOR_Y-44,496,FLOOR_Y-40,'steel_1')
    rect(img,430,FLOOR_Y-18,435,FLOOR_Y-1,'steel_2')
    rect(img,491,FLOOR_Y-18,496,FLOOR_Y-1,'steel_2')
    rect(img,429,FLOOR_Y-2,436,FLOOR_Y-1,'steel_3')
    rect(img,490,FLOOR_Y-2,497,FLOOR_Y-1,'steel_3')


def make_desk():
    img=base_room('wall_1')
    img._name='desk'
    for xd in (40, 300, 700):
        desk_side(img,xd)
    # Staff left records on the filing run; paper stacks sit ON desk surfaces, boxes stay against the wall.
    paper_stack(img,96,ybase=FLOOR_Y-58,sheets=8)
    paper_stack(img,338,ybase=FLOOR_Y-58,sheets=5)
    filing_cabinet(img,205,width=54,height=112)
    filing_cabinet(img,514,width=46,height=96)
    storage_box(img,584); storage_box(img,632)
    # An unused office printer and a small shared work table break up the repeated workstation silhouette.
    rect(img,458,FLOOR_Y-45,500,FLOOR_Y-18,'steel_1'); frame(img,458,FLOOR_Y-45,500,FLOOR_Y-18,'line')
    rect(img,463,FLOOR_Y-41,495,FLOOR_Y-34,'steel_2'); rect(img,467,FLOOR_Y-32,491,FLOOR_Y-29,'paper_1')
    rect(img,442,FLOOR_Y-18,516,FLOOR_Y-13,'wood_2')
    rect(img,447,FLOOR_Y-13,453,FLOOR_Y-1,'wood_1'); rect(img,505,FLOOR_Y-13,511,FLOOR_Y-1,'wood_1')
    fire_exit(img,800)
    img.save(os.path.join(OUT,'sweep_desk_960x540.png'))
    print("wrote desk 960x540")

def make_corridor():
    img=base_room('wall_1')
    img._name='corridor'
    # corridor: fewer desks, more doors along back wall
    for xd in (60, 700):
        desk_side(img,xd)
    # Filing cabinets and a waiting bench make this read as a lived-in corridor, not a row of desks.
    filing_cabinet(img,132,width=44,height=100)
    filing_cabinet(img,612,width=52,height=116)
    paper_stack(img,716,ybase=FLOOR_Y-56,sheets=6)  # base row meets the desk top at y=406
    waiting_bench(img)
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
    # A records/data room: labeled cabinet drawers, paper archive cartons, and only a few actual compute racks.
    rack_top=FLOOR_Y-DATABASE_RACK_HEIGHT
    server_rack(img,28,ytop=rack_top,width=76,rear=False)
    server_rack(img,136,ytop=rack_top,width=76,rear=True)
    server_rack(img,244,ytop=rack_top,width=76,rear=False)
    filing_cabinet(img,370,width=54,height=132)
    filing_cabinet(img,436,width=54,height=132)
    # This stack was suspended above the empty aisle. Sit it on the filing cabinet at x=436, top y=328.
    paper_stack(img,448,ybase=FLOOR_Y-132-2,sheets=10)
    storage_box(img,572); storage_box(img,624); storage_box(img,672)
    # Open audit station: monitor, keyboard and a loose printout make the room's records purpose readable.
    rect(img,736,FLOOR_Y-78,840,FLOOR_Y-72,'wood_2')
    rect(img,748,FLOOR_Y-72,754,FLOOR_Y-2,'wood_1'); rect(img,824,FLOOR_Y-72,830,FLOOR_Y-2,'wood_1')
    rect(img,774,FLOOR_Y-108,814,FLOOR_Y-79,'steel_1'); frame(img,774,FLOOR_Y-108,814,FLOOR_Y-79,'line')
    rect(img,779,FLOOR_Y-103,809,FLOOR_Y-84,'teal_1')
    rect(img,760,FLOOR_Y-80,779,FLOOR_Y-77,'key_1')
    paper_stack(img,818,ybase=FLOOR_Y-80,sheets=4)
    elevator_shaft(img,880)
    cable_tray(img,36,344,270)
    for x in (66,174,282):
        cable_drop(img,x,275,rack_top-4)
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
    # Fixed ceiling spill also reaches the one-screen lift; it is room light, not a character effect.
    ambient_fixtures(img)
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
    # The live camera starts at y=258. At the runtime 0.75 scale, the 96px walker draws 72px tall.
    # A 110px rack is 1.53x that actor in the crop, 46% shorter than the old 202 visible rows.
    rack_top=FLOOR_Y-SERVER_ROOM_RACK_HEIGHT
    # Distinct hot/cold aisles: alternate the rack fronts and exhaust backs.
    rack_positions=((24,False),(124,True),(246,False),(346,True),(468,False),(568,True),(690,False))
    for bx,rear in rack_positions:
        server_rack(img,bx,ytop=rack_top,width=84,rear=rear)
    # Open failed rack, restrained red status only (no room-wide alarm wash).
    server_rack(img,790,ytop=rack_top,width=82,rear=False)
    for y in range(rack_top+10,FLOOR_Y-18,20):
        put(img,854,y+3,'danger'); put(img,854,y+7,'danger')
    # The tray runs just above the shorter racks; short drops visibly connect it to each cabinet.
    cable_tray(img,24,870,284)
    for bx,_rear in rack_positions+((790,False),):
        cable_drop(img,bx+40,289,rack_top-4)
    # Retired chassis and a coil of cable on a low maintenance cart. Its wheels now meet the floor line.
    rect(img,796,FLOOR_Y-26,864,FLOOR_Y-4,'steel_1'); frame(img,796,FLOOR_Y-26,864,FLOOR_Y-4,'line')
    rect(img,802,FLOOR_Y-22,858,FLOOR_Y-16,'steel_2')
    rect(img,802,FLOOR_Y-4,808,FLOOR_Y-1,'steel_0'); rect(img,852,FLOOR_Y-4,858,FLOOR_Y-1,'steel_0')
    elevator_shaft(img,880)
    img.save(os.path.join(OUT,'sweep_server_960x540.png'))
    print("wrote server")

def main():
    os.makedirs(OUT, exist_ok=True)
    make_desk(); make_corridor(); make_database(); make_server(); make_lift()
    print("side-view rooms done, floor at", FLOOR_Y)
    return 0
if __name__=='__main__': raise SystemExit(main())
