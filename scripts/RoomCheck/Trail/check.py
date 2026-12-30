"""Run the real Trail layer and prop dispatch in a managed fixture, without launching Unity."""
import json
from pathlib import Path
import re
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "scripts/PracticeQA"))
from check_scenes import parse_scene, REF, require
from compile import DEFAULT_PROJECT, DOTNET, NETSDK, WORK, compile_cs, environment
from logic_tests import RULES

ASSETS = DEFAULT_PROJECT / "Assets/Practice"
SCRIPTS = ASSETS / "Scripts"
LAYER = ASSETS / "Scenarios/Trail"


def anchors():
    docs = parse_scene((ASSETS/"Scenes/Trail_Frostbite.unity").read_text())
    nodes = {key: obj for key, obj in docs.items() if obj.kind == 4 and "m_GameObject:" in obj.fields}

    def name(key):
        return docs[nodes[key].ref("m_GameObject")].attr("m_Name")

    def point(key):
        return tuple(float(v) for v in re.findall(r"[xyz]: ([-.0-9]+)", nodes[key].attr("m_LocalPosition")))

    def find(label, at):
        matches = [k for k in nodes if name(k) == label and
                   all(abs(x-y) < .001 for x, y in zip(point(k), at))]
        require(len(matches) == 1, f"{label} moved at {at}")
        return matches[0]

    post = find("Junction post", (0, .77, -18))
    parent = REF.match(nodes[post].attr("m_Father"))[1]
    require(name(parent) == "South concourse" and name(REF.match(nodes[parent].attr("m_Father"))[1]) ==
            "Location art", "Trail attachment path changed")
    require(nodes[post].attr("m_LocalScale") == "{x: 0.16, y: 1.54, z: 0.16}", "Gauge seat moved")
    find("REFUGE panel", (0, 1.55, -18.1))
    find("OVERLOOK panel", (0, 1.18, -17.9))
    find("Lookout rail post", (3.15, .64, -26.12))
    find("Waypost", (-9.7, .59, -14.67))
    find("Return portal", (8, 1.3, -5))
    require('"Refuge trail register"' in (SCRIPTS/"RoutineStations.cs").read_text(), "Register removed")
    print("PASS serialized junction, signs, ribbon anchors and exit", flush=True)


def run():
    output = WORK / "trail/TrailChecks.dll"
    sources = list(LAYER.glob("*.cs")) + list(HERE.glob("*.cs"))
    sources.append(HERE.parent / "ControllerDouble.cs")
    sources += [LAYER.parent / name for name in ("ScenarioLayer.cs", "ScenarioProp.cs")]
    sources += [SCRIPTS / name for name in (*RULES, "PracticeRoom.Layers.cs",
                                           "PracticePlayer.cs", "VRInteractionManager.cs")]
    refs = list((NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    compile_cs(output, sources, refs, ["PULSE_TESTS"], executable=True)
    output.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([str(DOTNET), str(output)], env=environment(), check=True)


if __name__ == "__main__":
    anchors()
    run()
