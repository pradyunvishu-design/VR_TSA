"""Blender optical preflight only. This private scene never launches the Unity Editor."""
from __future__ import annotations

from math import radians,tan

import bpy
import numpy as np

from paths_cast import ASSETS,WORK
from sets import MODELS
from framing import ASPECT,basis
from interior import Surface,aim,daylight,sky,studio,sunshine,world
from bpy_extras.object_utils import world_to_camera_view

RES=ASSETS/"Resources"


class Atlas(Surface):
    def image(self,slot,uv):
        if slot=="Grain" or self.name in MODELS:
            return super().image(slot,uv)
        file={
            "Gallery":RES/"GalleryArt/Gallery",
            "Exhibit":RES/"ExhibitArt/Exhibit",
            "Serialized":WORK/"Serialized",
            "Wayfinding":RES/"Wayfinding/Wayfinding"
        }[self.name]
        if self.name in ("Serialized","Wayfinding") and slot=="Bounce":
            # Flat context and trim have no light-map UV. Their active mask stays zero.
            file=RES/"GalleryArt/Gallery"
        tex=self.node("TexImage")
        tex.image=bpy.data.images.load(f"{file} {slot}.png",check_existing=True)
        if slot!="Print":
            tex.image.colorspace_settings.name="Non-Color"
        tex.extension="EXTEND"
        self.put(tex.inputs[0],uv)
        return tex.outputs


def raw_image(name,mask):
    h,w=mask.shape[:2]
    image=bpy.data.images.new(name,w,h,alpha=True)
    rgba=np.ones((h,w,4),np.float32)
    rgba[:,:,3]=mask[::-1,:,0]/255.
    image.pixels.foreach_set(rgba.ravel())
    image.update()
    return image


def plain(p):
    mat=bpy.data.materials.new(p.label+" surface")
    mat.use_nodes=True
    node=mat.node_tree.nodes
    links=mat.node_tree.links
    paint=node.get("Principled BSDF")
    paint.inputs["Roughness"].default_value=.59
    ink=node.new("ShaderNodeVertexColor")
    ink.layer_name="Tint"
    color=ink.outputs[0]
    if p.texture is not None:
        tex=node.new("ShaderNodeTexImage")
        if p.mode=="ink":
            tex.image=raw_image(p.label,p.texture)
        else:
            tex.image=bpy.data.images.load(str(p.texture),check_existing=True)
            if p.texture.name=="Palette.png":
                tex.interpolation="Closest"
            product=node.new("ShaderNodeMixRGB")
            product.blend_type="MULTIPLY"
            product.inputs[0].default_value=1
            links.new(tex.outputs[0],product.inputs[1])
            links.new(color,product.inputs[2])
            color=product.outputs[0]
        if p.mode in ("ink","decal"):
            links.new(tex.outputs[1],paint.inputs["Alpha"])
    for k in ("Base Color","Emission Color"):
        links.new(color,paint.inputs[k])
    paint.inputs["Emission Strength"].default_value=.23 if p.mode=="ink" else .086
    return mat


def axes(xyz):
    return np.column_stack((-xyz[:,0],-xyz[:,2],xyz[:,1])).astype("f")


