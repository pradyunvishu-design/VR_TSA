"""Original soft goods and practice-hand shapes. The glove props never gate treatment."""
import numpy as np

from form import Item, X, Z, unit
from bleeding import gauze


def palm(a, sections, tint, n=20):
    # Each transverse section sets centre and breadth independently, allowing a tapered thumb pad.
    theta=np.linspace(0,-2*np.pi,n+1)
    pts=[]; grads=[]
    for y,x,z,w,h in sections:
        pts.append(np.column_stack((x+w*np.cos(theta),np.full_like(theta,y),z+h*np.sin(theta))))
        grads.append(np.column_stack((w*np.sin(theta),np.zeros_like(theta),-h*np.cos(theta))))
    pts=np.array(pts)
    normals=unit(np.cross(np.array(grads),np.gradient(pts,axis=0)))
    a.grid(pts,normals,tint)
    # Winding of the ellipse is clockwise as seen from -Y.
    a.cap(pts[0,:-1],(0,-1,0),tint,True)
    a.cap(pts[-1,:-1],(0,1,0),tint)


def glove(a,tint='glove',cuff='cuff',fist=False,thin=False,pincered=False):
    flat=.54 if thin else 1.
    # Relaxed right-hand silhouette. The knuckles follow a shallow arc from index to little finger.
    palm(a,[(-79,1,0,30,11*flat),(-69,1,0,29,13*flat),(-59,1,-1,29.5,14*flat),
            (-46,-.5,0,32,16*flat),(-34,-3,.1,39,17*flat),(-18,-2,0,41,17*flat),
            (-4,-1,.2,40,16*flat),(6,-1,.8,39,14*flat),
            (14,-3,.4,34,11*flat),(21,-8,-.1,25,7*flat),(24,-13,0,15,3.3*flat)],tint)
    # A rolled cuff with a recessed edge and a practice colour stripe.
    palm(a,[(-85,1,0,28,8*flat),(-83,1,0,33,12*flat),(-66,1,0,32,14*flat),
            (-62,1,0,29,12*flat)],cuff)
    for p in (-82,-68):
        palm(a,[(p-1,1,0,33,13.3*flat),(p+1,1,0,33,13.8*flat)],'mint')
    rows=[(-28,10,68,9.9,-9),(-9,13,73,10.1,-1),(10,8,70,9.4,4),(27,0,59,8.35,10)]
    for i,(x,y,length,r,spread) in enumerate(rows):
        folded=fist or (pincered and i>=1)
        if folded:
            extent=(length-60)*.53
            path=[(x,y-10,1),(x,y+3,1),(x,y+11+extent,4),(x,y+16+extent,12),
                  (x,y+17+extent,22),(x,y+14+extent,30),(x,y+6+extent,36),
                  (x-1,y-6,37),(x-2,y-14,34),(x-2,y-19,30),(x-2,y-20,28)]
            radii=np.array([1.05,1,1.01,.97,.97,.96,.94,.92,.83,.56,.2])*r
            a.tube(path,radii,tint,n=12,up=X,flatten=.94)
        else:
            path=[]
            for s,h in [(-.12,1),(.02,1.3),(.22,2),(.37,2.25),(.48,2.6),
                        (.63,3.2),(.78,2.75),(.91,1.45),(.968,.4),(1,0)]:
                path.append((x+s*spread,y+s*length,h*flat))
            a.tube(path,np.array([1,1,.98,.95,.96,.87,.86,.78,.53,.17])*r,tint,
                   n=10,up=Z,flatten=.88*flat)
    if fist:
        # Thumb lies outside the curled fingers.
        path=[(-25,-34,3),(-32,-27,7),(-39,-17,13),(-40,-8,25),
              (-35,-3,36),(-23,0,43),(-14,0,47),(-6,1,48),(-1,2,47),(1,2,46)]
        a.tube(path,[15,15,14,13,12,11,9.5,9,6,2],tint,n=13,up=Z)
    else:
        path=[(-21,-32,0),(-30,-29,1),(-39,-23,1.5),(-47,-15,1.8),(-53,-7,2.1),
              (-59,3,2.5),(-62,8,2.2),(-64,12,2),(-64.5,14,2)]
        if pincered:
            path=[(-25,-31,0),(-38,-24,2),(-47,-8,6),(-51,9,12),(-48,25,16),
                  (-41,37,17),(-35,44,15),(-31,46,14),(-28,47,13)]
        a.tube(path,[15,15,14.7,13,12,11,10,7,3],tint,n=12,up=Z,flatten=.81*flat)
    # Two short folds where the material gathers at the base of the palm.
    for i in range(2):
        y=-57+i*5
        a.tube([(-20,y,10*flat),(-8,y+2,13.8*flat),(5,y,14.3*flat),(19,y+1,10*flat)],
               [.36,.92,.81,.36],tint,n=5,up=Z,flatten=.8)


