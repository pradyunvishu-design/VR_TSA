"""Validate Unity asset links and simulate the two-layer shader on measured gallery views."""

import argparse
from collections import Counter
from pathlib import Path
import re
import sys

import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, map_coordinates
import yaml

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/GalleryArt"))
from survey import ASSETS, Survey

PACK = ASSETS / "Resources/WindowArt"
RUNTIME = ASSETS / "Scripts/WindowArt"
WORK = ROOT / "tmp/places-windows"
NAMES = ("Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge")
SIZE = np.array((1024, 512))
METRES = np.array((2.12, 1.06))
SLOPE = np.array((.70, .35))
SETTINGS = ASSETS.parent.parent / "ProjectSettings/ProjectSettings.asset"
LINEAR = re.search(r"m_ActiveColorSpace: (\d+)", SETTINGS.read_text())[1] == "1"


def metadata(file):
    return yaml.safe_load(Path(str(file) + ".meta").read_text())


def package():
    files = [PACK, RUNTIME, RUNTIME / "WindowViews.cs", PACK / "VenueWindow.shader"]
    for name in NAMES:
        files.extend(PACK / (name + suffix) for suffix in (".mat", " Room.png", " Detail.png"))
    assert len(list(PACK.glob("*.png"))) == 10 and len(list(PACK.glob("*.mat"))) == 5
    identities = {metadata(path)["guid"] for path in files}
    assert len(identities) == len(files)
    counts = Counter()
    for file in ASSETS.parent.rglob("*.meta"):
        with file.open("rb") as stream:
            entry = re.search(rb"(?m)^guid: ([a-f0-9]{32})", stream.read(128))
            if entry and entry[1].decode() in identities:
                counts[entry[1].decode()] += 1
    assert counts == Counter(identities), "Duplicate or missing Unity GUID"
    source = (RUNTIME / "WindowViews.cs").read_text()
    assert [source.index(f'"{n}"') for n in NAMES] == sorted(source.index(f'"{n}"') for n in NAMES)
    assert "SetReducedMotion" in source and "GetPropertyBlock" in source and "SetPropertyBlock" in source
    shader = (PACK / "VenueWindow.shader").read_text()
    assert shader.count("tex2D(") == 2
    for part in ("UNITY_SETUP_INSTANCE_ID", "UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO",
                 "UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX", "float2(2.12, 1.06)", "float2(.70, .35)",
                 "max(1.45, -eye.z)", "* .92", "smoothstep(_Depth.z, _Depth.w", "saturate(_Parallax)"):
        assert part in shader, part
    runtime = re.sub(r"\s+", "", (ASSETS / "Scripts/LobbyConnections.cs").read_text())
    assert "newVector3(0,3.55f,-.268f)" in runtime and "newVector3(2.12f,1.06f,1)" in runtime
    print("Checked", len(files), "unique Unity metadata identities and the five gallery bindings")


def read_layers(name):
    path = PACK / (name + ".mat")
    mat = yaml.safe_load(path.read_text().split("--- !u!21 &2100000\n")[1])["Material"]
    assert mat["m_Name"] == name
    assert mat["m_Shader"]["guid"] == metadata(PACK / "VenueWindow.shader")["guid"]
    props = mat["m_SavedProperties"]
    assert props["m_Floats"] == [{"_Parallax": 1}]
    depth = [props["m_Colors"][0]["_Depth"][k] for k in "rgba"]
    assert 0 < depth[0] < depth[1] <= .06 and 0 < depth[2] < depth[3] - .1 and depth[3] < .72
    links = {key: data["m_Texture"]["guid"] for slot in props["m_TexEnvs"] for key, data in slot.items()}
    layers = []
    for field, role in (("_MainTex", "Room"), ("_Front", "Detail")):
        path = PACK / (name + " " + role + ".png")
        meta = metadata(path)
        assert links[field] == meta["guid"]
        imp = meta["TextureImporter"]
        assert imp["mipmaps"]["enableMipMap"] and imp["mipmaps"]["sRGBTexture"]
        assert not imp["isReadable"] and imp["alphaIsTransparency"] == int(role == "Detail")
        assert imp["textureSettings"]["wrapU"] == imp["textureSettings"]["wrapV"] == 1
        assert imp["textureSettings"]["filterMode"] == 2 and imp["textureSettings"]["aniso"] >= 4
        platform = {p["buildTarget"]: p for p in imp["platformSettings"]}
        for key, code in (("Standalone", 25), ("Android", 48)):
            override = platform[key]
            assert override["overridden"] and override["textureFormat"] == code
            assert override["maxTextureSize"] >= 1024 and override["compressionQuality"] >= 90
        assert not platform["DefaultTexturePlatform"]["textureCompression"]
        with Image.open(path) as image:
            assert image.size == tuple(SIZE)
            assert image.mode == ("RGB" if role == "Room" else "RGBA")
            layers.append(np.array(image.convert("RGBA")))
    coverage = layers[1][..., 3].mean() / 255
    assert .005 < coverage < .65
    return depth, layers


def eye_grid(gallery):
    # Floor samples exclude the original obstacles and the runtime entrances.
    x, z = np.mgrid[-11.5:11.501:.25, -7.5:15.501:.25]
    points = np.stack((x.ravel(), np.zeros(x.size), z.ravel()), axis=1)
    keep = np.linalg.norm(points[:, [0, 2]] - [0, 4], axis=1) <= 11.5
    for shape in gallery.solids + gallery.triggers:
        keep &= shape.gap(points) > gallery.radius
    heights = (.95, 1.2, 1.55, 1.75, 2.1)
    return np.vstack([points[keep] + (0, h, 0) for h in heights] + [gallery.eye.center])


