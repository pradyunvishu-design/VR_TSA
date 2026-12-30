"""A soft-sided accessory bag. Local X runs along the belt, −Y faces the learner, +Z is up."""
import numpy as np

from kit import Item,unit,turn,frame,transform
from form import perimeter,cross_section

# Calibrate against each exported outfit at the hip. The pose basis is shared with PersonalPouch.
HINGE=(0,-24.,-39.)
SLIDE=131.
OPEN=74.
DEVICE=(-1,-24.6,1.)
HANDLE=(65.5,-76.4,45.3)


def loop(width,height,radius):
    xy,n=perimeter(width/2,height/2,radius,seg=5)
    return np.vstack([xy,xy[0]]),np.vstack([n,n[0]])


def rim(a,reverse):
    # A turned, double-wall seam leaves an actual recess for the trainer. The pull
    # rides on the upper edge. The two lower edges are joined at a fabric hinge.
    outline,side=loop(196,78,16)
    profiles=[(-6.,2.),(-3.,3.),(-.7,5.),(0,9.),(0,19.),(-.6,21.5),(-1.,22.9),
              (-2.,23.66),(-3.7,23.5),(-5.2,22.2),(-5.8,20.),(-5.8,7.8),(-6.,2.)]
    if reverse: profiles=[(x,48.-y) for x,y in profiles[::-1]]
    pts=[]
    for d,y in profiles:
        p=outline+side*d
        pts.append(np.column_stack((p[:,0],np.full(len(p),-y),p[:,1])))
    pts=np.array(pts)
    n=unit(np.cross(np.gradient(pts,axis=1),np.gradient(pts,axis=0)))
    for lo,hi,shade in [(0,3,'web'),(3,5,'cuff'),(5,7,'rubber'),(7,9,'carbon'),(9,12,'web')]:
        if reverse: lo,hi=12-hi,12-lo
        a.grid(pts[lo:hi+1],n[lo:hi+1],shade)
    # Subtle nonreflective welt around each half.
    for depth,r,tint,inset in ((18.6,1.05,'ink',.25),(22.8,1.27,'carbon',1.12)):
        p=outline-side*inset
        y=48-depth if reverse else depth
        a.tube(np.column_stack((p[:,0],np.full(len(p),-y),p[:,1])),r,tint,n=6,up=(0,1,0))


def zip_track(a):
    # Individual catches across the working section, staggered on the two edges.
    for side in (-1,1):
        with a.at(parent='Flap' if side==1 else 'Body'):
            for x in np.arange(-72,73,4):
                a.box((x+side*.78,-24.-side*1.23,38.86),(1.7,2.37,1.18),'stone')
            for x in (-76,76):
                a.box((x,-24.-side*1.9,38.78),(5.3,3.55,2.1),'ink',.92,.71,seg=2)
    # A broad pull loop can be approached from either side, clear of the garment and zipper.
    with a.at((65.5,0,0),parent='Slide'):
        a.box((0,-24.9,40.3),(14.8,10.5,4.35),'gunmetal',3.1,1.34)
        a.box((-2,-24.9,43.2),(4.9,7.3,3.7),'metal',1.89,1.2)
        a.box((1,-24.9,43.2),(5.9,3.3,2.05),'rubber',1.3,.84)
        a.tube([(-1,-25.2,43.8),(-5.1,-30,44.8),(-8.,-35,46.5),(-8.,-49,46.7),
                (-7.5,-59,45.5),(0,-65,44.),(7.5,-59,45.5),(8,-49,46.7),
                (8,-35,46.5),(5.1,-30,44.8),(1,-25.2,43.8)],1.36,'rubber',n=8)
        a.box((0,-58.2,45.3),(21.8,16.3,5.6),'rust',4,2.3,seg=4,soft=2,ang=(8,0,0))
        a.box((0,-59.4,47.45),(19.4,13.7,1.69),'amber',3.7,.78,seg=4,ang=(8,0,0))
        for x in (-5.,0,5.):
            a.box((x,-59.4,48.28),(2,7,.79),'orange',.91,.37,ang=(8,0,0))
        # A woven trailing edge is thin enough for the actual responder pinch.
        a.box((0,-71.2,45.3),(12.6,18.6,.44),'web',2.5,.19,seg=4)
        for x in (-4.3,4.3):
            a.panel((x,-72.15,45.56),(1.,12.6),'amber')


