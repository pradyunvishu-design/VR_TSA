"""Optional managed cross-check of each (scene, voice, key, transcript) routing tuple."""
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

from directions import HOLD, notes
from build import HERE, CODE, roles, require

# Reuse the isolated input doubles and measured walking/seating examples. Compiled
# production C# is read as-is, including the shared RoomTalk.Input integration hook.
sys.path.insert(0,str(HERE.parent/"SmallTalk"))
import check as talk
from probes import fixture_rows


def sweep():
    cs=talk.cs
    with TemporaryDirectory(prefix="pulse-dialogue-") as tmp:
        work=cs.WORK=Path(tmp)
        # Fields for unrelated headset and walking controls stay at their defaults
        # in the two mocks. Compiler diagnostics remain on for all production code.
        for name,text in (("MockChat.cs",talk.extend_fixture()),
                          ("Doubles.cs",(talk.HERE/"Doubles.cs").read_text())):
            (work/name).write_text("#pragma warning disable 0649\n"+text)
        sample=(talk.HERE/"SmallTalkTests.cs").read_text()
        (work/"Room.cs").write_text(sample[:sample.index("    static readonly HashSet<string> delivered")]+"}\n")
        (work/"Survey.cs").write_text(
            "partial class SmallTalkTests { static readonly Sample[] Pairs={\n"+fixture_rows()+"\n}; }")
        sources=[CODE/(p+".cs") for p in talk.FIXTURES["talk"]+["Incidents/OrientationWalk"]]
        sources+=list(talk.SOURCE.glob("*.cs"))+list(work.glob("*.cs"))
        sources.append(HERE/"Trace.cs")
        dll=work/"DialogueTrace.dll"
        refs=list((cs.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        cs.compile_cs(dll,sources,refs,["PULSE_TESTS"],executable=True)
        dll.with_suffix(".runtimeconfig.json").write_text(json.dumps({
            "runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        run=subprocess.run([str(cs.DOTNET),str(dll)],cwd=work,env=cs.environment(),
                           stdout=subprocess.PIPE,encoding="utf-8",check=True)
    return {tuple(row.split("\t")) for row in run.stdout.splitlines()}


def exercise(cues,takes):
    shelf=(CODE/"Acoustics/DialogueShelf.cs").read_text()
    playback=(CODE/"Acoustics/PracticeAudio.Dialogue.cs").read_text()
    require('string id=actor+"/"+cue;' in shelf and 'Resources.Load<AudioClip>("PulseAudio/Dialogue/"+id)' in shelf,
            "Review dialogue file path convention.")
    require("dialogue.Find(actor.Member.name,reply.key)" in playback and "!actor.Member.Adult" in playback,
            "Review voice eligibility and casting keys at playback.")
    data=notes(roles())
    active={x["key"] for x in cues if x["status"]!=HOLD}
    expected={(room,t["casting"],t["key"],t["transcript"])
              for t in takes for room in data[t["key"]].rooms}
    actual=sweep()
    require(not actual-expected,f"Unexpected voice routing. Review {len(actual-expected)} output(s).")
    missing=expected-actual
    if missing:
        groups={key:sum(1 for x in missing if x[2]==key) for key in {r[2] for r in missing}}
        raise ValueError(f"Unobserved voice assignments in deterministic test sweep: {sorted(groups.items())}")
    require({row[2] for row in actual}==active,"A reachable cue is missing a recording path.")
    print(f"PASS {len(actual):,} scene/actor/key/transcript tuples via RoomTalk.Line, managed doubles only.")
