"""Check the reimported tools, printed boards, inspection robot and standing positions."""
from pathlib import Path
import re
import subprocess
import sys

import numpy as np

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent


def stature(work):
    # Keep the actor and geometry pipelines in different interpreters because
    # they have identically named Blender helpers.
    sys.path.insert(0, str(HERE.parent / "NeutralFit"))
    from venue_pose import Stage, CAST
    rows = []
    for name, (age, _) in CAST.items():
        if age < 18:
            continue
        actor = Stage(name)
        head, arm, elbow, wrist = (np.array(actor.bones[b].head)
                                  for b in ("Head", "UpperArm_R", "Forearm_R", "Hand_R"))
        hand = actor.body.vertex_groups["Hand_R"].index
        basis = actor.rig.matrix_world.inverted() @ actor.body.matrix_world
        points = [basis @ v.co for v in actor.body.data.vertices
                  if any(g.group == hand and g.weight > .5 for g in v.groups)]
        # Generous neutral estimate. It assumes a fully extended elbow and wrist.
        span = (np.linalg.norm(arm[:2]) + np.linalg.norm(arm - elbow) +
                np.linalg.norm(elbow - wrist) + np.linalg.norm(points - wrist, axis=1).max())
        rows.append([head[2], span])
    assert len(rows) == 7
    np.savetxt(work / "adults.tsv", np.array(rows))


