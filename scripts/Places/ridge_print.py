"""North Ridge paper maps, carved wayfinding and hand-routed boot tracks in the snow."""
from math import cos,sin,pi
import numpy as np
from PIL import Image
from scipy.interpolate import CubicSpline
from scipy.ndimage import gaussian_filter
from printwork import Press

BARK,IVORY,ROSE,SPRUCE,DEEP,GOLD="503c32","fff1d3","a94333","315a57","203e44","dfa340"
FROST="dce6ea"

# World-space X/Z corners of the clearing, mapped to the snowy part of the print sheet.
LEFT,RIGHT,BOTTOM,TOP=-9.96,9.96,-26.31,9.99
TRACKS=(
    ((4.92,-25.89),(3.77,-22.74),(2.33,-19.53),(2.07,-15.97),(3.99,-11.377),
     (3.167,-7.143),(.74,-3.851),(-.149,.081),(.81,3.959),(4.019,7.464),(6.634,8.54)),
    ((-7.691,-25.691),(-4.843,-22.66),(-4.921,-19.69),(-5.438,-16.407),
     (-3.691,-12.204),(-2.481,-8.152),(-2.512,-4.731),(-4.811,-.036),(-5.024,1.39)),
    ((-8.031,-16.031),(-5.371,-15.242),(-1.099,-15.612),(3.017,-16.141),(6.521,-16.139),(8.728,-15.841)),
    ((-7.611,-1.339),(-4.671,-.44),(-1.732,-.209),(1.215,1.346),(4.017,2.846),(7.258,2.125)),
    ((-8.39,-10.078),(-4.412,-9.625),(-1.286,-10.42),(3.06,-11.175),(6.812,-11.759),(8.659,-10.46)),
    ((-6.102,-22.943),(-3.671,-22.715),(1.074,-22.052),(3.572,-21.517),(7.549,-22.473)),
    ((-7.107,-22.781),(-7.211,-20.333),(-7.319,-17.659),(-7.098,-14.852)),
    ((6.716,-22.048),(6.371,-19.465),(6.521,-16.209),(6.451,-12.141)),
    ((7.367,-4.931),(5.116,-5.013),(4.127,-6.416),(3.027,-8.109))
)


def trail(p):
    w,h=1112,2032
    p.plate("trail",8,8,w,h,"cedee4")
    rng=np.random.default_rng(1018)
    def grain(scale):
        n=rng.standard_normal((h,w),dtype=np.float32)
        a=gaussian_filter(n,scale)
        return a/max(a.std(),.0001)
    def xy(point):
        return ((point[0]-LEFT)/(RIGHT-LEFT)*(w-1),(TOP-point[1])/(TOP-BOTTOM)*(h-1))
    blades=grain((6,22))
    soft=grain((19,46))
    fine=grain((1.4,3))
    coarse=grain(31)
    packed=np.zeros((h,w),np.float32)
    soles=np.zeros((h,w),np.float32)
    for i,track in enumerate(TRACKS):
        pts=np.asarray(track,dtype=np.float32)
        distance=np.r_[0.,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))]
        curve=CubicSpline(distance,pts)
        for s in np.arange(0,distance[-1],.164):
            x,y=xy(curve(s))
            a,b=max(0,int(x)-104),min(w,int(x)+104)
            j,k=max(0,int(y)-104),min(h,int(y)+104)
            v,u=np.ogrid[j:k,a:b]
            rad=(74 if i<2 else 49)+5*cos(.88*s+i)
            amount=np.clip((rad-np.sqrt((v-y)**2+(u-x)**2))/21+.46,0,1)
            packed[j:k,a:b]=np.maximum(packed[j:k,a:b],amount*(1 if i<2 else .67))
        # Alternate shoes, different strides and occasional doubled tracks.
        for layer in range(2 if i<4 else 1):
            drift=-.289 if layer else .116
            for k,s in enumerate(np.arange(.14,distance[-1]-.139,rng.uniform(.527,.746))):
                direction=curve(s,1)
                direction/=max(.0001,np.linalg.norm(direction))
                side=1 if k%2 else -1
                foot=curve(s)+np.array((direction[1],-direction[0]))*(drift+side*.126+rng.normal(0,.035))
                x,y=xy(foot)
                a,b=max(0,int(x)-14),min(w,int(x)+15)
                j,m=max(0,int(y)-14),min(h,int(y)+15)
                v,u=np.ogrid[j:m,a:b]
                angle=np.arctan2(direction[0],direction[1])+side*rng.uniform(.05,.30)
                along=(u-x)*sin(angle)-(v-y)*cos(angle)
                across=(u-x)*cos(angle)+(v-y)*sin(angle)
                heel=(across/2.76)**4+((along+5.14)/2.42)**4<1
                toe=(across/3.267)**2+((along-2.413)/5.747)**2<1
                tread=np.cos(along*3.31+np.abs(across)*.57)
                ink=(heel|toe)*(1+.19*tread)
                soles[j:m,a:b]=np.maximum(soles[j:m,a:b],ink*rng.uniform(.36,.92))
    footprint=gaussian_filter(soles,.51)
    rim=gaussian_filter(soles,1.81)-gaussian_filter(soles,.916)
    compact=np.clip(packed+.047*fine+.093*blades+.068*coarse,0,1)
    path=compact[:,:,None]
    ice=np.array((168,195,206),dtype=np.float32)
    snow=np.array((207,219,231),dtype=np.float32)
    color=ice*path+snow*(1-path)
    variation=soft*4.1+coarse*3.5+fine*2.1+blades*3.7+grain(.36)*2.3
    color+=(variation-footprint*50+rim*39)[:,:,None]
    p.card=Image.fromarray(np.uint8(np.clip(color,0,255)))
    p.ink()


