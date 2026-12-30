"""Verify both fixed cart surfaces and the portable case berth in each serialized venue."""
import argparse
import math
from pathlib import Path
import re

from check_scenes import DEFAULT, CASES, REF, parse_scene, require


def xyz(text):
    return tuple(float(x) for x in re.findall(r"[xyzw]: ([-+.\dEe]+)", text))


def check(project: Path) -> None:
    base = project / "Assets/Practice"
    plan = (base / "Scripts/FieldKit/TreatmentManager.Kits.cs").read_text()
    require("new Vector3(.85f, .5f * top.localScale.y + .002f, .65f)" in plan and
            "room, cart, where, 180f" in plan, "Resurvey the response case footprint")
    total, tested, lowest = 0, 0, math.inf
    for case, _, _ in CASES:
        docs = parse_scene((base / "Scenes" / (case + ".unity")).read_text())
        nodes = {k: d for k, d in docs.items() if d.kind == 4 and "m_GameObject:" in d.fields}
        parent = {k: REF.match(d.attr("m_Father"))[1] for k, d in nodes.items()}
        names = {k: docs[d.ref("m_GameObject")].attr("m_Name") for k, d in nodes.items()}

        def world(key):
            result = [0., 0., 0.]
            while key != "0":
                d = nodes[key]
                require(xyz(d.attr("m_LocalRotation"))[:3] == (0, 0, 0), case + " rotated " + names[key])
                require(xyz(d.attr("m_LocalScale")) == (1, 1, 1), case + " rescaled " + names[key])
                result = [a+b for a, b in zip(result, xyz(d.attr("m_LocalPosition")))]
                key = parent[key]
            return result

        def child(key, label):
            ids = [k for k in nodes if parent[k] == key and names[k] == label]
            require(len(ids) == 1, case + " ambiguous or missing " + label)
            return ids[0]

        art = child("0", "Location art")
        south = child(child(art, "South concourse"), "South response station")
        gear = {d.ref("m_GameObject"): d.attr("actionId") for d in docs.values()
                if d.kind == 114 and "  actionId: " in d.fields}
        for area in (art, south):
            cart = child(area, "Response cart")
            top = nodes[child(cart, "Instrument worktop")]
            x, y, z = xyz(top.attr("m_LocalPosition"))
            w, h, d = xyz(top.attr("m_LocalScale"))
            require(xyz(top.attr("m_LocalRotation"))[:3] == (0, 0, 0), case + " tilted cart")
            centre = world(cart)
            # Closed case measured 670 x 441 mm, hinge arcs inward, away from the outer edge.
            margin = min(w/2 - .85 - .335, d/2 - .65 - .221)
            require(margin >= .1 and abs(y + h/2 - .895) < .001, case + " case support")
            lowest = min(lowest, margin)
            nominal = (centre[0]+x+.85, centre[1]+y+h*.5+.002, centre[2]+z+.65)
            seen = set()
            for key, obj in nodes.items():
                action = gear.get(obj.ref("m_GameObject"))
                if not action:
                    continue
                tx, ty, tz = world(key)
                if abs(tx-centre[0]) > w/2 or abs(tz-centre[2]) > d/2:
                    continue
                require(action not in seen, case + " duplicate " + action)
                seen.add(action)
                # 200 mm radius covers the widest fixed prop. Bound lid sweep and loose tray labels.
                require(abs(tx-nominal[0]) > .335+.2 or abs(tz-nominal[2]) > .40+.2, case+" blocked "+action)
                tested += 1
            require(len(seen)*2 == len(gear), case + " mismatched cart inventory")
            for eye in (1.04, 1.18, 1.58, 1.82):
                for offset in (-.42, 0., .42):
                    origin = (nominal[0]+offset, eye, centre[2]+d/2+.42)
                    # The user approaches from +Z. Use the original authored kit handle.
                    for angle in (0, 104):
                        turn = math.radians(angle)
                        dz = .212 - .379*math.cos(turn) + .113*math.sin(turn)
                        dy = .076 + .379*math.sin(turn) + .113*math.cos(turn)
                        target = (nominal[0], nominal[1]+dy, nominal[2]-dz)
                        require(math.dist(origin, target) < 1.95, case + " handle beyond assisted range")
            total += 1
    print(f"PASS {total} cart berths, {tested} retained props, {24*total} handle distances, "
          f"{1000*lowest:.0f} mm minimum edge margin. Static projection only.")


if __name__ == "__main__":
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--project", default=DEFAULT, type=Path)
    check(args.parse_args().project.resolve())
