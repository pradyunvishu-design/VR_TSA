#!/usr/bin/env python3
"""Compare actual café assignments at the east window using Blender-evaluated source meshes."""

from dataclasses import replace
from pathlib import Path
import argparse
import os
import re
import shutil
import subprocess
import sys

sys.dont_write_bytecode = True
from check import Draw, OUT, trace

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from cast import DOC, BRIDGE, OUT as STUDY
from poses import Pose, Replay, traces
from portraits import Scene, Frame, draw, assemble, posed, tex
import views
from panel import label, TOOLS, MINT, CAPTION, GOLD, DARK
from venue_pose import spread
import numpy as np


def original_trace():
    # Use the earlier roster's actual seat assignment with the latest posture
    # in both views. Accept and ignore the new optional argument only here.
    dest = OUT / "reference"
    dest.mkdir(exist_ok=True)
    shutil.copyfile(STUDY / "bones.tsv", dest / "bones.tsv")
    source = (OUT / "CastRoster.cs").read_text()
    signature = "CastMember[] walking, int count)"
    assert source.count(signature) == 1
    old = dest / "EarlierRoster.cs"
    old.write_text(
        source.replace(signature, "CastMember[] walking, int count, bool peerAtSecondCounter = true)")
    )
    trace.OUT = dest
    trace.SHARED[trace.SHARED.index("Cast/CastRoster")] = str(old.with_suffix(""))
    trace.seated()


def aisle(name):
    # An isolated, stationary witness at the actual first waypoint. No camera,
    # hand load, emergency, secondary glances or player-driven detours.
    src = (trace.SCRIPTS / "ScenarioRoutine.cs").read_text()
    data = re.search(r'Visitor\("Guest \| window walk", Floor\(([^)]+)\), Floor\(([^)]+)\)', src)

    def floor(s):
        x, z = [float(v.strip().rstrip("f")) for v in s.split(",")]
        return np.array([x, 0.0, z])

    start, end = map(floor, data.groups())
    fwd = (end - start) / np.linalg.norm(end - start)
    up = np.array([0.0, 1.0, 0.0])
    frame = np.column_stack((np.cross(up, fwd), up, fwd))
    model = Replay(name)
    body = model.actor
    body.outfit(0, style=None, clip=None)
    body.animate("idle", swing=0.0, axis=1, spread=spread(body))
    expected = body.geometry() @ BRIDGE.T @ frame.T + start
    matrices = np.array([np.asarray(body.bones[key].matrix) for key in model.names])
    p = matrices[:, :3, 3] @ BRIDGE.T @ frame.T + start
    q = frame @ BRIDGE @ matrices[:, :3, :3] @ model.pose_basis.transpose(0, 2, 1)
    row = Pose(
        0,
        180,
        -1,
        name,
        1,
        "Idle",
        0.0,
        np.zeros(5),
        np.concatenate(([start, start], p)),
        np.concatenate(([frame, frame], q)),
    )
    check = model.apply(row)
    assert np.max(np.abs(check - expected)) < 0.0001
    return row


def jacket(visit):
    # Use the same variation index as PulseCastStage.ApplyClothingVariations.
    # A parked infant is not a duplicate and is mounted after the adult seats.
    script = (trace.SCRIPTS / "Cast/PulseCastStage.Visitors.cs").read_text()
    palette = [
        tuple(float(v.strip().rstrip("f")) for v in row.split(","))
        for row in re.findall(r"new Color\(([^)]+)\)", script)
    ]
    sequence = visit.walking[:12] + visit.seats
    seen = set()
    k = int(visit.role.split(",")[0]) % len(palette)
    tint = None
    for name in sequence:
        if name in seen:
            tint = palette[k]
            k = (k + 1) % len(palette)
        seen.add(name)
    return tint


