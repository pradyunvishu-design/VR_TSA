"""Original destination print, equipment symbols and contour map. Only the existing verified font cache is used."""
from hashlib import sha256
from math import sin, cos, pi
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from waypoints import WORK, PRINT
from printwork import Press, TMP, FONTS

NIGHT, MILK, ICE, SUN = "10383e", "fff8e9", "8decdd", "eaae62"


def atrium(p):
    # The gallery's curved balconies, open roof and ginkgo as a three-colour screen print.
    d = p.plate("atrium", 12, 12, 658, 292, NIGHT)
    colors = ("#1a5155", "#347778", "#559693", "#80b7a8")
    for i in range(4):
        h = 212-11*i
        d.ellipse((62+12*i,h+4*i,596-12*i,275-6*i), outline=colors[i], width=3)
    for side in [-1,1]:
        x = lambda a: 329+side*a
        d.polygon([(x(143),136),(x(288),100),(x(288),185),(x(143),209)], fill="#19494e")
        for i in range(7):
            w = 138+25*i
            d.line([(x(w),136-.24*(w-138)),(x(w),208-.16*(w-138))],colors[1],3)
        for y in (64,125,180):
            pts = [(x(132+u),y+8-.00165*u*u) for u in range(0,168)]
            d.line(pts,colors[3] if y<166 else colors[2],6)
            d.line([(u,v+8) for u,v in pts],colors[1],3)
        for i in range(4):
            x0=x(12+i*19)
            d.line([(x0,254),(x(24+i*57),285)],colors[1],3)
        d.line([(x(127),77),(x(127),213)],colors[3],4)
    for i in range(3):
        w,h=202-21*i,32-5*i
        d.ellipse((329-w,44-h,329+w,44+h),outline=colors[1+i],width=3)
    for side in (-1,1):
        x=329+side*81
        d.line((x,52,x,144),colors[2],2)
        d.ellipse((x-6,140,x+6,151),fill="#ebce87")
    for i in range(4):
        d.ellipse((217,188+i*7,441,232+i*7),fill="#17474b",outline=colors[2-i//2],width=3)
    d.ellipse((235,191,423,224),fill="#1d5150",outline="#97c1b1",width=2)
    d.polygon([(318,207),(323,167),(316,125),(329,136),(335,115),(333,171),(340,207)],fill="#e39e58")
    rng = np.random.default_rng(914)
    for j,(endx,endy,rx,ry) in enumerate(((271,138,39,26),(385,136,43,25),(290,108,40,23),
                                         (360,101,42,23),(325,92,32,28),(323,129,42,20))):
        d.line([(326,176),(endx,endy)],fill="#cf8649",width=4)
        for i in range(35):
            a=2*pi*rng.random()
            r=rng.random()**.5
            x=endx+rx*cos(a)*r
            y=endy+ry*sin(a)*r
            k=int(rng.integers(5,12))
            tone = ("#cb7440","#dc8e49","#eaae59","#f2c16e","#f8dc8a")[min(4,max(0,int((122-y)/20+1.5+rng.normal())))]
            d.polygon([(x-k,y),(x-.2*k,y-k*.8),(x+k,y-.4*k),(x+.74*k,y+.6*k),(x-.6*k,y+.51*k)],tone)
    p.ink()


def pulse(d, x, y, scale, ink):
    path = [(-46,0),(-27,0),(-16,-13),(-6,11),(5,-31),(14,24),(22,0),(45,0)]
    d.line([(x+a*scale,y+b*scale) for a,b in path], "#"+ink, max(2,round(6*scale)), joint="curve")


def shared(p):
    d = p.plate("return", 690, 12, 320, 292, NIGHT)
    p.text((160,100),"RETURN",76,MILK,"sans",710,max_w=303)
    p.text((160,190),"TO HUB",76,MILK,"sans",710,max_w=303)
    p.ink()
    d = p.plate("kit",12,322,658,110,"14424a")
    p.text((329,52),"RESPONSE KIT",79,"f5fff5","sans",700,max_w=610)
    p.ink()
    d = p.plate("case",690,322,150,151,"14424a")
    d.rounded_rectangle((55,23,95,69),8,outline="#"+MILK,width=7)
    d.rounded_rectangle((18,43,132,128),14,fill="#14424a",outline="#"+MILK,width=7)
    pulse(d,75,88,.95,ICE)
    p.ink()
    d = p.plate("back",858,322,152,151,NIGHT)
    # Walk into this arch from either side of the aisle.
    d.arc((25,13,127,115),180,360,"#7cd0c4",9)
    d.line([(29,64),(29,127),(48,127)],"#7cd0c4",9)
    d.line([(123,64),(123,127),(104,127)],"#7cd0c4",9)
    d.polygon([(76,47),(45,83),(54,91),(70,72),(70,138),(82,138),(82,72),(98,91),(107,83)],"#"+MILK)
    p.ink()
    d = p.plate("side",520,763,490,90,"13424b")
    pulse(d,83,47,1.1,ICE)
    p.text((160,43),"PULSE",63,MILK,"sans",760,anchor="lm")
    d.line((414,22,414,68),"#588d8b",3)
    for i in range(3):
        d.line([(432+i*13,61),(443+i*13,29)],"#79b9ad",5)
    p.ink()


def trade(p):
    for i,(plate,ink,accent,words,family) in enumerate([
        ("164538","ffefce","f7b56d","Coffee pickup","serif"),
        ("203d56","f3f7ed","efad39","FAMILY LUNCH","head"),
        ("f8b548","202e35","263745","COLLECTION","head"),
        ("244142","fff0da","f69854","PARTS PICKUP","head"),
        ("24483d","f1eed7","efbd72","Trail maps","serif")]):
        d = p.plate(str(i),12 if i<4 else 520,450+i*139 if i<4 else 883,490,114,plate)
        c="#"+accent
        if i==0:
            d.rounded_rectangle((33,47,85,73),10,outline=c,width=5)
            d.arc((73,48,98,67),-90,90,c,5)
            d.line((30,82,91,82),c,4)
            for x in [49,66]:
                d.line([(x,38),(x-4,31),(x,25)],c,4)
        elif i==1:
            d.arc((28,36,94,96),180,360,c,6)
            d.line((19,67,102,67),c,6)
            d.line((32,81,89,81),c,5)
            d.ellipse((56,26,66,36),c)
        elif i==2:
            d.line([(28,39),(63,22),(96,38),(96,78),(62,94),(28,78),(28,39),
                    (62,56),(96,38)],c,5,joint="curve")
            d.line((62,56,62,91),c,5)
            d.line([(44,31),(78,48),(78,64)],c,5)
        elif i==3:
            d.line((39,80,79,41),c,13)
            d.ellipse((27,68,50,91),outline=c,width=6)
            d.polygon([(57,45),(64,25),(79,21),(69,39),(83,47),(94,34),(94,53),(73,64)],fill=c)
        else:
            d.line([(20,79),(50,32),(66,53),(74,40),(100,79),(20,79)],c,5,joint="curve")
            d.line([(32,60),(48,55),(60,63),(82,57)],c,4)
        d.line((120,20,120,94),c,2)
        p.text((305,55),words,55,ink,family,610,max_w=328)
        p.ink()


def elevation(p):
    # Coordinates project the real five path segments. Keep the existing 'RIDGE LOOP' mesh at top left.
    p.plate("chart",520,493,490,252,"f5e9c5")
    y,x = np.mgrid[0:252,0:490].astype("f")
    relief = np.sin(x/87+y/176)*33 + np.cos(y/59-x/120)*28 + 17*np.sin(y/53+x/43)
    relief += gaussian_filter(np.random.default_rng(646).normal(0,19,x.shape),7)
    background=np.stack([233.+.08*relief,227.+.08*relief,196.+.07*relief],axis=-1)
    contours=np.exp(-((np.remainder(relief+6,12)-6)*1.35)**2)
    background-=contours[...,None]*np.array([37,31,27])
    p.card=Image.fromarray(np.uint8(background))
    from PIL import ImageDraw
    p.draw=d=ImageDraw.Draw(p.card)
    d.rectangle((1,1,488,250),outline="#688478",width=4)
    d.rounded_rectangle((71,196,169,225),5,fill="#ebe5cc")
    p.text((120,210),"REFUGE",18,"275346","sans",800)
    d.rounded_rectangle((351,131,470,161),5,fill="#ebe5cc")
    p.text((411,146),"LOOKOUT",18,"275346","sans",800)
    for x0,y0 in ((226,113),(268,180),(305,149),(339,56),(278,54),(200,126)):
        for i in range(3):
            x=x0+i*12
            y=y0+7*(i%2)
            d.polygon([(x-5,y+12),(x,y-2),(x+5,y+12)],"#699074")
            d.line((x,y+10,x,y+16),"#699074",2)
    d.polygon([(14,169),(29,158),(44,169),(40,169),(40,184),(18,184),(18,169)],"#934935")
    d.rectangle((26,174,32,184),fill="#ebe5cc")
    d.line([(441,60),(441,24),(459,30),(441,37)],"#934935",4)
    d.line([(348,223),(459,223)],"#486952",2)
    for i in range(8):
        d.line((348+i*16,219,348+i*16,228),"#486952",2)
    p.ink()


def sheet():
    for family,name,digest in FONTS.values():
        path=TMP/"font"/f"{family}-{name}"
        if not path.exists() or sha256(path.read_bytes()).hexdigest()!=digest:
            raise ValueError(f"Use the verified Places font cache for {family}.")
    p=Press(1024)
    atrium(p)
    shared(p)
    trade(p)
    elevation(p)
    return p


if __name__=="__main__":
    WORK.mkdir(parents=True,exist_ok=True)
    sheet().sheet.save(WORK/PRINT)
