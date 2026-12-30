# PULSE · Seated access to the response case

The portable case now raises its contents as the lid opens on the ten scenario carts. The manual hinge, assisted toggle, 0.52 s travel, inventory, pickup sizes, treatment criteria and scoring keep their previous settings. The lobby demonstrator and cases delivered to the floor retain the flat layout.

[CaseAccessTray](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FieldKit/CaseAccessTray.cs) moves the six slot parents through the middle of the existing 104° arc. From 38% to 96% open, a smooth lift raises the front row 26 mm and the rear 104 mm. The rear tilts 13° toward the player. Each 169 × 116 mm shelf sits on a sliding support connected to the deck. A raised insert adds 12 small renderers sharing the cart mesh and finishes, 144 triangles, no colliders and no independent update loop. Closed inserts are inactive.

[ResponseKit](../../../../New%20Unity%20Project/Assets/Practice/Scripts/FieldKit/ResponseKit.cs) sends the same lid fraction for assisted and manual use. An unknown slot layout or missing cart finishes skips the lift. A borrowed item blocks closing until released. A fitted band stays with the patient. A failed delivery returns the closed case to its berth, ready to lift again.

## Offline findings

The earlier [stock study](../StockStudy/README.md) measured a flat case. The following tests supersede its case results. A pass requires a desktop ray and both controller rays to reach the same target from one feet position. The carts use raised hands at least 1.025 m above the floor. The test samples four eye heights in order, 1.04, 1.20, 1.65 and 1.82 m.

| Open case | Flat baseline | Training | Certification |
|---|---:|---:|---:|
| Lower two heights, six items on ten carts | 0/120 | 120/120 | 120/120 |
| Upper two heights | 120/120 | 120/120 | 120/120 |
| Lid handle | 40/40 | 40/40 | 40/40 |

A second test required **both lid positions and all six items from a single stance**. Across both modes and all carts, at least 11, 11, 25 and 25 of 45 sampled positions worked respectively. Sampling extended 0.316–0.90 m from the handle-side cart edge. With the case open, closed or away, every Certification fixed target (480/480) and label (320/320) retained a shared approach per state.

The 105 sampled hinge angles showed no conflicts between the six assemblies, shell and moving lid, allowing 0.1 mm deck contact. Open selection boxes remained at least 3.3 mm apart by axis bounds. The closest was 316 mm from the lid grip, outside the 140 mm direct grip radius.

On clear, level ground the unraised case gave 21, 35, 21 and 14 shared positions out of 49. Only 105/196 open-handle probes passed. Approach on the handle side, starting about 0.9 m from the case centre. The handle still has a 1.95 m ray limit. This local check assumes successful placement and clear space.

## Reproduce and verify

From the repository root with the existing offline .NET SDK and Blender Python environment, run

```sh
python3 -B scripts/CaseAccess/managed.py
OPENBLAS_NUM_THREADS=1 tmp/places-py/bin/python -B scripts/CaseAccess/check.py
```

The [managed checks](../../../../scripts/CaseAccess/Checks.cs) run production state changes using scene and physics doubles. The [geometry check](../../../../scripts/CaseAccess/check.py) reads room data and exported meshes. Both are offline estimates. Moving crowds, actual tracking, comfort, rendering and Unity physics still need in-player tests.

In Play mode, inspect `Location art / Response cart / Portable response case / Field instrument kit / Equipment pose / Retracting case insert`. Capture the open case and Inspector at seated height. Repeat on the south cart, pause mid-drag, release a borrowed tool, and compare the helper-delivered case. No Editor screenshot was produced during these checks.
