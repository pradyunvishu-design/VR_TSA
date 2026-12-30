"""Numerical mirror of the field-check aiming rule, independent of Unity physics."""
from __future__ import annotations

from itertools import product
import json
from pathlib import Path
import subprocess
import tempfile
import numpy as np
from check_scenes import CASES, require

BLEND = .78
FRONT = (-30, 0, 30)
DISTANCES = (.6, .8, 1.2, 2., 2.8)
HEIGHTS = (1.20, 1.65)
SITES = ("eyes", "mouth", "forehead", "lower", "sternum")
PAD = ("pressure", "sleeve", "dressing")


class Survey:
    def __init__(self, rows, heights=HEIGHTS, distances=DISTANCES, angles=FRONT):
        self.rows = rows
        positions = np.array(list(product(heights, distances, angles)))
        self.positions = positions
        yaw = np.deg2rad(positions[:, 2])
        depth = positions[:, 1]
        self.origin = np.stack([np.sin(yaw)*depth, -np.cos(yaw)*depth, positions[:, 0]], axis=1)[None, :, :]
        self.eye = self.origin.copy()
        for slot, (height, _, _) in enumerate(positions):
            if height not in HEIGHTS:
                self.eye[0, slot, :2] += .35*np.array([np.sin(yaw[slot]), -np.cos(yaw[slot])])
                self.eye[0, slot, 2] = 1.2 if height == .9 else 1.65

    def point(self, key):
        return np.array([row.get(key, (0., 0., 0.)) for row in self.rows])[:, None, :]

    def count(self, key, blend=BLEND, stream=None, show=False, overlap_study=False):
        """Array rows are posed actors, columns are origins. The third axis indexes candidate sites."""
        require(all(key in row for row in self.rows), "Missing " + key)
        head, chest = self.point("head"), self.point("chest")
        if blend is None:
            head = head * 0 + [0., 0., 1.56]
            chest = chest * 0 + [0., 0., 1.17]
        else:
            head += blend * (self.point("face") - head)
            surface = self.point("shirt") + .15 * (self.point("neck") - chest)
            chest += blend * (surface - chest)
        targets = np.stack((head, chest, self.point("pressure")), axis=2)
        aim = self.point(key) - self.origin
        length = np.linalg.norm(aim, axis=-1)
        require(np.all(np.isfinite(aim)) and np.min(length) > 0., "Invalid aim geometry")
        direction = (aim / length[:, :, None])[:, :, None, :]
        delta = targets - self.origin[:, :, None, :]
        depth = (delta * direction).sum(axis=-1)
        error = np.linalg.norm(delta - direction * depth[:, :, :, None], axis=-1)
        far = (np.linalg.norm(delta, axis=-1) > 3.2) | (
            np.linalg.norm(targets - self.eye[:, :, None, :], axis=-1) > 3.2)
        allowed = (depth >= .16) & ~far & (error <= .125 + .022 * depth)
        # A palm-cover sample exercises the unavailability of a premature check.
        # The normal face/chest probe enables the extra target only after control.
        pad_on = np.array(["sleeve" in row and (key in PAD or row["phase"] in ("relief", "monitor", "followUp"))
                           for row in self.rows])[:, None]
        allowed[:, :, 2] &= pad_on
        picked = np.where(allowed, error, np.inf).argmin(axis=-1)
        picked[~allowed.any(axis=-1)] = -1
        if stream is not None:
            points = (self.origin, aim, self.eye, head, chest, self.point("pressure"))
            packed = np.concatenate([*(np.broadcast_to(v, aim.shape) for v in points),
                                     np.broadcast_to(pad_on, picked.shape)[:, :, None],
                                     picked[:, :, None]], axis=2)
            stream.write(packed.astype("<f4").tobytes())
        wanted = 2 if key in PAD else 1 if key in ("sternum", "lower") else 0
        if overlap_study:
            # Counterfactual. Keep the ray fixed after the closest site has
            # been seen and remove that site from consideration.
            first = np.where(allowed, error, np.inf)
            second = np.where(picked[:, :, None] == np.arange(3), np.inf, first)
            alternate = second.argmin(axis=-1)
            both = np.isfinite(second.min(axis=-1))
            margin = second.min(axis=-1)[both] - first.min(axis=-1)[both]
            recover = (picked[both] != wanted) & (alternate[both] == wanted)
            repeated = picked[both] == wanted
            print(f"{key} • stationary re-selection, tolerance in mm / recovered / possible extra area")
            for mm in (0, 1, 5, 10, 30, np.inf):
                print(f"  {mm} / {np.sum(recover & (margin <= mm*.001))} / "
                      f"{np.sum(repeated & (margin <= mm*.001))}")
        if show:
            for index, slot in np.argwhere(picked != wanted)[:12]:
                row = self.rows[index]
                h, d, a = self.positions[slot]
                selected = {0: "head", 1: "chest", 2: "dressing", -1: "none"}[picked[index, slot]]
                other = picked[index, slot]
                gap = (error[index, slot, wanted] - error[index, slot, other])*1000 if other >= 0 else np.nan
                print(f"  {row['actor']} {row['phase']} {row['frame']} • eye {h:g}, horizontal {d:g}, "
                      f"yaw {a:+g} • intended {key}, selected {selected}, miss difference {gap:.2f} mm")
        near = depth[:, :, wanted] < .16
        far = far[:, :, wanted]
        pitch = np.rad2deg(np.arcsin(direction[:, :, 0, 2]))
        return dict(total=picked.size, right=int((picked == wanted).sum()), none=int((picked < 0).sum()),
                    wrong=int(((picked >= 0) & (picked != wanted)).sum()),
                    near=int(near.sum()), far=int(far.sum()), overlap=int((allowed.sum(axis=2) > 1).sum()),
                    pitch=int(((pitch < -70) | (pitch > 65)).sum()))


