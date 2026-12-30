"""Read-only offline tests for the shared venue, gallery and station daylight atlas settings.

The optional --encode check uses independent codecs to estimate quality on the original
PNG and mip levels. Nothing is sent to Unity, saved into Assets or downloaded at runtime.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image
import yaml

RESOURCES = Path(__file__).resolve().parents[2] / "New Unity Project/Assets/Practice/Resources"
PACKS = ("Places", "GalleryArt", "ExhibitArt")


def daylight():
    for pack, count in zip(PACKS, (5, 1, 1)):
        atlases = sorted((RESOURCES / pack).glob("* Bounce.png"))
        assert len(atlases) == count, pack
        yield from atlases


def mip_sizes(size):
    while size:
        yield size
        size //= 2


def check_settings(atlas, size):
    meta = yaml.safe_load(Path(str(atlas) + ".meta").read_text())
    importer = meta["TextureImporter"]
    assert importer["mipmaps"]["enableMipMap"] and not importer["mipmaps"]["sRGBTexture"]
    assert not importer["isReadable"]
    assert importer["textureSettings"]["wrapU"] == importer["textureSettings"]["wrapV"] == 1
    platforms = {row["buildTarget"]: row for row in importer["platformSettings"]}
    for key, code in (("Standalone", 25), ("Android", 48)):
        p = platforms[key]
        assert p["overridden"] and p["textureFormat"] == code, (atlas.name, key)
        assert p["textureCompression"] == 2 and p["compressionQuality"] >= 90
        assert not p["crunchedCompression"] and p["maxTextureSize"] >= size
    default = platforms["DefaultTexturePlatform"]
    assert default["textureFormat"] == -1 and default["textureCompression"] == 0
    assert not platforms["WebGL"]["overridden"]
    material = atlas.with_name(atlas.name.replace(" Bounce.png", " Finish.mat")).read_text()
    slot = material.split("- _Bounce:", 1)[1].splitlines()[1]
    assert meta["guid"] in slot


def encode(image, codec):
    import texture2ddecoder as decoder

    w, h = image.size
    if codec == "BC7":
        import ispc_texcomp as ispc
        surface = ispc.RGBASurface(image.tobytes(), w, h)
        data = ispc.compress_blocks_bc7(surface, ispc.BC7EncSettings.from_profile("slow"))
        bgra = decoder.decode_bc7(data, w, h)
    else:
        import astc_encoder as astc
        settings = astc.ASTCConfig(astc.ASTCProfile.LDR, 4, 4, quality=astc.ASTCQualityPreset.THOROUGH)
        context = astc.ASTCContext(settings, threads=2)
        source = astc.ASTCImage(astc.ASTCType.U8, w, h, data=image.tobytes())
        data = context.compress(source, astc.ASTCSwizzle())
        bgra = decoder.decode_astc(data, w, h, 4, 4)
    assert len(data) == w*h
    # texture2ddecoder returns BGRA. The bake has no normal or alpha data.
    return np.frombuffer(bgra, np.uint8).reshape(h, w, 4)[:, :, 2::-1]


def chart_mask(atlas, size):
    import bpy
    # Each rectangular chart was packed from a quad with an outer gutter. Recover
    # UV2 coverage from the actual FBX batches to measure chart faces separately.
    key = atlas.stem.removesuffix(" Bounce")
    files = sorted(atlas.parent.glob("*.fbx")) if key == "Exhibit" else [atlas.with_name(key + ".fbx")]
    mask = np.zeros((size, size), bool)
    for model in files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(model))
        for obj in bpy.data.objects:
            if obj.type != "MESH":
                continue
            mesh = obj.data
            uv = np.empty((len(mesh.loops), 2), np.float32)
            mesh.uv_layers["Irradiance"].data.foreach_get("uv", uv.ravel())
            uv = uv.reshape(-1, 3, 2)
            used = uv[uv[:, 0, 0] > 0]
            bounds = np.rint(used * size - .5).astype(int)
            for (x, y), (u, v) in zip(bounds.min(axis=1), bounds.max(axis=1)):
                assert 0 <= x <= u < size and 0 <= y <= v < size
                mask[size-v-1:size-y, x:u+1] = True
    assert mask.any()
    return mask


def compare(original, mask, codec):
    # Each 4x4 block is encoded whether its texels are active or chart padding.
    levels = np.zeros(256, np.int64)
    edge = np.zeros(256, np.int64)
    worst = (0, 0, 0, 0)
    face = np.zeros(256, np.int64)
    peak = (0, 0, 0)
    image = original.convert("RGBA")
    for size in mip_sizes(original.width):
        if size < 4:
            break  # Unity chooses how to pad the smallest blocks.
        if image.width != size:
            image = image.resize((size, size), Image.Resampling.BOX)
        source = np.asarray(image, dtype=np.int16)[:, :, :3]
        error = np.abs(source - encode(image, codec))
        levels += np.bincount(error.ravel(), minlength=256)
        if size == original.width:
            face += np.bincount(error[mask].ravel(), minlength=256)
            position = np.unravel_index((error.max(axis=2)*mask).argmax(), mask.shape)
            peak = (int(error[position].max()), int(position[1]), int(position[0]))
        # Report steep shadow edges separately so blank pixels cannot mask damage.
        luminance = source.mean(axis=2)
        changes = np.maximum(np.abs(np.diff(luminance, axis=1, prepend=luminance[:, :1])),
                             np.abs(np.diff(luminance, axis=0, prepend=luminance[:1, :])))
        edge += np.bincount(error[changes > 12].ravel(), minlength=256)
        best = np.unravel_index(error.argmax(), error.shape)
        worst = max(worst, (int(error[best]), size, int(best[1]), int(best[0])))
    rms = np.sqrt(np.average(np.arange(256)**2, weights=levels))
    chart_rms = np.sqrt(np.average(np.arange(256)**2, weights=face))
    p999 = int(np.searchsorted(levels.cumsum(), levels.sum()*.999))
    edge99 = int(np.searchsorted(edge.cumsum(), edge.sum()*.99))
    print(f"  {codec} RMS {rms:.3f}  P99.9 {p999}  steep edges P99 {edge99}  "
          f"max {worst[0]} at {worst[1]}² ({worst[2]}, {worst[3]})   "
          f"mapped L0 RMS {chart_rms:.3f} max {peak[0]} at ({peak[1]}, {peak[2]})", flush=True)
    assert rms < 1 and p999 <= 4 and edge99 <= 5 and chart_rms < 1, (codec, worst)


def run(test_quality):
    pixels = blocks = 0
    for atlas in daylight():
        with Image.open(atlas) as image:
            size = image.width
            assert image.height == size and size in (1024, 2048) and image.mode == "RGB"
            pixels += sum(s*s for s in mip_sizes(size))
            blocks += sum(max(1, s//4)**2 for s in mip_sizes(size))
            print(f"{atlas.stem} {size}²", flush=True)
            check_settings(atlas, size)
            if test_quality:
                mask = chart_mask(atlas, size)
                for codec in ("BC7", "ASTC"):
                    compare(image, mask, codec)
    print(f"All daylight atlases with mips, MiB · RGB24 {3*pixels/2**20:.2f}   "
          f"RGBA32 {4*pixels/2**20:.2f}   BC7 or ASTC 4x4 {16*blocks/2**20:.2f}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--encode", action="store_true", help="Also run the offline codec quality tests")
    run(parser.parse_args().encode)
