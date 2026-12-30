"""Measure both exported LODs. Fit four independent gauze folds and an uncinched outer dressing."""
import numpy as np
from scipy.ndimage import gaussian_filter1d

from common import Item,unit
from rig import BONES,coords
from tailoring import skin_matrix


def hand_faces(body,wrist):
    weight=skin_matrix(body)[:,BONES.index('Hand_L')]
    faces=np.array([tuple(t.vertices) for t in body.data.loop_triangles])
    selected=faces[(weight[faces]>.01).all(axis=1)]
    return (coords(body.data)[selected]*1000-wrist).astype(float)


def section(tri,depth):
    t=tri[(tri[:,:,2].max(axis=1)>=-depth)&(tri[:,:,2].min(axis=1)<-depth)]
    left=t[:,(1,2,0)]
    crossing=(t[:,:,2]<-depth)!=(left[:,:,2]<-depth)
    a,b=t[crossing],left[crossing]
    return (a+(b-a)*((-depth-a[:,2])/(b[:,2]-a[:,2]))[:,None]).reshape(-1,2,3)


def smooth_power(x,power):
    return np.sign(x)*np.abs(x)**power


def strip(model,points,ink,inside=False):
    # Hand contours run counterclockwise around +Z, from fingertips up toward the wrist.
    pts=np.array(points)
    if inside: pts=pts[:,::-1]
    circum=np.roll(pts,-1,axis=1)-np.roll(pts,1,axis=1)
    normals=unit(np.cross(circum,np.gradient(pts,axis=0)))
    carried=np.concatenate((pts,pts[:,:1]),axis=1)
    shade=np.concatenate((normals,normals[:,:1]),axis=1)
    model.grid(carried,shade,ink)


def corridor(tri,depth,target):
    # A slice on either LOD can constrain the safe gap. Leave positive edge clearance.
    lines=np.concatenate([section(tri,depth+t) for t in (-.55,0,.55)])
    lo=lines[:,:,1].min(axis=1)
    hi=lines[:,:,1].max(axis=1)
    if not len(lo): return None
    if np.any((lo<target)&(hi>target)): return None
    before=hi[hi<=target]
    after=lo[lo>=target]
    if not len(before) or not len(after): return None
    a,b=before.max(),after.min()
    if b-a<3.15: return None
    reach=lines[(hi>a-12)&(lo<b+12),:,0]
    minimum,maximum=reach.min()-5.5,reach.max()+5.5
    return np.array([(minimum+maximum)*.5,(a+b)*.5,-depth,(maximum-minimum)*.5,min(6.5,(b-a)*.5-.93)])


def pads(tri,wrist,depth):
    model=Item('Separators')
    # Nominal gap centres and distal spans. Refine each against the two real meshes.
    spacers=[(-.29,.391,.598),(-.104,.612,.903),(.038,.616,.901),(.167,.567,.79)]
    for i,(target,low,high) in enumerate(spacers):
        raw=[]
        for d in np.arange(depth*low,depth*high,1.2):
            p=corridor(tri,d,depth*target)
            if p is not None: raw.append(p)
        assert len(raw)>=4,(i,'no safe space',depth)
        lane=max(np.split(raw,np.where(np.diff(np.array(raw)[:,2])< -1.4)[0]+1),key=len)
        assert lane[0,2]-lane[-1,2]>6,(i,lane)
        # Real cloth has soft, tapered ends. Keep pads inside the sampled free corridors.
        t=np.linspace(0,1,12)
        lane=lane[::-1]
        ring=np.arange(12)*2*np.pi/12
        sections=[]
        for j,k in enumerate(t):
            u=round(k*(len(lane)-1))
            x,y,z,w,h=lane[u]
            easing=np.interp(k,[0,.12,.25,.75,.88,1],[.36,.87,1,1,.87,.36])
            rows=np.stack((x+w*easing*smooth_power(np.cos(ring),.68),
                           y+h*easing*smooth_power(np.sin(ring),.68),np.full_like(ring,z)),axis=1)
            sections.append(rows+wrist)
        strip(model,sections,'sterile')
        model.cap(sections[0],np.array([0,0,-1]),'pad',True)
        model.cap(sections[-1],np.array([0,0,1]),'pad')
    return model


