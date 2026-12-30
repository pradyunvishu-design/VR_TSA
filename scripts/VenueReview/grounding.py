"""Check counter and tool-issue pickup poses against supporting triangles after FBX reimport."""
import numpy as np

from activity import north_anchors, prop
from audit import Rays
from layout import Scene, TMP
from reimport import affine, assemble


def check(index):
    scene = Scene(index)
    # The thin café cup print is an accessory. Require support from a real counter.
    rays = Rays([p for p in assemble(scene) if not p.label.endswith("Cup print")])
    picks = north_anchors(index).copy()
    if index == 2:
        picks.append(np.array((-6.89,1.1185,1.40)))
    for position, at in enumerate(picks):
        item = (prop(4,(0,0,0)).place(affine(at,(0,90,0))) if index == 3 and position == 1 else
                prop((0, 1, 3, 4)[index], at))
        keys = [k for k, obj in enumerate(rays.parts) if obj.label == item.label and
                np.allclose(obj.bounds, item.bounds, atol=.00001, rtol=0)]
        assert len(keys) == 1, (scene.name, item.label, at, keys)
        result = rays.support(keys[0])
        assert result is not None, (scene.name, item.label, "no mounting surface")
        gap, support = result
        print(scene.name, item.label, at.round(3), "offset %+.2f mm" % (gap * 1000), support.split("/")[-1])
        assert abs(gap) <= .002, (scene.name, item.label, at, gap, support)
        assert not support.startswith("RoutineProps/"), (scene.name, "mounted on a pickup item")


if __name__ == "__main__":
    TMP.mkdir(parents=True, exist_ok=True)
    for i in range(4):
        check(i)
    print("PASS • Eight pickup poses and the spare parcel supported within 2 mm")
