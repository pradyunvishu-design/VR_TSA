"""Measure the adult pairings on the current paths. The optional reimport opens no Editor."""
from __future__ import annotations

from dataclasses import dataclass
from functools import cache
import math
from pathlib import Path
import re
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PROJECT = ROOT / "New Unity Project"
SCRIPTS = PROJECT / "Assets/Practice/Scripts"
sys.path.insert(0,str(HERE.parent / "PracticeQA"))
from scene_layout import all_floors

VENUES = ("cafe","hall","parcel","shop","ridge")
# Walkable test viewpoints, x/z in metres. Never written to a scene or camera.
VIEWS = {
    (9,11):(3.8,-20.7), (6,9):(3.6,-13.4), (6,14):(5.25,-14.36),
    (9,14):(5.12,-15.68), (13,14):(1.1,-19.1), (7,8):(-4.74,-19.2),
    (14,15):(0,-21.65), (10,13):(-3.73,-22.65), (9,15):(5.1,-16.76)
}


@dataclass(frozen=True)
class Body:
    slot: int
    x: float
    z: float
    dx: float
    dz: float

    def point(self,h):
        return self.x,h,self.z

    def heights(self):
        return (1.08,1.18,1.34) if self.slot>12 else (1.47,1.62,1.78)


def clearance(view,record):
    cx,cz,w,d,c,s = record["rect"]
    x,z = view[0]-cx,view[1]-cz
    return math.hypot(max(0,abs(x*c+z*s)-w),max(0,abs(-x*s+z*c)-d))


def bench(seats,slot):
    x,y,z,u,v = seats[slot-13]
    assert .46 < y < .56
    return Body(slot,x,z,u-x,v-z)


def actor(lanes,seats,slot,other):
    if slot>12:
        return bench(seats,slot)
    (x,z),(u,v) = lanes[slot-3]
    if slot in (7,8,11):
        assert (x,z)==(u,v)
        cx,cz=lanes[other-3][0] if slot!=11 else (3.05,-20.8)
        return Body(slot,x,z,cx-x,cz-z)
    if slot==10 or (slot==9 and other!=11):
        x,z,u,v=u,v,x,z
    # Trail passer-by walking north, alongside the bench.
    t=.56 if slot==9 and other==15 else 1.
    return Body(slot,x+t*(u-x),z+t*(v-z),u-x,v-z)


@cache
def stations():
    floors=all_floors(PROJECT)
    sheet=(SCRIPTS/"SmallTalk/SmallTalkLines.cs").read_text()
    lines=re.findall(r'new\((\d+),(\d+),([.0-9]+)f, new Reply\("ambient_(\w+?)_',sheet)
    seats=(SCRIPTS/"Places/VenueSeats.cs").read_text().split("// Only features")[0]
    source=(SCRIPTS/"ScenarioRoutine.Crowd.cs").read_text()
    assert "witnesses[2 + role] = walker;" in source and "Floor(3.05f,-20.8f)" in source
    found={}
    for first,second,radius,place in lines:
        venue=VENUES.index(place)
        floor=floors[venue]
        group=seats.split("case "+str(venue)+":")[1].split("};")[0]
        benches=[tuple(float(x.strip().rstrip('f')) for x in row.split(","))
                 for row in re.findall(r'Seat\((.*?), "',group)]
        slots=tuple(sorted((int(first),int(second))))
        assert set(slots).isdisjoint((0,1,2,5,12))
        a,b=(actor(floor["lanes"],benches,slot,partner) for slot,partner in (slots,slots[::-1]))
        assert .6<=math.dist(a.point(1.65),b.point(1.65))<=float(radius)
        eye=VIEWS[slots]
        margin=min(clearance(eye,r) for r in floor["items"])
        assert margin>.28,(venue,slots,eye,margin)
        found[(venue,*slots)]=(venue,len(benches),a,b,eye)
    assert set(v[0] for v in found.values())==set(range(5))
    return tuple(found.values())


def fixture_rows():
    def coords(person):
        return ",".join([str(person.slot)]+[f"{x:.5f}f" for x in (person.x,person.z,person.dx,person.dz)])
    return ",\n".join(
        f"new({id},{n},new({coords(a)}),new({coords(b)}),{x}f,{z}f)"
        for id,n,a,b,(x,z) in stations())


def moving_lanes():
    source=(SCRIPTS/"ScenarioRoutine.Crowd.cs").read_text()
    for fragment in ("Between(.73f, 1.05f) * room.Visit.activity, Between(1.5f, 3.2f)",
                     "walker.turn = crowd.Next(2) == 0", "Between(.05f, .68f)", "Between(0f, 6.28f)"):
        assert fragment in source
    rooms=all_floors(PROJECT)
    lanes=rooms[0]["lanes"][2:]
    assert all(room["lanes"][2:]==lanes for room in rooms)
    return ",\n".join(f"(new({x}f,0,{z}f),new({u}f,0,{v}f))" for (x,z),(u,v) in lanes)


def reimport():
    sys.path.insert(0,str(HERE.parent / "VenueReview"))
    from layout import Scene
    from reimport import assemble
    from audit import Rays

    for id in range(5):
        scene=Scene(id)
        rays=Rays(list(assemble(scene)))
        count=0
        for room,_,a,b,(x,z) in stations():
            if room!=id:
                continue
            for i in a.heights():
                f,objects=rays.test(a.point(i),[b.point(j) for j in b.heights()])
                assert not f,(scene.name,a.slot,b.slot,objects)
                count+=len(b.heights())
            for y in (1.18,1.65):
                ends=[body.point(j) for body in (a,b) for j in body.heights()]
                f,objects=rays.test((x,y,z),ends)
                assert not f,(scene.name,a.slot,b.slot,x,z,objects)
                count+=len(ends)
        print(f"PASS {scene.name} • {count} unobstructed partner and observer probes",flush=True)


if __name__=="__main__":
    reimport()
