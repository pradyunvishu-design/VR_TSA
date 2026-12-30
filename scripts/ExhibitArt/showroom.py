"""Offline placement and preview. The original gallery is read only."""
from collections import defaultdict
from copy import copy
from dataclasses import replace
from shutil import copyfile
import numpy as np
from PIL import Image
from stations import ASSETS,WORK,PROGRESS,EQUIPMENT,rotation,vec
from survey import OUT as GALLERY
from pilot import design as original
from proxies import GalleryBaker
from preview import Preview,texture
from geometry import SIGN,PRINT
from export import to_blender


def scene(local):
    site,room,proxy,_=original()
    room.name="Exhibit"
    # Keep the two models local for installation. Only this copy carries world transforms.
    placed={}
    for spec,d in local.items():
        rot=rotation(spec.yaw)
        placed[spec]=[replace(f,pts=spec.world(f.pts),normals=f.normals@rot.T) for f in d.faces]
        room.faces.extend(placed[spec])
        room.lamps.extend((spec.world(pos),r,tint) for pos,r,tint in d.lamps)
    return site,room,placed,proxy


def compact(charts,path):
    """Crop the general-purpose room atlas down to the two exhibits, including edge bleed."""
    old=np.asarray(Image.open(path))[::-1]
    n=old.shape[0]
    gutters=6
    rects=[]
    for f in charts:
        # Texel centres are half a texel from a chart boundary.
        x,y=np.rint(f.light.min(axis=0)*n-.5).astype(int)-gutters
        right,top=np.rint(f.light.max(axis=0)*n+.5).astype(int)+gutters
        rects.append((right-x,top-y,x,y,f))
    rects.sort(key=lambda item:-item[1])
    for size in (512,1024,2048):
        rows=[]
        jobs=[]
        for w,h,x,y,f in rects:
            if w>size: break
            for row in rows:
                if row[0]+w<=size: break
            else:
                offset=sum(r[2] for r in rows)
                if offset+h>size: break
                row=[0,offset,h]
                rows.append(row)
            jobs.append((row[0],row[1],w,h,x,y,f))
            row[0]+=w
        else:
            atlas=np.full((size,size,3),170,np.uint8)
            for px,py,w,h,x,y,f in jobs:
                atlas[py:py+h,px:px+w]=old[y:y+h,x:x+w]
                f.light=(f.light*n+vec((px-x,py-y)))/size
            Image.fromarray(atlas[::-1]).save(path)
            print(f"Packed {len(jobs)} charts at {size} px")
            return
    raise ValueError("Station lighting atlas overflow")


def bake(room,local,placed,p,quality):
    WORK.mkdir(parents=True,exist_ok=True)
    copyfile(ASSETS/"Resources/Places/Surface Grain.png",WORK/"Surface Grain.png")
    p.sheet.save(WORK/"Exhibit Print.png")
    light=WORK/"Exhibit Bounce.png"
    tracer=GalleryBaker(room,quality)
    # Existing scenery contributes shade without changing its installed light map.
    tracer.d=copy(room)
    sampler=[f for group in placed.values() for f in group]
    tracer.d.faces=sampler+[f for f in room.faces if f.piece.startswith("Proxy ")]
    tracer.bake(light)
    compact((f for f in sampler if f.mapped),light)
    for spec,d in local.items():
        for index,(f,world) in enumerate(zip(d.faces,placed[spec])):
            f.color=world.color
            f.light=world.light
            if f.mapped:
                # Carry the chart edge across the last curved millimetres of a flat cap.
                # This prevents a straight lighting seam across the worktop near each end.
                for side in (index-1,index+1):
                    end=d.faces[side]
                    assert end.piece==f.piece and not end.mapped
                    basis=(f.pts[[1,3]]-f.pts[0]).T
                    uv=(end.pts-f.pts[0])@np.linalg.pinv(basis).T
                    result=f.light[0]+np.clip(uv,0,1)@(f.light[[1,3]]-f.light[0])
                    end.light=placed[spec][side].light=result
                    end.color=placed[spec][side].color=np.tile(f.base,(len(end.pts),1))


