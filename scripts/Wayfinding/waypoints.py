"""Authoring and survey coordinates, in Unity metres. No runtime assets are modified here."""
from pathlib import Path
import sys
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent / d) for d in ("Places", "VenueReview", "VenuePerformance")]
from geometry import ROOT, ASSETS

WORK = ROOT/"tmp/venue-review/wayfinding"
PACK = ASSETS/"Resources/Wayfinding"
CODE = ASSETS/"Scripts/Wayfinding"
DOC = ROOT/"Design/PracticeDevelopment/Immersive/Wayfinding"
NAME = "Wayfinding"
DOOR = "Gallery return"
CART = "Response cart finish"
LEDGES = ("Reading coffee", "Relay counter", "Collection desk", "Workshop drawers", "Trail supplies")
CHART = "Ridge map frame"
LOG = "Refuge ledger"
# Space the nine local modules apart for inspection in Blender. Runtime survey offsets undo the layout.
LAYOUT = {DOOR:(0,0,0), CART:(3,0,0), CHART:(-3,0,0), LOG:(-5,0,0)}
LAYOUT.update({name:(2*i-4,0,4) for i,name in enumerate(LEDGES)})
COUNTERS = ("Coffee pickup ledge", "Family lunch counter", "Collection desk", "Service parts desk", "Ridge map table")
PRINT = NAME+" Print.png"


def targets(scene):
    at = scene.find("Return portal").center
    yield DOOR, np.array((at[0], 0., at[2]))
    for item in ("Location art/Response cart", "South response station/Response cart"):
        yield CART, scene.find(item).center
    yield LEDGES[scene.index], np.array((-8.,0.,-16.1))
    if scene.index == 4:
        yield CHART, np.array((4.,0.,3.4))
        yield LOG, np.array((-6.89,0.,-.2))
