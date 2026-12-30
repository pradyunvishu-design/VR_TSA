"""Bind the portable scenario implementation to its actual route inputs offline."""
from __future__ import annotations
from pathlib import Path
import io
import json
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "TeleportSurvey"))
from world import SCRIPTS, ASSETS, CASES, marks, qa, read

COLUMNS = ("room scored visit seed lead label mark other extra first story sound opening reaction ready begin "
           "decline critical halt muted audible speed master world partner third").split()


def numbers(text,field):
    line = re.search(r"^  "+field+r": (.+)$",text,re.M)[1]
    return [float(v) for v in re.findall(r"-?\d+(?:\.\d+)?",line)]


def block(text,start):
    """Read a brace-delimited body. Source methods here contain no quoted braces."""
    at = text.index(start)
    i = text.index("{",at)
    level = 0
    for j in range(i,len(text)):
        level += (text[j] == "{") - (text[j] == "}")
        if not level:
            return text[at:j+1]
    raise ValueError(start)


def code():
    bounds,seconds = [],[]
    for name, _, _ in CASES:
        src = read(ASSETS / "Configs" / (name + ".asset"))
        values = numbers(src,"onsetSeconds")+numbers(src,"deteriorationPerSecond")
        bounds.append("new IncidentBounds("+",".join(f"{v}f" for v in values)+","+
                      ("true" if numbers(src,"allowEarlyResponseVariant")[0] else "false")+")")
        seconds.append(f"{numbers(src,'certificationSeconds')[0]}f")
    rows = ["new Vector3[]{"+",".join(f"Floor({x}f,{z}f)" for x,z in row)+"}" for row in marks()]
    src = read(SCRIPTS / "ScenarioRoutine.cs")
    starts = []
    for names in (("start","pickup","aisle"),("otherStart","otherPickup","otherAisle")):
        columns = [re.findall(r'\b'+key+r' = (Floor\([-.0-9f, ]+\));',src)[:5] for key in names]
        assert all(len(column)==5 for column in columns)
        starts.extend("new Vector3[]{"+",".join(row)+"}" for row in zip(*columns))
    # Adapt value types only. The actual crossing delay loop, obstacle skirt, lane
    # order, duration calculation, moving positions and aisle coordinates are reused.
    def portable(method):
        return (method.replace("Mathf.CeilToInt(", "(int)MathF.Ceiling(")
                .replace("Mathf.Clamp01(", "Clamp01(").replace("Mathf.","Math.")
                .replace(".sqrMagnitude",".LengthSquared()")
                .replace("Vector3.MoveTowards(","Move(").replace("Vector3.up","Vector3.UnitY")
                .replace("Vector3.ProjectOnPlane(","Project(")
                .replace("side.normalized","Vector3.Normalize(side)")
                .replace("line.normalized","Vector3.Normalize(line)")
                .replace(".x,", ".X,").replace(".z)",".Z)").replace(".z ", ".Z "))
    route = block(src,"Vector3[] Approach(Transform actor,")
    route = (route.replace("Vector3[] Approach(Transform actor,",
                           "static Vector3[] Approach(int actor, Vector3[] positions,")
             .replace("room.patients[i].transform == actor","i == actor")
             .replace("room.patients[i].transform.position","positions[i]")
             .replace("room.patients.Length","positions.Length")
             .replace("actor.position","positions[actor]"))
    south = block(src,"if (actor.position.z < -11f)")
    south = re.sub(r'^\s*(item =|prop.position =)[^;]+;', '',south,flags=re.M)
    south = south.replace("actor.position","positions[actor]")
    assert "aisle, -1.62f, wingCounter" in src and "room.scenarioId == 1 ? .72f : .30f" in src
    duration = block(src,"public void Start()\n            {\n                actor.position")
    duration = duration.replace("actor.position = start;","").replace("walker.Face(pickup - start, 1f);","")
    travel = block(src,"public Vector3 PositionAt(float time)")
    crossing = block(src,"static void SpaceCrossingPaths(")
    return f"""
using System;
using System.Numerics;
using System.Collections.Generic;
using First180.Practice;
internal static partial class VisitStudy
{{
    static readonly IncidentBounds[] Bounds = {{ {','.join(bounds)} }};
    static readonly float[] Seconds = {{ {','.join(seconds)} }};
    static readonly Vector3[][] Marks = {{ {','.join(rows)} }};
    static readonly Vector3[][] Stations = {{ {','.join(starts)} }};
    sealed class Errand
    {{
        public float Duration, startDelay;
        public Vector3 start, pickup, mark;
        public Vector3[] path;
        {portable(duration)}
        {portable(travel)}
    }}
    {portable(route)}
    {portable(crossing)}
    static Errand Journey(int scene, int counter, Vector3[] positions, int actor)
    {{
        var location = Stations[scene + counter*5];
        Vector3 start=location[0],pickup=location[1],aisle=location[2];
        Vector3[] path;
        {portable(south)}
        else path=Approach(actor,positions,pickup,aisle,counter==0 ? -1.62f : scene==1 ? .72f : .30f);
        var route = new Errand {{start=start, pickup=pickup, mark=positions[actor], path=path}};
        route.Start();
        return route;
    }}
}}
"""


def visits(count=1024,seed=180):
    sources = [SCRIPTS / path for path in (
        "ScenarioCatalog.cs", "Incidents/EmergencyDirector.cs", "Cast/CastRoster.cs",
        "Incidents/PatientCourse.cs", "Incidents/ActivityCadence.cs", "Interface/PracticeOptions.cs")]
    with TemporaryDirectory(prefix="pulse-onset-",dir=HERE) as temp:
        qa.WORK = Path(temp)
        route = qa.WORK / "RouteExtract.cs"
        route.write_text(code())
        exe = qa.WORK / "Discovery.dll"
        refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        qa.compile_cs(exe,[HERE/"VisitStudy.cs",route,*sources],refs,[],executable=True)
        exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        result = subprocess.run([str(qa.DOTNET),str(exe),str(count),str(seed)],cwd=temp,
                                env=qa.environment(),capture_output=True,text=True,check=True)
    fields = [(key,"U16" if key in ("lead","label","partner","third") else "f8")
              for key in COLUMNS]
    visits = np.loadtxt(io.StringIO(result.stdout),delimiter="\t",dtype=fields)
    assert len(visits)==count*10
    return visits
