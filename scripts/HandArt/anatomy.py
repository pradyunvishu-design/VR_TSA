"""Original, dimensioned right glove control cage. Coordinates are mm, +Y distal and +Z dorsal."""
from __future__ import annotations

import numpy as np


def unit(a):
    return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-10)


def morph(a, b, p):
    return (1 - p) * np.asarray(a) + p * np.asarray(b)


class Cage:
    def __init__(self):
        self.points = []
        self.polygons = []
        self.uv = []
        self.regions = []
        self.joints = {}

    def ring(self, xyz):
        start = len(self.points)
        self.points.extend(xyz)
        return list(range(start, len(self.points)))

    def stitch(self, first, second, v, vv, part, limit=None):
        count = len(first)
        for i in range(count if limit is None else limit):
            k = (i + 1) % count
            u, uu = i / count, (i + 1) / count
            self.polygons.append((first[i], first[k], second[k], second[i]))
            self.uv.append(((u,v), (uu,v), (uu,vv), (u,vv)))
            self.regions.append(part)

    def cap(self, loop, point, v, region, reverse=False):
        centre = self.ring([np.array(point)])[0]
        for i in range(len(loop)):
            a, b = loop[i], loop[(i+1) % len(loop)]
            self.polygons.append((b,a,centre) if reverse else (a,b,centre))
            self.uv.append(((.08,v), (.12,v), (.10,v+.001)))
            self.regions.append(region)

    def subdivide(self):
        """One Catmull-Clark pass shared by every pose. Interpolate UVs per corner across seams."""
        coords = np.asarray(self.points)
        owner = np.repeat(np.arange(len(self.polygons)), [len(f) for f in self.polygons])
        used, ids = np.unique(np.concatenate(self.polygons), return_inverse=True)
        coords = coords[used]
        nxt = np.arange(len(ids)) + 1
        lengths = np.array([len(f) for f in self.polygons])
        nxt[np.cumsum(lengths)-1] -= lengths
        prev = np.argsort(nxt)
        half = np.column_stack((ids, ids[nxt]))
        edges, index, multiplicity = np.unique(np.sort(half,axis=1),axis=0,return_inverse=True,return_counts=True)
        assert np.all(multiplicity == 2)
        index = index.ravel()
        assert np.all(np.bincount(index,weights=half[:,0]-half[:,1]) == 0), 'Winding error'
        def mean(i, samples):
            result = np.zeros((i.max()+1,samples.shape[1]))
            np.add.at(result,i,samples)
            return result / np.bincount(i)[:,None]
        centres = mean(owner,coords[ids])
        mid = coords[edges].mean(axis=1)
        degree = np.bincount(ids)[:,None]
        control = (mean(ids,centres[owner]) + 2*mean(ids,mid[index]) + (degree-3)*coords) / degree
        clean = np.vstack((control,(mid+mean(index,centres[owner]))*.5,centres))
        quads = np.column_stack((ids, len(coords)+index,len(coords)+len(edges)+owner,
                                 len(coords)+index[prev]))
        st = np.concatenate(self.uv)
        middle = .5*(st+st[nxt])
        uv = np.stack((st,middle,mean(owner,st)[owner],middle[prev]),axis=1)
        return clean,quads,uv,np.asarray(self.regions)[owner]


# Length, half width, metacarpal knuckle centre, cross-palm arch and resting spread of each digit.
DIGITS = [(83,9.82,-28.8,28.3,.1,-5.0),
          (89,10.04,-8.9,30.6,.7,-1.1),
          (83,9.57,10.8,27.4,-.3,3.9),
          (70,8.44,28.6,22.2,-2.2,10.6)]
FINGERS = ('Index','Middle','Ring','Little')
NAMES = ('Rest','Cup','Fist','Point','Pinch','Press','Barrel','Phone','Flat','Handle','Bottle')

