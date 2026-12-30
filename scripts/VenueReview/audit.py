"""Numeric clearance, mounting, seating-height sightlines and brightness checks on the reimports."""
from collections import Counter

import numpy as np

from layout import Scene, TMP
from reimport import assemble, unit
from views import Frame, FOV, tracer, cameras


class Rays:
    def __init__(self, pieces):
        self.parts = [x for x in pieces if x.mode in ("venue", "kit", "lit")]
        self.names = np.array([x.label for x in self.parts])
        self.parts_for_tri = np.repeat(np.arange(len(self.parts)), [len(x.data) for x in self.parts])
        self.geometry = np.concatenate([x.data[:, :, :3] for x in self.parts])
        self.bvh = tracer(self.geometry)
        self.lo, self.hi = self.geometry.min(1), self.geometry.max(1)

    def test(self, eye, targets):
        points = np.ascontiguousarray(np.atleast_2d(targets), dtype="f")
        start = np.broadcast_to(eye, points.shape).astype("f", copy=True, order="C")
        ray = points - start
        distance = np.linalg.norm(ray, axis=1)
        first = self.bvh.run(start, unit(ray), output=1)
        blocked = (first["primID"]>=0) & (first["tfar"] < distance-.00035)
        blockers = Counter(self.names[self.parts_for_tri[first["primID"][blocked]]])
        return float(blocked.mean()), blockers

    def support(self, k):
        # Sample the geometric bottom of each object and look for other supporting faces.
        part = self.parts[k]
        p = part.points
        at = np.unique(p[p[:, 1] < p[:, 1].min()+.0004], axis=0)
        if len(at)>1024:
            at = at[::int(np.ceil(len(at)/1024))]
        down = np.zeros_like(at)
        down[:, 1] = -1
        start = at - down*.025
        # Exclude the sampled mesh itself and start above contact, even if the bottoms are exactly flush.
        lo, hi = at.min(0)-(.001,.4,.001), start.max(0)+(.001,0,.001)
        possible = np.where((self.parts_for_tri!=k) & np.all(self.hi>=lo,1) & np.all(self.lo<=hi,1))[0]
        if len(possible)==0:
            return None
        hit = tracer(self.geometry[possible]).run(start, down, output=1)
        valid = hit["primID"]>=0
        if not valid.any():
            return None
        best = hit["tfar"][valid].argmin()
        return (float(hit["tfar"][valid][best]-.025),
                self.names[self.parts_for_tri[possible[hit["primID"][valid][best]]]])


def exposure(camera, eyes, target):
    width, height = 256, 144
    y,x = np.mgrid[:height, :width]
    forward = unit(np.array(target)-eyes)
    right = unit(np.cross([0,1,0],forward))
    up = np.cross(forward,right)
    dx = ((x+.5)*2-width)/width
    dy = (height-(y+.5)*2)/width
    f = np.tan(np.radians(FOV*.5))
    ray = unit(forward+(dx[:,:,None]*right+dy[:,:,None]*up)*f).astype("f").reshape(-1,3)
    color = camera.pixels(np.array(eyes,dtype="f"),ray)
    lum = color @ [.2126,.7152,.0722]
    return np.array([lum.mean(),(color.min(1)==255).mean()*100,(lum<10).mean()*100])


def panel(center, span):
    x,y = np.meshgrid(np.linspace(-.49,.49,80),np.linspace(-.49,.49,28))
    return np.array(center)+np.stack((x.ravel()*span[0],y.ravel()*span[1],x.ravel()*0),1)


def review(index):
    scene = Scene(index)
    pieces = list(assemble(scene))
    camera = Frame(scene,pieces)
    rays = Rays(pieces)
    print(scene.name, "retained renderers", len(scene.live), "sampled triangles", sum(len(x.data) for x in pieces))
    probes = [
        ("portal", "Return label", (5.5,0,-1.), (5.7,0,-9.15)),
        ("cart", "Equipment station label", (-4.9,0,-.96), (-4.9,0,-5.72)),
        ("south", "South response kit label", (-2.95,0,-15.64), (-2.95,0,-20.38))]
    for key, name, a, b in probes:
        target = scene.find(name).center
        for h in (1.18,1.65):
            north, blockers = rays.test(np.array(a)+(0,h,0),target)
            south, other = rays.test(np.array(b)+(0,h,0),target)
            print(" Centre ray", key, h, "north blocked", round(north), ",".join(blockers),
                  "south blocked", round(south), ",".join(other))
            assert north==1 and south==0, (key,h,blockers,other)
    for label, eye, target in cameras(index):
        if label in ("Arrival","Seated","Aisle","KitNorth","Centre"):
            values = exposure(camera,eye,target)
            print(" Exposure", label, "luma | white % | near black %", *np.round(values,2))
        if index==0 and label in ("Arrival","Seated","Service","Staging","Orders","Kit"):
            blocked, names = rays.test(eye, panel((-5.032,3.426,8.522),(6.596,1.558)))
            print(" Coffee sign",label, "%.1f"%(100*blocked), list(names.most_common(3)))
    for k,item in enumerate(rays.parts):
        if item.mode!="lit" or not item.texture:
            continue
        contact = rays.support(k)
        if contact and abs(contact[0]) > .002:
            mid = item.bounds.mean(0)
            print(" Base gap", item.label.split("(Clone)")[0].split("/")[-1], mid.round(3),
                "%+.1f mm"%(contact[0]*1000), contact[1].split("(Clone)")[0].split("/")[-1])
    if index==0:
        counter = next(x for x in pieces if x.label=="Bakery counter and pastry shelves")
        lower = counter.points[counter.points[:,1]<1.061]
        sill = next(x for x in pieces if x.label.endswith("/Observation sill"))
        print(" Bakery sill z clearance", "%.2f mm"%((lower[:,2].min()-sill.bounds[1,2])*1000))
        assert lower[:,2].min() > sill.bounds[1,2]+.019
    for piece in pieces:
        if piece.label.endswith("/kit/Body"):
            print(" Mounted kit bounds",piece.bounds.round(3).ravel())


if __name__=="__main__":
    TMP.mkdir(parents=True, exist_ok=True)
    for i in range(5):
        review(i)
