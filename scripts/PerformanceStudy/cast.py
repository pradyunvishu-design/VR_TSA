"""Read actual PULSE FBXs and emit metre references for the managed pose probe."""

from pathlib import Path
import sys

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tmp/performance-study"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/PerformanceStudy"
sys.path.insert(0, str(ROOT / "scripts/NeutralFit"))
from venue_pose import Stage, CAST
import numpy as np

# One test convention uses the avatar's authored _R dir for positive X.
# Axis basis is proper, so the probe preserves joint rotation handedness.
BRIDGE = np.array([[1.0, 0.0, 0.0], [0.0, 0.0, 1.0], [0.0, -1.0, 0.0]])


def export():
    OUT.mkdir(parents=True, exist_ok=True)
    with (OUT / "bones.tsv").open("w") as dst:
        for name, (age, _) in CAST.items():
            if age < 6:
                continue
            a = Stage(name)
            assert np.allclose(a.forward, [0, -1, 0], atol=0.0001), (name, a.forward)
            for bone in a.bones:
                origin = BRIDGE @ np.array(bone.head)
                dst.write(
                    "\t".join(
                        [
                            name,
                            bone.name,
                            bone.parent.name if bone.parent else "-",
                            *[f"{x:.8f}" for x in origin],
                        ]
                    )
                    + "\n"
                )
            print("POSE", name, len(a.bones), flush=True)


if __name__ == "__main__":
    export()
