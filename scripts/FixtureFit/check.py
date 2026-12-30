"""Independent geometry and unchanged-prop checks using the project reimports and support rays."""
from __future__ import annotations
import re
from collections import Counter
import numpy as np

from measure import Scene, assemble, check_errand, compare, separation
from detail import moved, additions, PACK
from selection import ASSETS, fits, WHITELIST
from audit import Rays


def check_meta():
    pattern=re.compile(rb"^guid: ([0-9a-f]{32})\s*$",re.M)
    counts=Counter()
    for file in ASSETS.parent.rglob("*.meta"):
        m=pattern.search(file.read_bytes())
        if m:
            counts[m[1]]+=1
    for folder in (ASSETS/"Editor/FixtureFit",ASSETS/"Scripts/FixtureFit"):
        for asset in (folder,*folder.glob("*.cs")):
            meta=asset.with_name(asset.name+".meta")
            assert counts[pattern.search(meta.read_bytes())[1]]==1,meta
    print("PASS • Unity folder and script GUIDs unique")


def seats(index):
    scene=Scene(index)
    original=list(assemble(scene))
    rows=fits(scene,original)
    applied={r.item:r.change for r in rows}
    hidden={r.dish for r in rows if r.table}
    fitted=moved(original,applied,hidden)
    assert len(fitted)==len(original)-len(hidden)
    assert len(rows)==len(WHITELIST[index])
    for before,after in zip((x for x in original if x.obj_id not in hidden),fitted):
        if before.obj_id in applied:
            assert after.label==before.label
            assert np.array_equal(after.data[:,:,0],before.data[:,:,0])
            assert np.array_equal(after.data[:,:,2:],before.data[:,:,2:])
        else:
            assert before is after

    rays=Rays(fitted+list(additions(scene,PACK)))
    for row in rows:
        k,=[k for k,p in enumerate(rays.parts) if p.obj_id==row.item]
        item=rays.parts[k]
        # Two independent estimates. Exact projected contact catches supports at
        # edges missed by rays from the lowest vertices, such as the bakery breads.
        final=separation(item,row.contact)
        gap,base=rays.support(k)
        assert base==row.contact.label and abs(final-gap)<.00001
        assert .00045<final<.00155 and .00045<row.original_top<.00055
        assert abs(final-row.after)<.000002
        # A broad phase over the actual triangle AABBs in the solid reimport.
        # Only the expected supporting piece may touch the 2 mm envelope.
        lo,hi=item.bounds
        possible=(np.all(rays.hi>=lo-.002,1)&np.all(rays.lo<=hi+.002,1)&(rays.parts_for_tri!=k))
        close=np.unique(rays.parts_for_tri[possible])
        assert len(close)==1 and rays.parts[close[0]] is row.contact,(row.item,rays.names[close])
        print(f"{row.item:10} contact {final*1000:.3f} mm • {base}")

    if index==0:
        bread=[m for m in compare(scene,original) if m.name=="loaf-baguette"]
        assert len(bread)==3 and all(m.base=="plate-rectangle" and abs(m.gap)<.00002 for m in bread)
        print("PASS • Three baguettes already touch the rim of a plate")
    print(f"PASS • {scene.name}, {len(rows)} seated with no unrelated geometry within 2 mm")


def workshop():
    scene=Scene(3)
    pieces=list(assemble(scene))
    assert not fits(scene,pieces)
    matches=list(compare(scene,pieces))
    for kind,n in (("bench_vice_01",4),("adjustable_wrench",1),("drill_press_01",3)):
        group=[x for x in matches if x.name==kind]
        assert len(group)==n and all(abs(x.gap)<.002 for x in group)
        print(f"PASS • {n} {kind}, max gap {max(abs(x.gap) for x in group)*1000:.3f} mm")
    hooks=[p for p in pieces if p.label=="RoutineStations/Marked hook"]
    portable=[p for p in pieces if p.label=="RoutineProps/adjustable_wrench"]
    tools=[p for p in portable if p.bounds[0,1]>1.12]
    assert len(hooks)==len(tools)==3
    for wrench in tools:
        # A downward ray would incorrectly mark tools hanging by the jaw.
        # Test only a unique overlap with their named dynamic mount, leave them alone.
        nearby=[hook for hook in hooks if np.all(wrench.bounds[1]>hook.bounds[0]) and
                np.all(wrench.bounds[0]<hook.bounds[1])]
        assert len(nearby)==1
    print("PASS • Three activity wrenches each overlap one marked hook in bounds")
    worktop,=[p for p in pieces if p.label=="RoutineStations/PublicCounter/Worktop"]
    wing,=[p for p in portable if p.bounds[0,2]<0]
    assert abs(separation(wing,worktop))<.002
    print("PASS • West counter activity wrench supported within 2 mm")
    rays=Rays([p for p in pieces if p.label!="RoutineProps/adjustable_wrench"])
    desktop=[p for p in portable if p.bounds[0,2]>0 and p.bounds[0,1]<1.12]
    assert len(desktop)==2
    for tool in desktop:
        label="North drilling cell" if tool.bounds[0,0]>0 else "Bench and tool issue"
        base,=[p for p in pieces if p.label==label]
        gap=separation(tool,base)
        assert 0<gap<.002
        at=np.ascontiguousarray(np.unique(tool.points,axis=0),dtype="f")
        at[:,1]=1.012
        down=np.zeros_like(at)
        down[:,1]=-1
        hit=rays.bvh.run(at,down,output=1)
        assert (hit["primID"]>=0).all()
        assert np.all(rays.names[rays.parts_for_tri[hit["primID"]]]==label)
        assert (np.abs(1.012-hit["tfar"]-.97)<.001).all()
        lo,hi=tool.bounds
        near=np.all(rays.hi>=lo-(.01,0,.01),1)&np.all(rays.lo<=hi+.01,1)
        assert not near.any()
        print(f"PASS • {label}, {len(at)} vertices over worktop, {gap*1000:.3f} mm clearance")


if __name__=="__main__":
    check_meta()
    for i in WHITELIST:
        seats(i)
    workshop()
    for i in range(4):
        check_errand(i)
    print("PASS • Eight independent pickup poses plus the spare parcel within 2 mm")
