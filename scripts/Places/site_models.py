"""Local read-only references for workshop fixtures already present in Workshop_LostLimb.

The original renderer, albedo, collider and placement remain in Unity. Offline meshes are excluded
from export. They are used to check clearances and to bake contact shadows into the surrounding art.
"""
from functools import lru_cache
import numpy as np
from PIL import Image
from geometry import ASSETS, Face, PAINT, vec, rotation


@lru_cache(maxsize=8)
def fixture(name):
    base=ASSETS/"Art/Field"
    points,tex,normal,refs=[],[],[],[]
    for line in (base/(name+".obj")).read_text().splitlines():
        if line.startswith("v "): points.append(line.split()[1:])
        elif line.startswith("vt "): tex.append(line.split()[1:])
        elif line.startswith("vn "): normal.append(line.split()[1:])
        elif line.startswith("f "):
            refs.append([token.split("/") for token in line.split()[1:]])
    ref=np.asarray(refs,dtype=np.int32)-1
    assert ref.shape[1:]==(3,3), f"Review updated source triangles for {name}"
    uv=vec(tex)[ref[:,:,1]]
    with Image.open(base/(name+"-albedo.jpg")) as source:
        image=np.asarray(source.convert("RGB").resize((256,256)),dtype=np.float32)/255
    s,t=np.moveaxis(np.mod(uv*256,256).astype(np.int32),-1,0)
    return vec(points)[ref[:,:,0]],vec(normal)[ref[:,:,2]],uv,image[255-t,s]


def site_fixture(d, name, center, height, yaw=0, pitch=0):
    # Unity OBJ import mirrors X. Align the bottom of each renderer as FieldArt.Model does.
    verts,norm,uv,colors=fixture(name)
    M=rotation(yaw,pitch=pitch)*vec((-1,1,1))
    orientation=rotation(0,pitch=pitch)*vec((-1,1,1))
    upright=verts@orientation.T
    low,high=upright.min(axis=(0,1)),upright.max(axis=(0,1))
    pivot=(low+high)*.5
    pivot[1]=low[1]
    scale=height/(high[1]-low[1])
    points=((upright-pivot)*scale)@rotation(yaw).T+vec(center)
    normals=norm@M.T
    label="Proxy Poly Haven "+name
    d.faces.extend(Face(label,p,n,tex,c,PAINT,False) for p,n,tex,c in zip(points,normals,uv,colors))
    return (high-low)*scale


def workshop_kit(d):
    for z in (-13.6,-19.8):
        site_fixture(d,"bench_vice_01",(9.12,1.02,z-.44),.30)
    site_fixture(d,"bench_vice_01",(0,.98,-18.48),.32)
    for x in (-7.4,-5.5):
        site_fixture(d,"metal_tool_chest",(x,0,-25.18),1.153,180)
    site_fixture(d,"metal_tool_chest",(3.38,0,-16.85),1.04)
    site_fixture(d,"metal_stool_02",(4.33,0,-17.5),.484)
    for z in (-12.67,-20.71):
        site_fixture(d,"drill_press_01",(-9.16,1.02,z),1.28)
    site_fixture(d,"bench_vice_01",(-3.15,.97,4.39),.25,140)
    site_fixture(d,"adjustable_wrench",(-4.17,.97,4.42),.031,27,89)
    site_fixture(d,"metal_stool_02",(-5.65,0,3.52),.56,-24)
    site_fixture(d,"metal_tool_chest",(-6.91,0,5.02),.95)
    site_fixture(d,"metal_tool_chest",(-2.72,.31,4.71),.50)
    site_fixture(d,"drill_press_01",(3.34,.97,4.46),1.14,5)