def cover(tri,spacers,wrist,length):
    model=Item('Dressing')
    parts=next(spacers.batches())[1][:,:3]-wrist
    theta=np.arange(28)*np.pi/14
    directions=np.column_stack((np.cos(theta),np.sin(theta)))
    lines=[]
    # Convex support envelope around hand plus pads. Offset for loose gauze and wrist freedom.
    depths=np.array([1.038,1.017,.987,.939,.89,.84,.79,.735,.674,.616,.556,.493,.426,
                     .373,.332,.303,.28,.26,.242,.228,.216,.205])
    for i,f in enumerate(depths):
        d=f*length
        samples=[section(tri,max(3,min(d+dy,length-1.4))).reshape(-1,3) for dy in (-9,0,9)]
        near=parts[np.abs(-parts[:,2]-d)<12]
        p=np.vstack([*samples,near])
        distance=np.max(p[:,:2]@directions.T,axis=0)
        # Circumscribe the true profile rather than fitting an ellipse through the thumb.
        # The thumb pad on both low-detail male hands is broader than the near mesh.
        # Preserve room for it through the diagonal fold and after profile smoothing.
        thumb_room=3.9*np.maximum(0.,-np.sin(theta))*np.interp(f,[.32,.48,.67,.84],[0,1.,1.,0.])
        dist=distance+8.6+np.cos(theta*3+f*5)*.81+thumb_room
        first=directions
        second=np.roll(directions,-1,axis=0)
        rhs=np.column_stack((dist,np.roll(dist,-1)))
        profile=np.linalg.solve(np.stack((first,second),axis=1),rhs[:,:,None])[:,:,0]
        profile=gaussian_filter1d(profile,1.2,axis=0,mode='wrap')
        lines.append(np.column_stack((profile,np.full(len(profile),-d))))
    base=np.asarray(lines)
    base[:,:,:2]=gaussian_filter1d(base[:,:,:2],1.12,axis=0)
    # Carry the width of the relaxed fingertips up to the loose rounded end.
    for i,r in enumerate((.81,.76,.66,.49,.23)):
        base[i,:,1]=r*base[5,:,1]+(1.-r)*base[i,:,1]
    # Rounded distal end and shallow transverse overlaps. No band, strap or tight cuff.
    for i,ratio in enumerate([.80,.96,1]):
        center=base[i,:,:2].mean(axis=0)
        base[i,:,:2]=center+ratio*(base[i,:,:2]-center)
    side=unit(base[:,:,:2]-base[:,:,:2].mean(axis=1,keepdims=True))
    rise=np.array([0,0,0,0,1.1,1.6,0,.8,1.7,.5,0,1,1.7,0,.8,1.2,.2,0,0,.6,.9,0])
    base[:,:,:2]+=side*rise[:,None,None]
    # Rake the ulnar edge of the opening clear of the opposite supporting palm.
    # Sample the curved profile at the new level to preserve the inner clearance.
    ulnar=np.clip((base[-1,:,1]+4.)/22.,0.,1.)
    lift=ulnar*ulnar*(3.-2.*ulnar)*.108
    for k,delta in enumerate(lift):
        profile=base[::-1,k].copy()
        shifted=depths+delta*np.clip((.46-depths)/(.46-depths[-1]),0.,1.)
        for axis in range(3):
            base[:,k,axis]=np.interp(shifted,depths[::-1],profile[:,axis])
    base+=wrist
    # Thin, overlapping diagonal gauze passes sit on the loose profile.
    for centre,angle in ((6,-1.),(11,1.)):
        around=np.arange(len(theta))
        patch=[]
        for off,lift in [(-1.12,.25),(-.98,1.55),(-.25,2.2),(.42,1.96),(.95,1.28),(1.1,.22)]:
            t=centre+np.sin(theta*1.0+.6)*1.74*angle+off
            low=np.floor(t).astype(int)
            k=t-low
            panel=base[low,around]*(1-k[:,None])+base[low+1,around]*k[:,None]
            panel[:,:2]+=side[low,around]*lift
            patch.append(panel)
        strip(model,patch,'sterile')
    for start,end,ink in [(0,6,'sterile'),(6,10,'pad'),(10,13,'sterile'),
                          (13,16,'pad'),(16,18,'sterile'),(18,19,'edge'),(19,21,'pad')]:
        strip(model,base[start:end+1],ink)
    model.cap(base[0],np.array([0,0,-1]),'pad',True)
    lip=base[-1].copy()
    lip[:,:2]-=side[-1]*2.8
    lip[:,2]-=.85
    inner=lip.copy()
    inner[:,2]-=6
    strip(model,[base[-1],lip,inner],'edge')
    return model


def dress(bodies,arm):
    wrist=np.array(arm.data.bones['Hand_L'].head_local)*1000
    tri=np.concatenate([hand_faces(body,wrist) for body in bodies])
    depth=-tri[:,:,2].min()
    pad=pads(tri,wrist,depth)
    return pad,cover(tri,pad,wrist,depth)