def verify_runtime(rows):
    """Compare every frontal and close hand prediction against the real Aim() implementation."""
    import compile as qa
    here = Path(__file__).resolve().parent
    care = qa.DEFAULT_PROJECT / "Assets/Practice/Scripts/Care"
    runtime = (care / "TreatmentManager.Observation.cs").read_text(encoding="utf-8-sig")
    for expression in ('"AssessmentTarget"', '"ClothingTarget"', 'actor.Bone("Neck")',
                       '(neck.position-origin.position)*.15f', 'Lerp(origin.position,edge,.78f)',
                       'SiteFor(id,"pressure")'):
        require(expression in runtime, "Check runtime anchor calculation for " + expression)
    with tempfile.TemporaryDirectory(prefix="pulse-survey-") as directory:
        qa.WORK = Path(directory)
        target = qa.WORK / "SurveyRuntime.dll"
        refs = list((qa.NETSDK / "packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        qa.compile_cs(target, [care / "VisualCheck.cs", here / "AimCheck.cs"], refs, [], executable=True)
        target.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
            "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}}))
        cases = qa.WORK / "cases.bin"
        with cases.open("wb") as stream:
            for key in (*SITES, *PAD):
                samples = [r for r in rows if key in r]
                Survey(samples).count(key, stream=stream)
                Survey(samples, (.90, 1.30), (.3, .5)).count(key, stream=stream)
        subprocess.run([str(qa.DOTNET), str(target), str(cases)], env=qa.environment(), cwd=directory, check=True)


def compact(count):
    return f"{count['right']}/{count['total']} ({count['none']} miss, {count['wrong']} other)"


def compare(label, survey, keys):
    for key in keys:
        old, new = survey.count(key, 0.), survey.count(key)
        print(f"{label} {key} • pivot {compact(old)} → fitted {compact(new)} • "
              f"shallow {new['near']}, far {new['far']}, overlap {new['overlap']}, pitch {new['pitch']}")


def pad_report(rows):
    for room in (2, 3):
        case = [r for r in rows if r["index"] == room and "sleeve" in r]
        for kind, name in (("sleeve", "after control"), ("dressing", "early resolution"), ("sleeve", "supporting hand")):
            if kind == "dressing" and room == 3:
                continue
            phases = ("holding",) if name == "supporting hand" else ("relief", "monitor", "followUp")
            samples = [r for r in case if r["phase"] in phases and kind in r]
            require(samples, "Missing pressure outcome")
            print(f"{CASES[room][0]} • {name} • {len(samples)} poses")
            for label, survey in (
                ("front", Survey(samples)),
                ("near hands", Survey(samples, (.9, 1.30), (.3, .5))),
                ("centre", Survey(samples, HEIGHTS, (.8, 1.2, 2.), (-15, 0, 15))),
            ):
                site, outer = survey.count("pressure"), survey.count(kind)
                print(f"  {label} • exact socket {compact(site)} • visible surface {compact(outer)} • "
                      f"shallow {outer['near']}, overlap {outer['overlap']}")
                if label == "centre":
                    require(outer["right"] == outer["total"], "Pressure centre changed")
            for label, arc in (("centred", 15), ("side", 90)):
                sight = [(front, blocked[kind]) for r in samples for yaw, h, front, blocked in r["sight"]
                         if (abs(yaw) <= 15 if arc == 15 else 60 <= abs(yaw) <= 90)]
                print(f"  {label} • {len(sight)} rays, {sum(not front for front, _ in sight)} "
                      f"back-facing, {sum(blocked for _, blocked in sight)} blocked by another mesh")


def report(rows):
    require(len(rows) == 476, "Review sample count")
    upright = [r for r in rows if r["phase"] != "supported"]
    diner = [r for r in rows if r["phase"] == "supported"]
    require(len(upright) == 448 and len(diner) == 28, "Review supported poses")
    print("Eyes, lower face, forehead and sternum are surface samples on body or clothing triangles.")
    for label, survey in (("front", Survey(upright)), ("side", Survey(upright, angles=(-90, -60, 60, 90)))):
        compare(label, survey, SITES)
    for label, survey in (
        ("seated", Survey(upright, (1.2,))),
        ("standing", Survey(upright, (1.65,))),
        ("near hands", Survey(upright, (.9, 1.30), (.3, .5))),
        ("middle hands", Survey(upright, (.9, 1.30), (.8, 1.2, 1.7))),
        ("far edge", Survey(upright, distances=(3., 3.1, 3.2))),
        ("supported diner", Survey(diner)),
    ):
        compare(label, survey, ("eyes", "sternum"))
    for i, (name, _, _) in enumerate(CASES):
        case = [r for r in upright if r["index"] == i]
        front = Survey(case)
        central = Survey(case, HEIGHTS, (.8, 1.2, 2.), (-15, 0, 15))
        for key in ("eyes", "sternum"):
            regular, safe = front.count(key, show=True), central.count(key)
            print(f"{name} {key} • fitted {compact(regular)} • centred {compact(safe)}")
            require(safe["right"] == safe["total"], name + " frontal selection changed")
    for key in ("eyes", "sternum"):
        print(f"Fixed fallback {key} on a moving adult, diagnostic only • {compact(Survey(upright).count(key, None))}")
        Survey(upright).count(key, overlap_study=True)
    pad_report(rows)
