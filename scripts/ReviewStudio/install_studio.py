"""Install only the two verified models and the ReviewStudio material package."""
from pathlib import Path
import re
from shutil import copyfile
import uuid

from studio import ASSETS, CODE, OUT, ROOM, SCREEN, WORK
from export import guid

EXHIBIT = ASSETS/"Resources/ExhibitArt"
TEXTURE = EXHIBIT/"Exhibit Bounce.png"


def meta(path, template):
    """Reuse the approved import rules. Keep every existing local GUID."""
    target = Path(str(path)+".meta")
    if not target.exists():
        key = "https://github.com/pradyunvishu-design/VR_TSA/Practice/" + path.relative_to(ASSETS).as_posix()
        identifier = uuid.uuid5(uuid.NAMESPACE_URL, key).hex
        source = Path(str(template)+".meta").read_text()
        if path.suffix == ".png":
            source = source.replace("maxTextureSize: 2048", "maxTextureSize: 1024")
        target.write_text(re.sub(r"(?m)^guid: [a-f0-9]{32}", "guid: "+identifier, source, count=1))
    return guid(path)


def install():
    assert (CODE/"ReviewStudio.cs").is_file()
    OUT.mkdir(parents=True, exist_ok=True)
    meta(OUT, EXHIBIT)
    meta(CODE, ASSETS/"Scripts/ExhibitArt")
    meta(CODE/"ReviewStudio.cs", ASSETS/"Scripts/ExhibitArt/ExhibitDesign.cs")

    for name in (ROOM, SCREEN):
        file = name+".fbx"
        copyfile(WORK/file, OUT/file)
        meta(OUT/file, EXHIBIT/"ProgressConsole.fbx")

    source = EXHIBIT/"Exhibit Finish.mat"
    text = source.read_text().replace("m_Name: Exhibit Finish", "m_Name: "+ROOM+" Finish")
    for layer in ("Print", "Bounce"):
        file = f"{ROOM} {layer}.png"
        copyfile(WORK/file, OUT/file)
        key = meta(OUT/file, TEXTURE)
        original = guid(EXHIBIT/f"Exhibit {layer}.png")
        assert original in text
        text = text.replace(original, key)
    material = OUT/(ROOM+" Finish.mat")
    material.write_text(text)
    meta(material, source)
