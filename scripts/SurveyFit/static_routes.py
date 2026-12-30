"""Conservative, flat projection of the static clearance of a frontal check."""
import math
import re
import numpy as np

from check_scenes import DEFAULT, require
from scene_layout import all_floors


def rectangle(item):
    x, z, w, d, c, s = item["rect"]
    a, b = abs(c)*w + abs(s)*d, abs(s)*w + abs(c)*d
    return x-a, z-b, x+a, z+b


def separate(a, b):
    return a[2] < b[0] or b[2] < a[0] or a[3] < b[1] or b[3] < a[1]


def clear(origin, targets, bounds):
    lo, hi = np.array(bounds[:2]), np.array(bounds[2:])
    if np.linalg.norm(np.maximum(np.maximum(lo-origin, origin-hi), 0.)) < .25:
        return False
    # Clip each segment against the projected blocker. A closed top-down
    # silhouette makes this stricter than testing only eye-level obstructions.
    direction = targets - origin
    parallel = np.abs(direction) < 1.e-9
    denominator = np.where(parallel, 1., direction)
    a, b = (lo-origin)/denominator, (hi-origin)/denominator
    enter = np.maximum(np.where(parallel, -np.inf, np.minimum(a,b)).max(axis=1), 0.)
    leave = np.minimum(np.where(parallel, np.inf, np.maximum(a,b)).min(axis=1), 1.)
    outside = np.any(parallel & ((origin < lo) | (origin > hi)), axis=1)
    return not np.any((enter <= leave) & ~outside)


def check_positions(rows):
    text = (DEFAULT / "Assets/Practice/Scripts/PracticeRoom.Patients.cs").read_text()
    south = re.findall(r"new Vector3\(([-+.\d]+)f?,\s*0f?,\s*([-+.\d]+)f?\)", text)
    require([list(map(float, p)) for p in south] == [[-3, -15], [3, -21]], "Recheck concourse positions")
    for i, scene in enumerate(all_floors(DEFAULT)):
        boxes = [rectangle(item) for item in scene["items"]]
        # Envelope includes both lateral signs, every upright sampled pose,
        # and the entire projected segment from the eye to each point.
        sites = [r[key] for r in rows if r["index"] == i and r["phase"] != "supported"
                 for key in ("head", "face", "chest", "shirt", "pressure", "dressing") if key in r]
        paired = np.array([(s*p[0], p[1]) for p in sites for s in (-1,1)])
        width = max(abs(p[0]) for p in sites)
        lo, hi = min(p[1] for p in sites), max(p[1] for p in sites)
        free = []
        for x, z in scene["marks"]:
            count = 0
            for radius in (.8, 1.12, 1.4):
                for yaw in (-15, 0, 15):
                    px = radius * math.sin(math.radians(yaw))
                    pz = -radius * math.cos(math.radians(yaw))
                    # Include a 25 cm body margin around the eye projection.
                    region = (x + min(-width, px-.25), z + min(lo, pz-.25),
                              x + max(width, px+.25), z + max(hi, pz+.25))
                    eye = np.array([px+x,pz+z])
                    if all(separate(region, blocker) or clear(eye, paired + [x,z], blocker)
                           for blocker in boxes):
                        count += 1
            free.append(count)
        print(f"{scene['name']} • static frontal envelopes {sum(free)}/72 • per mark {free}")
        require(len(free) == 8 and min(free) > 0, "Review frontal clearance at " + scene["name"])
