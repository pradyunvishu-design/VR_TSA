"""Extract static footprints for portable route probes from the actual text scenes.

Prefab-only shapes, procedural dressing and dynamic actors are outside this snapshot. A real
Unity player test remains necessary to validate the final instantiated world.
"""
from __future__ import annotations

import functools
import math
from pathlib import Path
import re

from check_scenes import CASES, REF, parse_scene


VECTOR = re.compile(r"[xyzw]: ([-+.0-9eE]+)")
SKIP = ("Patient ", "Player /", "ROOK /", "Scenario systems", "Interactive response equipment",
        "South response equipment", "Unexpected event /")


def vector(text):
    return tuple(map(float, VECTOR.findall(text)))


def mul(matrix, v):
    return tuple(sum(x * y for x, y in zip(row, v)) for row in matrix)


def add(a, b):
    return tuple(x + y for x, y in zip(a, b))


def matrix_product(a, b):
    return tuple(zip(*(mul(a, v) for v in zip(*b))))


def trs(t):
    x, y, z, w = vector(t.attr("m_LocalRotation"))
    scale = vector(t.attr("m_LocalScale"))
    rotate = ((1 - 2*y*y - 2*z*z, 2*(x*y - z*w), 2*(x*z + y*w)),
              (2*(x*y + z*w), 1 - 2*x*x - 2*z*z, 2*(y*z - x*w)),
              (2*(x*z - y*w), 2*(y*z + x*w), 1 - 2*y*y - 2*x*x))
    return tuple(tuple(a * b for a, b in zip(row, scale)) for row in rotate), vector(t.attr("m_LocalPosition"))


def footprint(doc, matrix, offset):
    x, y, z = add(mul(matrix, vector(doc.attr("m_Center"))), offset)
    if doc.kind == 65:
        half = [a * .5 for a in vector(doc.attr("m_Size"))]
        width, height, depth = (sum(abs(a) * b for a, b in zip(row, half)) for row in matrix)
        if y + height < .25 or y - height > 1.90:
            return None
        if abs(matrix[1][0] * half[0]) < .001 and abs(matrix[1][2] * half[2]) < .001:
            length = math.hypot(matrix[0][0], matrix[2][0])
            if length * half[0] > .001:
                return [x, z, half[0] * length, half[2] * math.hypot(matrix[0][2], matrix[2][2]),
                        matrix[0][0] / length, matrix[2][0] / length]
    else:
        sizes = [math.sqrt(sum(v*v for v in axis)) for axis in zip(*matrix)]
        radii = [float(doc.attr("m_Radius")) * a for a in sizes]
        if doc.kind == 136:
            axis = int(doc.attr("m_Direction"))
            radius = max(value for i, value in enumerate(radii) if i != axis)
            span = max(0., float(doc.attr("m_Height")) * .5 * sizes[axis] - radius)
            width, height, depth = (radius + abs(row[axis]) / max(sizes[axis], .001) * span for row in matrix)
        else:
            width = height = depth = max(radii)
        if y + height < .25 or y - height > 1.90:
            return None
    return [x, z, width, depth, 1, 0]


def survey(path: Path):
    docs = parse_scene(path.read_text(encoding="utf-8-sig"))
    transforms = {d.ref("m_GameObject"): d for d in docs.values() if d.kind == 4 and "m_GameObject:" in d.fields}

    @functools.lru_cache(None)
    def world(key):
        t = transforms[key]
        go = docs[key]
        name = go.attr("m_Name")
        parent = REF.match(t.attr("m_Father"))[1]
        matrix, pos = trs(t)
        active = go.attr("m_IsActive") == "1" and not name.startswith(SKIP)
        if parent == "0":
            return matrix, pos, active, name
        above = docs[parent].ref("m_GameObject")
        previous, offset, visible, ancestor = world(above)
        return matrix_product(previous, matrix), add(offset, mul(previous, pos)), visible and active, ancestor + "/" + name

    work = []
    spawn = None
    for key in transforms:
        if docs[key].attr("m_Name").startswith("Player /"):
            xyz = world(key)[1]
            spawn = [xyz[0], xyz[2]]
    for doc in docs.values():
        if doc.kind not in (65, 135, 136) or "m_GameObject:" not in doc.fields:
            continue
        if doc.attr("m_Enabled") == "0" or doc.attr("m_IsTrigger") == "1":
            continue
        matrix, pos, active, name = world(doc.ref("m_GameObject"))
        if not active:
            continue
        rect = footprint(doc, matrix, pos)
        if rect is not None:
            work.append({"label":name, "rect":rect})
    if not spawn or len(work) < 10:
        raise ValueError(path.stem + " static survey incomplete")
    return dict(name=path.stem, spawn=spawn, items=work)


def all_floors(project: Path):
    practice = project / "Assets/Practice"
    marks = (practice / "Scripts/PracticeRoom.Patients.cs").read_text()
    rows = [x for x in marks.splitlines() if x.lstrip().startswith("{ new(")]
    if len(rows) != 5:
        raise ValueError("Read five sets of patient marks")
    number = r"([-+]?[0-9.]+)f?"
    # Pull the actual walking lanes out of the room routines. These order-specific
    # assignments are the service counter, side aisle and seven public-area people.
    primary = (practice / "Scripts/ScenarioRoutine.cs").read_text()
    crowd = (practice / "Scripts/ScenarioRoutine.Crowd.cs").read_text()
    def lanes(lines):
        output = []
        for line in lines:
            pairs = re.findall(r"Floor\(" + number + r", *" + number + r"\)", line)
            if len(pairs) != 2:
                raise ValueError("Expected two walking lane endpoints in " + line.strip())
            output.append([[float(x), float(z)] for x, z in pairs])
        return output
    north = lanes(x for x in primary.splitlines() if ('Service("' in x or 'Visitor("' in x))
    south = lanes(x for x in crowd.splitlines() if re.search(r"^ +Add\([0-6],", x))
    if len(north) != 10 or len(south) != 7:
        raise ValueError("Missing crowd lane data")
    values = []
    for (name, _, _), row in zip(CASES, rows):
        result = survey(practice / "Scenes" / (name + ".unity"))
        pairs = re.findall(r"new\(" + number + r", *" + number + r"\)", row)
        locations = [[float(x), float(z)] for x, z in pairs]
        if len(locations) != 6:
            raise ValueError("Six northern floor positions required for " + name)
        result["marks"] = locations + [[-3, -15], [3, -21]]
        result["lanes"] = north[2*len(values):2*len(values)+2] + south
        values.append(result)
    return values
