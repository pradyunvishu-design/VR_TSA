"""Verify or regenerate the explicit 17-setting recipe from surveyed geometry.

No asset or scene is reserialized. Pass --write only to regenerate FixtureFit.Survey.cs.
"""
from __future__ import annotations
import argparse
from collections import Counter
from dataclasses import dataclass
from functools import cache
import re
import numpy as np

from measure import Scene, Piece, assemble, compare, guids, separation, test_math
from layout import ASSETS
from reimport import affine, in_frame, obj_mesh, primitive

SURVEY=ASSETS/"Scripts/FixtureFit/FixtureFit.Survey.cs"
# Surveyed serialized transforms only. Last field identifies the retained table
# or counter inspected instead of a redundant second bowl. IDs never ship.
WHITELIST={
  0: [
    (182020353,1072008653,None),
    (745953713,2092131745,None), (754361387,2092131745,None),
    (857008928,1533538939,None), (1588526131,1799896946,None)
  ],
  1: [
    (333091027,107431644,None), (1908668792,911784862,None),
    (1246969454,1495190381,None), (1235163441,443344441,None),
    (1024259590,1965917988,1808114368), (1726309514,1841328647,2080396803),
    (284478489,463503261,2128779264), (1079824775,1404538719,2128779264),
    (225853733,1154690764,2137314118), (635694478,2128902881,2137314118),
    (673727147,538410729,2137314118), (983404879,1887642965,2137314118),
  ],
}
HALL=("Location art","Dining architecture and furnishings")
SOUTH=("Location art","South concourse")
GROUPS={HALL:"Hall",SOUTH:"South",HALL+("West long table",):"West",HALL+("East cross table",):"East"}
TOPS={1808114368:"Relay north stalls",2080396803:"Relay north stalls",
      2128779264:"Family lunch table",2137314118:"Garden grill south entrance"}


def number(v):
    return (f"{float(v):.7f}".rstrip("0").rstrip(".") or "0")+"f"


def numbers(values):
    return ", ".join(number(v) for v in values)


def game(scene,obj):
    return scene.docs[obj.data[4]["m_GameObject"]["fileID"]][1]


def asset(obj):
    file=guids().get(obj.geo.get("guid"))
    if not file:
        assert obj.geo["fileID"]==10202
        return obj.name,primitive(10202)
    kind=file.stem
    folder="Furniture" if kind=="table" else "Food"
    assert file==ASSETS/f"Art/Interiors/{folder}/{kind}.obj", file
    return kind,obj_mesh(file)


@cache
def refs(scene):
    return Counter(map(int,re.findall(r"\{fileID:\s*(-?\d+)\}",scene.file.read_text())))


def check_refs(scene,obj,leaf):
    go=game(scene,obj)
    indices=[v["component"]["fileID"] for v in go["m_Component"]]
    assert len(indices)==(3 if leaf else 1)
    # The owner is referenced by its components. A transform has a component
    # reference and its parent's child link, plus a child backlink per child.
    pairs=[(obj.data[4]["m_GameObject"]["fileID"],len(indices))]
    pairs.extend((i,2+len(obj.data[4]["m_Children"]) if i==obj.id else 1) for i in indices)
    for key,count in pairs:
        assert refs(scene)[key]==count,(obj.path,key,refs(scene)[key],count)


def audited_pin(scene,ident,table=False):
    obj=scene.objects[ident]
    kind,src=asset(obj)
    wrap=obj.path[:2]==SOUTH and kind!="Tray slide"
    suffix=(kind,kind+"(Clone)","default") if wrap else (kind,)
    group=obj.path[:-len(suffix)]
    assert group in GROUPS and obj.path==group+suffix
    assert obj.active and obj.data[23]["m_Enabled"] and not obj.data[4]["m_Children"]
    size=np.ptp(src[:,:,:3].reshape(-1,3),axis=0)
    box=src[:,:,:3].reshape(-1,3)
    assert np.allclose((box.max(0)+box.min(0))*.5,
        [0.,0. if kind in ("Stainless pass","Tray slide") else size[1]*.5,0.],atol=.00001)
    assert game(scene,obj)["m_StaticEditorFlags"]==4
    assert len(game(scene,obj)["m_Component"])==(4 if kind=="Stainless pass" else 3)
    assert (65 in obj.data)==(kind=="Stainless pass")
    if not table:
        assert obj.drawable and obj.material==[ASSETS/"Art/Interiors/Materials/Food palette.mat"]
        check_refs(scene,obj,True)
    node=obj
    while parent:=node.data[4]["m_Father"]["fileID"]:
        node=scene.objects[parent]
        support=table and node.id==1399140129
        assert len(game(scene,node)["m_Component"])==(2 if support else 1),node.path
        if support:
            assert set(node.data)=={4,65}
            assert not node.data[65]["m_IsTrigger"] and node.data[65]["m_Enabled"]
        if len(node.path)>len(group):
            assert len(node.data[4]["m_Children"])==1
            assert np.allclose(obj.center,node.center,atol=1.e-5)
            if not table:
                check_refs(scene,node,False)
    yaw=round(np.degrees(np.arctan2(obj.mat[0,2],obj.mat[2,2])),3)
    scale=np.linalg.norm(obj.mat[:3,:3],axis=0)
    assert np.allclose(affine(obj.center,(0,yaw,0),scale),obj.mat,atol=1.e-5)
    return GROUPS[group],kind,size,f'new Pin("{kind}", '+numbers([*obj.center,yaw,*scale])+')'


