"""Finishes, original gallery signage and daylight studies for the existing atrium."""
from math import sin,cos,radians
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from survey import vec,X,Y,Z
from geometry import STEEL,ENAMEL
from printwork import Press

BIRCH="c59465"
OAK_GOLD="b78251"
OAK_DARK="795037"
TEAK="8c6041"
BARK="573d2e"
BARK_SUN="81533a"
CERAMIC="e7e0cf"
OYSTER="d8d0bd"
MARBLE="d5d4c7"
GROUND="cfc9b8"
INLAY="8e9b91"
BRONZE="896546"
BRASS="be985e"
CHAMPAGNE="d3af72"
CHROME="acb8b8"
BLACKENED="324141"
INK="192c30"
LEAF="2f5e57"
WARM="ffe3ac"
PORCELAIN="f6f1e6"
BAY=("3c86a2","ba692d","b55448","8b5774","477c9c")
BAY_BRIGHT=("86dded","fec284","f48c7b","e89abb","9bccf2")


def radial(angle):
    return X*sin(radians(angle))+Z*cos(radians(angle))


def ribbon(d,r1,r2,y,color,finish=STEEL,start=0,end=360,count=128,down=False):
    """Horizontal annulus or partial arc. The centre is the current modelling origin."""
    for a,b in zip(np.linspace(start,end,count+1)[:-1],np.linspace(start,end,count+1)[1:]):
        l,r=radial(a),radial(b)
        pts=vec((l*r1,l*r2,r*r2,r*r1))+Y*y
        d.face(pts[::-1] if down else pts,color,finish)


def wrap(d,r,y,h,tone,finish=ENAMEL,count=96,start=0,end=360,inside=False):
    angles=np.linspace(start,end,count+1)
    for a,b in zip(angles,angles[1:]):
        l,m=radial(a),radial(b)
        pts=vec((l*r,m*r,m*r+Y*h,l*r+Y*h))+Y*y
        normals=vec((l,m,m,l))
        if inside:
            pts=pts[::-1]
            normals=-normals[::-1]
        d.face(pts,tone,finish,normals=normals)


def trim(d,inner,outer,y,height,color,finish,count=96):
    ribbon(d,inner,outer,y,color,finish,count=count,down=True)
    ribbon(d,inner,outer,y+height,color,finish,count=count)
    wrap(d,inner,y,height,color,finish,count=count,inside=True)
    wrap(d,outer,y,height,color,finish,count=count)


def bright_glass(p):
    # Sandblasted clerestory and centre roof light. No source photographs.
    g=np.random.default_rng(317)
    n=768
    yy,xx=np.mgrid[-1:1:n*1j,-1:1:n*1j]
    light=np.exp(-((xx-.42)**2+(yy+.113)**2)/.276)
    clouds=gaussian_filter(g.standard_normal((n,n)),(16,46))
    clouds/=clouds.std()
    image=np.array((181,212,226))+light[:,:,None]*np.array((71,46,32))
    image+=np.sqrt(yy**2+xx**2)[:,:,None]*np.array((33,23,11))+clouds[:,:,None]*2.1
    p.plate("dome",8,8,n,n,"ffffff")
    p.card=Image.fromarray(image.clip(0,255).astype(np.uint8))
    p.ink()
    h,w=366,776
    y,x=np.mgrid[0:1:h*1j,0:1:w*1j]
    haze=gaussian_filter(g.standard_normal((h,w)),(24,8))
    haze=haze/haze.std()
    base=np.array((206,221,222))+(y**.78)[:,:,None]*np.array((41,21,10))
    base+=np.minimum(0,haze[:,:,None])*y[:,:,None]*5.2
    base-=np.exp(-np.minimum(x,1-x)*49)[:,:,None]*np.array((17,16,14))
    base-=np.exp(-(1-y)*22)[:,:,None]*14.5
    p.plate("haze",794,8,w,h,"ffffff")
    p.card=Image.fromarray(base.clip(0,255).astype(np.uint8))
    p.ink()


