"""Sample actual Errand.Advance + RoutineWalker.Walk with a planar .NET adapter."""
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import re
import subprocess

import numpy as np

from marks import WORK,paths_cast
from visits import block

qa=paths_cast.qa
RATES=(24,30,60,120)


def motion(v,path):
    """Use project timing and stride. Adapt quaternion turning to equivalent world yaw."""
    src=paths_cast.SCRIPTS
    walker=(src/"RoutineWalker.cs").read_text()
    routine=(src/"ScenarioRoutine.cs").read_text()
    errand=block(routine,"sealed class Errand")
    face=block(walker,"public void Face(Vector3 direction, float dt)")
    rate,=re.findall(r"RotateTowards\(actor.rotation, yaw, dt \* ([\d.]+f)\)",face)
    walk=block(walker,"public bool Walk(Vector3 destination, float speed, float dt)")
    advance=block(errand,"public void Advance(float dt)")
    fit=block(walker,"public void FitBody(float height)")
    start=block(errand,"public void Start()")
    assert "new Vector3(-8f, 0f, -16.1f)" in (src/"RoutineStations.cs").read_text()
    assert "new Vector3(.20f,.943f,-.11f)" in (src/"RoutineStations.cs").read_text()

    def portable(method):
        return method.replace("Mathf.Min(","Math.Min(").replace("Mathf.Clamp(","Math.Clamp(").replace(
            "Mathf.PI","MathF.PI").replace("Mathf.MoveTowards(","Move(").replace(".magnitude",".Length()")

    # This file only exists in a disposable directory, outside Assets.
    adapted=(Path(__file__).with_name("Stride.cs.in")).read_text().replace(
        "// Walker methods",portable(walk+"\n"+fit)).replace("// Errand methods",portable(advance+"\n"+start)
        ).replace("/* Turn speed */",rate)
    args=[v["cast"][0]["height"],path["delay"],*np.asarray(path["route"]).flat]
    original=qa.WORK
    WORK.mkdir(exist_ok=True,parents=True)
    try:
        with TemporaryDirectory(dir=WORK) as tmp:
            qa.WORK=Path(tmp)
            code=qa.WORK/"Stride.cs"
            code.write_text(adapted)
            exe=qa.WORK/"Stride.dll"
            refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
            qa.compile_cs(exe,[code],refs,[],executable=True)
            exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
                "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
            process=subprocess.run([str(qa.DOTNET),str(exe),*map(str,args)],cwd=tmp,env=qa.environment(),
                                   capture_output=True,text=True,check=True)
    finally:
        qa.WORK=original
    results={int(key):np.array(data) for key,data in json.loads(process.stdout).items()}
    assert tuple(results)==RATES
    for rate,data in results.items():
        assert np.isfinite(data).all() and np.allclose(data[:,0],np.arange(len(data))/rate,atol=.00001)
        assert np.all(data[data[:,0]>=5.25,5]==1.) and np.isclose(data[-1,6],path["arrival"],atol=.0001)
    return results
