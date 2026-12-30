"""Replay centred and displaced selections against real production methods."""
from pathlib import Path
import json
import subprocess
import tempfile
import numpy as np

from check_scenes import DEFAULT, require
from scene_layout import all_floors
from picking import (ACTIONS, PRACTICE, ROOMS, aim, angles, grid, points,
                     stances, visible_poses, winner)


def write(stream,sites,origin,eye,at,exact,trigger,action,shift=None):
    """Use one fixed-width little-endian trace per pose and view for Check.cs."""
    shifted,hit,held,fresh = shift if shift is not None else (at,exact,trigger,trigger)
    values = (sites.reshape(len(sites),1,-1),origin,eye,at,shifted,
              exact[...,None],hit[...,None],trigger[...,None],
              held[...,None],fresh[...,None],
              np.full_like(trigger[...,None],action=="thrusts"),
              stances(eye,action=="thrusts",True)[...,None])
    data = np.concatenate([np.broadcast_to(v,trigger.shape+(v.shape[-1],))
                           for v in values],axis=-1)
    stream.write(data.astype("<f4").tobytes())


def measurements(stream, scenes, layouts):
    limits = np.array([0., .010, .0125, .015, .020, .025])
    counts = np.zeros((3,len(limits)),int)
    print("Room, action, input, rays, centred losses before and now, 20mm shifted fresh and held, 2.45m beyond reach")
    total = 0
    for i, rows in enumerate(scenes):
        for action in ROOMS[i]:
            sites = points(visible_poses(rows,action))
            idx = ACTIONS.index(action)
            at = sites[:,None,idx]
            for desktop in (True, False):
                heights = (1.2, 1.65) if desktop else (.90, 1.30)
                def evaluate(distances):
                    origin = grid(distances,heights,angles(action),i==1)
                    return origin, aim(sites,origin,at,layouts[i],desktop)

                origin,(baseline,error,depth,exact) = evaluate((.6,.8,1.,1.2,1.6,2.,2.2))
                trigger = winner(error,depth)
                previous = (winner(baseline)!=idx).sum()
                count = trigger.size
                total += count
                misdirected = (trigger!=idx).sum()
                require(not misdirected, f"Unreachable or wrong target in {action}")
                alternative = error.copy()
                alternative[:,:,idx] = np.inf
                counts[0] += (np.sqrt(alternative.min(axis=-1))[:,:,None] <= limits).sum(axis=(0,1))
                view = at - origin
                view /= np.linalg.norm(view,axis=-1,keepdims=True)
                right = np.cross(view,[0.,0.,1.])
                right /= np.linalg.norm(right,axis=-1,keepdims=True)
                up = np.cross(right,view)
                drift = np.zeros((2,len(limits)),int)
                for n,amount in enumerate((.010,.020)):
                    for axis in (right,-right,up,-up):
                        shifted = at + axis*amount
                        _,cost,along,hit = aim(sites,origin,shifted,layouts[i],desktop)
                        fresh = winner(cost,along)
                        gap = np.sqrt(cost[:,:,idx]) - np.sqrt(cost.min(axis=-1))
                        require(np.isfinite(gap).all(),"Perturbation left the cone")
                        drift[n] += (gap[:,:,None]>limits).sum(axis=(0,1))
                        if n==1 and stream:
                            held = np.where(gap<=.0125,idx,fresh)
                            write(stream,sites,origin,origin,at,exact,trigger,action,(shifted,hit,held,fresh))
                counts[1:] += drift
                _,(_,far,_,_) = evaluate((2.45,))
                out = np.isinf(far[:,:,idx])
                print(i,action,"eye" if desktop else "hand",count,previous,misdirected,
                      drift[1,0],drift[1,2],f"{out.sum()}/{out.size}")
    print("Centre rays",total,"hold margins (mm)",limits*1000)
    print("Competing centre, 10 and 20 mm drift switches by margin",counts,sep="\n")
    require(total==66640 and counts[1,2]==0, "Review sampling or 10 mm tolerance")


