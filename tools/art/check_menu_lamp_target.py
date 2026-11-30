import re, zlib, struct, sys

def png_ink(path):
    d=open(path,'rb').read(); pos=8; w=h=None; idat=b''
    while pos<len(d):
        ln=struct.unpack('>I',d[pos:pos+4])[0]; typ=d[pos+4:pos+8]; data=d[pos+8:pos+8+ln]
        if typ==b'IHDR': w,h,bd,ct=struct.unpack('>IIBB',data[:10])
        elif typ==b'IDAT': idat+=data
        elif typ==b'IEND': break
        pos+=12+ln
    raw=zlib.decompress(idat); bpp=4; stride=w*bpp
    out=[]; prev=bytearray(stride); i=0
    for y in range(h):
        f=raw[i]; i+=1; line=bytearray(raw[i:i+stride]); i+=stride
        for x in range(stride):
            a=line[x-bpp] if x>=bpp else 0
            b=prev[x]; c=prev[x-bpp] if x>=bpp else 0
            if f==1: line[x]=(line[x]+a)&255
            elif f==2: line[x]=(line[x]+b)&255
            elif f==3: line[x]=(line[x]+(a+b)//2)&255
            elif f==4:
                pp=a+b-c; pa=abs(pp-a); pb=abs(pp-b); pc=abs(pp-c)
                pr=a if (pa<=pb and pa<=pc) else (b if pb<=pc else c)
                line[x]=(line[x]+pr)&255
        out.append(bytes(line)); prev=line
    return w,h,out

w,h,rows = png_ink("art/kit/menu/lamp.png")
ink=set()
for y in range(h):
    r=rows[y]
    for x in range(w):
        if r[x*4+3]>0: ink.add((x,y))

# the constants, read out of the source so the gate cannot drift from the code
src=open("unity/Assets/Scripts/Core/Rules/MenuLayout.cs",encoding="utf-8").read()
LampX=int(re.search(r"LampX\s*=\s*(\d+)",src).group(1))
LampY=int(re.search(r"LampY\s*=\s*(\d+)",src).group(1))
body=src[src.index("public static bool InLamp(int x, int y)"):]
body=body[:body.index("return false;")+len("return false;")]
rects=[tuple(int(v) for v in m) for m in re.findall(r"x\s*>=\s*(\d+)\s*&&\s*x\s*<=\s*(\d+)\s*&&\s*y\s*>=\s*(\d+)\s*&&\s*y\s*<=\s*(\d+)",body)]
if not rects:
    print("FAIL: the menu lamp's target is a BOUNDING BOX, not the fixture's own parts. "
          "A rectangle round a 56x132 sprite answers on the empty pixels beside the shade and below the base, "
          "which the player reported as 'it can be clicked anywhere near it, not exactly in it' (BUG-168). "
          "Enumerate the shade / pole / base rects and this gate will check them against the PNG.")
    sys.exit(1)

# Blit puts PNG row y at canvas row LampY+y, so canvas pixel (LampX+x, LampY+y) is ink iff (x,y) is ink
minx=min(x for x,y in ink); maxx=max(x for x,y in ink)
miny=min(y for x,y in ink); maxy=max(y for x,y in ink)
print(f"ink bbox in sprite coords: x {minx}..{maxx}  y {miny}..{maxy}   (canvas x {LampX+minx}..{LampX+maxx}, y {LampY+miny}..{LampY+maxy})")

missed=[]; outside=[]; accepted=0
for cy in range(LampY-8, LampY+h+9):
    for cx in range(LampX-8, LampX+w+9):
        drawn = (cx-LampX, cy-LampY) in ink
        inrect = any(x1<=cx<=x2 and y1<=cy<=y2 for x1,x2,y1,y2 in rects)
        if inrect: accepted+=1
        if drawn and not inrect: missed.append((cx,cy))
        # 1 px of tolerance on the fixture's own outline, and NOTHING below its base
        if inrect and not drawn:
            sx, sy = cx-LampX, cy-LampY
            if sx < minx-1 or sx > maxx+1 or sy < miny-1 or sy > maxy+1:
                outside.append((cx,cy))

print(f"target accepts {accepted} canvas pixels of {len(ink)} ink pixels")
print(f"ink the target MISSES: {len(missed)}")
print(f"accepted pixels OUTSIDE the fixture's own outline: {len(outside)}")
if outside[:5]: print("  e.g.", outside[:5])
fail=False
if missed:
    print(f"FAIL: {len(missed)} painted pixels of the lamp do not answer, e.g. {missed[:6]}"); fail=True
if outside:
    print("FAIL: the lamp's target reaches past its own outline -- a click on the wall or the desk beside/below it switches the lamp"); fail=True
if not fail:
    print("PASS: the menu lamp answers on every pixel it is drawn on, and nowhere else")
sys.exit(1 if fail else 0)
