"""Compare the settled assisted proxy on both skin meshes, including reaction samples."""

import sys

sys.dont_write_bytecode = True
import numpy as np
from geometry import Diner, tilt
from probe import ADULTS
from profiles import PROFILES, contract, fit


def samples(actor, key):
    # CareReaction is the transition after the back set, before any abdominal set.
    for take in ("distress",) if key == "backblows" else ("distress", "careReaction"):
        for tick in range(actor.takes[take][1] + 1):
            yield take, tick, 0.0
            if tick % 8 == 0:
                yield take, tick, actor.reaction * (1 if key == "backblows" else -1)


def measure():
    contract()
    assert set(PROFILES) == set(ADULTS)
    count = 0
    for name in ADULTS:
        actor = Diner(name)
        for key, glove in actor.gloves.items():
            original = []
            fitted = []
            expected = (-4, 1, 18.9) if key == "backblows" else (-15, -34, 57)
            np.testing.assert_allclose(glove.tip * 1000, expected, atol=0.001)
            depth, pitch, yaw = fit(name, key)
            angles = tilt(pitch, yaw)
            for take, tick, pulse in samples(actor, key):
                centre, outward, axis = actor.sample(key, take, tick, pulse)
                for layer, body in enumerate(actor.layers()):
                    # Use the same continuous anatomical up for the depth comparison.
                    # The managed fixture checks the old camera-dependent roll separately.
                    before = glove.gap(body, centre, axis, outward)
                    after = glove.gap(body, centre - outward * depth, axis @ angles, outward)
                    assert -4.0 < after < 0.02, (name, key, take, tick, layer, pulse, before, after)
                    original.append(before)
                    fitted.append(after)
                    count += 1
            print(
                f"{name:8} {key:9}  {min(original):6.2f} to {max(original):6.2f} mm before   "
                f"{min(fitted):6.2f} to {max(fitted):6.2f} mm after",
                flush=True,
            )
    print("PASS", count, "assisted glove placements over two body levels")


if __name__ == "__main__":
    measure()