def venues(layouts):
    data = all_floors(DEFAULT)
    for index, (room,layout) in enumerate(zip(data,layouts)):
        room["person"] = [np.r_[(low+high)[:2]/2,(high-low)[:2]/2].tolist()
                          for low,high in layout.boxes]
        keys = ("backblows","thrusts") if index==1 else ("frontal",)
        room["approaches"] = {k:grid((.8,1.12,1.4),[0],angles(k),index==1)[0,:,:2].tolist()
                              for k in keys}
        carts = [item["rect"] for item in room["items"] if item["label"].endswith("/Instrument worktop")]
        require(len(carts)==2 and all(c[4:]==[1.,0.] for c in carts),"Check kit mounting axes")
        room["aprons"] = [[x+.85,z+d+.50] for x,z,w,d,_,_ in carts]
    return data


def verify(scenes, layouts):
    """Compile unchanged method bodies with a deliberately small, engine-free stand-in."""
    import compile as qa
    care = PRACTICE / "Scripts/Care"
    contacts = (care/"TreatmentManager.Contacts.cs").read_text(encoding="utf-8-sig")
    airway = (care/"TreatmentManager.Airway.cs").read_text(encoding="utf-8-sig")
    picker = contacts[contacts.index("TreatmentTarget pointed"):contacts.index("Ray lastUseRay;")]
    base = (care.parent/"TreatmentManager.cs").read_text(encoding="utf-8-sig")
    guidance = base[base.index("void Report(string"):base.index("void Note(string")]
    stance = airway[airway.index("var offset = Vector3.ProjectOnPlane"):airway.index("}",airway.index("var offset ="))]
    start = airway.index("if (frame.assisted)\n",airway.index("void UseAirway("))
    support = airway[start:airway.index("\n            else\n",start)]
    posture = airway[airway.index("room.SupportDiner = SupportEngaged",start):airway.index("var offsetTip",start)]
    methods = """using First180.Practice;
partial class Probe {
    void AssistedTick(Frame frame, Actor actor, bool abdominal, bool auxiliaryDown, bool stance,
                  Vector3 here, AirwayPractice drill) {
        var eye = new Transform { position = frame.pointer.origin };
        var patient = new Transform();
        """ + support + posture + """
        drill.Step(abdominal,true,frame.pressed,true,true,stance,SupportEngaged,0,0,0,1f/60);
    }

    static bool Stance(Vector3 point, bool abdominal, bool assisted) {
        bool stance = false;
        Transform eye = new Transform { position = point }, patient = new Transform();
        Vector3 forward = new Vector3(0,0,-1);
        Frame frame = new Frame { assisted = assisted };
        """ + stance + "return stance;\n}\n" + picker + guidance + "}\n"
    with tempfile.TemporaryDirectory(prefix="pulse-reach-") as directory:
        qa.WORK = folder = Path(directory)
        generated = folder/"Methods.cs"
        generated.write_text(methods)
        target = folder/"ReachStudy.dll"
        refs = list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        sources = [care/"AirwayPractice.cs",Path(__file__).with_name("Check.cs").resolve(),generated]
        sources += [PRACTICE/"Scripts/Incidents"/name for name in ("WalkSurface.cs","WalkingMap.cs")]
        sources.append(Path(__file__).with_name("Routes.cs").resolve())
        qa.compile_cs(target,sources,refs,[],executable=True)
        target.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0", "framework":{"name":"Microsoft.NETCore.App", "version":"8.0.0"}}}))
        cases = folder/"traces.bin"
        with cases.open("wb") as stream:
            measurements(stream,scenes,layouts)
            close_range(stream,scenes,layouts)
        rooms = folder/"routes.json"
        rooms.write_text(json.dumps(venues(layouts)))
        subprocess.run([str(qa.DOTNET),str(target),str(cases),str(rooms)],cwd=folder,env=qa.environment(),check=True)


