"""Sample the mounted cast at actual clinical targets, then compare contact angles."""
import json
import sys

import bpy
import numpy as np
from mathutils import Vector
from plan import ACTIONS,DINER,HERE,SCRIPTS,cases,temp,table

sys.path.insert(0,str(HERE.parent/"ReachStudy"))
import sample
from picking import ACTIONS as ALL,aim,patient,winner
from instruments import Instrument
from measure import fit,sleeve,visible_faces
from diner import cast,visibility


def markers(asset):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    model=SCRIPTS.parent/"Resources"/asset
    bpy.ops.import_scene.fbx(filepath=str(model),use_anim=False)
    pts={obj.name:np.array(obj.matrix_world.translation) for obj in bpy.context.scene.objects}
    base=pts["Origin"]
    axes=np.column_stack([pts[key]-base for key in ("Right","Up","Forward")])
    return {k:np.linalg.solve(axes,p-base) for k,p in pts.items()}


def worktop():
    # The dynamic worktop may be relocated in response to bystanders. Record
    # only the nominal first berth and complete lid arc, in case-local XYZ.
    assert "OpenDegrees = 100f" in (SCRIPTS/"FieldCareArt/RecoveryArt.cs").read_text()
    assert "new Vector3(.187f, .895f, 0f)" in (SCRIPTS/"FieldStand/FieldStand.cs").read_text()
    assert "angle,1.58f+range*.25f" in (SCRIPTS/"Incidents/RecoveryBerth.cs").read_text()
    marks=markers("FieldCareArt/Recovery.fbx")
    path=[marks[k] for k in ("WrapGrip","SealGrip","Home","Bay","CoolantHome","CoolantGrip")]
    hinge=marks["Hinge"]
    for angle in np.deg2rad(np.arange(0,101,5)):
        c,s=np.cos(angle),np.sin(angle)
        slide=np.array(((1.,0.,0.),(0.,c,-s),(0.,s,c)))
        path.append(hinge+slide@(marks["Handle"]-hinge))
    temp("tray.json").write_text(json.dumps(np.array(path).tolist()))


UP=np.array([0.,0.,1.])
FRONT=np.array([0.,-1.,0.])


def unit(p):
    return p/np.linalg.norm(p)


def flat(p):
    return unit(np.asarray(p)*[1.,1.,0.])


def pocket(rig,marks,key):
    # This is PersonalPouch.Mount in the rig coordinate system. Use its fixed
    # closed pull frame through pickup, independent of the moving flap.
    def joint(name):return np.array(rig.pose.bones[name].head)
    hip=joint("Hips")
    side=unit(joint("Thigh_R")-joint("Thigh_L"))
    spine=joint("Spine")-hip
    up=unit(spine-side*(spine@side))
    front=np.cross(side,up)
    if front@FRONT<0:front=-front
    position=hip+np.column_stack([side,up,-front])@marks[key]
    delta=marks["Axis_"+key]-marks[key]
    tangent=unit(side*delta[0]-front*delta[2])
    inward=unit(-side*delta[2]-front*delta[0])
    basis=np.column_stack([tangent,up,inward])
    pull=position+basis@marks["Zip"]
    seat=position+basis@marks["Socket"]
    eye=pull-.74*inward+.36*UP
    assert (eye-seat)@inward<=.04 and np.linalg.norm(eye-seat)<2.1
    return pull,seat,eye