def safety():
    a=Item('safety')
    a.grips((0,-29,18),(0,40,0))
    with a.at((-10,0,9.4),(0,0,-2.2)):
        glove(a,'glove2','sea',thin=True)
    with a.at((13,0,25.7),(0,180,3)):
        glove(a,thin=True)
    # Paper keeper holding the pair together. Centre press remains visible as the learner reaches in.
    for x in (-73,73):
        a.box((x,-30,18),(3,33,35),'pale',1.3,.8)
    a.box((0,-30,36.8),(146,33,3.3),'pale',2,1.12)
    a.box((0,-30,1.8),(146,33,3.3),'pale',2,1.12)
    a.panel((0,-30,38.56),(81,29),'gloves')
    return a


def hand(action):
    a=Item(action)
    tint,cuff={'backblows':('glove','ink'),'thrusts':('glove','sea'),
               'rub':('glove2','amber'),'loosen':('glove2','rust')}[action]
    centre=16 if action=='thrusts' else 0
    contacts={'backblows':(-4,-35,33.9),'thrusts':(-15,16,72),'rub':(0,-8,33.5),'loosen':(-25,47,35)}
    a.grips((0,-34+centre,15),contacts[action])
    with a.at((6,centre,17.3)):
        glove(a,tint,cuff,action=='thrusts',pincered=action=='loosen')
    return a


def dry():
    a=Item('protect')
    a.grips((0,-13,21),(0,27,0))
    gauze(a,133,119,18,n=3)
    # A loose fan of smaller separators rests over a large, uncompressed sheet.
    with a.at((0,6,18)):
        for i in range(5):
            x=(i-2)*24.4
            with a.at((x,0,0),(0,0,(2-i)*3.6)):
                a.box((0,0,6.4),(24,99,12.7),'pad',4.6,4.25,soft=2)
                a.box((0,4,11.1),(23.6,89,10.7),'sterile',5.5,4.8,soft=3)
                a.box((0,43,16.22),(21,3.4,.71),'edge',1,.3)
    for x in (-66,66):
        a.box((x,-16,18),(3,39,36),'seal',1.1,.74)
    a.box((0,-16,36),(135,39,3),'seal',3.2,1.3)
    for x in (-56,56):
        a.stitches((x,-32,37.61),(x,0,37.61),'ice',7,.93)
    a.panel((0,-16,37.68),(88,31.5),'dry')
    return a


def winter():
    a=Item('shelter')
    a.grips((0,-31,48),(0,52,23))
    # A folded dry base layer and fleece with an exposed zip and bundled knit cap.
    for j in (0,1):
        with a.at((0,-4+j*4,1+j*30),(0,0,2-j*4)):
            a.box((0,0,15.5),(219,157,31),'cuff' if j==0 else 'wool',22,14.44,soft=3)
            for k in (-1,1):
                a.box((k*49,1,23),(112,152,18),'cuff' if j==0 else 'wool',17,8.6,soft=2)
            a.box((0,1,31.5),(12,144,3.3),'web',3,1.57)
            for k in range(25):
                a.box(((-1)**k,-63+k*5.3,33.6),(5.4,2.9,1.5),'stone')
            a.box((0,-53,35),(10,18,4),'gunmetal',2,1.8)
            a.box((0,-44,38),(6,20,2.7),'amber',2.7,1.29)
    with a.at((35,5,62),(0,0,-6)):
        a.box((0,4,16),(140,122,33),'fleece',49,16,soft=4,seg=5)
        a.box((0,-37,19),(145,45,38),'brick',15,14,soft=4)
        for i in range(22):
            a.box((-60+i*5.66,-37,37.31),(3.1,21,2.2),'fleece',1.35,.95,seg=1)
        for x in (-1,1):
            a.stitches((x*14,-9,32.64),(x*24,43,32.64),'brick',12,1.2)
        a.box((0,-32,39.31),(38,20,2),'sea',3,.9)
        a.panel((0,-32,40.46),(34,7.8),'brand')
    a.box((-65,0,59),(52,149,16),'web',6,4.1)
    for y in (-73,73):
        a.box((-65,y,32),(52,10,61),'web',4,3.2)
    a.panel((-65,1,67.14),(112,40.1),'warm',(0,0,90))
    for x in (-89,-41):
        a.stitches((x,-66,67.2),(x,66,67.2),'stitch',27,.92)
    return a
