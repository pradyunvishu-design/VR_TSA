"""Sample production desktop tool roots from the managed scene doubles."""
from __future__ import annotations

from dataclasses import dataclass
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa
import fixture

ART = qa.DEFAULT_PROJECT / "Assets/Practice"
SCRIPTS = ART / "Scripts"
SCREENS = ("1600x900", "1280x720", "1920x1080", "2560x1440", "1440x900",
           "1512x982", "1440x960", "1280x960", "1280x1024", "1024x1024",
           "900x1200", "900x1600", "2560x1080", "3840x1080")


@dataclass(frozen=True)
class Sample:
    mode: str
    width: int
    height: int
    fov: float
    item: str
    stage: str
    step: int
    bar: bool
    pos: tuple
    rot: tuple
    detached: bool
    extended: bool
    slide: float

    @classmethod
    def read(cls, line):
        mode,w,h,angle,key,stage,idx,bar,*values=line.split()
        p = tuple(map(float, values))
        if len(p) != 10:
            raise ValueError(line)
        return cls(mode,int(w),int(h),float(angle),key,stage,int(idx),bar=="1",p[:3],p[3:7],bool(p[7]),bool(p[8]),p[9])


def source(name):
    return (SCRIPTS / (name+".cs")).read_text(encoding="utf-8-sig")


def validate():
    cameras=[]
    scenes=sorted(path for path in (ART/"Scenes").glob("*.unity") if path.stem!="TrainingHub")
    if len(scenes)!=5:
        raise RuntimeError("Recheck the five scenario paths")
    for scene in scenes:
        text=scene.read_text()
        for attr in ("m_FOVAxisMode: 0","orthographic: 0","near clip plane: 0.05"):
            if attr not in text:
                raise RuntimeError(f"Review camera type in {scene.name}")
        fov=re.findall(r"field of view: ([\d.]+)",text)
        if len(fov)!=1:
            raise RuntimeError(f"Expected one lens in {scene.name}")
        cameras.append(float(fov[0]))
    if set(cameras)!={70.}:
        raise RuntimeError("Recheck vertical FOV before comparing to the 70° baseline")
    expected={
        "PracticeRoom.UI": ("Mathf.Min(Screen.width/1600f,Screen.height/900f)",
            "(Screen.width-1600f*HudScale)*.5f","HudHeight=>Screen.height/HudScale",
            "newRect(1150,103,430,CaseOpen?690:280)", "newRect(28,103,430,82)",
            "newRect(left,0,width,74)","footer=HudHeight-60","Mathf.Min(560,hintStyle.CalcSize",
            "newRect(800-w*.5f,y+24,w,38)","newRect(749,y+13,102,6)"),
        "Communication/PracticeRoom.Talk": ("newRect(28,260,430,height+56)", "newRect(28,193,430,59)"),
        "RookInstructor": ("newVector2(1600,900)","newVector2(28,100)",
            "CanvasScaler.ScreenMatchMode.Expand","rect.pivot=Vector2.zero"),
        "RookLessons/RookInstructor.Lesson": ("newVector2(760,open?192:134)",),
        "FieldKit/FieldInstrument": ('"call"or"monitor"=>-62','"pressure"or"tourniquet"or"protect"=>-90',
            '"backblows"or"thrusts"or"rub"or"loosen"=>90', 'pose.localRotation*GripPoint.localPosition',
            'GuardTravel=.016f', 'Vector3.back*Mathf.Clamp(metres,0,.09f)'),
        "Showcase/RecordingDirector.Display": ("Box(880,126,688,147,Plate)",
            "Box(32,28,590,77,Plate)","Box(1368,28,201,77,Plate)",
            "boolhands=responder.Latest.actionisTakeAction.TakeorTakeAction.ContactFrame",
            "floatx=hands?1120:883","Box(x,771,1568-x,92,Plate)"),
    }
    for name,tokens in expected.items():
        value="".join(source(name).split())
        missing=[t for t in tokens if t not in value]
        if missing:
            raise RuntimeError(f"Check {name} against these changed assumptions: {missing}")
    return cameras[0]


def probe(contacts):
    fov=validate()
    work=qa.ROOT/"tmp/interactive-ui-review"
    work.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=work) as folder:
        qa.WORK=out=Path(folder)
        care=fixture.HERE/"Fixtures/care"
        drill=out/"Drill.cs"
        drill.write_text((care/"CareChecks.cs").read_text().split("    static void Main()")[0]+"}\n")
        geometry=out/"Geometry.cs"
        mocks=(care/"Geometry.cs").read_text()
        if "float aspect" not in mocks:
            mocks=mocks.replace("public float fieldOfView;","public float fieldOfView,aspect;")
        geometry.write_text(mocks)
        files=[SCRIPTS/(name+".cs") for name in fixture.FIXTURES["care"]]
        files.extend(p for p in care.glob("*.cs") if p.name not in ("Geometry.cs","CareChecks.cs"))
        files.extend([geometry,drill,HERE/"Desktop.cs"])
        refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        exe=out/"RestView.dll"
        qa.compile_cs(exe,files,refs,["PULSE_TESTS","UNITY_EDITOR"],executable=True)
        exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        settings=dict(qa.environment(),TMPDIR=folder,TEMP=folder,TMP=folder)
        tips=";".join(",".join([key,*map(str,vector)]) for key,vector in contacts.items())
        rows=subprocess.run([qa.DOTNET,exe,str(fov),tips,*SCREENS],env=settings,cwd=out,check=True,
                            stdout=subprocess.PIPE,text=True).stdout.splitlines()
        return [Sample.read(row) for row in rows]
