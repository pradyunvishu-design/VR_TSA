"""Exercise treatment skill sampling on the existing offline scene and input doubles."""
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent))
from ConsentStudy.check import qa, fixture, run


def check(folder):
    qa.WORK = folder
    care = fixture.HERE / "Fixtures/care"
    code = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts"
    drill = folder / "Drill.cs"
    # Share the exact player and scene doubles, with our own entry point.
    drill.write_text((care / "CareChecks.cs").read_text().split("    static void Main()")[0] + "}\n")
    sources = [code / (name + ".cs") for name in fixture.FIXTURES["care"]]
    sources += [care / name for name in ("CareScene.cs", "Geometry.cs", "RecoveryArt.cs", "PocketChecks.cs")]
    sources += [drill, HERE / "SkillChecks.cs"]
    run(folder, "SkillChecks", sources, ["UNITY_EDITOR"])


if __name__ == "__main__":
    root = qa.ROOT / "tmp"
    root.mkdir(exist_ok=True)
    with TemporaryDirectory(dir=root) as temp:
        check(Path(temp))
