"""Construct, bake into split vertex colours, export and check nine original PULSE modules."""
from __future__ import annotations
from argparse import ArgumentParser
from pathlib import Path
from hashlib import sha256
import re
from shutil import copyfile
import uuid

import numpy as np
from waypoints import NAME, PACK, CODE, WORK, ASSETS, PRINT, LEDGES, LAYOUT
from graphics import sheet
from equipment import hub, cart
from ledges import console, chart, ledger
from geometry import Design, vec
from baker import LightBaker
from export import export, guid
from reimport import read_fbx


def construct():
    art=sheet()
    art.sheet.save(WORK/PRINT)
    d=Design(NAME,789,sun=(.34,.88,.27))
    d.ambient=vec((.923,.907,.881))
    d.sky=vec((.382,.421,.461))
    d.direct=vec((.175,.166,.149))
    hub(d,art.plates)
    cart(d,art.plates)
    for i in range(len(LEDGES)):
        console(d,art.plates,i)
    chart(d,art.plates)
    ledger(d)
    assert not any(f.mapped for f in d.faces)
    # All contact/lighting samples use per-corner tints. The baker's constant output is scratch-only.
    LightBaker(d,True).bake(WORK/"Unused.png")
    export(d,WORK)
    return d


def audit(design):
    parts=read_fbx(WORK/(NAME+".fbx"))
    assert set(parts)==set(LAYOUT), sorted(parts)
    for key,center in LAYOUT.items():
        p=parts[key]
        faces=[f for f in design.faces if f.piece==key]
        tri=sum(len(f.pts)-2 for f in faces)
        assert len(p.data)==tri
        raw=np.vstack([f.pts for f in faces])
        assert np.allclose(p.bounds,[raw.min(0),raw.max(0)],rtol=0,atol=.00002)
        assert p.data[:,:,8:10].max()==0
        vertices=p.data[:,:,:3]
        area=np.cross(vertices[:,1]-vertices[:,0],vertices[:,2]-vertices[:,0])
        assert (np.linalg.norm(area,axis=1)>1e-11).all(), key
        print(f"{key:<24} {tri:5d} triangles. Local min/max", (p.bounds-center).ravel().round(4))
    assert sum(len(p.data) for p in parts.values())<20000


def meta(path,base):
    target=Path(str(path)+".meta")
    if not target.exists():
        key="https://github.com/pradyunvishu-design/VR_TSA/Practice/" + path.relative_to(ASSETS).as_posix()
        identifier=uuid.uuid5(uuid.NAMESPACE_URL,key).hex
        source=Path(str(base)+".meta").read_text()
        if path.suffix==".png":
            source=source.replace("maxTextureSize: 2048","maxTextureSize: 1024")
        target.write_text(re.sub(r"(?m)^guid: [a-f0-9]{32}", "guid: "+identifier, source, count=1))
    return guid(path)


def install():
    source=ASSETS/"Resources/ExhibitArt"
    cs=CODE/"VenueWayfinding.cs"
    assert cs.is_file()
    PACK.mkdir(parents=True,exist_ok=True)
    meta(PACK,source)
    meta(CODE,ASSETS/"Scripts/ExhibitArt")
    meta(cs,ASSETS/"Scripts/ExhibitArt/ExhibitDesign.cs")
    for name,template in ((PRINT,"Exhibit Print.png"), (NAME+".fbx","ProgressConsole.fbx")):
        copyfile(WORK/name,PACK/name)
        meta(PACK/name,source/template)
        assert sha256((WORK/name).read_bytes()).digest()==sha256((PACK/name).read_bytes()).digest()
    template=source/"Exhibit Finish.mat"
    txt=template.read_text().replace("m_Name: Exhibit Finish","m_Name: Wayfinding Finish")
    txt=txt.replace(guid(source/"Exhibit Print.png"),guid(PACK/PRINT))
    prior="{fileID: 2800000, guid: "+guid(source/"Exhibit Bounce.png")+", type: 3}"
    assert txt.count(prior)==1
    txt=txt.replace(prior,"{fileID: 0}")
    file=PACK/"Wayfinding Finish.mat"
    file.write_text(txt)
    meta(file,template)


if __name__=="__main__":
    arg=ArgumentParser(description=__doc__)
    arg.add_argument("--install",action="store_true")
    options=arg.parse_args()
    WORK.mkdir(exist_ok=True,parents=True)
    design=construct()
    audit(design)
    if options.install:
        install()
