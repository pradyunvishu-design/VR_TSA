"""Check the five gallery smoke walks against static Unity geometry without starting Unity.

Use the same Python environment as TeleportSurvey/check.py. Paths come from
PracticeSmokeTests.WalkToExhibit. This predicts clearance before wall sliding.
"""
from __future__ import annotations

from argparse import ArgumentParser
import re

import numpy as np

from world import CASES, SCRIPTS, STATIONS, Room, read, scenes
from InputReview.check import RADIUS

STEP = .01  # At most 1 cm between horizontal test points.
NUMBER = r"(-?(?:\d+(?:\.\d*)?|\.\d+))f?"


def compact(path):
    return "".join(re.sub(r"//[^\n]*", "", read(SCRIPTS / path)).split())


def fields(source, pattern):
    match = re.search(pattern, source)
    if not match:
        raise ValueError(f"Review the source assumptions in walk.py for {pattern}")
    return tuple(float(v) for v in match.groups())


def triplet():
    return r"newVector3\(" + ",".join([NUMBER] * 3) + r"\)"


def station_check():
    """Fail if the measured fixed consoles no longer match the runtime boxes."""
    src = compact("Gallery/GalleryStations.cs")
    z, = fields(src, r"newVector3\(x,0," + NUMBER + r"\)")
    for key, (model, offset, yaw, solids) in zip(("stand", "counter"), STATIONS):
        x, angle = fields(src, "var" + key + r'=Place\(scene,"[^"]+",' + NUMBER + "," + NUMBER + r"\)")
        found = re.findall(r"Solid\(" + key + "," + triplet() + "," + triplet() + r"\)", src)
        assert (x, 0, z) == offset and yaw == angle, model + " anchor changed"
        assert len(found) == len(solids) and np.allclose(
            np.array(found, dtype=float).reshape(-1, 2, 3), solids
        ), model + " collision envelope changed"


def read_route():
    station_check()
    loader = compact("LobbyConnections.cs")
    origin = fields(loader, "entrance.transform.localPosition=" + triplet())
    trigger = fields(loader, "trigger.size=" + triplet())
    assert origin == (0., 1.2, -.8) and trigger == (3., 2.4, 2.), "Update world.Room.hub"
    assert "trigger.isTrigger=true" in loader and "AddComponent<PortalEntryTrigger>().portal=p" in loader
    assert "GetComponentInParent<PracticePlayer>()" in compact("PortalEntryTrigger.cs")

    src = compact("PracticeSmokeTests.cs").split("IEnumeratorWalkToExhibit(PracticePortalentry)")[1]
    centre = fields(src, "varcentre=" + triplet())
    approach = fields(src, r"entry.transform.TransformPoint\(" + triplet())
    radius, = fields(src, r"Vector3.forward\*" + NUMBER + r"\);")
    parts, = fields(src, r"for\(inti=0;i<=(\d+);i\+\+\)")
    divisor, = fields(src, r"Mathf.Lerp\(startAngle,azimuth,i/" + NUMBER + r"\)")
    stop, = fields(src, "remaining.magnitude<" + NUMBER)
    step, = fields(src, r"ClampMagnitude\(remaining," + NUMBER)
    limit, = fields(src, r"for\(intstep=0;step<(\d+)")
    assert parts == divisor and "azimuth<=0?-180:180" in src and "waypoints.Add(approach)" in src
    assert "Vector3.SignedAngle(Vector3.forward,approach-centre,Vector3.up)" in src
    assert min(radius, parts, step, stop, limit) > 0 and stop < step
    return radius, np.array(centre), np.subtract(approach, origin), int(parts), step, stop, int(limit)


def sample(start, route, step, stop, limit):
    """Nominal horizontal displacement, including the final incomplete step."""
    start = start.copy()
    start[1] = 0.
    points = [start]
    for goal in route:
        for _ in range(limit):
            delta = goal - points[-1]
            distance = np.linalg.norm(delta)
            if distance < stop:
                break
            points.append(points[-1] + delta * min(1., step/distance))
        else:
            raise ValueError("Movement step limit exhausted before the next waypoint")
    return np.concatenate([
        np.linspace(a, b, 1 + int(np.ceil(np.linalg.norm(b-a)/STEP))) for a, b in zip(points, points[1:])
    ])


def gap(box, points):
    assert abs(box.axes[1, 1]) > .99999, "Nonvertical exhibit frame"
    delta = np.abs((points-box.center) @ box.axes) - box.half
    return np.linalg.norm(np.maximum(0., delta[:, [0, 2]]), axis=1)


def analyze(hub, radius, centre, offset, parts, step, stop, limit):
    portals = [hub.targets[title] for _, title, _ in CASES]
    solids = [box for box in hub.boxes if not box.trigger and box.name != "Visitor lane"]
    fixtures = [box for box in solids if box.name in {item[0] for item in STATIONS}]
    assert len(fixtures) == 4 and len(portals) == 5
    clear = 0
    print(f"Gallery arc {radius:g} m, {parts} segments, {step:g} m per move, body radius {RADIUS:g} m")
    for portal in portals:
        approach = portal.center + portal.axes @ offset
        aim = approach - centre
        heading = np.arctan2(aim[0], aim[2])
        angles = np.linspace(-np.pi if heading <= 0 else np.pi, heading, parts+1)
        arc = centre + radius*np.column_stack((np.sin(angles), np.zeros_like(angles), np.cos(angles)))
        path = sample(hub.spawn, [*arc, approach], step, stop, limit)
        entries = []
        for other in portals:
            hits = np.flatnonzero(gap(other, path) <= RADIUS)
            if len(hits):
                entries.append((int(hits[0]), other.name))
        if not entries:
            raise ValueError(f"Missed entrance {portal.name}")
        index, first = min(entries)
        route = path[:index+1]
        conflicts = sorted(set(b.name for b in solids if b.blocked(route).any()))
        margin = min(gap(s, route).min() for s in fixtures) - RADIUS
        ok = first == portal.name and not conflicts and margin > STEP/2
        print(f"  {portal.name} first={first}, nearest station margin={margin:.3f} m, "
              f"potential conflicts={', '.join(conflicts) or 'none'}")
        clear += int(ok)
    return clear


def main():
    if not __debug__:
        raise SystemExit("Enable assertions. Remove -O.")
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--compare", action="store_true", help="Also print the historical 6.5 m route.")
    args = parser.parse_args()
    hub = Room(-1, scenes())
    radius, *parameters = read_route()
    if args.compare:
        print(f"Prior route clear {analyze(hub, 6.5, *parameters)}/5")
    clear = analyze(hub, radius, *parameters)
    if clear != 5:
        raise SystemExit(f"FAIL nominal walk clearance {clear}/5")
    print("PASS all five gallery walks reach their intended trigger first. Static estimate only.")


if __name__ == "__main__":
    main()
