"""Folded and placed practice dressings. Rings use local +Z as the limb axis before Unity import."""
import numpy as np

from form import Item, Z

ALONG=(0,90,0)


def buckle(a):
    # Open rectangular return buckle. The strap comes back through the loop.
    for y in (-21,21):
        a.box((0,y,4),(24,5.5,6),'gunmetal',2,1.3,seg=2)
    for x in (-10,10):
        a.box((x,0,4),(5,43,6),'gunmetal',1.7,1.4,seg=2)
    a.disc((0,0,4),2.9,41,'metal',ang=(-90,0,0),n=10,edge=.35)


def rod(a):
    a.mark('Spindle',(0,0,18.5))
    with a.at((0,0,18.5),parent='Rod'):
        profile=[(5,-57),(6.1,-56),(6.6,-54),(6.6,-45),(5.6,-43),(5.6,-14),(4.4,-11),
                 (4.4,11),(5.6,14),(5.6,43),(6.6,45),(6.6,54),(6.1,56),(5,57)]
        a.lathe((0,0,0),profile,'rubber',ang=ALONG,n=16)
        for sign in (-1,1):
            a.disc((sign*54.25,0,0),6.76,1.6,'orange',ang=ALONG,n=16)
            a.disc((sign*57.12,0,0),3.6,.5,'gunmetal',ang=ALONG,n=12)
            for i in range(5):
                a.disc((sign*(17+5.5*i),0,0),5.92,1.3,'carbon',ang=ALONG,n=14)
        # Wide tension web crossing the rod, leaving space at either end for a hand.
        a.box((0,0,0),(18,12.3,11.7),'flap',3,2.6,seg=3)
        for x in (-5,0,5):
            a.box((x,0,5.79),(1.7,9,.78),'web',.6,.28,seg=2)
    with a.at(parent='Riser'):
        for y in (-5.3,5.3):
            a.box((0,y,21),(14,2.4,12.2),'web',.9,.5,seg=2)
    # Anchorage plate and triangulated clip with a clear insertion gap.
    a.box((0,0,2.7),(110,39,5.4),'rubber',7,1.15)
    for x in (-46,46):
        for y in (-15,15):
            a.disc((x,y,5.54),1.45,.53,'gunmetal',n=9)
    for y in (-5.3,5.3):
        a.box((0,y,10),(16,3.1,14),'web',1,.61,seg=2)
    a.box((41,0,7.3),(18,34,6),'carbon',3,1.2)
    for y in (-12,12):
        a.box((41,y,14),(18,5.5,16),'carbon',2,1,seg=2)
        a.box((41,y*.88,21),(18,6,3.7),'carbon',1.8,.83,seg=2)
    # This is a blank physical time tab. The simulation owns the actual treatment time.
    with a.at(parent='Lock'):
        a.box((42,0,28),(19,37,4),'edge',2,1)
        a.box((42,0,30),(18,36,2.1),'pale',1.5,.67)
        a.panel((42,0,31.18),(32.4,12.53),'time',(0,0,90))
        for y in (-17,17):
            a.box((42,y,19.5),(18,4.1,19),'edge',1.5,.75)


def patch(a,radius,azimuth,height,width,depth,tint,count=16):
    # Woven patches stay flush on the curved strap, including at the smallest tested arm radius.
    theta=np.linspace(-.5,.5,count+1)*width/radius+np.radians(azimuth)
    radial=np.stack((np.cos(theta),np.sin(theta),theta*0),axis=1)[None,:,:]
    pos=radius*radial+(height+np.array([[[-.5]],[[.5]]])*depth)*Z
    a.grid(pos,np.broadcast_to(radial,pos.shape),tint)