def gallery_finish(room):
    """Read the stored colour and lighting UVs back from the installed gallery FBX."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(GALLERY/"Gallery.fbx"))
    groups=defaultdict(list)
    for f in room.faces:
        if f.color is None: groups[f.piece].append(f)
    assert set(groups)=={o.name for o in bpy.data.objects if o.type=="MESH"}
    for label,faces in groups.items():
        mesh=bpy.data.objects[label].data
        points=np.empty(len(mesh.vertices)*3,np.float32)
        mesh.vertices.foreach_get("co",points)
        expected=np.concatenate([f.pts for f in faces])
        assert np.allclose(points.reshape(-1,3),to_blender(expected),atol=.0001),label
        corners=np.empty(len(mesh.loops),np.int32)
        mesh.loops.foreach_get("vertex_index",corners)
        def per_vertex(array,key,size):
            values=np.empty(len(array)*size,np.float32)
            array.foreach_get(key,values)
            result=np.empty((len(mesh.vertices),size),np.float32)
            result[corners]=values.reshape(-1,size)
            return result
        light=per_vertex(mesh.uv_layers["Irradiance"].uv,"vector",2)
        colors=per_vertex(mesh.color_attributes["Tint"].data,"color_srgb",4)
        index=0
        for f in faces:
            stop=index+len(f.pts)
            f.light=light[index:stop]
            f.color=colors[index:stop,:3]
            index=stop


class Proof(Preview):
    """Combine three separate print sheets and two light maps in memory, only for review."""
    def __init__(self,room,proxy,placed):
        gallery_finish(room)
        super().__init__(room,WORK)
        _,refs=room.triangles()
        source=np.fromiter((f.piece.startswith("Proxy ") for f,_ in refs),bool)
        exhibit_keys={f.piece for group in placed.values() for f in group}
        fixture=np.fromiter((f.piece in exhibit_keys for f,_ in refs),bool)
        lettering=(self.kind==SIGN)|(self.kind==PRINT)
        self.print=self.combine(3,[(lettering&~source&~fixture,texture(GALLERY/"Gallery Print.png")),
                                  (lettering&source,np.asarray(proxy.sheet)),(lettering&fixture,self.print)])
        mapped=self.geometry[:,0,5]>0
        self.bounce=self.combine(5,[(mapped&~fixture,texture(GALLERY/"Gallery Bounce.png")),
                                   (mapped&fixture,self.bounce)])

    def combine(self,attr,groups):
        height=max(t.shape[0] for _,t in groups)
        width=sum(t.shape[1] for _,t in groups)
        offset=0
        parts=[]
        for mask,t in groups:
            h,w=t.shape[:2]
            self.geometry[mask,:,attr]=(self.geometry[mask,:,attr]*w+offset)/width
            self.geometry[mask,:,attr+1]*=h/height
            parts.append(np.pad(t,((height-h,0),(0,0),(0,0))))
            offset+=w
        return np.concatenate(parts,axis=1)


def views():
    stand=PROGRESS.world
    case=EQUIPMENT.world
    return {
        "Arrival":((0,1.65,-7),(0,1.99,2.71),107),
        "Progress":(stand((.783,1.558,-3.328)),stand((-.053,1.086,-.23)),78),
        "Equipment":(case((-.851,1.736,-2.429)),case((.086,.774,-.128)),83),
        "Display":(stand((1.59,1.646,-1.619)),stand((.742,1.59,-.274)),61),
        "Counter":(case((.238,1.571,-1.198)),case((.433,.922,.142)),81),
        "Service":(stand((-1.35,1.638,3.125)),stand((.016,1.083,.071)),74),
        "Casework":(case((1.821,1.311,-1.943)),case((.693,.636,-.273)),71),
        "Plaza":((1.923,1.659,1.095),(0,1.128,-3.128),109)
    }