def check(work):
    sys.path.insert(0, str(HERE.parent / "ShowcaseLens"))
    import paths_cast
    paths_cast.WORK = work
    from sets import location
    from world import Room, scenes, FACES
    from mathutils.bvhtree import BVHTree

    def surface(t):
        return BVHTree.FromPolygons(t.reshape(-1, 3), np.arange(len(t) * 3).reshape(-1, 3), all_triangles=True)

    source = (paths_cast.ASSETS / "Scenarios/Workshop/ScenarioRoutine.Workshop.cs").read_text()
    goals = {name: (label, np.array([float(v.strip().rstrip("f")) for v in point.split(",")]))
             for name, label, point in re.findall(r'(\w+) = Aim\("(.+?)", ".+?", new Vector3\((.+?)\)', source)}
    assert len(goals) == 6
    parts = [p for p in location(3) if p.mode in ("lit", "kit", "venue", "glass")]
    batches = {p.label: p.data[:, :, :3] for p in parts}
    fixed = [p for p in parts if not p.label.startswith(("Robot ", "Glass ")) and p.mode != "glass"]
    lengths = np.cumsum([len(p.data) for p in fixed])
    tri = np.concatenate([p.data[:, :, :3] for p in fixed])
    building = surface(tri)
    levels = surface(tri[(tri.min(1)[:, 1] <= 1.59) & (tri.max(1)[:, 1] >= .63)])
    glass = surface(batches["Glass observation window"])
    heads, arm = np.loadtxt(work / "adults.tsv").T
    distances = [levels.find_nearest((-.31, 1.12, z))[3] for z in (4.70, 7.01)]
    assert min(distances) > arm.max() + .25

    tech = (-.31, 4.70)
    doors = (-.31, 7.01)
    display = (7.34, 2.42)
    south = (7.34, -1.54)
    arrivals = {(-1.20, 1.40): tech, (-.25, 2.77): doors, (5.12, -3.5): display}
    room = Room(3, scenes())
    feet = np.array([[x, 0., z] for x, z in arrivals])
    for box in room.boxes:
        if not box.trigger:
            assert not box.blocked(feet).any(), (box.name, feet[box.blocked(feet)])
    patients = surface(np.concatenate([box.vertices[FACES] for box in room.boxes if box.name.startswith("patient ")]))

    def screens(eye, direction):
        result = patients.ray_cast(eye, direction)[3]
        return result is not None and result < np.linalg.norm(direction)

    def point(p, h):
        return np.array([p[0], h, p[1]])

    # Check that the observer's head and the intended landmark can be in
    # the same view. Exclude moving cast and measure the horizontal crop.
    eyes = (1.18, 1.65)
    angles = []
    for name, actor in (("bayNumber", doors), ("isolationNotice", doors), ("drillGuard", tech),
                        ("hookBoard", tech), ("cellStatus", display)):
        observer = next(p for p in arrivals if arrivals[p] == actor)
        label, target = goals[name]
        for h in (*heads, *eyes):
            source = point(actor if h in heads else observer, h)
            _, _, index, depth = building.ray_cast(source, target - source)
            hit = fixed[np.searchsorted(lengths, index, side="right")].label
            assert hit == label and abs(depth - np.linalg.norm(target - source)) < .13, (name, source, hit, depth)
            assert not screens(source, target - source)
        angles.append(aperture(observer, actor, target))
    for actor in (tech, doors, display, south):
        observer = next(p for p in arrivals if arrivals[p] == (display if actor == south else actor))
        for h in eyes:
            eye = point(observer, h)
            for level in heads:
                d = point(actor, level) - eye
                assert building.ray_cast(eye, d)[3] > np.linalg.norm(d), (observer, actor, level)
                assert not screens(eye, d)

    # Transform all three moving meshes at the real VenueMotion pivots.
    motion = (paths_cast.SCRIPTS / "Places/VenueMotion.cs").read_text()
    assert "18f * Mathf.Sin(phase)" in motion and "-9f * Mathf.Sin(phase) + 3f * Mathf.Sin(2f * phase)" in motion
    a, b, c = [np.array([float(s.strip().rstrip("f")) for s in coords.split(",")])
               for coords in re.findall(r"var (?:shoulder|elbow|wrist) = new Vector3\((.+?)\);", motion)]
    assert np.allclose(c, goals["gauge"][1])
    fore, base, probe = (batches["Robot " + name] for name in ("forearm", "upper arm", "probe"))
    passed = 0
    for phase in np.linspace(0, 2 * np.pi, 96, endpoint=False):
        tilt = rotation(18 * np.sin(phase))
        lean = rotation(-9 * np.sin(phase) + 3 * np.sin(2 * phase))
        e = a + tilt @ (b - a)
        goal = e + lean @ (c - b)
        robot = surface(np.concatenate((probe + goal - c, (fore - b) @ lean.T + e, (base - a) @ tilt.T + a)))
        for mark in (display, south, (5.12, -3.5)):
            for h in (heads if mark != (5.12, -3.5) else eyes):
                eye = point(mark, h)
                delta = goal - eye
                _, _, first, length = robot.ray_cast(eye, delta)
                assert first is not None and first < len(probe), (phase, mark, h, first)
                assert glass.ray_cast(eye, delta)[3] < length < building.ray_cast(eye, delta)[3]
                assert not screens(eye, delta)
                passed += 1
        angles.extend(aperture((5.12, -3.5), actor, goal) for actor in (display, south))
    assert min(angles) > 9 and max(angles) < 58, (min(angles), max(angles))
    print(f"PASS 7 adult rigs. Longest neutral reach {arm.max():.3f} m, earlier work distances "
          f"{distances[0]:.3f} m and {distances[1]:.3f} m.")
    print(f"PASS 45 landmark rays, 56 observer rays and {passed} through glass to the moving gauge, "
          f"horizontal separation {min(angles):.1f}–{max(angles):.1f} degrees.")


def rotation(deg):
    s, c = np.sin(np.radians(deg)), np.cos(np.radians(deg))
    return np.array([[1., 0., 0.], [0., c, -s], [0., s, c]])


def aperture(camera, actor, target):
    first = np.array(actor) - camera
    second = target[[0, 2]] - camera
    return np.degrees(np.arccos((first @ second) / (np.linalg.norm(first) * np.linalg.norm(second))))


if __name__ == "__main__":
    temp = Path(sys.argv[1])
    if "--cast" in sys.argv:
        stature(temp)
    else:
        subprocess.run([sys.executable, "-B", __file__, temp, "--cast"], check=True)
        check(temp)