# Wrist fibres and rolled lip are part of the same manifold as the palm and the five fingers.
# y, half-width, half-depth, z rise, longitudinal UV and blend to the individual finger webs.
LEVELS = [(-110,29,18.8, .9,.008,0), (-110,33,21,.9,.02,0), (-108,35,22.5,.9,.031,0),
          (-103,35.2,22.6,.9,.055,0), (-96,34,21.8,.9,.087,0),(-92,33.5,21.6,.8,.11,0),
          (-88,33,21.1,.7,.132,0),(-86,32.8,20.9,.7,.143,0),(-85.3,34,21.8,.7,.151,0),
          (-84,35,22.6,.7,.16,0),(-81.5,34.7,22.5,.7,.174,0),(-80,33.8,21.4,.7,.18,0),
          (-79,32,20.5,.7,.193,0),(-71,30.5,18.9,.7,.227,0),(-64,29.4,17.8,.8,.257,0),
          (-61,30.4,18.4,.8,.271,0),(-59,28.8,17.4,.7,.28,0),(-55,29.7,17.4,.7,.295,0),
          (-50,30.4,17.4,.5,.32,0),(-42,31.4,17.1,.2,.354,0),
          (-34,32.2,16.4,0,.387,0),(-24,34.9,16.0,-.4,.423,0),
          (-14,36.2,15.3,-.6,.465,0),(-4,37.2,14.8,-.5,.509,0),
          (6,38.2,14,-.2,.55,0),(13,38.8,13,.2,.582,.19),
          (20,39.1,11.6,.4,.612,.55),(26,39.4,10.8,.3,.635,1)]


