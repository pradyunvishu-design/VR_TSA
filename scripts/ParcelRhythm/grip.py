"""Probe two-handed grip using the project's existing NeutralFit reimport."""
from pathlib import Path
import sys
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "NeutralFit"))
from venue_pose import Stage, spread, F, UP
from worker import ADULTS
from venue_props import item, place, gap

rows = []
for lod in (0, 1):
    for name in sorted(ADULTS):
        actor = Stage(name, lod)
        actor.outfit(2, clip="Neutral")
        model = item("trolley")
        for swing in (-1., -.6, -.3, 0., .3, .6, 1.):
            actor.animate("trolley", spread=spread(actor), swing=swing)
            place(model, actor, "trolley")
            # Same 45 mm lift in the routine grip and 39 mm subtraction
            # in FitTrolley. NeutralFit already includes the lift.
            handle = actor.grip(True) + F * .003 - UP * .084
            rows.append([handle.x, handle.z, -handle.y, *gap(actor, model)])
rows = np.array(rows)
assert len(rows) == 98 and np.abs(rows[:, 0]).max() < .02
assert rows[:, 1].min() > .69 and rows[:, 1].max() < 1.12 and rows[:, 3:].max() < 7
assert rows[:, 2].min() > .34 and rows[:, 2].max() < .46
print(f"PASS {len(rows)} posed grips. Handle {rows[:, 2].min():.3f}–{rows[:, 2].max():.3f} m forward, "
      f"maximum gap {rows[:, 3:].max():.2f} mm.")
