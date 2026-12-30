"""Exercise the consent-to-ROOK handoff with managed doubles, without a camera or microphone."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as qa
import fixture


def run(folder, name, sources, flags):
    out = folder / (name + ".dll")
    refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
    qa.compile_cs(out, sources, refs, ["PULSE_TESTS", *flags], executable=True)
    out.with_suffix(".runtimeconfig.json").write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    subprocess.run([qa.DOTNET, out], cwd=folder, env=qa.environment(), check=True)


def check(folder):
    qa.WORK = folder
    code = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts"
    talk = fixture.HERE / "Fixtures/talk"

    def part(name, start, end):
        text = (code / (name + ".cs")).read_text()
        a = text.index(start)
        return text[a:text.index(end, a)]

    # Reuse the managed conversation fixture's actual patient and witness setup.
    # Extract the small callbacks, caption setter and visibility predicate verbatim.
    # No Canvas, texture import, pose sampling, or Unity lifecycle is simulated.
    example = (talk / "ExchangeTraces.cs").read_text().split("    static void CallerTiming()")[0]
    adapter = folder / "Actual.cs"
    adapter.write_text(
        example + "}\nnamespace First180.Practice { public partial class PracticeRoom {\n"
        + part("PracticeRoom.Care", "internal void CoachTechnique(", "public void Perform(")
        + part("PracticeRoom", "void PresentInstruction(", "public const string SearchPrompt")
        + "} public partial class RookInstructor {\n"
        + part("RookInstructor", "public void Present(", "void Configure(")
        + "internal bool Visible() {\n"
        + part("RookInstructor", "bool visible =", "canvas.enabled = visible;")
        + "return visible; } } }\n")
    files = fixture.FIXTURES["talk"] + ["Care/PracticeRoom.Observation", "Care/VisualCheck",
                                       "Incidents/PatientFindings", "RookMotion/RookPose"]
    sources = [code / (name + ".cs") for name in files]
    sources.extend([talk / "MockChat.cs", HERE / "Trace.cs", adapter])
    run(folder, "ConsentTrace", sources, ["PULSE_CONSENT_STUDY"])

    # Reuse scene and geometry doubles without registering another Main in the shared tests.
    care = fixture.HERE / "Fixtures/care"
    drill = folder / "Drill.cs"
    drill.write_text((care / "CareChecks.cs").read_text().split("    static void Main()")[0] + "}\n")
    sources = [code / (name + ".cs") for name in fixture.FIXTURES["care"]]
    sources.extend([drill, HERE / "Equipment.cs"])
    sources.extend(source for source in care.glob("*.cs") if source.name != "CareChecks.cs")
    run(folder, "Equipment", sources, ["UNITY_EDITOR"])


if __name__ == "__main__":
    temp = qa.ROOT / "tmp/interactive-ui-review"
    temp.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=temp) as path:
        os.environ["TMPDIR"] = os.environ["TEMP"] = os.environ["TMP"] = path
        check(Path(path))