def destination(p,index,tone):
    """Five one-weight enamel route symbols, drawn at their actual print resolution."""
    bright="#"+BAY_BRIGHT[index]
    ink="#"+PORCELAIN
    for col in ("no","mark"):
        y=1072 if col=="no" else 1388
        d=p.plate(col+str(index),8+index*232,y,212,292,INK)
        d.rounded_rectangle((11,11,200,280),radius=10,width=3,outline="#"+tone)
        d.line([(39,226),(173,226)],width=5,fill=bright)
        if col=="no":
            p.text((106,118),f"{index+1:02}",153,PORCELAIN,"head",600)
            p.ink()
            continue
        def path(*points,width=8,color=ink):
            d.line(points,width=width,fill=color,joint="curve")
            r=width//2
            for x,y in (points[0],points[-1]):
                d.ellipse((x-r,y-r,x+r,y+r),fill=color)
        if index==0:
            # Deep porcelain coffee cup, handle and steam.
            path((140,104),(161,104),(173,113),(173,131),(161,144),(138,144))
            path((43,95),(143,95),(138,146),(127,162),(113,170),(72,170),(56,162),(48,147),(43,95))
            path((39,188),(157,188))
            for x in (75,101,127):
                path((x,76),(x-4,66),(x+3,55),(x,43),width=6,color=bright)
        if index==1:
            # Relay Hall place setting.
            d.ellipse((66,78,148,172),width=8,outline=ink)
            d.ellipse((81,94,133,156),width=4,outline=bright)
            path((31,66),(31,99),(43,111),(43,185))
            path((55,66),(55,99),(43,111),(43,66),width=6)
            path((174,185),(174,66),(167,71),(161,88),(161,127),(174,127))
        if index==2:
            # Taped parcel with short tracking strokes.
            path((40,83),(106,50),(172,83),(172,157),(106,192),(40,157),(40,83))
            path((40,83),(106,116),(172,83))
            path((106,116),(106,192))
            path((73,67),(139,100),(139,126),width=9,color=bright)
            path((59,131),(81,142),width=5,color=bright)
            path((59,142),(81,153),width=5,color=bright)
        if index==3:
            # Open-end wrench with a ringed handle.
            path((137,56),(115,59),(99,75),(94,93),(98,111),(48,161),
                 (44,175),(54,186),(69,185),(120,133),(138,137),(158,129),
                 (172,111),(174,92),(149,116),(126,109),(118,78),(137,56))
            d.ellipse((56,167,65,176),fill=bright)
            for a,b in (((61,60),(77,76)),((46,85),(68,91)),((88,49),(93,68))):
                path(a,b,width=6,color=bright)
        if index==4:
            # North Ridge trail above a lower saddle.
            path((33,177),(92,70),(151,177),(33,177))
            path((119,116),(137,86),(181,177),(151,177))
            path((67,122),(84,112),(101,124),(114,112),width=6,color=bright)
            d.ellipse((129,39,157,67),width=6,outline=bright)
            path((70,195),(169,195),width=6)
        p.ink()