def fit_band(worker,model,sites,rows):
    # The desktop pointer currently uses Outward(site) == Facing. The band
    # itself uses a more vertical normal on the measured arm. Check both.
    target=np.array(sites["tourniquet"])
    n=np.array(sites["band"])
    options={"forward":.98*FRONT+.34*UP,"flat-band":.98*flat(n)+.34*UP,
             "raised":.76*flat(n)+.42*UP}
    body,gear=worker.geometry()
    cover,tri=sleeve(worker.site)
    solid=[body[worker.tris[visible_faces(worker)]],gear[worker.gear_tris],cover[tri]]
    for turn in (0.,.125,.25,.375):
        model.place(worker.site,turns=turn,**fit(worker))
        rest=solid+[points[model.faces[k]] for k,points in model.fitted.items() if k!="Rod"]
        soup=np.concatenate(rest)
        hide=cast(soup.reshape(-1,3),np.arange(soup.size//3).reshape(-1,3))
        rod=model.fitted["Rod"]
        hit=cast(rod,model.faces["Rod"])
        for label,offset in options.items():
            eye=target+offset
            frac,count,total,inset=visibility(eye,target+.035*UP,rod,hit,hide)
            rows.setdefault(label,[]).append((eye[2],unit(offset)@n,frac,count,inset))
    return options


def keyframes(i,name,marks,band_rows):
    source,takes=sample.scene(i)
    height=sample.CAST[name][1]
    worker=None
    if i in (2,3):
        worker=sample.Worker(name,i)
        rig=worker.rig
        model=Instrument("tourniquet_applied")
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        rig,_=sample.load(sample.DEFAULT_OUTPUT/(name+".fbx"))
        driver,_=sample.load(source,True)
    assert np.allclose(flat(rig.pose.bones["AssessmentTarget"].head-rig.pose.bones["Head"].head),FRONT,atol=.0001)
    clip,end=takes["distress"]
    action,=[a for a in bpy.data.actions if a.name.endswith("|"+clip)]
    _,bend,pulse=sample.diner_settings()
    for fraction in (.05,.25,.5,.75,.95):
        tick=round(fraction*end)
        phases=[("standing",None,0.)]
        if i==1:
            phases.extend((key,slope,beat) for key,slope in (("backblows",bend),("thrusts",0.))
                          for beat in (-pulse,0.,pulse))
        for label,slope,beat in phases:
            if worker:worker.sample("Distress",tick,1.,0.)
            else:
                sample.pose(rig,driver,action,tick)
                if slope is not None:
                    sample.bend_pose(rig,height,slope,1.,beat)
                else:
                    sample.clinical_reach(rig,i)
                    sample.clear_torso(rig,height,"Cold" if i==4 else None)
                bpy.context.view_layer.update()
            sites=sample.landmarks(rig,height,worker,name=name,index=i)
            head,chest,face,shirt=map(Vector,(sites[k] for k in ("head","chest","safety","shelter")))
            neck=rig.pose.bones["Neck"].head
            sites["observe_face"]=head.lerp(face,.78)
            sites["observe_chest"]=chest.lerp(shirt+(neck-chest)*.15,.78)
            if worker:
                choices=fit_band(worker,model,sites,band_rows)
                for key,offset in choices.items():
                    sites["band_"+key]=np.asarray(sites["tourniquet"])+offset
            if i==0:
                sites["pull"],sites["socket"],sites["pouch_eye"]=pocket(rig,marks,name+"_Everyday")
            yield dict(phase=label,**{k:list(map(float,v)) for k,v in sites.items()})


def treatment_eyes(r,action):
    # Return positions in the same Z-up coordinates as the fitted contacts.
    if action in DINER:
        return np.array(DINER[action][1:])[:,[0,2,1]]
    if action=="tourniquet":
        return [r["band_forward"],r["band_raised"]]
    axis={"pressure":"normal","epinephrine":"outward"}.get(action)
    direction=flat(r[axis]) if axis else FRONT
    return [np.array(r[action])+.98*direction+(.58 if action=="epinephrine" else .34)*UP]


def test_pointer(i,rows):
    layout=patient(i)
    count=0
    for action in ACTIONS[i]:
        idx=ALL.index(action)
        poses=[r for r in rows if r["phase"] in ("standing",action)]
        points=np.array([[r[key] for key in ALL] for r in poses])
        eyes=np.array([treatment_eyes(r,action) for r in poses])
        assess=np.broadcast_to([[.20,-1.45,1.49],[-.20,-1.45,1.49]],(len(poses),2,3))
        origins=np.concatenate([assess,eyes],axis=1)
        _,cost,depth,_=aim(points,origins,points[:,None,idx],layout,True)
        assert np.all(winner(cost,depth)==idx),(i,action)
        count+=cost.shape[0]*cost.shape[1]
    return count


def run(write):
    contacts=(SCRIPTS/"Care/TreatmentManager.Contacts.cs").read_text()
    outward=contacts.split("internal Vector3 Outward(")[1].split("static bool Visible(")[0]
    assert 'site.Accepts("pressure")' in outward and "return actor.PadNormal" in outward
    assert "tourniquet" not in outward and "return forward;" in outward
    assert "actor.BandNormal : Outward(site)" in (SCRIPTS/"Care/TreatmentManager.Band.cs").read_text()
    worktop()
    marks=markers("PersonalKit/Pouch.fbx")
    hardware=[]
    aimed=0
    for v in cases():
        i=v["id"]
        name=v["cast"][0]["name"]
        band={}
        rows=list(keyframes(i,name,marks,band))
        aimed+=test_pointer(i,rows)
        temp("sites-"+v["label"]+".json").write_text(json.dumps(rows))
        for mode,samples in band.items():
            heights,cosine,visible,area,inset=np.array(samples).T
            n=np.median(np.array([r["band"] for r in rows]),axis=0)
            hardware.append(dict(scene=i,person=name,view=mode,tests=len(heights),
                median_nx=f"{n[0]:.3f}",median_ny=f"{n[2]:.3f}",median_nz=f"{n[1]:.3f}",
                eye_min=f"{heights.min():.3f}",eye_max=f"{heights.max():.3f}",
                min_alignment=f"{cosine.min():.3f}",min_visible_pct=f"{100*visible.min():.1f}",
                min_visible_px=int(area.min()),mean_visible_px=round(area.mean()),
                min_margin_pct=f"{100*inset.min():.1f}"))
    table("Hardware",hardware,write)
    print("PASS",len(hardware),"worker view comparisons and",aimed,"centered desktop pointer trials")


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    run("--write" in sys.argv)
