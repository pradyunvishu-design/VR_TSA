"""CPU-only art checks. These are approximations of venue surfaces, never Unity screenshots."""
from pathlib import Path
from math import tan, radians
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import map_coordinates

from geometry import vec, unit, Y, TMP, OUT
from baker import tracer
from printwork import typeface


def sample(tex, uv, repeat=True):
    xy = np.remainder(uv, 1) if repeat else np.clip(uv, 0, 1)
    indices = np.vstack(((1-xy[:, 1])*tex.shape[0]-.5, xy[:, 0]*tex.shape[1]-.5))
    return np.column_stack([map_coordinates(chan, indices, order=1, mode="nearest")
                            for chan in tex.transpose(2, 0, 1)]).astype(np.float32)/255


def texture(path):
    return np.asarray(Image.open(path))


class Preview:
    def __init__(self, design, directory=TMP):
        self.design = design
        self.grain = texture(directory/"Surface Grain.png")
        self.print = texture(directory/(design.name+" Print.png"))
        self.bounce = texture(directory/(design.name+" Bounce.png"))
        triangles, faces = design.triangles()
        self.rays = tracer(triangles)
        self.kind = np.asarray([face.finish for face, _ in faces], np.int32)
        self.geometry = vec([np.column_stack((face.normals, face.uv, face.light, face.color))[[0,k,k+1]]
                            for face, k in faces])
        glass = [f.pts[[0, k, k+1]] for f in design.faces if f.piece.startswith("Glass ")
                 for k in range(1, len(f.pts)-1)]
        self.glass = tracer(vec(glass)) if glass else None

    def pixels(self, origin, directions):
        starts = np.broadcast_to(origin, directions.shape).copy()
        hit = self.rays.run(starts, directions, output=1)
        # As in Unity, a back-facing opaque polygon cannot hide the surface behind it.
        for _ in range(6):
            hidden = (hit["primID"] >= 0) & (np.sum(hit["Ng"]*directions, axis=1) > 0)
            if not hidden.any():
                break
            base = hit["tfar"][hidden]+.0001
            retry = self.rays.run(starts[hidden]+base[:, None]*directions[hidden], directions[hidden], output=1)
            for key in ("primID", "Ng", "u", "v"):
                hit[key][hidden] = retry[key]
            hit["tfar"][hidden] = base + retry["tfar"]
        keep = hit["primID"] >= 0
        color = vec((.87, .91, .94)) - np.clip(directions[:, 1:2], 0, 1)*vec((.39, .21, .08))
        index = hit["primID"][keep]
        u, v = hit["u"][keep], hit["v"][keep]
        weights = np.column_stack((1-u-v, u, v))
        final = np.einsum("ijk,ij->ik", self.geometry[index], weights)
        normal = unit(final[:, :3])
        uv, light, c = final[:, 3:5], final[:, 5:7], final[:, 7:10].copy()
        finish = self.kind[index]
        grain = sample(self.grain, uv)-.5
        for i, channel in ((1, 0), (2, 1), (3, 3), (4, 2), (5, 0), (6, 2)):
            match = finish == i
            c[match] *= 1+grain[match, channel:channel+1]*(.35 if i == 5 else 1)
        for i, tile, offset, channel in ((11, (2.13, .21), .38197, 0), (12, (.32, .16), .5, 2)):
            match = finish == i
            cell = uv[match]/vec(tile)
            cell[:, 0] += np.floor(cell[:, 1])*offset
            joint = np.min((.5-np.abs(np.remainder(cell, 1)-.5))*vec(tile), axis=1, keepdims=True)
            contrast = np.remainder(np.floor(cell)@vec((.71429, .42857)), 1)[:, None]-.5
            c[match] *= (1+grain[match, channel:channel+1]+.12*contrast) * (1-.22*(joint<.003))
        match = finish == 13
        slab = uv[match]
        joint = np.min((.5-np.abs(np.remainder(slab, 1)-.5)),axis=1,keepdims=True)
        c[match] *= (1+grain[match,1:2]*.72 + grain[match,2:3]*.63)*(1-.21*(joint<.0019))
        match = finish == 14
        rib = np.abs(np.remainder(uv[match, :1]*6,1)-.5)
        c[match] *= 1+grain[match,2:3]*.66 + .096*(rib<.095) - .18*((rib>.096)&(rib<.156))
        letter_snow = finish == 15
        if letter_snow.any():
            snow = sample(self.grain,uv[letter_snow]*vec((39.5,39.5)))[:,2:3]-.5
            c[letter_snow]*=1+snow*.86
        lettering = (finish == 8) | (finish == 9) | letter_snow
        if lettering.any():
            c[lettering] *= sample(self.print, uv[lettering], False)
        mapped = light[:, 0] > 0
        if mapped.any():
            c[mapped] *= 1.5*sample(self.bounce, light[mapped], False)
        eye = -directions[keep]
        incidence = np.sum(normal*eye, axis=1, keepdims=True)
        refl = normal*incidence*2 - eye
        rim = np.maximum(0, 1-incidence)**3
        sun = np.clip(refl@self.design.sun, 0, 1)[:, None]**46
        sky = np.clip((refl[:, 1:2]+.18)/.83, 0, 1)
        shine = vec([0, .055, .09, 0, .17, .38, 0, .20, .025, 0, 0, .08, .22, .13, .21, .115])[finish, None]
        c += shine*(rim*(.16+.42*sky)+.07*sky+.7*sun)
        distance = hit["tfar"][keep, None]
        fog = np.exp(-(distance*getattr(self.design,"fog_density",.007))**2)
        color[keep] = c*fog + getattr(self.design,"fog_color",vec((.66, .76, .81)))*(1-fog)
        if self.glass:
            pane = self.glass.run(starts, directions, output=1)
            visible = (pane["primID"] >= 0) & (pane["tfar"] < hit["tfar"])
            n = unit(pane["Ng"][visible])
            eye = directions[visible]
            incidence = np.sum(n*eye, axis=1, keepdims=True)
            rim = np.maximum(0, 1-np.abs(incidence))**4
            alpha = .075 + .24*rim
            sky = np.clip((eye[:, 1:2]-2*n[:, 1:2]*incidence+.3)/.9, 0, 1)
            color[visible] = color[visible]*(1-alpha)+alpha*(vec((.33, .48, .48))+sky*vec((.53, .45, .52)))
        return np.uint8(np.clip(color*255+.5, 0, 255))

    def render(self, label, eye, target, fov=79, width=1280, aa=1, folder=TMP):
        fwd = unit(vec(target)-vec(eye))
        right = unit(np.cross(Y, fwd))
        up = np.cross(fwd, right)
        h, w = round(width*9/16)*aa, width*aa
        image = np.empty((h, w, 3), np.uint8)
        angle = tan(radians(fov*.5))
        for index in range(0, h, 36):
            y, x = np.mgrid[index:min(h,index+36), :w]
            dx, dy = ((x+.5)*2-w)*angle/w, (h-2*(y+.5))*angle/w
            directions = unit(vec(fwd + dx.reshape(-1, 1)*right + dy.reshape(-1, 1)*up))
            image[index:index+36] = self.pixels(vec(eye), directions).reshape(len(x), w, 3)
        pic = Image.fromarray(image)
        if aa > 1:
            pic = pic.resize((width, h//aa), Image.Resampling.LANCZOS)
        proof = Image.new("RGB", (width, pic.height+36), "#172325")
        proof.paste(pic, (0, 0))
        draw = ImageDraw.Draw(proof)
        font = typeface("sans", 13, 600)
        draw.text((16, pic.height+17), self.design.name.upper()+"   /   "+label.upper(),
                  fill="#efeadf", font=font, anchor="lm")
        draw.text((width-16, pic.height+17), "APPROXIMATE ART PREVIEW    •    NO UNITY CAPTURE",
                  fill="#badacf", font=font, anchor="rm")
        path = folder/(self.design.name+"-"+label+".png")
        proof.save(path)
        print(path)
