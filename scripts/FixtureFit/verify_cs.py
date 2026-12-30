"""Run recipe idempotence and rejection checks in .NET with a minimal scene façade."""
from __future__ import annotations
import json
import subprocess
import numpy as np

from selection import ASSETS, Scene, GROUPS, WHITELIST, fits, game, numbers, number, assemble, guids, asset
from measure import WORK,HERE
from layout import xyz
from compile import compile_cs, environment, NETSDK, DOTNET

ROOT=ASSETS.parent.parent
SCRIPTS=sorted((ASSETS/"Scripts/FixtureFit").glob("*.cs"))
PROCESSOR=ASSETS/"Editor/FixtureFit/FixtureFitBuild.cs"


def vec(v):
    return "new Vector3("+numbers(v)+")"


def source(scene):
    """Keep each surveyed group's immediate siblings and all matching descendants."""
    yield f'if (index=={scene.index}) {{'
    yield f'    scene.path="{scene.file.relative_to(ROOT).as_posix()}";'
    rows=fits(scene,list(assemble(scene)))
    tags=set()
    for triplet in WHITELIST[scene.index]:
        for i in triplet:
            if i:
                tags.add(asset(scene.objects[i])[0])
    for q in sorted(scene.objects.values(),key=lambda o:len(o.path)):
        if q.path!=("Location art",) and q.path not in GROUPS:
            overlap=[k for k in GROUPS if q.path[:len(k)]==k and len(q.path)>len(k)]
            if not overlap:
                continue
            n=len(max(overlap,key=len))
            if q.path[n] not in tags:
                continue
        parent=q.data[4]["m_Father"]["fileID"]
        scale=np.linalg.norm(q.mat[:3,:3],axis=0)
        yaw=number(np.degrees(np.arctan2(q.mat[0,2],q.mat[2,2])))
        go=game(scene,q)
        yield (f'    Node({q.id},{parent},{json.dumps(q.name)},{go["m_StaticEditorFlags"]},'
               f'{vec(q.center)},{yaw},{vec(scale)});')
        if q.geo:
            _,data=asset(q)
            verts=data[:,:,:3].reshape(-1,3)
            center=(verts.max(0)+verts.min(0))*.5
            file=guids().get(q.geo.get("guid"))
            src=file.relative_to(ROOT).as_posix() if file else ""
            material=q.material[0].relative_to(ROOT).as_posix() if q.material and q.material[0] else ""
            yield f'    Surface({q.id},"{src}",{vec(center)},{vec(np.ptp(verts,axis=0))},"{material}");'
        if 65 in q.data:
            box=q.data[65]
            yield f'    Support({q.id},{vec(xyz(box["m_Center"]))},{vec(xyz(box["m_Size"]))});'
        assert len(go["m_Component"])==1+2*int(bool(q.geo))+int(65 in q.data),q.path
    for row in rows:
        yield f'    Expect({row.item},{number(row.height)},{row.dish},{row.table or 0});'
    yield "}"


if __name__=="__main__":
    WORK.mkdir(parents=True,exist_ok=True)
    stub=WORK/"MeasuredSettings.cs"
    lines=["using UnityEngine;", "sealed partial class Rig { void Load(int index) {"]
    for index in WHITELIST:
        lines.extend(source(Scene(index)))
    stub.write_text("\n".join(lines+["}}"])+"\n")
    out=WORK/"FitTests.dll"
    refs=list((NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    compile_cs(out,SCRIPTS+[PROCESSOR,stub,HERE/"FitTests.cs",HERE/"OfflineScene.cs"],
               refs,["UNITY_EDITOR"],executable=True)
    out.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}
    }))
    subprocess.run([str(DOTNET),str(out)],cwd=WORK,env=environment(),check=True)