def body(a):
    rim(a,False)
    # A short, inward-facing storm lip prevents a glimpse through the closed zip.
    p,_=loop(183,65,11.)
    a.tube(np.column_stack((p[:,0],np.full(len(p),-23.7),p[:,1])),1.52,'night',n=8,up=(0,1,0))
    a.box((0,-3.7,0),(190,72,8.1),'web',13.2,3.4,ang=(90,0,0),seg=5,soft=2)
    a.box((0,-7.6,0),(176,60,2.8),'flap',10.4,1.14,ang=(90,0,0),seg=5)
    # Recessed non-specific padded cradle and textile end stops. No diagnosis cue.
    for sign in (-1,1):
        a.box((sign*55,-17.8,-20.95),(21,14,23),'rubber',5,3,ang=(90,0,0),seg=3,soft=2)
        a.box((sign*88,-15,0),(8.4,52,19),'cuff',4.,3.1,ang=(90,0,0),seg=4,soft=2)
        a.box((sign*39,-8.75,0),(20,54,2.64),'cuff',4.7,1.2,ang=(90,0,0),seg=4)
        # The waist webbing passes through two soft, close-fitting loops.
        a.box((sign*70,8.7,0),(19,4.9,41),'web',2.1,1.48,seg=3)
        for z in (-17,17):
            a.box((sign*70,4,z),(18.7,11,6.5),'rubber',2.3,1.9,seg=3)
    a.box((0,-23.75,-38),(137.,16,5.1),'ink',2.1,1.8,seg=4)
    for x in (-59,-22,22,59):
        a.box((x,-23.97,-39.2),(13,16.,4.3),'rubber',1.9,1.15)


def flap(a):
    with a.at(parent='Flap'):
        rim(a,True)
        a.box((0,-44.3,0),(190,72,8.1),'web',13.2,3.4,ang=(90,0,0),seg=5,soft=2)
        a.box((0,-41.2,0),(175,61,3.1),'flap',11,1.15,ang=(90,0,0),seg=5)
        # Low exterior envelope pocket, two narrow saddle seams and a cloth pull tab.
        with a.at((0,-47.7,.1),(90,0,0)):
            a.box((0,0,1),(180.,62.,5.3),'ink',13,2.4,soft=2,seg=5)
            a.box((0,0,2.8),(175.,58.,3.5),'flap',11,1.55,soft=2,seg=5)
            a.box((0,-6.5,4.8),(164.,37.,3.4),'web',7.7,1.45,seg=4)
            a.box((0,11,6.1),(159,4.1,2.5),'cuff',2.0,1.02)
            a.stitches((-71,7.3,6.61),(71,7.3,6.61),'stone',27,.7)
            a.stitches((-71,-20.7,6.61),(71,-20.7,6.61),'stone',27,.7)
            for x in (-76.,76.):
                a.box((x,1.1,6.6),(4,17,1.33),'carbon',1.25,.61,seg=2)
            a.box((47,7,6.94),(14.5,16,2.),'wool',2.7,.92)
            a.box((47,10.3,8),(14.5,1.8,1.2),'stitch',.78,.52,seg=2)


def webbing(a,profile,outerwear):
    n=cross_section(profile[:-1])
    n=np.vstack((n,n[0]))
    rows=[(-14,-1.5),(-14.7,-.8),(-14.5,.7),(-13.4,1.3),(-11.4,1.45),(-10.8,1.),
          (10.8,1.),(11.4,1.45),(13.4,1.3),(14.5,.7),(14.7,-.8),(14,-1.5),(-14,-1.5)]
    pts=np.array([np.column_stack((profile+n*d,np.full(len(profile),h))) for h,d in rows])
    normal=unit(np.cross(np.gradient(pts,axis=1),np.gradient(pts,axis=0)))
    for lo,hi,shade in [(0,3,'rubber'),(3,5,'cuff'),(5,6,'web'),(6,8,'cuff'),(8,12,'rubber')]:
        a.grid(pts[lo:hi+1],normal[lo:hi+1],shade)
    if outerwear:
        # A small woven keeper where the web tucks beneath a bulky outer layer.
        for i in (5,43):
            x,y=profile[i]
            if abs(x)<109.:continue
            angle=np.degrees(np.arctan2(n[i,0],-n[i,1]))
            with a.at((x,y,0.),(0,0,angle)):
                a.box((0,0,0),(12,5.6,34),'ink',2.2,1.58,seg=2)
                a.box((0,-2.7,0),(8,27,1.3),'web',2.2,.6,seg=2,ang=(90,0,0))


def pouch(anchors):
    model=Item('Pouch')
    body(model)
    flap(model)
    zip_track(model)
    model.mark('Fold',HINGE)
    model.mark('Socket',DEVICE)
    model.mark('Zip',HANDLE)
    model.mark('ZipEnd',np.array(HANDLE)-[SLIDE,0,0])
    for key,(point,belt,axis) in anchors.items():
        model.mark(key,point)
        model.mark('Axis_'+key,axis)
        with model.at(parent='Belt_'+key): webbing(model,belt,key.endswith('_Cold'))
    return model


def pose(t):
    # Keep these curves in sync with PersonalPouch.SetOpen.
    slide=min(1.,max(0.,t/.57))
    k=min(1.,max(0.,(t-.57)/.43))
    arc=turn('x',OPEN*k*k*(3-2*k))
    flap_frame=frame(HINGE-arc@HINGE,arc)
    return {'Body':np.eye(4),'Flap':flap_frame,'Slide':flap_frame@frame([-SLIDE*slide,0,0])}
