"""Optional CPU proof from the reimported FBX, with neutral stand-ins for the two mounts."""
from math import radians, tan
import shutil

import bpy
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from hardware import ASSETS, TMP, HINGE, CONTACT
from inspect_model import read_model
from geometry import Design, Y, vec, unit, rotation, OAK, ENAMEL
from preview import Preview


def render(tri, bench, after, width=720):
    d = Design("Workshop", 0, sun=(-.42, .75, -.51))
    if bench:
        parts = ["Pin bed", "Ridge bracket"]
        turn, pivot = rotation(pitch=0 if after else 76), HINGE
        eye, target, fov = (.205, .39, -.484), (0, .083, 0), 49
        d.box((0, -.025, 0), (2, .05, 2), "bd936b", OAK)
    else:
        parts = ["Contact case", "Contact arm"]
        if not after:
            parts.append("Pilot strip")
        turn, pivot = rotation(roll=-42 if after else 0), CONTACT
        eye, target, fov = (-.26, .121, -.682), (0, 0, -.04), 48
        d.box((0, 0, .035), (.065, .95, .07), "d29535", ENAMEL)
        d.box((0, 0, .34), (3, 3, .05), "526167")
    for face in d.faces:
        face.color = np.tile(face.base, (4, 1))
        face.light = np.zeros((4, 2))
    axes = vec([bpy.context.scene.objects["Survey "+key].location for key in ("East", "Sky", "North")])
    for name in parts:
        obj = bpy.context.scene.objects[name]
        mesh = obj.data
        colors = vec([c.color_srgb for c in mesh.color_attributes["Tint"].data])
        normals = vec([obj.matrix_world.to_3x3() @ v.vector for v in mesh.corner_normals]) @ axes.T
        uv = vec([v.uv for v in mesh.uv_layers["Finish"].data])
        for poly, pts in zip(mesh.polygons, tri[name]):
            # The exported FBX is right-handed. Restore the design's winding.
            ids = list(reversed(poly.loop_indices))
            ns = normals[ids]
            if name == parts[1]:
                pts = pts @ turn.T + pivot
                ns = ns @ turn.T
            d.face(pts[::-1], "ffffff", round(colors[ids[0], 3]*16), uv[ids], ns)
            d.faces[-1].color = colors[ids, :3]
            d.faces[-1].light = np.zeros((3, 2))

    camera = Preview(d, TMP)
    h, w = width*9//8, width*2
    forward = unit(vec(target)-vec(eye))
    right = unit(np.cross(Y, forward))
    up = np.cross(forward, right)
    pixels = np.empty((h, w, 3), np.uint8)
    for row in range(0, h, 32):
        y, x = np.mgrid[row:min(row+32, h), :w]
        u, v = (x+.5)*2/w-1, (h-2*y-1)/w
        rays = unit(vec(forward + tan(radians(fov/2))*(u[..., None]*right + v[..., None]*up)))
        pixels[row:row+32] = camera.pixels(vec(eye), rays.reshape(-1, 3)).reshape(len(y), w, 3)
    return Image.fromarray(pixels).resize((width, h//2), Image.Resampling.LANCZOS)


if __name__ == "__main__":
    triangles = read_model()
    shutil.copyfile(ASSETS/"Resources/Places/Surface Grain.png", TMP/"Surface Grain.png")
    for name in ("Print", "Bounce"):
        Image.new("RGB", (2, 2), "white").save(TMP/f"Workshop {name}.png")
    sheet = Image.new("RGB", (1448, 946), "#142331")
    draw = ImageDraw.Draw(sheet)
    draw.text((18, 13), "PULSE   /   Fabrication Workshop", font=ImageFont.load_default(size=22), fill="#b8f1e2")
    draw.text((1430, 25), "OFFLINE FBX PROOF   /   Simulated mounts and lighting", anchor="rm",
              font=ImageFont.load_default(size=16), fill="#e5edf2")
    for i, label in enumerate(("North Ridge bracket raised", "Seated on round and relieved pins",
                               "Guard upright before onset", "Contact open and pilot extinguished")):
        x, y = i%2*728, 48+i//2*449
        sheet.paste(render(triangles, i<2, bool(i%2)), (x, y))
        draw.text((x+17, y+416), label, font=ImageFont.load_default(size=18), fill="#feedd6")
    sheet.save(TMP/"Workshop-Offline.jpg", quality=93, subsampling=0)
    print(TMP/"Workshop-Offline.jpg")