@dataclass(frozen=True)
class Fit:
    item:int
    dish:int
    table:int|None
    height:float
    change:float
    before:float
    after:float
    original_top:float
    contact:Piece


def fits(scene,pieces):
    matches={m.item.obj_id:m for m in compare(scene,pieces)}
    out=[]
    for item,dish,table in WHITELIST.get(scene.index,[]):
        found=matches[item]
        assert found.support.obj_id==dish
        contacts=[found.support,found.support]
        if table:
            assert found.name=="salad" and found.base=="bowl"
            podium=scene.objects[table]
            contacts[0]=Piece(podium.name,in_frame(asset(podium)[1],podium.mat))
            contacts[1],=[p for p in pieces if p.mode=="venue" and p.label==TOPS[table]]
        else:
            assert found.name in ("muffin","apple","sandwich") and .008<found.gap<.014
            assert found.base in ("plate","plate-rectangle")
        gaps=[separation(found.item,p) for p in contacts]
        assert np.isfinite(gaps).all() and abs(gaps[0]-gaps[1])<.0011, (table,gaps)
        original=scene.objects[item].center[1]
        # Clear the higher of the original and clad surfaces by half a mm.
        height=round(original-min(gaps)+.0005,6)
        delta=height-original
        assert -.106<delta<-.008
        out.append(Fit(item,dish,table,height,delta,found.gap,gaps[1]+delta,gaps[0]+delta,contacts[1]))
    return out


def offsets_for(scene,pieces):
    adjustments=fits(scene,pieces)
    return {f.item:f.change for f in adjustments}, {f.dish for f in adjustments if f.table}


def generate():
    yield "// Verified by scripts/FixtureFit/selection.py. All coordinates in world metres."
    yield "#if UNITY_EDITOR"
    yield "using UnityEngine;"
    yield ""
    yield "namespace First180.Practice"
    yield "{"
    yield "    public static partial class FixtureFit"
    yield "    {"
    shapes={}
    for index,location in enumerate(("Cafe","Relay")):
        scene=Scene(index)
        pieces=list(assemble(scene))
        yield f"        static readonly Setting[] {location} ="
        yield "        {"
        for fit in fits(scene,pieces):
            group=None
            pins=[]
            for i,ident in enumerate((fit.item,fit.dish,fit.table)):
                if not ident:
                    continue
                code,kind,size,pin=audited_pin(scene,ident,i==2)
                assert not group or group==code
                group=code
                shapes[kind]=numbers(size)
                pins.append(pin)
            yield f"            new Setting({group}, {number(fit.height)},"
            yield "                "+",\n                ".join(pins)+"),"
            print(f"{location:5} {fit.item:10} {fit.before*1000:+7.2f} mm → {fit.after*1000:+6.3f} mm",
                  f"(legacy {fit.original_top*1000:+.3f} mm, y {fit.height:.6f} m)")
        yield "        };"
        yield ""
    yield "        static Vector3 Dimensions(string kind) => kind switch"
    yield "        {"
    for key,value in sorted(shapes.items()):
        yield f'            "{key}" => new Vector3({value}),'
    yield "            _ => Vector3.zero"
    yield "        };"
    yield "    }"
    yield "}"
    yield "#endif"


if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--write",action="store_true")
    args=p.parse_args()
    test_math()
    expected="\n".join(generate())+"\n"
    if args.write:
        SURVEY.write_text(expected)
    assert SURVEY.read_text()==expected, "Recheck the changed recipe before accepting any new survey"
    print("PASS • 17 meal placements, 8 removable white renderers and 4 station supports matched")