def strap(applied=False):
    a=Item('tourniquet_applied' if applied else 'tourniquet')
    if applied:
        a.grips((0,-65,0),(0,-46,0))
        a.band((0,0,0),46,49.7,38,'web',n=40)
        for z in (-16.8,16.8):
            a.band((0,0,z),49.4,49.99,1.6,'flap',n=36,edge=.18)
        patch(a,49.96,12,0,52,18.6,'tqc')
        for y in (14,-14):
            for azimuth in range(0,360,10):
                patch(a,49.96,azimuth,y,4.65,.85,'stitch',count=1)
        # Keep rigid hardware separate from deformable textiles for the character's arm radius.
        with a.at((0,-49,0),(90,0,0),'Mount'):
            a.box((0,0,1),(115,40,3.6),'web',5,1)
            rod(a)
        with a.at((0,0,0),(0,0,-94),'Return'):
            a.mark('ReturnPivot',(0,-46,0))
            with a.at((0,-49,0),(90,0,0)):
                buckle(a)
                a.box((3,0,8),(39,34,3.6),'web',2,.9)
                a.box((16,0,10),(16,32,2.7),'orange',2,.8)
                a.panel((16,0,11.48),(23,10),'arrow',(0,0,90))
    else:
        a.grips((-3,0,19),(0,12,0))
        for i,(x,w) in enumerate([(-6,151),(-1,158),(-5,154),(-2,149)]):
            a.box((x,0,2.65+i*5),(w,39,5.3),'web' if i%2 else 'flap',3.4,2.37,seg=3,soft=2)
        for y in (-16.7,16.7):
            a.stitches((-62,y,20.44),(62,y,20.44),count=22,width=.74)
        with a.at((-68,0,18)):
            buckle(a)
            a.box((-3,0,7.6),(24,35,3.6),'brick',2,1)
            a.box((-9,0,9),(21,34,3.5),'orange',2,.98)
            a.panel((-9,0,10.84),(25,10),'arrow',(0,0,90))
        with a.at((5,0,20.22)):
            rod(a)
        a.box((69,0,23),(17.5,40,4),'pale',2,.98)
        a.panel((69,0,25.09),(37.5,13.4),'tqc',(0,0,90))
        # Stowed keeper tag, visible beside the clip until the band is placed.
        a.box((0,-19.43,10.3),(43.2,1.4,15.95),'edge',.5,.45)
        a.panel((0,-20.25,10.25),(40,15.5),'time',(90,0,0))
    return a


def roll(a,center,length,radius):
    with a.at(center):
        a.disc((0,0,0),radius,length,'pad',ang=ALONG,n=24,edge=1.8)
        for sign in (-1,1):
            a.disc((sign*length*.5,0,0),radius*.2,.72,'edge',ang=ALONG,n=12)
            for n in (1,2,3,4):
                r=radius*n*.19
                a.band((sign*length*.5,0,0),r,r+1.12,.76,'edge',ang=ALONG,n=20,edge=.21)
        a.disc((0,0,0),radius+.38,length*.36,'brick',ang=ALONG,n=24,edge=.48)
        for x in (-1,1):
            a.disc((x*length*.13,0,0),radius+.56,1.24,'rust',ang=ALONG,n=24)


def gauze(a,width,length,depth,tint='sterile',n=4):
    for i in range(n):
        spot=(i+.5)*depth/n
        a.box(((i%2-.5)*1.8,(i%3-.7)*1.5,spot),
              (width-(i%2)*2,length,depth/n+.18),tint if i%2 else 'pad',
              7,depth/n*.46,seg=3,soft=2)


def pressure(applied=False):
    a=Item('pressure_applied' if applied else 'pressure')
    if applied:
        a.grips((0,-71,0),(0,-46,0))
        a.band((0,0,0),46,50,65,'pad')
        a.band((0,0,0),49.8,52.8,49,'sterile',ang=(-6,0,0))
        for j in (-1,1):
            a.band((0,0,j*27),49.8,50.7,1.5,'edge',n=36,edge=.28)
        with a.at(angles=(-6,0,0)):
            for j in (-1,1):
                a.band((0,0,j*20.4),52.65,53.11,1.42,'edge',n=36,edge=.2)
            patch(a,53.15,12,0,19,33,'pad')
        with a.at((0,-51,0),(90,0,0),'Mount'):
            a.box((0,0,4),(48,63,12),'pad',13,5.9,soft=3)
            a.box((0,0,8),(54,48,10),'sterile',10,4.4,ang=(0,0,7),soft=3)
            with a.at((0,0,0),(0,0,7)):
                for y in (-20,20):
                    a.stitches((-21,y,13.15),(21,y,13.15),'edge',9,.86)
                a.box((17,0,13.12),(7,33,.9),'edge',2,.4)
    else:
        a.grips((0,-18,14),(0,-25,0))
        with a.at((0,-25,0)):
            gauze(a,119,82,33)
            a.box((0,0,33.12),(80,82,1.35),'brick',2,.63)
            for y in (-41,41):
                a.box((0,y,17),(80,2.8,33.5),'brick',1,.85)
            for y in (-35.5,35.5):
                a.stitches((-36,y,33.92),(36,y,33.92),'edge',15)
            a.panel((0,0,33.93),(71,25.4),'press')
        roll(a,(0,44,24.56),105,24)
        a.box((0,12,11),(32,27,5),'brick',2,1.3)
    return a