def tint(texture, color):
    atlas = tex(texture).copy()
    area = atlas[: len(atlas) // 2, atlas.shape[1] // 2 :, :3]
    value = area.astype(np.float32) / 255.0
    light = value @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    upper = np.array(color[:3])[None, None, :] * (0.22 + 0.78 * light[:, :, None])
    area[:] = np.clip((value + (upper - value) * color[3]) * 255 + 0.5, 0, 255).astype(np.uint8)
    return atlas


def comparison(tag, detail=False):
    visit = Draw.parse((OUT / (tag + ".tsv")).read_text().splitlines()[0])
    original = tag == "original"
    positions = traces(OUT / "reference/seated.tsv" if original else STUDY / "seated.tsv")
    seated = next(p for p in positions if (p.venue, p.seed, p.seat, p.frame) == (0, 180, 3, 1))
    assert seated.name == visit.seats[3]
    passing = aisle(visit.walking[4])
    print(
        tag,
        passing.name,
        seated.name,
        "spawn separation",
        np.linalg.norm(passing.p[0] - seated.p[0]),
        flush=True,
    )
    scene = Scene(0)
    pieces = list(assemble(scene))
    pieces.extend(posed(passing))
    custom = {}
    for item in posed(seated):
        key = f"visitor/{seated.name}"
        custom[key] = tint(item.texture, jacket(visit))
        pieces.append(replace(item, texture=key))
    views.tex = lambda path: custom[path] if path in custom else tex(path)
    view = Frame(scene, pieces)
    people = np.array([p.label in (seated.name, passing.name) for p in view.parts])[view.part]
    raycast = view.rays.run

    def two_sided(starts, directions, *args, **kwargs):
        result = raycast(starts, directions, *args, **kwargs)
        mask = (result["primID"] >= 0) & people[result["primID"]]
        result["Ng"][mask] = -directions[mask]
        return result

    view.rays.run = two_sided
    draw(
        view,
        (7.49, 1.46, 2.79),
        (6.48, 1.12, 5.24),
        48,
        860 if detail else 512,
        2 if detail else 1,
        OUT / (tag + ".png"),
    )
    views.tex = tex


def panel():
    folder = DOC / "Seating"
    folder.mkdir(parents=True, exist_ok=True)
    ff = os.environ.get("PULSE_FFMPEG") or (str(TOOLS) if TOOLS.exists() else shutil.which("ffmpeg"))
    filters = [
        f"[0:v][1:v]xstack=inputs=2:layout=0_0|878_0:fill=0x{DARK}",
        f"pad=1834:930:48:122:color=0x{DARK}",
        label("PULSE", 48, 78, 43, "Arial Black", MINT),
        "drawbox=x=240:y=42:w=2:h=43:color=0x3E535F:t=fill",
        label("Switchback Coffee   /   East window", 270, 78, 42, "Arial Bold"),
        label("BLENDER FBX REIMPORT", "1786-text_w", 54, 21, "Arial Bold", MINT),
        label("Unity review pending", "1786-text_w", 86, 21, color=CAPTION),
        label("BEFORE", 48, 812, 23, "Courier New Bold", GOLD),
        label("Amara in the aisle and at the table", 174, 812, 29, "Arial Bold"),
        label("AFTER", 926, 812, 23, "Courier New Bold", MINT),
        label("Amara in the aisle and Olivia at the table", 1052, 812, 29, "Arial Bold"),
        "drawbox=x=48:y=855:w=1738:h=1:color=0x3E535F:t=fill",
        label(
            "Visit 180    /    Starting positions    /    1.24 m between anchors",
            48,
            900,
            23,
            color=CAPTION,
        ),
        label("Matched camera    /    Approximate lighting", "1786-text_w", 900, 23, color=CAPTION),
    ]
    subprocess.run(
        [
            ff,
            "-hide_banner",
            "-loglevel",
            "error",
            "-nostdin",
            "-filter_complex_threads",
            "2",
            "-i",
            str(OUT / "original.png"),
            "-i",
            str(OUT / "current.png"),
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
            str(folder / "Window.jpg"),
        ],
        check=True,
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reuse", action="store_true")
    parser.add_argument("--detail", action="store_true")
    args = parser.parse_args()
    if not args.reuse:
        original_trace()
    for key in ("original", "current"):
        comparison(key, args.detail)
    if args.detail:
        panel()
