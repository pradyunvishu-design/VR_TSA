"""Project the serialized patient colliders and compare neutral sight-ranking rules."""
from dataclasses import dataclass
import math
import numpy as np
from check_scenes import CASES, DEFAULT, REF, parse_scene, require
from scene_layout import add, mul, trs, vector

ACTIONS = ("safety", "epinephrine", "pressure", "tourniquet", "backblows", "thrusts", "shelter", "protect")
PRACTICE = DEFAULT / "Assets/Practice"


@dataclass
class Patient:
    boxes: list
    radius: np.ndarray


def patient(index):
    scene = PRACTICE / "Scenes" / (CASES[index][0] + ".unity")
    docs = parse_scene(scene.read_text(encoding="utf-8-sig"))
    transforms = {d.ref("m_GameObject"): d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields}
    lead, = [d for d in docs.values() if d.kind == 114 and "Practice.PracticePatient" in d.fields and
             d.attr("patientId") == "0"]
    controls = [d for d in docs.values() if d.kind==143 and d.attr("m_Enabled")=="1"]
    require(len(controls)==1 and float(controls[0].attr("m_Radius"))==.25,"Review player radius")
    root = lead.ref("m_GameObject")
    require(np.allclose(trs(transforms[root])[0], np.eye(3)), "Review patient axes")
    sites = {d.ref("m_GameObject"): d.items("actions")[0] for d in docs.values() if d.kind == 114 and
             "Practice.TreatmentTarget" in d.fields and d.attr("patientId") == "0"}
    require(all(d.attr("m_Enabled")=="1" for d in docs.values() if d.kind==114 and
                "Practice.TreatmentTarget" in d.fields and d.attr("patientId")=="0"),"Review disabled target")
    boxes, triggers = [], {}
    for d in docs.values():
        if d.kind not in (65, 135, 136) or "m_GameObject:" not in d.fields or d.attr("m_Enabled") != "1":
            continue
        go = d.ref("m_GameObject")
        if go not in transforms or docs[go].attr("m_IsActive") != "1":
            continue
        if REF.match(transforms[go].attr("m_Father"))[1] != transforms[root].ident:
            continue
        matrix, position = trs(transforms[go])
        require(np.allclose(matrix, np.diag(np.diag(matrix))), "Review non-axis-aligned patient collider")
        if d.kind == 65 and d.attr("m_IsTrigger") == "0":
            centre = np.array(add(position, mul(matrix, vector(d.attr("m_Center")))))[[0,2,1]]
            half = .5*np.abs(np.diag(matrix)*vector(d.attr("m_Size")))[[0,2,1]]
            boxes.append((centre-half, centre+half))
        elif d.kind == 135 and go in sites:
            require(d.attr("m_IsTrigger") == "1" and np.allclose(vector(d.attr("m_Center")), 0),
                    "Review pressure sphere")
            triggers[sites[go]] = float(d.attr("m_Radius")) * np.max(np.abs(np.diag(matrix)))
    require(len(boxes)==6 and set(triggers)==set(ACTIONS) | {"preserve"}, "Review body collider set")
    return Patient(boxes, np.array([triggers[a] for a in ACTIONS]))


def ray_box(origin, direction, bounds):
    """First intersection of incoming rays. An origin inside a shape is ignored."""
    low, high = bounds
    parallel = np.abs(direction) < 1.e-8
    denominator = np.where(parallel, 1., direction)
    first, second = (low-origin)/denominator, (high-origin)/denominator
    start = np.where(parallel, -np.inf, np.minimum(first,second)).max(axis=-1)
    end = np.where(parallel, np.inf, np.maximum(first,second)).min(axis=-1)
    outside = np.any(parallel & ((origin<low) | (origin>high)), axis=-1)
    return np.where((start>=0) & (start<=end) & ~outside, start, np.inf)


def points(rows):
    return np.array([[row[key] for key in ACTIONS] for row in rows])


def aim(sites, origin, goal, layout, desktop, maximum=2.6):
    """Rows of poses by view, in Blender Z-up metres. Virtual target transforms use live fitted sockets."""
    direction = goal - origin
    direction /= np.linalg.norm(direction, axis=-1, keepdims=True)
    delta = sites[:, None, :, :] - origin[:, :, None, :]
    along = (delta*direction[:, :, None, :]).sum(axis=-1)
    offset = delta - along[:, :, :, None]*direction[:, :, None, :]
    miss2 = (offset**2).sum(axis=-1)
    eligible = (along >= .04) & ((delta**2).sum(axis=-1) <= maximum*maximum)
    exact = np.zeros_like(eligible)
    if desktop:
        # Estimate the closest trigger seen by PracticePlayer before the six parented opaque boxes.
        body = np.minimum.reduce([ray_box(origin, direction, bounds) for bounds in layout.boxes])
        radicand = layout.radius**2 - miss2
        entry = along - np.sqrt(np.maximum(radicand, 0.))
        distance = np.where((radicand >= 0) & (entry >= 0) & (entry < body[:, :, None]), entry, np.inf)
        exact = (distance == distance.min(axis=-1, keepdims=True)) & np.isfinite(distance)
    cone = miss2 <= (.084+.028*along)**2
    legacy = np.where(eligible & (exact | cone), miss2+.004*along-.003*exact, np.inf)
    error = np.where(eligible & (exact | cone), miss2, np.inf)
    return legacy, error, along, np.where(exact.any(axis=-1), exact.argmax(axis=-1), -1)


def winner(score, depth=None):
    cost = score if depth is None else np.where(score == score.min(axis=-1, keepdims=True), depth, np.inf)
    return np.where(np.isfinite(score).any(axis=-1), cost.argmin(axis=-1), -1)


def stances(offset, abdominal, assisted):
    length = np.linalg.norm(offset[..., :2], axis=-1)
    behind = offset[..., 1] / np.maximum(length, 1.e-8)
    return (length > .12) & (length < (2.5 if assisted else 1.65)) & (
        behind > .4 if abdominal else ((behind > -.12) & (behind < .96)))


def grid(distances, heights, angles, behind=False):
    result = [(d*math.sin(math.radians(a)), (1 if behind else -1)*d*math.cos(math.radians(a)), h)
              for h in heights for d in distances for a in angles]
    return np.array(result, float)[None, :, :]


ROOMS = (("epinephrine",), ("backblows", "thrusts"), ("pressure", "tourniquet"),
         ("pressure", "tourniquet"), ("shelter", "protect"))


def visible_poses(rows, action):
    phase = {"thrusts": "standing", "backblows": "supported"}.get(action, "distress")
    return [row for row in rows if row["phase"] == phase]


def angles(action):
    if action == "backblows":
        return (-90,-75,-60,-45,-30,30,45,60,75,90)
    if action == "thrusts":
        return tuple(range(-60,61,15))
    return tuple(range(-45,46,15))
