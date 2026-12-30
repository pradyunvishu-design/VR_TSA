"""Reproduce the old camera-relative pressure pack against both handoff destinations."""

import os
import shutil
import subprocess
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tmp/cast-interaction-review/worker"
DOC = ROOT / "Design/PracticeDevelopment/Immersive/WorkerFit"
sys.path.insert(0, str(ROOT / "scripts/PressureFit"))
from worker import ADULTS, KIT, UP, Worker, basis

# isort: split
from instruments import Instrument, material, transform
from measure import tree, trees
from panel import CAPTION, DARK, GOLD, MINT, TOOLS, label
from rig import coords
from studio import appearance, cover, render

SHOTS = {
    ("Ethan", 2, False): ("RoadPressure   /   Ethan   /   Frame 30", "The assisting palm is clear"),
    ("Amara", 3, False): (
        "WorkshopPressure   /   Amara   /   Frame 30",
        "The hand rests on the closed cover",
    ),
    ("Daniel", 2, True): ("RoadRelief   /   Daniel   /   Frame 25", "The secured dressing remains"),
}


def held(actor):
    """Settle the held pad against the wound on Distress frame 30, then hold the camera still."""
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(KIT / "pressure.fbx"), use_anim=False)
    items = {o.name.split(".")[0]: o for o in set(bpy.context.scene.objects) - before}
    points = {k: np.asarray(o.matrix_world.translation) for k, o in items.items()}
    origin = points["Origin"]
    axes = np.column_stack([points[k] - origin for k in ("Right", "Up", "Forward")])
    space = np.linalg.inv(transform(axes, origin))
    contact = (space @ np.r_[points["Contact"], 1.0])[:3]
    obj = items["Body"]
    # SetHeld applies a -90 degree tilt. PresentAt subtracts the held tip.
    tilt = np.asarray(Matrix.Rotation(np.radians(-90), 3, "X"))
    local = transform(tilt, -tilt @ contact) @ space @ np.asarray(obj.matrix_world)
    site = actor.sample("Distress", 30)
    up = (UP - site.n * UP.dot(site.n)).normalized()
    world = transform(basis(up, site.n), site.pad) @ local
    obj.parent = None
    obj.matrix_world = Matrix(world)
    obj.data.materials.clear()
    obj.data.materials.append(material())
    points = coords(obj.data) @ world[:3, :3].T + world[:3, 3]
    faces = np.array([t.vertices[:] for t in obj.data.loop_triangles])
    probe = tree(points, faces)
    assert not probe.overlap(trees(actor, *actor.geometry())["hand"])
    return obj, probe


def test(actor, draw):
    obj, probe = held(actor)
    for early in [False, True] if actor.case == 2 else [False]:
        if early:
            secured = Instrument("pressure_applied")
            site = actor.sample("Relief", 25, support=0.98)
            secured.place(site)
            hits = sum(len(probe.overlap(secured.tree(k))) for k in secured.fitted)
        else:
            actor.sample("Pressure", 30, assist=1.0)
            palm = trees(actor, *actor.geometry())["hand"]
            hits = len(probe.overlap(palm))
        assert hits, (actor.name, actor.case, actor.level, early)
        yield early, hits
        shot = actor.name, actor.case, early
        if draw and actor.level == 0 and shot in SHOTS:
            scene = appearance(actor, 12)
            cloth = cover(actor)
            for state in ("before", "after"):
                obj.hide_render = state == "after"
                render(
                    actor,
                    scene,
                    OUT / f"{actor.name}-{state}.png",
                    view=(-0.18, -1, 0.42),
                    scale=0.58,
                    w=624,
                    h=360,
                    mix=0.30,
                )
            bpy.data.objects.remove(cloth, do_unlink=True)


def panel():
    DOC.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    args = [ff, "-hide_banner", "-loglevel", "error", "-nostdin", "-filter_complex_threads", "2"]
    filters = [
        "[0:v][1:v][2:v][3:v][4:v][5:v]xstack=inputs=6:layout=0_0|640_0|0_426|640_426|0_852|640_852:fill=0x"
        + DARK,
        f"pad=1344:1456:40:136:color=0x{DARK}",
        label("PULSE", 40, 61, 40, "Arial Black", MINT),
        label("Pressure handoff", 220, 60, 36, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1304-text_w", 41, 19, "Arial Bold", MINT),
        label("Offline fit study    /    Unity review pending", "1304-text_w", 72, 19, color=CAPTION),
        label("BEFORE    /    Held pack still visible", 40, 114, 22, "Arial Bold", GOLD),
        label("AFTER    /    Held pack hidden on transfer", 680, 114, 22, "Arial Bold", MINT),
    ]
    for index, ((name, _, _), (clip, caption)) in enumerate(SHOTS.items()):
        for stage in ("before", "after"):
            args.extend(["-i", str(OUT / f"{name}-{stage}.png")])
        y = 532 + 426 * index
        filters.extend([label(clip, 40, y, 21, "Arial Bold"), label(caption, 680, y, 21, "Arial Bold")])
    filters.extend(
        [
            "drawbox=x=40:y=1404:w=1264:h=1:color=0x3E535F:t=fill",
            label(
                "Stationary camera    /    Near mesh    /    Same pose and lighting in each pair",
                40,
                1438,
                19,
                color=CAPTION,
            ),
        ]
    )
    subprocess.run(
        [
            *args,
            "-filter_complex",
            ",".join(filters),
            "-frames:v",
            "1",
            "-update",
            "1",
            "-q:v",
            "2",
            "-pix_fmt",
            "yuvj444p",
            "-y",
            str(DOC / "PressureHandoff.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    if "--captions-only" in sys.argv:
        panel()
        sys.exit(0)
    palm_hits = []
    strap_hits = []
    for case in (2, 3):
        for name in ADULTS:
            for level in (0, 1):
                for early, count in test(Worker(name, case, level), "--render" in sys.argv):
                    (strap_hits if early else palm_hits).append(count)
    print(
        f"Palm overlaps in {len(palm_hits)} poses with {min(palm_hits)} to {max(palm_hits)} triangle pairs"
    )
    print(
        f"Secured dressing overlaps in {len(strap_hits)} poses with {min(strap_hits)} to {max(strap_hits)} triangle pairs"
    )
    assert len(palm_hits) == 28 and len(strap_hits) == 14
    if "--render" in sys.argv:
        panel()
