"""Copy the five complete Cycles plate pairs and link the Unity materials."""

import json
from pathlib import Path
import re
import shutil
import uuid

from PIL import Image

from interior import ASSETS, EXPORT, PLACES, SCENES, WORK

CODE = ASSETS / "Scripts/WindowArt"
SHADER = EXPORT / "VenueWindow.shader"


def meta(path, source):
    """Preserve any existing Unity GUID or importer customization on re-export."""
    metadata = Path(str(path) + ".meta")
    if not metadata.exists():
        key = "https://github.com/pradyunvishu-design/VR_TSA/Practice/" + str(path.relative_to(ASSETS))
        identity = uuid.uuid5(uuid.NAMESPACE_URL, key).hex
        metadata.write_text(re.sub(r"(?m)^guid: [\da-f]{32}", "guid: " + identity, source, count=1))
    return re.search(r"(?m)^guid: ([\da-f]{32})", metadata.read_text())[1]


def components():
    EXPORT.mkdir(parents=True, exist_ok=True)
    folder = (ASSETS / "Resources/Places.meta").read_text()
    for path in (CODE, EXPORT):
        meta(path, folder)
    meta(CODE / "WindowViews.cs", (ASSETS / "Scripts/Places/VenueSeats.cs.meta").read_text())
    return meta(SHADER, (PLACES / "VenueSurface.shader.meta").read_text())


def check_layer(name, role):
    with Image.open(WORK / f"{name} {role}.png") as image:
        assert image.size == (1024, 512)
        assert image.mode == ("RGB" if role == "Room" else "RGBA")
        if role == "Detail":
            assert image.getextrema()[3] == (0, 255)
        image.load()


def layer(name, role):
    file = f"{name} {role}.png"
    path = EXPORT / file
    shutil.copyfile(WORK / file, path)
    # Inherit trilinear filtering, clamp, offline BC7 and ASTC 4×4, and the uncompressed fallback.
    settings = (PLACES / "Switchback Bounce.png.meta").read_text()
    settings = settings.replace("sRGBTexture: 0", "sRGBTexture: 1")
    settings = settings.replace("maxTextureSize: 2048", "maxTextureSize: 1024")
    if role == "Detail":
        settings = settings.replace("alphaIsTransparency: 0", "alphaIsTransparency: 1")
    return meta(path, settings)


def measurements(name):
    measure = json.loads((WORK / f"{name}.json").read_text())
    assert name == measure["venue"]
    front, back = measure["virtual_depth"]
    floor, full = measure["ground_anchors"]
    assert 0 < front < back <= .06 and 0 < floor < full - .1 and full < .72
    return front, back, floor, full


def install(name, shader, depth):
    front, back, floor, full = depth
    textures = {"_MainTex": layer(name, "Room"), "_Front": layer(name, "Detail")}
    # Use only the header and footer of a current Unity 6 material.
    template = (PLACES / "Switchback Finish.mat").read_text()
    body = template.split("    m_TexEnvs:")[0].replace("Switchback Finish", name)
    body = re.sub(r"(?<=m_Shader: \{fileID: 4800000, guid: )[\da-f]{32}", shader, body)
    body += "    m_TexEnvs:\n"
    for key, guid in textures.items():
        body += f"    - {key}:\n"
        body += f"        m_Texture: {{fileID: 2800000, guid: {guid}, type: 3}}\n"
        body += "        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n"
    body += "    m_Ints: []\n    m_Floats:\n    - _Parallax: 1\n    m_Colors:\n"
    body += f"    - _Depth: {{r: {front}, g: {back}, b: {floor}, a: {full}}}\n"
    body += template[template.index("  m_BuildTextureStacks:"):]
    path = EXPORT / (name + ".mat")
    path.write_text(body)
    meta(path, (PLACES / "Switchback Finish.mat.meta").read_text())
    print("Installed", name, "with measured foreground and floor", front, floor, full)


if __name__ == "__main__":
    # Validate the entire set before changing anything under Assets.
    prepared = {scene: measurements(scene) for scene in SCENES}
    for scene in SCENES:
        for layer_name in ("Room", "Detail"):
            check_layer(scene, layer_name)
    guid = components()
    for scene in SCENES:
        install(scene, guid, prepared[scene])