def close_range(stream, scenes, layouts):
    """Test actual desktop pitch limits and hand offsets from the tracked head."""
    print("Room, action, total, clipped and lost at 70°, clipped and lost at 82°")
    total = np.zeros(5,int)
    hands = 0
    for i,rows in enumerate(scenes):
        for key in ROOMS[i]:
            idx = ACTIONS.index(key)
            poses = visible_poses(rows,key)
            sites = points(poses)
            at = sites[:,None,idx]
            origin = grid((.3,.4,.5,.6,.8,1.12,1.4),[1.65],angles(key),i==1)
            xy = origin[0,:,:2]
            free = np.ones(len(xy),bool)
            for low,high in layouts[i].boxes:
                free &= np.linalg.norm(np.maximum(np.maximum(low[:2]-xy,xy-high[:2]),0.),axis=-1)>=.25
            detail = [int(free.sum())*len(sites)]
            delta = at-origin
            distance = np.linalg.norm(delta[:,:,:2],axis=-1)
            for down in (70,82):
                vector = delta.copy()
                lower = -distance*np.tan(np.radians(down))
                vector[:,:,2] = np.clip(delta[:,:,2],lower,distance*np.tan(np.radians(65)))
                _,error,depth,hit = aim(sites,origin,origin+vector,layouts[i],True)
                best = winner(error,depth)
                clear = origin[:,free]
                write(stream,sites,clear,clear,clear+vector[:,free],hit[:,free],best[:,free],key)
                lost = (best!=idx)&free
                detail += [int(((delta[:,:,2]<lower)&free).sum()),int(lost.sum())]
                if down==82:
                    for row,angle in np.argwhere(lost):
                        yaw = angles(key)[angle%len(angles(key))]
                        radius = np.linalg.norm(xy[angle])
                        picked = best[row,angle]
                        print("  Clamped",poses[row]["name"],poses[row]["tick"],round(radius,2),yaw,
                              ACTIONS[picked] if picked>=0 else "none")
                        require(radius<.599,"Review desktop reach at or beyond 0.60 m")
            print(i,key,*detail)
            total += detail
            hmd = grid((.8,1.12,1.4),[1.2,1.65],angles(key),i==1)
            forward = -hmd.copy()
            forward[:,:,2] = 0.
            forward /= np.linalg.norm(forward,axis=-1,keepdims=True)
            for side in (-1.,1.):
                origin = hmd+.25*forward+.18*side*np.cross(forward,[0,0,1])-[0,0,.30]
                _,error,depth,hit = aim(sites,origin,at,layouts[i],False)
                selected = winner(error,depth)
                write(stream,sites,origin,hmd,at,hit,selected,key)
                hands += selected.size
                require((selected==idx).all(),"Check offset controller aim for "+key)
    require(total[4]<=5 and total[4]<total[2],"Review pitch limit regression")
    print("Desktop total",total,"Offset hand centres",hands)


def bend(rows, layout):
    """Track a frozen pointer while the actor moves. Keep the disturbance take fixed."""
    index = ACTIONS.index("backblows")
    def frame(label):
        return points([r for r in rows if r["phase"]==label])
    at = frame("initial")[:,None,index]
    for eye,heights in ((True,(1.20,1.65)),(False,(.9,1.3))):
        origin = grid((.8,1.12,1.4),heights,angles("backblows"),True)
        held = np.ones((len(at),origin.shape[1]),bool)
        trace = []
        for step in (*range(1,13),19,30):
            _,error,depth,_ = aim(frame("bend "+str(step)),origin,at,layout,eye)
            own = np.sqrt(error[:,:,index])
            keep = np.isfinite(own) & (own<=np.sqrt(error.min(axis=-1))+.0125)
            held &= keep
            if step in (6,12,19,30):
                trace.append(int(held.sum()))
        print("Back target retained through frames 6,12,19,30", "eye" if eye else "hand",trace,"of",held.size)
