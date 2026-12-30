"""Re-run camera, body and hand checks with local tools. Pass --write only for an intentional refresh."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

from plan import HERE,PARTS,SCRIPTS,WORK,assert_framing,temp


def roster():
    # Reuse the read-only deterministic route adapter. The only schedule change
    # in the disposable copy is to include the four assessment warm-ups.
    sys.path.insert(0,str(HERE.parent/"ShowcaseLens"))
    from paths_cast import HERE as LENS,qa,code,benches
    extra=[SCRIPTS/name for name in ("ScenarioCatalog.cs","Incidents/EmergencyDirector.cs",
        "Cast/CastRoster.cs","Cast/WardrobePlan.cs","Gallery/GalleryVisits.cs","Incidents/PatientCourse.cs",
        "Incidents/ActivityCadence.cs","Interface/PracticeOptions.cs")]
    script=(LENS/"Trajectories.cs").read_text()
    specs=",".join(f"({i},{seed},{str(kind!='Coach').lower()})" for kind,i,seed in PARTS)
    for old,new in (
        ("for (int id=-1;id<5;++id)","foreach (var (id,seed,assessment) in new[]{"+specs+"})"),
        ("int seed=int.Parse(args[id+1]);",""),
        ("Rehearse(id,id!=0,seed)","Rehearse(id,assessment,seed)"),
        ("new {id,seed,cast,marks=", "new {id,seed,cast,visit.backBlows,visit.thrusts,visit.earlyResolution,visit.recoveryAvailable,marks="),
        ("args[6+id]","args[id]"),
    ):
        assert script.count(old)==1,old
        script=script.replace(old,new)
    with TemporaryDirectory(dir=WORK) as folder:
        qa.WORK=Path(folder)
        driver,source,exe=[qa.WORK/name for name in ("Schedule.cs","Routes.cs","Roster.dll")]
        driver.write_text(script)
        source.write_text(code())
        refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        qa.compile_cs(exe,[driver,source,*extra],refs,[],executable=True)
        exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        result=subprocess.run([qa.DOTNET,exe,*[str(len(benches(i))) for i in range(5)]],cwd=folder,
                              capture_output=True,env=qa.environment(),text=True,check=True)
    records=[]
    for (kind,i,seed),line in zip(PARTS,result.stdout.splitlines(),strict=True):
        visit=json.loads(line)
        assert (visit["id"],visit["seed"])==(i,seed)
        path,=[p for p in visit.pop("paths") if p["slot"]==0]
        assert path["samples"][-1]==visit["marks"][0]
        visit.update(kind=kind,label=f"{i}-{seed}",seats=benches(i))
        assert visit["cast"][0]["slot"]==0
        assert len([a for a in visit["cast"] if a["slot"]>=13])==len(visit["seats"])
        records.append(visit)
    temp("roster.json").write_text(json.dumps(records))


if __name__=="__main__":
    if not __debug__:raise SystemExit("Remove -O to enable validation.")
    parser=argparse.ArgumentParser()
    parser.add_argument("--write",action="store_true")
    args=parser.parse_args()
    WORK.mkdir(parents=True,exist_ok=True)
    os.environ.update(TMPDIR=str(WORK),PYTHONDONTWRITEBYTECODE="1")
    assert_framing()
    roster()
    for module in ("diner.py","sites.py","rooms.py"):
        subprocess.run([sys.executable,"-B",HERE/module,*(["--write"] if args.write else [])],check=True)