def study(p,index):
    """Two original screen-print studies of the institute's teaching equipment."""
    base=("#efe7d4","#e9e2d5")[index]
    field=("#aec9bd","#edb994")[index]
    accent=("#286563","#914930")[index]
    main=("#397a77","#cc673f")[index]
    dark="#183638"
    light="#f9f4e9"
    d=p.plate("study"+str(index),1174,1072+488*index,856,470,base[1:])
    d.rectangle((0,0,15,470),accent)
    d.ellipse((389,37,803,451),fill=field)
    d.ellipse((379,27,813,461),outline=field,width=2)
    p.text((58,61),"EQUIPMENT STUDIES",26,dark[1:],"sans",800,"lm")
    d.line((58,96,338,96),fill=accent,width=4)
    for j in range(19):
        x=58+15*j
        d.line((x,99,x,125 if j%6==0 else 112),fill=accent,width=2)
    p.text((51,172),("Field kit","Radio")[index],84,accent[1:],"serif",540,"lm",298)
    p.text((58,253),("First aid","Communications")[index],30,dark[1:],"sans",575,"lm")
    p.text((58,389),f"Nº  0{index+1}",45,dark[1:],"sans",650,"lm")
    d.line((58,428,338,428),fill=accent,width=4)
    def box(rect,radius,tone,stroke=dark,width=5):
        d.rounded_rectangle(rect,radius,fill=tone,outline=stroke,width=width)
    def line(*pts,tone=dark,w=5): d.line(pts,fill=tone,width=w,joint="curve")
    if index==0:
        # Buckled case with a small rolled dressing. White on sea green is the project marker.
        box((514,65,677,151),25,main)
        box((541,84,650,139),13,field)
        box((407,206,784,387),34,accent)
        box((438,119,755,397),37,main)
        box((452,134,741,381),23,accent)
        box((459,143,734,378),21,main)
        box((441,211,752,248),7,accent)
        for x in (485,674):
            box((x,119,x+31,365),6,"#c5c1ac")
            box((x-6,209,x+37,253),8,dark)
            box((x+3,215,x+28,238),3,field,width=3)
            line((x+15,216),(x+15,239))
        box((486,264,705,383),16,accent)
        line((496,293),(694,293),tone=field,w=3)
        box((524,149,667,252),22,accent,field,4)
        d.rectangle((583,164,607,236),fill=light)
        d.rectangle((559,188,631,212),fill=light)
        for x in (508,665):
            box((x,286,x+17,312),4,light,width=3)
        box((671,352,804,415),25,light)
        d.ellipse((749,352,804,415),fill=base,outline=dark,width=4)
        d.ellipse((764,369,790,398),fill=field,outline=dark,width=3)
        for x in (684,701,718,735):
            line((x,362),(x-5,402),tone=field,w=2)
    else:
        # Handheld unit with rubber aerial, squelch dial and speaker grille.
        box((513,42,543,158),14,dark)
        box((506,118,550,175),5,accent)
        box((636,114,675,170),7,dark)
        for x in (644,654,664):
            line((x,119),(x,138),tone=field,w=3)
        box((470,169,513,257),11,accent)
        box((474,267,505,296),6,accent)
        box((483,143,697,416),34,accent)
        box((487,147,684,411),31,main,width=3)
        box((503,163,668,391),17,dark)
        box((516,182,655,246),8,"#cee0c6",field,3)
        p.text((528,217),"CH 03",40,dark[1:],"head",600,"lm")
        for j in range(4):
            x=615+j*8
            line((x,229),(x,223-j*6),w=4)
        for i in range(5):
            line((529,297+i*13),(641,297+i*13),tone="#93aba2",w=4)
        for x in (520,565,610):
            box((x,259,x+37,278),5,field,main,2)
        line((470,210),(443,210),(430,222),(430,341),(442,352),(484,352),w=8)
        d.arc((448,12,617,166),start=307,end=355,fill=accent,width=7)
        d.arc((468,33,595,148),start=307,end=355,fill=accent,width=7)
        d.arc((493,56,571,128),start=307,end=355,fill=accent,width=7)
    p.ink()


def sheets():
    p=Press()
    bright_glass(p)
    p.label("institute",(8,803,1524,122),INK,PORCELAIN,"EMERGENCY RESPONSE INSTITUTE",84,"sans",590)
    p.label("collection",(8,949,981,102),CERAMIC,LEAF,"SIMULATION GALLERY",79,"sans",620)
    for i,tone in enumerate(BAY):
        destination(p,i,tone)
    for i in range(2):
        study(p,i)
    return p
