"""Collect the desktop rehearsal's production IMGUI calls. No images or player are created."""
from functools import lru_cache
from pathlib import Path
from subprocess import Popen, PIPE
import json
import os
import re
import sys

from PIL import ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa

ROOT = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts"
FONT = Path(os.environ.get("PULSE_TEST_FONT", "/System/Library/Fonts/Supplemental/Arial.ttf"))
BOLD = Path(os.environ.get("PULSE_TEST_BOLD", FONT.with_name("Arial Bold.ttf")))
SOURCES = (
    "Showcase/RecordingDirector.Display", "Showcase/RecordingDirector.Review",
    "Showcase/RecordingReadout", "Showcase/RecordingRun", "Showcase/RecordingReview",
    "Interface/PracticeOptions", "Interface/PracticeRoom.Pause", "Interface/PanelMode",
    "Incidents/EmergencyDirector", "Incidents/CaseMetrics", "Incidents/PatientCourse",
    "Incidents/WitnessResponse", "Incidents/PatientFindings", "Encounter", "ScenarioCatalog",
    "Cast/CastRoster", "SmallTalk/SmallTalkLines",
    "Communication/PracticeDial", "Communication/Exchange", "Communication/CommandGrammar",
)


def read(path):
    return (ROOT / (path+".cs")).read_text(encoding="utf-8-sig")


def one(text, pattern):
    hits = re.findall(pattern, text)
    if len(hits) != 1:
        raise ValueError(f"Expected a single matching call for {pattern}. Review the test adapter.")
    return hits[0]


def adapter(folder):
    # Only the pause menu is in scope from the legacy HUD. Isolate its production
    # styles, helpers and body verbatim, without compiling unrelated scene systems.
    ui = read("PracticeRoom.UI")
    # Keep real font, text and control layout. The probe supplies the drawing
    # primitives, so it needs no GPU, mouse state or Unity matrix transforms.
    pause = (ui[:ui.index("        static void Round(")] +
             ui[ui.index("        enum Face "):ui.index("        GUIStyle PaintButton(")] +
             ui[ui.index("        static void Fill("):ui.index("        void OnGUI()")] +
             ui[ui.index("        internal int settingsPage;"):])
    out = folder/"Pause.cs"
    out.write_text("#pragma warning disable 0169\n"+pause, encoding="utf-8")
    cue = read("Showcase/RecordingSequence")
    sound = read("Acoustics/SoundPolicy")
    code = cue[cue.index("    internal enum TakeAction"):cue.index("    // A request describes inputs")]
    code += sound[sound.index("    internal static class Transcript"):sound.index("    internal static class ScoreRegion")]
    tool = read("Care/TreatmentManager.Injector")
    detail = {
        "notice": one(ui, r'rehearsalNotice="([^"]+)"'),
        "connected": one(read("Communication/RoomTalk"), r'if \(room.TryAction\("call"\)\) Notify\("([^"]+)"\);'),
        "error": one(tool, r'case Signal.Capped:\s*Miss\("([^"]+)"\);'),
    }
    for tag, key in (("cap", "cap_off"), ("click", "trainer_click"), ("guard", "guard_check")):
        detail[tag] = one(tool, rf'Note\("{key}",\s*"([^"]+)"\);')
    stops = sorted(set(re.findall(r'Stop\("([^"]+)"\)', read("Showcase/RecordingDirector"))))
    notices = re.findall(r'"([^"]+ · [^"]+)"', read("Care/PracticeRoom.Observation").split(
        "internal string Surroundings =>")[1].split("internal string RecordedFinding")[0])
    checks = re.findall(r'SurveyEvent\.\w+=>"([^"]+)"', read("Care/TreatmentManager.Observation"))
    if len(stops)<8 or len(notices)<5 or len(checks)!=3:
        raise ValueError("Expected runtime error and observation variants")
    code += "static class Copy {\n"
    for name, value in detail.items():
        code += f"internal const string {name} = {json.dumps(value)};\n"
    for name, values in (("stops", stops), ("notices", notices), ("checks", checks)):
        code += f"internal static readonly string[] {name} = new string[] " + "{" + ", ".join(
            json.dumps(v) for v in values) + "};\n"
    helper = folder/"Calls.cs"
    helper.write_text("using System;\nnamespace First180.Practice {\n"+code+"}\n}\n", encoding="utf-8")
    return [out, helper]


@lru_cache(None)
def font(size, bold):
    return ImageFont.truetype(str(BOLD if bold else FONT), size)


@lru_cache(None)
def measure(text, width, size, bold, wrap=True):
    # Preserve multiple spaces, apostrophes, arrows and non-ASCII punctuation.
    # Allow 3% horizontal slack for hinting and shaping differences.
    face = font(size, bold)
    rows = []
    for paragraph in text.splitlines():
        line = ""
        for token in re.findall(r"\s*\S+", paragraph):
            if line and wrap and face.getlength(line+token) > .97*width:
                rows.append(line)
                line = token.lstrip()
            else:
                line += token
        rows.append(line)
    step = sum(face.getmetrics())
    return max(face.getlength(line) for line in rows), len(rows)*step, len(rows)


def probe(folder):
    qa.WORK = folder
    files = [ROOT/(s+".cs") for s in SOURCES]+adapter(folder)+[HERE/"GuiProbe.cs", HERE/"Study.cs"]
    exe = folder/"Layout.dll"
    refs = list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    qa.compile_cs(exe, files, refs, [], executable=True)
    exe.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
        "tfm":"net8.0", "framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
    frames = []
    with Popen([str(qa.DOTNET),str(exe)], cwd=folder, env=qa.environment(), text=True, encoding="utf-8",
               stdin=PIPE, stdout=PIPE) as process:
        try:
            for row in process.stdout:
                item = json.loads(row)
                if "measure" in item:
                    pad = item["padding"]
                    available = item["width"]-pad["l"]-pad["r"]
                    _, height, _ = measure(item["measure"], available, item["fontSize"], item["bold"], item["wordWrap"])
                    print(height+pad["t"]+pad["b"], file=process.stdin, flush=True)
                else:
                    frames.append(item)
        finally:
            process.stdin.close()
        if process.wait():
            raise RuntimeError("Layout probe failed")
    return frames
