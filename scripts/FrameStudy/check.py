"""Check the desktop diagnostic without opening a player, Unity, a headset or a network service."""
from __future__ import annotations

import argparse
import io
import json
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE.parent))
from InputReview.check import SCRIPTS, marks, qa

FLAG = "FIRST180_FRAME_BENCHMARK"
GUARD = f"#if {FLAG} && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR"
POLICY = SCRIPTS / "Benchmarks/FrameStudy.cs"
PLAYER = SCRIPTS / "PracticeFrameBenchmark.cs"
EDITOR = SCRIPTS.parent / "Editor/PracticeBenchmarkBuild.cs"


def check(value, message):
    if not value:
        raise SystemExit("FAIL " + message)


def source():
    for path in (PLAYER, POLICY):
        text = path.read_text()
        check(text.startswith(GUARD + "\n") and text.rstrip().endswith("#endif"), "desktop guards")
        for word in ("PlayerPrefs", "persistentDataPath", "WriteReport(", ".Export(", ".Record(",
                     ".ResetTraining(", "StartCertification(", "BeginEmergency(", "Microphone.", "UnityWebRequest"):
            check(word not in text, "unsafe dependency " + word)
    player = PLAYER.read_text()
    for fragment in ("RequireDesktop(eye);", "display.running", "!XRSettings.isDeviceActive",
                     "StereoTargetEyeMask.None", "session.BeginFrameStudy();", "session.StartTraining(",
                     "room.Routine.ReadyForIncident", "room.LeadVisibleForStudy(eye)", "room.EmergencyActive",
                     "Application.isFocused", "Application.Quit(code)", "Time.timeScale == 1f"):
        check(fragment in player, "runtime guard " + fragment)
    session = "".join((SCRIPTS / "PracticeSession.cs").read_text().split())
    settings = "".join((SCRIPTS / "Interface/PracticeSession.Options.cs").read_text().split())
    ledger = "".join((SCRIPTS / "PracticeSession.Profiles.cs").read_text().split())
    for guard in ("WriteStat(PrefPrefix+", "if(Presenting||testMode||Guest)return;",
                  "if(!testMode&&!Guest)PlayerPrefs.DeleteKey(", "if(!testMode&&!Guest)PlayerPrefs.Save();"):
        check(guard in session, "review learner isolation in PracticeSession " + guard)
    check("WriteStat(SettingPrefix+key,value);" in settings and
          "if(Guest||testMode||Presenting)return;PlayerPrefs.SetInt(" in ledger,
          "review preferences isolation")
    check("testMode = true;" in player and "testMode = false;" not in player and
          player.index("session.BeginFrameStudy();") < player.index("steps = Traverse();"),
          "profile write protection must precede navigation and last through process exit")
    for path in (POLICY, POLICY.parent):
        check(re.search(r"^guid: [a-f0-9]{32}$", Path(str(path)+".meta").read_text(), re.M), "missing GUID")
    build = EDITOR.read_text()
    check("BuildOptions.None" in build and "AutoRunPlayer" not in build and
          'diagnostic ? new[] {"FIRST180_FRAME_BENCHMARK"} : Array.Empty<string>()' in build and
          "BuildTarget.StandaloneOSX" in build and "BuildTarget.StandaloneWindows64" in build, "build isolation")
    check('BuildDesktop(BuildTarget.StandaloneOSX, Path.Combine(folder, "PULSE.app"), false)' in build and
          "PULSE_MAC_RELEASE_BUILT=" in build and "PULSE/Build Mac practice player" in build, "Mac practice release")
    check(FLAG not in (qa.DEFAULT_PROJECT/"ProjectSettings/ProjectSettings.asset").read_text(), "global define")
    print("PASS explicit diagnostic defines and source safeguards")


def reader():
    from timing import summarize

    def rows(data, metric="interval_ms", rate=90):
        return summarize(io.StringIO("frame," + metric + "\n" + data), rate)

    data = "".join(f"{k},{10 if k < 114 else 25}\n" for k in range(120))
    r = rows(data)
    check(r["p95_ms"] == 10 and r["p99_ms"] == 25 and r["over_budget_count"] == 6 and
          r["over_double_budget_count"] == 6 and abs(r["seconds"] - 1.29) < 1e-8, "CSV interval math")
    for label in ("cpu_ms", "gpu_ms"):
        r = rows(data, label)
        check("seconds" not in r and "mean_recorded_rate_hz" not in r, "CPU/GPU metric cannot imply frame delivery")
    for bad in (data[:24], data + "119,10\n", data + "121,10\n", data + "120,0\n", data + "120,NaN\n",
                data + "120,Inf\n", data + "120,-1\n", data + "120,10,other\n", data + "120,\n"):
        try:
            rows(bad)
        except ValueError:
            continue
        check(False, "reader accepted invalid frame data")
    for metric, rate in (("fps", 90), ("cpu_ms", 0), ("gpu_ms", float("inf"))):
        try:
            rows(data, metric, rate)
        except ValueError:
            continue
        check(False, "bad metric or refresh")
    print("PASS synthetic CSV boundary cases, units, order, finite values and metric separation")


