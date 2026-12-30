#!/usr/bin/env python3
"""Run the production facial sampler with the real conversation and patient classes."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
QA = ROOT / "scripts/PracticeQA"
sys.path.insert(0, str(QA))
from compile import DEFAULT_PROJECT, NETSDK, DOTNET, compiler

OUT = ROOT / "tmp/speech-fit"
G = DEFAULT_PROJECT / "Assets/Practice/Scripts"
CLASSES = (
    "Encounter",
    "ScenarioCatalog",
    "Incidents/CaseMetrics",
    "Incidents/EmergencyDirector",
    "Incidents/WitnessResponse",
    "Incidents/PatientCourse",
    "Cast/CastRoster",
    "Communication/CommandGrammar",
    "Communication/Exchange",
)


def contract():
    base = "".join((G / "Cast/PulseCastActor.cs").read_text().split())
    motion = base.split("voidLateUpdate()", 1)[1]
    hooks = [
        "Express(dt);",
        "RetargetVenueArms(dt);",
        "AnimateActivity(dt);",
        "ClearTorso();",
        "AlignWitnessPhone();",
    ]
    assert sorted(hooks, key=motion.index) == hooks
    assert "ApplySpeechFace(dt,distressed,angle,sway,blink);" in motion
    assert "SpeechReduced" in motion and "talkingGoal" not in motion
    assert "if(!patient&&distanceSquared>144f&&poseWait>0f)return;" in motion
    assert "if(distanceSquared<196f||patient)Express(dt);" in motion
    conversation = "".join((G / "Communication/PulseCastActor.Conversation.cs").read_text().split())
    assert conversation.index("PrepareSpeech(line);") < conversation.index("ReplyGesture.Still")
    partial = (G / "Cast/PulseCastActor.Speech.cs").read_text()
    for text in (
        "GetData(",
        "GetOutputData(",
        "GetSpectrumData(",
        "AudioSource",
        "distanceView.SetBlendShapeWeight",
        "SetActive(",
        "TryAction(",
    ):
        assert text not in partial


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--source", type=Path, default=G / "Cast/PulseCastActor.Speech.cs")
    args = p.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    contract()
    # Extend the existing managed Vector3 and Quaternion fixture with the
    # scalar overloads used by the expression and acknowledgement samplers.
    geometry = (QA / "Fixtures/care/Geometry.cs").read_text()
    definitions = """
        public const float PI=MathF.PI;
        public static int Max(int a,int b) => Math.Max(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
        public static float Sin(float x) => MathF.Sin(x);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
"""
    marker = "public const float Deg2Rad ="
    assert marker in geometry
    adapter = OUT / "Geometry.cs"
    adapter.write_text(geometry.replace(marker, definitions + marker))
    cues = OUT / "cues.txt"
    text = (G / "Communication/Exchange.cs").read_text()
    replies = re.findall(r'new Reply\(\s*"[^"]+"\s*,\s*"([^"]+)"', text)
    assert len(replies) > 25
    cues.write_text("\n".join(dict.fromkeys(replies)))
    dll = OUT / "SpeechChecks.dll"
    sources = [G / (k + ".cs") for k in CLASSES] + [
        G / "Communication/PulseCastActor.Conversation.cs",
        args.source.resolve(),
        HERE / "SpeechChecks.cs",
        adapter,
    ]
    refs = sorted((NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    env = dict(
        os.environ,
        DOTNET_CLI_HOME=str(OUT),
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
        DOTNET_CLI_TELEMETRY_OPTOUT="1",
        DOTNET_NOLOGO="1",
    )
    command = [
        *compiler(),
        "-warnaserror",
        "-target:exe",
        f"-out:{dll}",
        *[f"-r:{r}" for r in refs],
        *[str(f) for f in sources],
    ]
    subprocess.run(command, check=True, env=env, cwd=ROOT)
    dll.with_suffix(".runtimeconfig.json").write_text(
        json.dumps(
            {
                "runtimeOptions": {
                    "tfm": "net8.0",
                    "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"},
                }
            }
        )
    )
    subprocess.run(
        [str(DOTNET), str(dll), str(cues), str(OUT / "frames.tsv")], env=env, check=True, cwd=ROOT
    )


if __name__ == "__main__":
    main()