def shift(eyes, motion=1):
    p = np.asarray(eyes, dtype=np.float32)
    slope = (p[..., :2] + [0, 1.85]) / np.maximum(1.45, -p[..., 2:])
    return slope / np.sqrt(1 + (slope / SLOPE)**2) * np.clip(motion, 0, 1) / METRES


def angles(bay, sample, depth):
    assert np.allclose(bay.size, [1, 1, 1])
    local = (sample - bay.at((0, 3.55, -.268))) @ bay.orientation
    # Sample the side reveals as well as through and beyond the normal trigger.
    x, up, z = np.meshgrid(np.array((-12., -3., -1.5, -.75, 0., .75, 1.5, 3., 12.)),
                           [-2.65, -1.85, -1.37], [-8., -2., -1.532, -.05, 0., .05])
    local = np.vstack((local, np.column_stack((x.ravel(), up.ravel(), z.ravel()))))
    assert np.all(shift(local, 0) == 0)
    eyes = [shift(local + [sign * .037, 0, 0]) for sign in (-1, 1)]
    drift = np.vstack(eyes)
    assert np.all(np.isfinite(drift))
    assert np.all(np.abs(drift) <= SLOPE / METRES)
    # Pixels in the original texture reserved past the most extreme projected edge.
    margin = ((.04 - np.abs(drift)*depth[1])*SIZE).min(axis=0)
    assert min(margin) > 10
    stereo = np.abs((eyes[0] - eyes[1])*SIZE*depth[1]).max()
    assert stereo < 1.1
    # The floor blend is monotone and cannot fold over itself at any lateral angle.
    max_warp = SLOPE[1] * (depth[1] - depth[0]) / METRES[1] * 1.5 / (depth[3] - depth[2])
    assert max_warp < .15
    print(f"  {len(drift):,} eye samples  min border {margin[0]:.2f} × {margin[1]:.2f} px  "
          f"max eye difference {stereo:.3f} px  max vertical warp {max_warp:.4f}")


def working_space(image):
    value = image.astype(np.float32) / 255
    if not LINEAR:
        return value
    rgb = value[..., :3]
    value[..., :3] = np.where(rgb <= .04045, rgb / 12.92, ((rgb + .055) / 1.055)**2.4)
    return value


def srgb(value):
    rgb = np.clip(value, 0, 1)
    pixels = np.where(rgb <= .0031308, 12.92*rgb, 1.055 * rgb**(1/2.4) - .055) if LINEAR else rgb
    return (pixels*255+.5).astype(np.uint8)


def composite(images):
    room, detail = map(working_space, images)
    alpha = detail[..., 3:4]
    return srgb(room[..., :3]*(1-alpha) + detail[..., :3]*alpha)


def dilate(rgba):
    """Approximate the importer's RGB dilation into transparent texels."""
    missing = rgba[..., 3] == 0
    source = distance_transform_edt(missing, return_indices=True, return_distances=False)
    rgba = rgba.copy()
    rgba[missing, :3] = rgba[source[0][missing], source[1][missing], :3]
    return rgba


def proof(images, depth, eye, motion):
    """CPU estimate of the portal content before foreshortening, outside Unity."""
    near, far, floor, full = depth
    drift = shift(eye, motion)
    y, x = np.mgrid[:512, :1024].astype(np.float32)
    uv = np.stack(((x + .5)/1024 - .5, .5 - (y + .5)/512), 2)*.92 + .5
    front = uv - drift * near
    t = np.clip((front[..., 1:] - floor)/(full - floor), 0, 1)
    behind = front - drift * (far - near) * t*t*(3-2*t)

    def sample(data, coords):
        indices = (511.5 - coords[..., 1]*512, coords[..., 0]*1024-.5)
        samples = [map_coordinates(channel, indices, order=1, mode="nearest")
                   for channel in np.moveaxis(data, 2, 0)]
        return np.stack(samples, axis=2)

    room, detail = map(working_space, images)
    nearest = sample(detail, front)
    alpha = nearest[..., 3:4]
    return srgb(nearest[..., :3] * alpha + sample(room[..., :3], behind) * (1 - alpha))


def verify_render(name, depth, images):
    target = WORK / (name + " Reference.png")
    full = composite(images)
    with Image.open(target) as image:
        reference = np.array(image)
    error = np.abs(reference.astype(np.float32) - full)
    print(f"  Still vs full render   MAE {error.mean():.3f} / 255   P99 {np.percentile(error,99):.1f}")
    assert error.mean() < 3 and np.percentile(error, 99) < 20
    folder = WORK / "Checks"
    folder.mkdir(exist_ok=True)
    images = (images[0], dilate(images[1]))
    for key, eye, motion in (("Still", (-4, -2.2, -1.5), 0),
                             ("Left", (-4, -2.2, -1.5), 1), ("Right", (4, -1.37, -1.5), 1)):
        pixels = proof(images, depth, eye, motion)
        if not motion:
            assert np.array_equal(pixels, proof(images, depth, (0, -1.85, -20), 1))
        Image.fromarray(pixels).save(folder / (name + " " + key + ".png"))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--proof", action="store_true", help="Compare against the Blender reference renders")
    args = parser.parse_args()
    print("Project color space", "Linear" if LINEAR else "Gamma")
    package()
    gallery = Survey()
    sample = eye_grid(gallery)
    for bay, name in zip(gallery.exhibits, NAMES):
        print(name)
        depths, images = read_layers(name)
        angles(bay, sample, depths)
        if args.proof:
            verify_render(name, depths, images)
