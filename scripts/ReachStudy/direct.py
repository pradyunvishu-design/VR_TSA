"""Straight-line reach sensitivity study. These are character proportions, not participant data."""
import numpy as np

from check_scenes import require
from picking import ACTIONS, ROOMS, grid, points, stances, visible_poses

UP = np.array([0.,0.,1.])
HEIGHTS = (1.2,1.45,1.65,1.82)


def length(vector):
    return np.linalg.norm(vector,axis=-1)


def free_views(layout, action, pad):
    rear = action in ("backblows","thrusts")
    eye = grid(np.arange(.30,.91,.02),[0],np.arange(-96,97,3),rear)[0]
    keep = stances(eye,action=="thrusts",False) if rear else np.ones(len(eye),bool)
    for low,high in layout.boxes:
        # Torso and head have the same depth as the wider arm boxes in these rooms.
        xy = eye[:,:2]
        keep &= length(np.maximum(np.maximum(low[:2]-xy,xy-high[:2]),0.)) >= pad
    return eye[keep]


def envelopes(rows, action, layout, measures, height, pad=.25, yaw=0., offset=False):
    # Separate the static placement from what the scoring code requires. These optimistic
    # bounds allow the person to choose either controller and orient each contact freely.
    people, reach = measures
    origins = free_views(layout,action,pad)
    forward = -origins / length(origins)[:,None]
    lateral = np.cos(np.radians(yaw))*np.cross(forward,UP) + np.sin(np.radians(yaw))*forward
    eye = origins + UP*height
    view = visible_poses(rows,action)
    target = np.array([r[action] for r in view])[:,None,:]
    first = last = target
    brace = final = None
    radius = {"thrusts":.24, "backblows":.265, "pressure":.22,
              "shelter":.39, "protect":.186}.get(action,0.)
    if action in ("backblows","thrusts"):
        if action=="backblows":
            inward = np.array([r["front"] for r in view])[:,None,:]
            up = np.array([r["up"] for r in view])[:,None,:]
            brace = np.array([r["brace"] for r in rows if r["phase"]=="initial"])[:,None,:]
            final = np.array([r["brace"] for r in view])[:,None,:]
        else:
            inward, up = np.array([0.,1.,0.]), UP
            brace = final = target
        # A repeatable successful AirwayPractice.Step trace. The units are game coordinates only.
        first = target - .071*inward - .020*up
        last = target - .012*inward + .032*up
    elif radius:
        brace = final = target

    samples = []
    for arm,width,drop in people.values():
        cases = []
        for side in (-1,1):
            shoulders = eye-drop*UP
            primary = shoulders+side*lateral*width
            helper = shoulders-side*lateral*width
            if action=="epinephrine":
                # The exported trainer is centred on local +Z. Solve for the closest axis inside
                # the .85 dot product cone. An uninterrupted hold also needs a stable position.
                toward = -np.array([r["outward"] for r in view])[:,None,:]
                delta = target-primary
                along = (delta*toward).sum(axis=-1)
                radial = length(delta-along[:,:,None]*toward)
                projection = np.where(along>=.85*length(delta),length(delta),
                                      .85*along + np.sqrt(1-.85**2)*radial)
                gap = np.sqrt(length(delta)**2 + reach[action]**2 - 2*reach[action]*projection)
                margin = gap - arm - (.112 if offset else 0.)
            else:
                # Bound the alternate gesture by a 55 mm lateral and 34 mm vertical
                # offset. Both endpoints stay in the direct corridor throughout.
                shift = 0.
                if offset and action in ("backblows","thrusts"):
                    shift = .055*np.sign(primary[:,0:1])*np.array([1.,0.,0.])
                    shift = shift + .034*np.sign(((primary-target)*up).sum(axis=-1,keepdims=True))*up
                margin = np.maximum(length(first+shift-primary),length(last+shift-primary)) - (arm+reach[action])
            if brace is None:
                assisted = sustained = margin
            else:
                available = arm+reach["support"]+radius
                assisted = np.maximum(margin,length(brace-helper)-available)
                sustained = np.maximum(assisted,length(final-helper)-available)
            cases.append(np.stack((margin.min(axis=-1),assisted.min(axis=-1),sustained.min(axis=-1))))
        samples.append(np.minimum(*cases))
    return np.stack(samples,axis=1)


def report(scenes, layouts, measures):
    print("Grip offsets (mm)",{k:round(v*1000,1) for k,v in measures[1].items()})
    print("Room and action, nearest other centre (mm), primary centre matches at four eye heights")
    for i, rows in enumerate(scenes):
        for key in ROOMS[i]:
            sites = points(visible_poses(rows,key))
            pos = ACTIONS.index(key)
            separation = length(sites-sites[:,pos:pos+1,:])
            separation[:,pos] = np.inf
            # A perturbation less than half this spacing cannot cross the nearest-point bisector.
            require(separation.min()>.040, f"Direct 20 mm margin failed on {key}")
            detail = []
            for height in HEIGHTS:
                data = envelopes(rows,key,layouts[i],measures,height)
                detail.append(data)
            print(i,key,round(1000*separation.min(),1),[int((s[0]<=0).sum()) for s in detail])
            if i==0:
                print("   trainer valid-angle placement inside 112mm",
                      [int((envelopes(rows,key,layouts[i],measures,h,offset=True)[0]<=0).sum()) for h in HEIGHTS])
            if i!=1:
                continue
            for h, data in zip(HEIGHTS,detail):
                turned = np.minimum.reduce([data]+[
                    envelopes(rows,key,layouts[i],measures,h,yaw=y) for y in (-30.,30.)])
                softer = envelopes(rows,key,layouts[i],measures,h,pad=.20)
                inside = np.minimum.reduce([turned]+[
                    envelopes(rows,key,layouts[i],measures,h,yaw=y,offset=True) for y in (-30.,0.,30.)])
                print("  ",h,"initial, sustained, yaw, yaw+offset, 50mm inset, largest initial shortfall (mm)",
                      *(int((s<=0).sum()) for s in (data[1],data[2],turned[1],inside[1],softer[1])),
                      round(1000*max(0,data[1].max())))
            rays = np.array([v for r in visible_poses(rows,key) for v in r["occlusion"]])
            hidden = rays[:,2]>.03
            print("  body surface >30mm before target",int(hidden.sum()),"/",len(rays),
                  "distance (mm), min/median/max",np.round(1000*np.percentile(rays[:,2],[0,50,100]),1))
    movement(scenes[1])


def movement(rows):
    def compare(a,b,k):
        left = [r for r in rows if r["phase"]==a]
        right = [r for r in rows if r["phase"]==b]
        if len(right)==2*len(left):
            left = [r for r in left for _ in range(2)]
        require(all(x["name"]==y["name"] and x["tick"]==y["tick"] for x,y in zip(left,right)),
                "Misaligned time samples")
        return length(np.array([r[k] for r in left])-np.array([r[k] for r in right]))
    for start,end,key in (("initial","supported","backblows"), ("initial","supported","brace"),
                          ("supported","back pulse","backblows"),("standing","fist pulse","thrusts")):
        d = compare(start,end,key)
        print(start,end,key,"travel in mm",np.round(1000*np.percentile(d,[0,50,100]),1))
