"""Offline package contract. Exercise scale, handedness, renderer bounds, marker and atlas assumptions."""
from itertools import product
from pathlib import Path
import re

from PIL import Image
import numpy as np
from scipy.spatial.transform import Rotation

from waypoints import (ASSETS, PACK, CODE, PRINT, NAME, LAYOUT, CHART, LOG, CART, DOOR, COUNTERS)
from reimport import read_fbx, unit
from export import guid
from graphics import sheet

SOURCE = (CODE/"VenueWayfinding.cs").read_text()


def triple(line):
    return np.array([float(value.strip().rstrip("f")) for value in line.split(",")])


def bounds():
    entries=re.findall(r"(\w+) => new Bounds\(new Vector3\(([^)]+)\), new Vector3\(([^)]+)\)\)",SOURCE)
    parsed={name:np.array([triple(center),triple(size)]) for name,center,size in entries}
    return {name:parsed.get({DOOR:"Door",CART:"Cart",LOG:"Register",CHART:"Map"}.get(name,"_")) for name in LAYOUT}


def importer():
    pieces=read_fbx(PACK/(NAME+".fbx"))
    expected=bounds()
    frames=re.findall(r'\("([^"]+)", (?:Vector3\.zero|new Vector3\(([^)]+)\))\)',SOURCE)
    placement={name:triple(values) if values else np.zeros(3) for name,values in frames}
    assert list(placement)==list(LAYOUT), placement
    assert set(pieces)==set(LAYOUT)
    assert all(name in SOURCE for name in COUNTERS)
    count=0
    corners=np.array(list(product((-1,1),repeat=3)))
    # Model transforms available in FBX authoring and import workflows. Keep the local bounds axis aligned.
    for i,(name,part) in enumerate(pieces.items()):
        reference=expected[name]
        assert np.allclose(placement[name],LAYOUT[name])
        assert np.all(part.data[:,:,8:10]==0)
        for step,units,mirror,turn in product((1,100,.01),(.01,1),(-1,1),(0,1)):
            # Model the same vector projection and parity correction as VenueWayfinding.Load.
            q=Rotation.from_euler("xyz",(19,51,-11),degrees=True).as_matrix()
            survey=q @ np.diag([mirror*step,step,step])
            physical=Rotation.from_euler("xyz",(90*turn,0,0),degrees=True).as_matrix()
            physical=physical @ np.diag([units*mirror,units,units])
            bias=placement[name]*(i%2)
            raw=(part.points-bias) @ np.linalg.inv(physical).T
            centre=(raw.min(0)+raw.max(0))*.5
            extent=np.ptp(raw,axis=0)*.5
            origin=np.array([.27,-.34,.12],dtype="f")
            local=(survey@physical).astype("f")
            surveyed=(origin+survey.T).astype("f")-origin
            inverse=surveyed/np.sum(surveyed**2,axis=1,keepdims=True)
            shift=inverse @ ((origin+survey@bias).astype("f")-origin) - placement[name]
            x,y,z=(inverse@local).T
            assert min(np.linalg.norm(v) for v in (x,y,z))>1e-4
            for a,b in ((x,y),(y,z),(x,z)):
                assert abs(unit(a)@unit(b)) < .0001
            right=unit(np.cross(y,z))
            rotation=np.stack((right,unit(np.cross(z,right)),unit(z)),axis=1)
            scale=np.linalg.norm((x,y,z),axis=1)
            scale[0]*=np.sign(right@x)
            placed=shift+((centre+extent*corners)*scale)@rotation.T
            observed=np.array([(placed.min(0)+placed.max(0))*.5,np.ptp(placed,axis=0)])
            assert np.max(np.linalg.norm(observed-reference,axis=1))<.003,(name,observed,reference)
            count+=1
    print(count,"projected marker fits across 9 modules")
    print(sum(len(x.data) for x in pieces.values()),"unique triangles")


def textures():
    source=sheet()
    printfile=PACK/PRINT
    with Image.open(printfile) as image:
        assert np.array_equal(image,source.sheet)
        for key in ("return","kit",*(str(i) for i in range(5))):
            x,y,right,low,_=next(row for row in source.reserved if row[-1]==key)
            stamp=image.crop((x,y,right,low))
            if key.isdigit():
                stamp=stamp.crop((137,0,stamp.width,stamp.height))
            ratios=[]
            for mip in (1,2,4,8):
                thumb=stamp.resize((stamp.width//mip,stamp.height//mip),Image.Resampling.BOX)
                display=np.asarray(thumb)/255
                linear=np.where(display<=.04045,display/12.92,((display+.055)/1.055)**2.4)
                ink=linear @ [.2126,.7152,.0722]
                a,b=np.quantile(ink,[.02,.98])
                ratios.append(round((b+.05)/(a+.05),2))
            print("Ink contrast",key,np.array(ratios))
            assert min(ratios[:3])>4.5
    text=(PACK/"Wayfinding Finish.mat").read_text()
    expected=[ASSETS/"Resources/Places/Surface Grain.png",ASSETS/"Resources/Places/VenueSurface.shader",printfile]
    assert set(re.findall(r"guid: (\w+)",text))=={guid(p) for p in expected}
    meta=Path(str(printfile)+".meta").read_text()
    assert all(k in meta for k in ("sRGBTexture: 0","enableMipMap: 1","isReadable: 0","maxTextureSize: 1024"))
    targets=[CODE,PACK,CODE/"VenueWayfinding.cs",PACK/(NAME+".fbx"),printfile,PACK/"Wayfinding Finish.mat"]
    ids=set(guid(file) for file in targets)
    assert len(ids)==len(targets)
    count=0
    for file in ASSETS.parent.rglob("*.meta"):
        ident=re.search(rb"(?m)^guid: (\w+)",file.read_bytes())
        if ident and ident[1].decode() in ids:
            count+=1
    assert count==len(ids)
    print(count,"unique Unity import records. Material links and mip flags verified.")


if __name__=="__main__":
    importer()
    textures()