def peaks(d,x,y,scale,ink):
    def mountain(points):
        return [(x+scale*a,y+scale*b) for a,b in points]
    d.line(mountain(((0,.78),(.236,.316),(.327,.469),(.561,.121),(.993,.784))),
           fill="#"+ink,width=max(2,int(.042*scale)),joint="curve")
    d.line(mountain(((.339,.45),(.43,.51),(.531,.436),(.677,.469),(.748,.402))),
           fill="#"+ink,width=max(2,int(.032*scale)),joint="curve")
    d.line(mountain(((.081,.787),(.928,.787))),fill="#"+ink,width=max(2,int(.03*scale)))


def trail_map(p):
    d=p.plate("guide",1136,243,902,718,"f0e9d3")
    d.rectangle((0,0,902,104),fill="#"+SPRUCE)
    peaks(d,25,2,99,IVORY)
    p.text((156,48),"North Ridge",62,IVORY,"serif",684,"lm")
    p.text((862,56),"WINTER TRAILS",30,IVORY,"sans",850,"rm")
    # Panorama repeats the north-south relationship of the actual village.
    for i in range(20):
        x=30+i*49
        y=184+26*sin(i*3.002)
        d.polygon(((x-79,252),(x,y-44),(x+79,252)),fill="#c4d4cb")
        d.polygon(((x-34,y+20),(x,y-44),(x+32,y+18),(x+8,y+4)),fill="#faf4dd")
    for i in range(17):
        for j in range(3):
            x=46+i*51+17*sin(j); y=248+27*j+11*cos(i)
            d.polygon(((x-16,y+14),(x,y-27),(x+16,y+14)),fill="#6b9279")
    d.rounded_rectangle((24,328,876,633),27,fill="#dce7db")
    d.line(((46,577),(99,552),(213,587),(346,527),(482,590),(626,515),(712,538),(865,594)),
           fill="#accbd0",width=18,joint="curve")
    route=((242,369),(208,427),(305,468),(415,450),(514,518),(655,469),(704,366))
    d.line(route,fill="#"+SPRUCE,width=11,joint="curve")
    d.line(((415,450),(349,519),(410,569),(471,595)),fill="#"+ROSE,width=10,joint="curve")
    for x,y in (route[0],route[3],route[-1],(471,595)):
        d.ellipse((x-15,y-15,x+15,y+15),fill="#"+IVORY,outline="#"+ROSE,width=7)
    for x,y,text in ((124,362,"Refuge"),(425,407,"Junction"),(694,422,"Gear rack"),(619,592,"Lookout")):
        p.text((x,y),text,35,DEEP,"sans",765)
    p.text((33,676),"NORTH   ↑",28,DEEP,"sans",780,"lm")
    p.text((857,676),"ILLUSTRATED ROUTES",24,DEEP,"sans",713,"rm")
    p.ink()


def plates():
    p=Press()
    trail(p)
    d=p.plate("ridge",1136,8,902,219,ROSE)
    peaks(d,34,28,171,IVORY)
    p.text((239,100),"North Ridge",112,IVORY,"serif",661,"lm",627)
    p.ink()
    trail_map(p)
    p.label("lookout",(1136,977,902,149),DEEP,IVORY,"NORTH RIDGE LOOKOUT",100)
    p.label("hut",(1136,1142,902,145),SPRUCE,IVORY,"WARMING HUT",112)
    p.label("gear",(1136,1303,902,153),SPRUCE,IVORY,"GEAR RETURN",119)
    for i,(key,label,tone) in enumerate((("north","REFUGE",SPRUCE),("south","LOOKOUT",ROSE))):
        d=p.plate(key,1136,1472+i*160,617,144,tone)
        p.text((256,65),label,101,IVORY,"head",600,"mm",441)
        peaks(d,477,23,113,IVORY)
        p.ink()
    d=p.plate("blaze",1769,1472,269,304,GOLD)
    peaks(d,24,49,218,DEEP)
    p.text((134,241),"NR  /  04",43,DEEP,"sans",844)
    p.ink()
    d=p.plate("lift",1136,1792,500,244,ROSE)
    peaks(d,46,53,162,IVORY)
    p.text((342,108),"04",143,IVORY,"head")
    p.ink()
    d=p.plate("tea",1652,1792,386,244,SPRUCE)
    peaks(d,112,0,156,IVORY)
    p.text((194,178),"Switchback",54,IVORY,"serif",603)
    p.ink()
    return p
