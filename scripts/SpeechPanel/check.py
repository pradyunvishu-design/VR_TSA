"""Run the production headset transcript and caption layout without a camera or devices."""
from pathlib import Path
import json
import re
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/"PracticeQA"))
import compile as qa

SCRIPTS = qa.DEFAULT_PROJECT/"Assets/Practice/Scripts"


def source(name):
    return (SCRIPTS/(name+".cs")).read_text(encoding="utf-8-sig")


def require(name, *expected):
    text = "".join(source(name).split())
    for token in expected:
        if token not in text:
            raise AssertionError(f"Recheck the geometry or lifecycle in {name} for {token}")


def configure(tmp):
    require("SpatialPanel", "extra=string.IsNullOrEmpty(objective)?0:86",
            "height=stage==PanelMode.Arrive?(room.CanScout||introButton?566:472)+extra:"
            "stage==PanelMode.Recorded?(room.Assessment?600:700):876",
            "newPulseSurface(content,title,Vector3.zero,flow.Personal?.0013f:.00114f,1000,height)")
    require("RookInstructor", "root.pivot=Vector2.zero", "root.localScale=Vector3.one*.00142f",
            "card.anchoredPosition=spatial?Vector2.zero:")
    require("RookLessons/RookInstructor.Lesson", "newVector2(760,open?192:134)")
    require("Interface/PulseSurface", "root.sizeDelta=newVector2(w,h)", "root.localScale=Vector3.one*scale")
    require("Interface/FocusSurface", "canvas.sortingOrder=interactive?240:210")
    require("InputReview/LandingCursor", "constintSegments=40", ">.766f", "PreviewLift(", "?.056f:.017f")
    require("Communication/RoomTalk.Input", "RefreshTranscript();", "subtitles.root.gameObject.SetActive(false)")
    geometry=(HERE.parent/"PracticeQA/Fixtures/care/Geometry.cs").read_text()
    geometry=geometry.replace("public bool activeInHierarchy = true;",
                              "public bool activeInHierarchy = true; public bool activeSelf=>activeInHierarchy;")
    geometry=geometry.replace("public static Quaternion identity",
            "public static Quaternion LookRotation(Vector3 f)=>LookRotation(f,Vector3.up); public static Quaternion identity")
    geometry=geometry.replace("public static Collider barrier;",
            "public static Collider barrier; public static bool Linecast(Vector3 a,Vector3 b,int l,QueryTriggerInteraction q)=>false;")
    (tmp/"Geometry.cs").write_text(geometry)
    # Use the original message choice, visibility accessors and panel pose.
    board=source("SpatialPanel")
    coach=source("RookInstructor")
    # Use the actual headset card anchor, including when the companion changes sides.
    offsets=re.findall(r"facing\s*\*\s*(new Vector3\([-0-9f.,\s]+\))",coach)
    if len(offsets)!=1:
        raise AssertionError("Recheck ROOK's world-space caption obstacle")
    policy=source("Acoustics/SoundPolicy")
    code=policy[policy.index("    internal static class Transcript"):policy.index("    internal static class ScoreRegion")]
    for name,text in [("SpatialPanel",board),("RookInstructor",coach)]:
        code+="partial class "+name+" {\n"
        code+=next(line for line in text.splitlines() if "internal RectTransform CaptionObstacle" in line)+"\n"
        if name=="RookInstructor":
            code+="        static Vector3 CaptionAnchor=>"+offsets[0]+";\n"
        if name=="SpatialPanel":
            code+=text[text.index("        public void Recenter()"):text.index("        void Update()")]
        code+="}\n"
    (tmp/"Anchors.cs").write_text("using UnityEngine;\nnamespace First180.Practice {\n"+code+"}\n")


def run():
    scratch=qa.ROOT/"tmp/interactive-ui-review"
    scratch.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=scratch) as temp:
        qa.WORK=out=Path(temp)
        configure(out)
        files=[SCRIPTS/(name+".cs") for name in (
            "Communication/RoomTalk.Display","Communication/RoomTalk.CaptionLayout",
            "Communication/PracticeDial","Communication/CommandGrammar","Interface/PracticeOptions")]
        files.extend([HERE/"DisplayDoubles.cs",HERE/"CaptionChecks.cs",out/"Geometry.cs",out/"Anchors.cs"])
        exe=out/"CaptionChecks.dll"
        refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        qa.compile_cs(exe,files,refs,["PULSE_TESTS"],executable=True)
        exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        subprocess.run([qa.DOTNET,exe],cwd=temp,env=dict(qa.environment(),TMPDIR=temp,TEMP=temp,TMP=temp),check=True)


if __name__=="__main__":
    run()
