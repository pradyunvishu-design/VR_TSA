"""PULSE review studio. All authoring dimensions are metres in the local room frame."""
from pathlib import Path
import sys

import numpy as np

sys.path[:0] = [str(Path(__file__).resolve().parents[1] / key)
                for key in ("Places", "GalleryArt", "ExhibitArt")]
from geometry import ASSETS, ROOT, Design, vec

OUT = ASSETS / "Resources/ReviewStudio"
CODE = ASSETS / "Scripts/ReviewStudio"
WORK = ROOT / "tmp/review-studio"
SHARED = ASSETS / "Resources/Places"
ROOM = "ReviewAlcove"
SCREEN = "ReviewDisplay"
WIDTH, HEIGHT = 1.82, 1.06
UI_Z, SURFACE_Z = 1.550, 1.562
MIN_Y, MAX_Y = 1.10, 1.75
DEFAULT_Y = 1.61
SHELL = "Limestone shell"
CROWN = "Oak ceiling"
PIER = "Instrument wall"
BENCH = "Reading nook"
WEST = "Window frame"
OUTSIDE = "Courtyard"
LEAVES = "Ginkgo canopy"
DOOR = "Studio entrance"
FASCIA = "Display housing"
GLASS = "Active rectangle"
SOLIDS = {ROOM: (SHELL, CROWN, PIER, WEST, OUTSIDE, LEAVES, BENCH, DOOR), SCREEN: (FASCIA, GLASS)}

# Interior extents before trim. +Z is the viewer's forward axis.
SIDE, BACK, FRONT, CEILING = 2.874, -2.465, 2.722, 3.084
# Geometric sun and fill locations are used only by the offline atlas baker.
SUN = (-.942, .621, .393)


def blank(name):
    design = Design(name, 624, SUN)
    design.ambient = vec((.934, .907, .853))
    design.direct = vec((.634, .514, .374))
    design.sky = vec((.69, .769, .812))
    return design


def positioned(room, screen, y=DEFAULT_Y):
    """Place a temporary copy of the movable display for checks and previews."""
    from dataclasses import replace

    result = blank(room.name)
    offset = vec((0, y, SURFACE_Z))
    result.faces = room.faces + [replace(f, pts=f.pts + offset) for f in screen.faces]
    result.lamps = list(room.lamps)
    return result


# Horizontal field of view. The actual TrainingHub camera uses 70° vertical.
_DESKTOP = np.degrees(2 * np.arctan(np.tan(np.radians(35)) * 16 / 9))
VIEWS = {
    "Standing": ((0, 1.65, 0), (0, 1.65, 1.55), _DESKTOP),
    "Seated": ((0, 1.18, 0), (0, 1.18, 1.55), _DESKTOP),
    "Approach": ((-.434, 1.571, -1.066), (.19, 1.395, 1.782), 88),
    "Daylight": ((.186, 1.544, -.332), (-2.95, 1.431, 1.722), 86),
    "Reading": ((.54, 1.44, -.743), (1.998, 1.109, 1.91), 76),
    "Entrance": ((.96, 1.529, .389), (-.214, 1.317, -2.41), 97),
    "Turn": ((-.682, 1.49, .449), (2.966, 1.411, .217), 80),
    "Up": ((.653, 1.43, .093), (-.129, 3.11, -.135), 95),
}