def portable():
    files = ["ScenarioCatalog", "Incidents/OrientationWalk", "Incidents/EmergencyDirector", "Cast/CastRoster"]
    sources = [SCRIPTS / (name + ".cs") for name in files] + [POLICY, HERE / "StudyTests.cs"]
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    exe = qa.WORK / "TimingFixture.dll"
    qa.compile_cs(exe, sources, refs, [FLAG, "UNITY_STANDALONE_OSX"], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
        "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
    lines = "".join(f"{i} {j} {x} {z}\n" for i, variations in enumerate(marks()) for j, (x,z) in enumerate(variations))
    result = subprocess.run([str(qa.DOTNET), str(exe)], cwd=qa.WORK, env=qa.environment(),
                            text=True, input=lines, capture_output=True)
    check(result.returncode == 0, result.stderr or "timing fixture")
    poses, visits = {}, {}
    for line in result.stdout.splitlines():
        k, *row = line.split()
        if k == "VIEW":
            i, j, n = map(int,row[:3])
            poses[i,j,n] = tuple(map(float,row[3:]))
        elif k == "VISIT":
            i, seed, j = map(int,row)
            visits[i,j] = seed
            print(f"  case {i} / seed {seed} / {'concourse' if j >= 6 else 'main'} mark {j//2} variant {j%2}")
        else:
            print(line)
    check(len(poses) == 480 and len(visits) == 10, "five paired visits and 12 views of all 40 patient marks")
    check({j//2 for _,j in visits} == {0,1,2,3} and {j for _,j in visits if j >= 6} == {6,7},
          "repeatable study should cover all three main aisles and both distant marks")
    return poses, visits


def geometry(poses, visits):
    import numpy as np
    from TeleportSurvey.world import FACES, UP, Rays, Room, scenes
    saved = scenes()
    first = 0
    for i in range(5):
        room = Room(i, saved)
        choices = []
        for j, (x, z) in enumerate(room.marks):
            boxes = [b for b in room.boxes if not b.trigger and b.name != "Visitor lane" and
                     b.name != f"patient {j+1}"]
            rays = Rays([b.vertices[FACES] for b in boxes])
            points = np.array([poses[i,j,n] for n in range(12)])
            eyes = points[:, :3]
            feet = eyes.copy()
            feet[:, 1] = 0
            clear = points[:, 3] == 0
            clear &= ~np.logical_or.reduce([b.blocked(feet) for b in boxes])
            visible = room.art.clear(feet + UP*.10, feet + UP*1.88)
            for y in (1.20,1.54):
                target = np.broadcast_to([x,y,z],eyes.shape)
                clear &= rays.clear(eyes,target)
                visible &= room.art.clear(eyes,target)
            usable = np.flatnonzero(clear & visible)
            check(len(usable) > 0, room.name + " no available static angle " + str(j))
            preferred = int(np.flatnonzero(clear)[0])
            first += int(visible[preferred])
            choices.append((len(usable), preferred, bool(visible[preferred])))
            if (i,j) in visits:
                print(f"  {room.name} / seed {visits[i,j]} / mark {j//2}.{j%2}: first {preferred}, "
                      f"mesh clear {bool(visible[preferred])}, {len(usable)}/12 candidate views")
        print(f"  {room.name} minimum candidate views per mark: {min(k[0] for k in choices)}")
    print(f"Static first-choice mesh clearance {first}/40. This excludes moving people and HUD coverage.")
    check(first == 40, "review obscured first angles")


def compile_paths():
    for target in ("mac", "win", "quest", "editor", "editor-win"):
        flags = qa.TARGETS[target]
        qa.TARGETS[target] = [*flags, FLAG]
        try:
            qa.check(qa.DEFAULT_PROJECT, target)
        finally:
            qa.TARGETS[target] = flags
        dll = qa.WORK / "build" / target / "Assembly-CSharp.dll"
        check((b"PracticeFrameBenchmark" in dll.read_bytes()) == (target in ("mac", "win")), "define scope " + target)
    for target in ("mac", "win"):
        qa.check(qa.DEFAULT_PROJECT, target)
        dll = qa.WORK / "build" / target / "Assembly-CSharp.dll"
        check(b"PracticeFrameBenchmark" not in dll.read_bytes(), "release contains harness " + target)
    print("PASS diagnostic / release code paths. Managed compilation only.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--geometry", action="store_true", help="also trace the existing Unity scenes and Blender meshes")
    parser.add_argument("--compile", action="store_true", help="also compile release and diagnostic symbols against Unity refs")
    args = parser.parse_args()
    source()
    reader()
    scratch = ROOT / "tmp/frame-study"
    scratch.mkdir(exist_ok=True, parents=True)
    with TemporaryDirectory(dir=scratch) as folder:
        qa.WORK = Path(folder)
        qa.LIBS = qa.WORK / "xr"
        poses, visits = portable()
        if args.geometry:
            geometry(poses, visits)
        if args.compile:
            compile_paths()
