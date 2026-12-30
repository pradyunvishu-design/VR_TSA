"""Count projected settled glove pixels before and after the Relay camera change."""
import sys
import numpy as np
import bpy
from embreex import rtcore_scene
from embreex.mesh_construction import TriangleMesh

from plan import DINER,FOV,HERE,cases,table,temp
sys.path.insert(0,str(HERE.parent))
from DinerFit.geometry import Diner,tilt,coords
from DinerFit.profiles import contract,fit


def unit(p):
    return p/np.linalg.norm(p,axis=-1,keepdims=True)


def triangles(mesh):
    return np.array([t.vertices[:] for t in mesh.loop_triangles],np.int32)


def cast(vertices,faces):
    bvh=rtcore_scene.EmbreeScene()
    TriangleMesh(bvh,np.ascontiguousarray(vertices[faces],np.float32))

    def first(origin,direction):
        return bvh.run(np.ascontiguousarray(origin,np.float32),
                       np.ascontiguousarray(direction,np.float32),query="DISTANCE")
    return first


def frame(actor,key,take,tick,pulse):
    centre,outward,axis=actor.sample(key,take,tick,pulse)
    glove=actor.gloves[key]
    depth,pitch,yaw=fit(actor.name,key)
    basis=axis@tilt(pitch,yaw)
    seat=centre-outward*depth
    hand=glove.points@basis.T+seat
    body=actor.near.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    shell=coords(body)
    return hand,cast(hand,triangles(glove.body.data)),cast(shell,triangles(body)),seat,basis


def visibility(eye,look,glove,contact,skin):
    # XZY here. The FBX reimport has +Z up, facing -Y after the scene root alignment.
    forward=unit(look-eye)
    right=unit(np.cross(forward,[0.,0.,1.]))
    up=np.cross(right,forward)
    scale=540./np.tan(np.radians(FOV*.5))
    delta=glove-eye
    depth=delta@forward
    assert depth.min()>.30
    image=scale*np.stack((delta@right,delta@up),axis=-1)/depth[:,None]
    minimum=image.min(0)
    maximum=image.max(0)
    inset=min(np.minimum(minimum,-maximum)/[1920.,1080.]+.5)
    assert inset>.05
    # One sample per 1080p pixel centre over the projected glove's bounding box.
    x,y=np.meshgrid(*(np.arange(np.floor(a),np.ceil(b))+.5 for a,b in zip(minimum,maximum)))
    rays=unit(forward+(x.ravel()[:,None]*right+y.ravel()[:,None]*up)/scale)
    origins=np.broadcast_to(eye,rays.shape)
    palm=contact(origins,rays)
    dressed=skin(origins,rays)
    total=np.count_nonzero(palm<5.)
    visible=np.count_nonzero((palm<5.)&(palm<dressed))
    assert total>100
    return visible/total,visible,total,inset


def save_mesh(obj,path):
    # Exchange geometry, normals and UV only with the separate Relay reimport process.
    current=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh=current.data
    m=np.asarray(current.matrix_world)
    assert np.linalg.det(m[:3,:3])>0
    corners=np.array([t.loops[:] for t in mesh.loop_triangles]).ravel()
    uv={layer.name:np.array([t.uv[:] for t in layer.data])[corners] for layer in mesh.uv_layers}
    normals=np.array([n.vector[:] for n in mesh.corner_normals])[corners]
    xyz=coords(mesh)@m[:3,:3].T+m[:3,3]
    data=dict(xyz=xyz,faces=triangles(mesh),normals=unit(normals@np.linalg.inv(m[:3,:3])))
    np.savez_compressed(temp(path),**data,**uv)
    return xyz


def run(write):
    contract()
    relay,=[v for v in cases() if v["id"]==1]
    actor=Diner(relay["cast"][0]["name"])
    assert actor.name=="Evelyn"
    output=[]
    for key,(height,before,after) in DINER.items():
        centre=np.array((0.,0.,height))
        eyes=np.array((before,after))[:,[0,2,1]]
        stance=eyes[:,1]/np.linalg.norm(eyes[:,:2],axis=1)
        assert np.all(stance>.4) if key=="thrusts" else np.all((stance>-.12)&(stance<.96))
        end=actor.takes["distress"][1]
        checked=[]
        for fraction in (.05,.25,.50,.75,.95):
            for pulse in (-actor.reaction,0.,actor.reaction):
                glove,hit,skin,seat,basis=frame(actor,key,"distress",round(end*fraction),pulse)
                checked.append([visibility(e,centre,glove,hit,skin) for e in eyes])
                if fraction==.5 and pulse==0:
                    hand=actor.gloves[key]
                    hand.place(seat,basis)
                    preview=save_mesh(hand.body,key+"-hand.npz")
                    assert np.allclose(preview,glove,atol=.0001)
                    save_mesh(actor.near,key+"-body.npz")
        result=np.array(checked)
        if key=="backblows":
            assert result[:,:,0].min()>.98
        else:
            assert result[:,0,0].max()<.001 and result[:,1,0].min()>.25
        for j,label in enumerate(("before","after")):
            xyz=eyes[j][[0,2,1]]+[relay["marks"][0][0],0.,relay["marks"][0][1]]
            ratio,pixels,size,margin=result[:,j].T
            output.append(dict(action=key,camera=label,eye_x=f"{xyz[0]:.2f}",eye_y=f"{xyz[1]:.2f}",
                eye_z=f"{xyz[2]:.2f}",focus_above_root_m=height,vfov=FOV,behind=f"{stance[j]:.3f}",
                samples=len(ratio),min_pct=f"{100*ratio.min():.1f}",mean_pct=f"{100*ratio.mean():.1f}",
                max_pct=f"{100*ratio.max():.1f}",min_pixels=int(pixels.min()),max_pixels=int(pixels.max()),
                framing_margin_pct=f"{100*margin.min():.1f}",still_frame=round(.50*end),
                still_visible=int(pixels[7]),still_total=int(size[7])))
            print(output[-1])
    table("Gloves",output,write)


if __name__=="__main__":
    if not __debug__:raise SystemExit("Enable assertions.")
    run("--write" in sys.argv)
