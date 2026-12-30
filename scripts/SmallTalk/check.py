"""Exercise actual RoomTalk and authored roles with a temporary managed test assembly."""
from __future__ import annotations

import json
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

sys.dont_write_bytecode = True
from probes import HERE, SCRIPTS, fixture_rows, moving_lanes
import compile as cs
from fixture import FIXTURES

TALK = HERE.parent/"PracticeQA/Fixtures/talk"
SOURCE = SCRIPTS/"SmallTalk"


def replace(text,before,after):
    if text.count(before)!=1:
        raise AssertionError(f"Review the fixture adapter for {before}")
    return text.replace(before,after)


def extend_fixture():
    # Extend only the test doubles. No production C# is rewritten for these checks.
    raw=(TALK/"MockChat.cs").read_text()
    for token in ("class Camera","class PulseCastActor","class PracticeRoom","struct Vector3","class ScenarioRoutine"):
        raw=replace(raw,"public "+token,"public partial "+token)
    for before,after in (
        ("public int scene=>0;", "public int scene,layer;"),
        ("SpeechToken++;last=r;", "SpeechToken++;last=r;LookAt(subject,r.Seconds);"),
        ("public bool dashboard,testMode", "public bool landingPreview,dashboard,testMode"),
        ("public bool CanAssist(CrowdBystander", "public bool ReadyForIncident;\n        public bool CanAssist(CrowdBystander"),
        ("public static Transform block,aim;", "public static Transform block,aim; public static bool divide;"),
        ("{ hit=new(){transform=block}; return block; }",
         """{ var solid=divide && a.value!=Camera.main.transform.position.value?new Transform():block;
            hit=new(){transform=solid}; return solid; }"""),
    ):
        raw=replace(raw,before,after)
    return raw


def catalogue():
    source=(SOURCE/"SmallTalkLines.cs").read_text()
    pattern=r'new Reply\("([a-z0-9_]+)","([^"]+)"\)'
    named=re.findall(pattern,source)
    assert len(named)==source.count("new Reply(")
    existing=set(re.findall(r'new Reply\("([^"]+)"',(SCRIPTS/"Communication/Exchange.cs").read_text()))
    assert len({key for key,text in named})==len(named)
    for key,text in named:
        assert key.startswith("ambient_") and key not in existing and 4<len(text)<54
    assert len({text for key,text in named})==len(named)
    print(f"PASS {len(named)} unique literal ambient lines, {sum(len(s) for _,s in named)} characters",flush=True)
    return len(named)


def main():
    count=catalogue()
    with TemporaryDirectory(prefix="pulse-smalltalk-") as out:
        work=cs.WORK=Path(out)
        (work/"MockChat.cs").write_text(extend_fixture())
        # Run the pre-existing direct input suite in this same extended fixture.
        code=replace((TALK/"ExchangeTraces.cs").read_text(),"static void Main()","internal static void Direct()")
        (work/"ExchangeTraces.cs").write_text(code)
        (work/"Survey.cs").write_text(
            "using UnityEngine;\npartial class SmallTalkTests { static readonly Sample[] Pairs={\n"+
            fixture_rows()+"\n}; static readonly (Vector3 x, Vector3 y)[] Lanes={\n"+moving_lanes()+"\n}; }")
        sources=[SCRIPTS/(p+".cs") for p in FIXTURES["talk"]+["Incidents/OrientationWalk"]]
        sources.append(TALK/"RehearsalTraces.cs")
        for folder in (SOURCE,HERE,work):
            sources.extend(folder.glob("*.cs"))
        dll=work/"SmallTalkTests.dll"
        refs=list((cs.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        cs.compile_cs(dll,sources,refs,["PULSE_TESTS"],executable=True)
        dll.with_suffix(".runtimeconfig.json").write_text(json.dumps({
            "runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        subprocess.run([str(cs.DOTNET),str(dll),str(count)],cwd=work,env=cs.environment(),check=True)


if __name__=="__main__":
    main()