def build(p,atlas):
    # A single reflection reverses the triangle winding. Keep the authored
    # per-corner normals, two texture coordinates and sRGB finish tint.
    src=p.data[:,[0,2,1]].reshape(-1,14)
    n=len(src)
    m=bpy.data.meshes.new(p.label)
    m.vertices.add(n)
    m.vertices.foreach_set("co",axes(src[:,:3]).ravel())
    m.loops.add(n)
    m.loops.foreach_set("vertex_index",np.arange(n,dtype=np.int32))
    m.polygons.add(n//3)
    m.polygons.foreach_set("loop_start",np.arange(0,n,3,dtype=np.int32))
    m.polygons.foreach_set("use_smooth",np.ones(n//3,bool))
    m.update()
    normals=axes(src[:,3:6])
    assert np.isfinite(normals).all()
    m.normals_split_custom_set(normals)
    tint=m.color_attributes.new(name="Tint",type="FLOAT_COLOR",domain="CORNER")
    tint.data.foreach_set("color_srgb",src[:,10:14].ravel())
    for slot,k in (("Finish",6),("Irradiance",8)):
        uv=m.uv_layers.new(name=slot)
        uv.uv.foreach_set("vector",src[:,k:k+2].ravel())
    if p.mode=="glass":
        m.materials.append(atlas.material(-1))
    elif p.mode=="venue":
        ids=np.rint(src[:,13]*16).astype(int).reshape(-1,3)
        assert np.all(ids==ids[:,:1]),p.label
        kinds,indices=np.unique(ids[:,0],return_inverse=True)
        for kind in kinds:
            m.materials.append(atlas.material(int(kind)))
        m.polygons.foreach_set("material_index",indices.astype(np.int32))
    else:
        m.materials.append(plain(p))
    obj=bpy.data.objects.new(p.label,m)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def lighting(scene,i):
    # Approximate the project window materials under Cycles. These area lights
    # are only for reading depth and human scale in the optical previews.
    if i<0:
        sky((1.,1.17,1.33),(.51,.77,1.12))
        daylight("Skylight",(0,6.97,4),(0,0,4),2430,(6.35,6.35),(1,.962,.871))
        daylight("Front",(0,4.85,-4),(0,1.6,2),708,(4.7,5.4),(.904,.985,1))
        for angle in (-76,-41,0,41,76):
            a=radians(angle)
            x,z=9.59*np.sin(a),4+9.59*np.cos(a)
            daylight("Side light",(x*.74,5.23,z*.78),(x,.69,z),558,(4.4,4.2),(.924,.973,1))
        return
    if i==4:
        sky((.609,.976,1.513),(.046,.321,1.26),1.407)
        sunshine((-.643,-.677,.664),5.674,(1,.841,.66),2.07)
        scene.view_settings.exposure=-1.13
        daylight("Shelter",(-4.91,2.44,3.56),(-4.84,.5,2.32),159,(2.22,1.24),(1,.67,.4))
        return
    sky((.976,1.26,1.55),(.288,.672,1.273),1.)
    if i==0:
        sunshine((-1,-.182,.327),3.24)
        daylight("West counter",(-5.14,3.33,5.12),(-4.83,.78,5.78),382,(5.4,.81),(1,.831,.66))
        daylight("Reading",(-6.49,3.41,-16.24),(-7.7,.87,-16.1),331,(2.73,2.16),(1,.87,.71))
        daylight("Tables",(-1.84,3.77,1.62),(-1.74,.64,3.24),367,(3.52,2.12))
        daylight("Bakery",(4.92,3.29,-24.1),(5.51,.81,-24.79),352,(5.07,.86),(1,.817,.69))
        daylight("South",(2.63,3.6,-20.1),(2.1,1.02,-21),421,(4.92,3.4))
        for z in (2.5,-17.,-22.):
            daylight("Street windows",(7.71,3.41,z),(-3.4,1,z+1.13),871,(5,4),(.928,.969,1))
    elif i==1:
        scene.view_settings.exposure=-.67
        sunshine((-.361,-1,.263),2.86,(1,.923,.742),1.6)
        for x in (-6.25,6.25):
            daylight("Service",(x,2.394,7.571),(x,1.104,8.09),218,(3.83,.629))
            daylight("Tables",(x*.804,3.899,3.73),(x*.77,.861,5.508),363,(3.12,3.18),(.912,.977,1))
        daylight("Food hall",(.319,3.28,-.67),(0,1.18,5.8),380,(4.15,1.73),(.837,.959,1))
        daylight("East",(9.37,2.81,3.41),(3.2,1.21,3.66),324,(3.12,1.89),(.864,.949,1))
    else:
        scene.view_settings.exposure=-.76
        if i==2:
            sunshine((-.402,-1,-.865),6.12,(1,.867,.656),1.27)
        else:
            sunshine((.946,-.312,.367),7.51,(1,.762,.46),1.39)
        for x in (-5.,1.,6.):
            daylight("Striplight",(x,3.41,3.74),(x-.8,.8,2.9),415,(2.92,4.42),(.803,.925,1))
    daylight("Central fill",(.21,3.42,-.93),(.24,.73,2.13),493,(5.58,5.14),(.824,.913,1))


def setup(index,parts,width,samples):
    scene=studio(width,samples)
    scene.render.resolution_y=width*9//16
    scene.render.threads=3
    scene.cycles.max_bounces=5
    scene.cycles.diffuse_bounces=2
    scene.cycles.transparent_max_bounces=18
    collections={}
    objects=[]
    for p in parts:
        family=p.label.split("/")[0]
        name={"Serialized":"Serialized","ExhibitArt":"Exhibit","GalleryArt":"Gallery",
              "Wayfinding":"Wayfinding"}.get(family,MODELS[index])
        if name not in collections:collections[name]=Atlas(name)
        objects.append(build(p,collections[name]))
    lighting(scene,index)
    bpy.context.view_layer.update()
    return scene,objects


def set_eye(scene,shot,p):
    eye,look,t=shot.at(p)
    if not scene.camera:
        camera=bpy.data.cameras.new("Desktop")
        camera.sensor_fit="HORIZONTAL"
        camera.sensor_width=36
        camera.clip_start=.08
        camera.clip_end=160
        scene.camera=bpy.data.objects.new("Desktop",camera)
        scene.collection.objects.link(scene.camera)
    camera=scene.camera.data
    camera.lens=camera.sensor_width/(2*ASPECT*tan(radians(shot.vfov*.5)))
    scene.camera.location=world(eye)
    aim(scene.camera,look)
    bpy.context.view_layer.update()
    f,r,u=basis(eye,look,shot.vfov)
    # Independent projection of all four image corners and the viewing axis.
    for x,y in ((-1,-1),(1,-1),(-1,1),(1,1),(0,0)):
        ndc=world_to_camera_view(scene,scene.camera,world(eye+f+x*r+y*u))
        assert np.allclose(ndc[:2],(.5+.5*x,.5+.5*y),atol=.00001),(shot.id,x,y,ndc)
    return t


def save(scene,path):
    path.parent.mkdir(parents=True,exist_ok=True)
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)
    assert path.is_file()