def section(y,w,h,z,blend,curve):
    # A continuous transverse arch dips toward the little finger. The palm has
    # separate hypothenar and thenar pads with a soft depression between them.
    out = []
    for i in range(40):
        if i <= 16:
            t,side = i/16,1
        elif 20 <= i <= 36:
            t,side = (36-i)/16,-1
        else:
            t,side = (1,0) if i<20 else (0,0)
        k=2*t-1
        dorsal=np.sqrt(1-.58*k*k)
        if side:
            edges = (i if i<=16 else 36-i)
            finger = min(3,edges//4)
            part = edges/4-finger
            lobe=np.sin(part*np.pi)
            web_x=np.interp(t,[0,.25,.50,.75,1],[-39.2,-18.85,1.1,20.4,37.6])
            web_y=np.interp(t,[0,.25,.50,.75,1],[27,26.2,28,23.1,18.7])
            web_z=np.interp(t,[0,.25,.5,.75,1],[-.4,.1,.4,-1,-2.7])
            web_z+=side*(5.6+lobe*(4.1 if side>0 else 3.4))
            web_y+=lobe*(2.2 if side>0 else 1.6)
            x=(1-blend)*(w*k*.934)+blend*web_x
            yy=(1-blend)*y+blend*web_y
            dz=h*side*dorsal
            if side==-1 and y>=-50:
                dz-=5.9*np.exp(-((k+.59)/.36)**2-((y+16)/24)**2)
                dz-=2.1*np.exp(-((k-.56)/.31)**2-((y+17)/32)**2)
                dz+=2.7*np.exp(-(k/.43)**2-((y+1)/18)**2)
                dz-=1.8*curve*np.exp(-((y+11)/23)**2)
            if side==1 and y>=-42:
                dz-=1.55*np.exp(-((y-16)/13)**2)*np.cos(k*4*np.pi)
                dz-=.91*np.exp(-((y-5)/25)**2)*np.cos(k*4*np.pi)
            zz=(1-blend)*(z+dz)+blend*web_z
            if -72<=y<=-55:
                yy+=2.1*np.sin(3*k+.68*side)+.8*np.cos(6*k+y)
                zz+=side*.63*np.sin(3*k-y*.2)
            if -88<=y<=-79: yy+=.45*np.sin(3*k+.76*side)
        else:
            step = 18-i if i<20 else i-38
            xx=np.sqrt(1-.034*step*step)
            x=(1-blend)*w*k*xx+blend*((38.8-.53*abs(step)) if k>0 else -40.2+.53*abs(step))
            yy=(1-blend)*y+blend*(18.7 if k>0 else 27)
            zz=(1-blend)*(z+step*h*.36)+blend*((-2.7 if k>0 else -.4)+step*2.8)
        arch=np.clip((y+54)/48,0,1)
        zz-=arch*(k*k*1.45+curve*(max(0,k)**2*5.7+.7*k))
        if y< -48: x+=1.7
        out.append((x,yy,zz))
    return np.array(out)


def palm(cage,curve):
    rings=[]
    a=next(i for i,s in enumerate(LEVELS) if s[0]==-34)
    b=a+4
    for i,(y,w,h,z,v,amount) in enumerate(LEVELS):
        rings.append(cage.ring(section(y,w,h,z,amount,curve)))
        if i:
            cage.stitch(rings[i-1],rings[i],LEVELS[i-1][4],v,'Palm',36 if a<i<=b else 40)
    cage.cap(rings[0],(1.7,-110,.9),.008,'Palm',True)
    thenar=[rings[i][0] for i in range(a,b+1)] + [rings[b][i] for i in (39,38,37)]
    thenar+=[rings[i][36] for i in range(b,a-1,-1)] + rings[a][37:40]
    top=rings[-1]
    dividers=[top[37:40][::-1]]
    for i in (4,8,12):
        dorsal,pad=cage.points[top[i]], cage.points[top[36-i]]
        between=[morph(dorsal,pad,t)-np.array([0,1.7*np.sin(t*np.pi),0]) for t in (.25,.5,.75)]
        dividers.append(cage.ring(between))
    dividers.append(top[17:20])
    loops=[]
    for j in range(4):
        i=j*4
        loops.append(top[i:i+5]+dividers[j+1]+top[32-i:37-i]+dividers[j][::-1])
    return loops,thenar


def angles(pose,i):
    params = {
        'Rest':(9+3*i,17+3*i,8+2*i,1.0),
        'Cup':(39+2*i,54+3*i,25+i,.18),
        'Fist':(75+2*i,90,55,.025),
        'Pinch':(37+3*i,54+i*4,26+i*2,.34),
        'Press':(1,2,2,1.35),
        'Barrel':((78,79.2,76,70)[i],(61,62,61,54)[i],49,.035),
        'Phone':(0,80,62,.26),
        'Bottle':((51,54.5,50.5,41)[i],(62,64,62,59)[i],27,.20),
        'Flat':(0,(39,47,31,10)[i],(37,41,25,11)[i],.48),
        'Handle':((53,54,52,46)[i],(83,84,83,80)[i],47,.11),
    }
    if pose=='Point':
        if i==0: return 0,0,0,-.015
        return 76+i,93,53,.035
    if pose=='Pinch' and i==0: return 31,77,40,1.45
    if pose=='Phone' and i==1: return 4,85,68,.26
    if pose=='Phone' and i==3: return 7,56,35,.26
    return params[pose]


def finger(cage,base,i,pose,curve):
    name=FINGERS[i]
    length,r,x,y,z,spread=DIGITS[i]
    p,m,d,s=angles(pose,i)
    abd=np.radians(spread*s)
    root=np.array([x,y,z-(x/39)**2*(1.3+max(np.sign(x),0)*curve*5.6)])
    # Integrate curvature across the joints instead of kinking the tube at a single angle.
    u=np.linspace(0.,1.,361)
    ramp=lambda first,last: np.clip((u-first)/(last-first),0,1)
    turn=np.radians(p*ramp(0,.234)+m*ramp(.366,.61)+d*ramp(.661,.847))
    right=np.array([np.cos(abd),-np.sin(abd),0.])
    forward=np.array([np.sin(abd),np.cos(abd),0.])
    path=np.cos(turn)[:,None]*forward-np.sin(turn)[:,None]*[0,0,1]
    centres=np.vstack((root,root+np.cumsum((path[1:]+path[:-1])*.5,axis=0)*length/(len(u)-1)))
    cage.joints[name]=centres
    # MCP, proximal shaft, PIP, middle shaft, DIP, distal pad, fingertip.
    samples=[(.053,1.02),(.116,1.025),(.191,1),(.289,.94),(.381,.93),(.441,.958),
             (.493,.986),(.556,.928),(.617,.884),(.676,.839),(.727,.888),(.778,.877),
             (.83,.837),(.875,.82),(.911,.775),(.952,.64),(.986,.356)]
    theta=np.arange(-2,14)*np.pi/8
    v=.635
    for t,scale in samples:
        j=round(t*360)
        up=np.sin(turn[j])*forward+np.cos(turn[j])*np.array([0,0,1])
        width=r*scale*(1-.059*np.clip((.31-t)/.27,0,1))
        depth=width*(.93+.12*np.exp(-((t-.86)/.105)**2))
        # A slightly flatter dorsal tip and a fuller fingertip pad.
        top=np.cos(theta)
        dz=top*depth*(1-.09*np.maximum(0,top)**4*t**3)
        points=centres[j]+np.sin(theta[:,None])*right*width+dz[:,None]*up
        end=cage.ring(points)
        uv=.635+.344*t
        cage.stitch(base,end,v,uv,name)
        base=end
        v=uv
    cage.cap(base,centres[-1],.979,name)


def thumb(cage,base,pose):
    origin=np.mean(np.array(cage.points)[base],axis=0)
    landmarks={
        'Rest':[(-44,-13,-5),(-54,-2,-10),(-61,16,-15),(-64,30,-21)],
        'Press':[(-44,-12,-1),(-58,-3,-1),(-72,11,-2),(-80,22,-3)],
        'Cup':[(-45,-13,-7),(-54,0,-15),(-52,16,-32),(-44,28,-43)],
        'Fist':[(-46,-15,-9),(-49,-9,-27),(-38,1,-46),(-17,12,-55)],
        'Point':[(-46,-13,-7),(-49,-9,-23),(-34,2,-39),(-14,11,-48)],
        'Pinch':[(-45,-11,-10),(-50,3,-23),(-46,23,-35),(-36,42,-44)],
        'Barrel':[(-46,-14,-9),(-52,-11,-24),(-42,-5,-43),(-23,5,-58)],
        'Phone':[(-46,-20,-6),(-51,-37,-22),(-44,-34,-44),(-34,-10,-50)],
        'Flat':[(-46,-12,-4),(-57,-4,-6),(-61,11,-8),(-59,24,-14)],
        'Bottle':[(-45,-17,-8),(-50,-29,-25),(-48,-32,-47),(-37,-22,-67)],
        'Handle':[(-45,-14,-6),(-51,-9,-18),(-45,-4,-33),(-31,2,-43)],
    }
    pts=np.vstack((origin,landmarks[pose]))
    control=np.vstack((2*pts[0]-pts[1],pts,2*pts[-1]-pts[-2]))
    def catmull(t):
        j=min(3,int(t))
        a,b,c,d=control[j:j+4]
        s=t-j
        return b+.5*s*((c-a)+s*((2*a-5*b+4*c-d)+s*(3*b-3*c-a+d)))
    samples=[(.35,15.6),(.70,14.8),(1.12,14.3),(1.52,13.56),(1.95,12.36),
             (2.35,11.21),(2.72,10.65),(3.03,10.75),(3.26,10.8),(3.54,9.65),
             (3.78,8.3),(3.93,5.3)]
    side=np.array([0.,1.,0.])
    theta=np.arange(-2,14)*np.pi/8
    v=.555
    for t,r in samples:
        axis=unit(catmull(t+.02)-catmull(t-.02))
        axis=unit(morph((-1.,0.,0.),axis,min(1,t/1.68)))
        side=unit(side-axis*np.dot(side,axis))
        top=np.cross(side,axis)
        rows=catmull(t)+r*(np.sin(theta[:,None])*side+.88*np.cos(theta[:,None])*top)
        ring=cage.ring(rows)
        vv=.555+t*.106
        cage.stitch(base,ring,v,vv,'Thumb')
        v=vv
        base=ring
    cage.cap(base,pts[-1],.98,'Thumb')
    cage.joints['Thumb']=np.array([catmull(t) for t in np.linspace(0,4,361)])


def make(pose):
    cage=Cage()
    curve={'Fist':1.,'Barrel':.47,'Cup':.52,'Point':.72,'Pinch':.36,'Handle':.49,'Bottle':.31}.get(pose,0.)
    loops,root=palm(cage,curve)
    for i,loop in enumerate(loops): finger(cage,loop,i,pose,curve)
    thumb(cage,root,pose)
    return cage
