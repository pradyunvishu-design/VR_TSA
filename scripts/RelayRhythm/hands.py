"""Replay the former reach and both current seated glances on the actual adult FBXs."""
from pathlib import Path
import sys
import numpy as np

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PerformanceStudy"))
import trace
import cast
import poses
from venue_pose import Patch


def trace_seat(work):
    trace.OUT = cast.OUT = poses.OUT = work
    cast.export()
    # Reuse production arm/hand and face updates. Isolate a single visit, running
    # the old action once and the new targets after the arm has settled again.
    original = trace.HERE
    driver = (original / "SeatTrace.cs").read_text()
    for key, value in [
        ("int venue = 0; venue < 5", "int venue = 1; venue < 2"),
        ("frame <= 360", "frame <= 424"),
        ("foreach (var a in actors) a.Pose();", """
            var diner = actors[2];
            if (frame == 60 || frame == 196)
            {
                var roll = new Transform { position = new Vector3(-3.704f,.78f,3.05f) };
                if (frame == 60) diner.Act(VenueActivity.Working, 1.1f, roll);
                else diner.LookAt(roll, 1.1f);
            }
            if (frame == 330) diner.LookAt(new Transform { position = new Vector3(-.85f,1.15f,5.60f) }, 1.3f);
            foreach (var a in actors) a.Pose();"""),
        ("if (frame == 1 || frame % 5 == 0) foreach (int k in keep) actors[k].Print(file, frame);",
         "if (keep.Contains(2) && (frame is >=59 and <=144 or >=195 and <=280 or >=329)) actors[2].Print(file,frame);")
    ]:
        assert driver.count(key) == 1
        driver = driver.replace(key, value)
    # The original 12,600-frame general study retains its own checks. No need
    # to emit other visitors' interruptions or props for this focused replay.
    (work / "SeatTrace.cs").write_text(driver)
    (work / "Checks.cs").touch()
    (work / "Resting").mkdir(exist_ok=True)
    (work / "Resting/Overlay.cs").touch()
    trace.HERE = work
    for mirror in (False, True):
        trace.seated(mirror)
    trace.HERE = original


def measure(work):
    trace_seat(work)
    with np.load(work / "table.npz") as data:
        room, labels = poses.surface(data["tri"]), data["labels"]
    for mirror in (False, True):
        cast.BRIDGE[0, 0] = -1 if mirror else 1
        rows = poses.traces("mirror-seated.tsv" if mirror else "seated.tsv")
        names = sorted({x.name for x in rows})
        assert len(names) == 7
        for level in (0, 1):
            total = np.zeros(3, dtype=int)
            hits = np.zeros((len(names), 3), dtype=int)
            sources = {}
            peaks = np.zeros((len(names), 2))
            for j, name in enumerate(names):
                guest = poses.Replay(name, level)
                patches = None
                for row in rows:
                    if name != row.name:
                        continue
                    case = 0 if row.frame < 145 else 1 if row.frame < 281 else 2
                    total[case] += 1
                    g = guest.apply(row)
                    if patches is None:
                        indices = guest.actor.indices["Visible"]
                        patches = [Patch(indices[np.isin(indices, ids).any(1)]) for ids in guest.hand]
                        patches.extend(guest.actor.regions["Arm_" + side] for side in ("L", "R"))
                    contact = {str(labels[i]) for patch in patches for i, _ in room.overlap(patch(g))}
                    if contact:
                        hits[j, case] += 1
                        for surface in contact:
                            sources[surface] = sources.get(surface, 0) + 1
                    if case:
                        # Head axis in the local FBX contact-study convention.
                        head = row.r[2 + guest.index["Head"]] @ np.array([0, 0, 1])
                        peaks[j, case - 1] = max(peaks[j, case - 1], -head[1] if case == 1 else head[2])
            assert (hits[:, 0] > 0).all() and hits[:, 1:].sum() == 0, hits
            assert (peaks > .25).all(), peaks
            print(f"PASS reflected={mirror} LOD={level} hits {hits.sum(0)} / {total}, "
                  f"ranges {hits[:, 0].min()}–{hits[:, 0].max()} former, "
                  f"former contacts {sources}.", flush=True)


if __name__ == "__main__":
    measure(Path(sys.argv[1]))
