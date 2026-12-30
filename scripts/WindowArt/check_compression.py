"""Optional independent codec round trips. Do not copy codec binaries into Unity."""

import numpy as np
from check import NAMES, composite, dilate, read_layers


def encode(rgba, codec, alpha):
    import texture2ddecoder as decoder

    h, w, _ = rgba.shape
    if alpha:
        rgba = dilate(rgba)
    if codec == "BC7":
        import ispc_texcomp as ispc
        surface = ispc.RGBASurface(rgba.tobytes(), w, h)
        preset = ispc.BC7EncSettings.from_profile("alpha_slow" if alpha else "slow")
        data = ispc.compress_blocks_bc7(surface, preset)
        bgra = decoder.decode_bc7(data, w, h)
    else:
        import astc_encoder as astc
        settings = astc.ASTCConfig(astc.ASTCProfile.LDR, 4, 4, quality=astc.ASTCQualityPreset.THOROUGH)
        context = astc.ASTCContext(settings, threads=2)
        source = astc.ASTCImage(astc.ASTCType.U8, w, h, data=rgba.tobytes())
        data = context.compress(source, astc.ASTCSwizzle())
        bgra = decoder.decode_astc(data, w, h, 4, 4)
    assert len(data) == w*h
    return np.frombuffer(bgra, np.uint8).reshape(h, w, 4)[..., (2, 1, 0, 3)]


def run():
    for name in NAMES:
        _, images = read_layers(name)
        expected = composite(images).astype(np.float32)
        mask = images[1][..., 3]
        edge = (mask > 0) & (mask < 255)
        for codec in ("BC7", "ASTC"):
            decoded = [encode(image, codec, i == 1) for i, image in enumerate(images)]
            actual = composite(decoded)
            difference = abs(expected - actual)
            rms = np.sqrt((difference**2).mean())
            p999 = np.percentile(difference, 99.9)
            edge99 = np.percentile(difference[edge], 99)
            print(f"{name} {codec}  RMS {rms:.3f}  P99.9 {p999:.1f}  silhouette P99 {edge99:.1f}")
            assert rms < 3.5 and p999 < 35 and edge99 < 45
    blocks = sum(((1024 >> i) + 3)//4 * ((max(512 >> i, 1) + 3)//4) for i in range(11))
    print(f"Five opaque/alpha pairs including mips at 16 bytes per 4×4 block = {10*16*blocks/2**20:.3f} MiB")


if __name__ == "__main__":
    run()
