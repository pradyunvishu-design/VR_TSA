"""Room marks, actual role assignments, measured lanes and approach timing. Read-only."""
from __future__ import annotations

import json
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

import numpy as np

sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[1]
WORK=ROOT/"tmp/showcase-lens"
DOC=ROOT/"Design/PracticeDevelopment/Immersive/ShowcaseLens"
sys.path[:0]=[str(HERE.parent/d) for d in ("DiscoveryStudy","VenueReview","GalleryArt","Wayfinding")]
from visits import SCRIPTS, ASSETS, qa, code
from world import lanes

SEEDS={-1:180,0:41,1:655,2:180,3:180,4:180}


def benches(venue):
    layout=(SCRIPTS/"Places/VenueSeats.cs").read_text()
    area=layout.split("case "+str(venue)+":")[1].split("};")[0]
    return [tuple(float(k.strip().rstrip("f")) for k in line.split(","))
            for line in re.findall(r'Seat\((.*?), "',area)]


def visits():
    original=qa.WORK
    WORK.mkdir(parents=True,exist_ok=True)
    try:
        with TemporaryDirectory(prefix="positions-",dir=WORK) as tmp:
            qa.WORK=Path(tmp)
            src=qa.WORK/"Portable.cs"
            src.write_text(code())
            production=[SCRIPTS/f for f in ("ScenarioCatalog.cs","Incidents/EmergencyDirector.cs",
                       "Cast/CastRoster.cs","Cast/WardrobePlan.cs","Gallery/GalleryVisits.cs","Incidents/PatientCourse.cs",
                       "Incidents/ActivityCadence.cs","Interface/PracticeOptions.cs")]
            dll=qa.WORK/"Trajectories.dll"
            refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
            qa.compile_cs(dll,[src,HERE/"Trajectories.cs",*production],refs,[],executable=True)
            dll.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
                "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
            args=[str(qa.DOTNET),str(dll)]+list(map(str,SEEDS.values()))+[str(len(benches(i))) for i in range(5)]
            result=subprocess.run(args,cwd=tmp,env=qa.environment(),capture_output=True,text=True,check=True)
    finally:
        qa.WORK=original
    visits={v["id"]:v for v in map(json.loads,result.stdout.splitlines())}
    for id,v in visits.items():
        assert v["seed"]==SEEDS[id]
        v["cast"]={c["slot"]:c for c in v["cast"]}
        v["lanes"]=list(lanes(id))
        if id<0:
            continue
        v["seats"]=benches(id)
        for path in v["paths"]:
            assert np.allclose(path["route"][-1],v["marks"][path["slot"]])
            assert np.allclose(path["samples"][-1],path["route"][-1])
    for id,person,mark in ((0,"Amara",(3,-21)),(1,"Evelyn",(4.85,.70))):
        assert visits[id]["cast"][0]["name"]==person
        assert np.allclose(visits[id]["marks"][0],mark)
    return visits


if __name__=="__main__":
    for i,v in visits().items():
        print(i,v["seed"]," ".join(f"{k}:{c['name']}" for k,c in v["cast"].items()))
        if i==-1:
            print(v["lanes"])
            continue
        print("Marks",v["marks"])
        for p in v["paths"]:
            print(p["slot"],"pickup",round(p["pickup"],2),"arrival",round(p["arrival"],2),p["route"])
