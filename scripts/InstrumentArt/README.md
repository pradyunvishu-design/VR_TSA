# PULSE field equipment

This practice pack contains 17 original, measured FBX models for the built-in Unity render pipeline. The [Blender master](FieldKit.blend) includes the assembled review scene, pivoted moving parts, studio lights, and the packed print atlas. See the [review and source register](../../Design/PracticeDevelopment/Immersive/FieldKit/Review.md) for the design rationale, evidence and clinical limits.

## Runtime

Use [FieldInstrument.cs](../../New%20Unity%20Project/Assets/Practice/Scripts/FieldKit/FieldInstrument.cs) in the `First180.Practice` namespace. The adapter has no input loop, medical rules, real phone access, haptics or colliders.

- Call `FieldInstrument.Mount(tool)` after the tool has its action ID. It returns the same child on a repeat call. On successful load it hides only the stock “Equipment model” and “Tool body” meshes. Original colliders and the gameplay transform stay in place. When the visual is destroyed, the renderers it hid are restored.
- The adapter returns null for unknown actions and missing or malformed model assets. Keep interaction code independent of that return value. `FieldInstrument.ValidatePack(out string problem)` checks the resource manifest, material, pivots and mesh groups without instantiating scene objects. The first failure names its model.
- Pass the existing grab state into `SetHeld(bool)`. At rest the model floor is 83 mm below the existing tool transform. In hand the grip aligns to its origin. Use `GripPoint` and `ContactPoint` for position. The injector tip points along the tool's local +Z. A held phone or paper pad faces the user. `SetCallActive(bool)` changes only the simulated display.
- The injector exposes `CapGrip`, `SetCapPull(float metres)` for a partial axial pull up to .09 m, and `SetCapRemoved(bool)` to hide or replace the cap. `SetGuardExtended(true)` advances the solid orange end and its contact marker 16 mm. The adapter does not decide when an activation occurred.
- `ResetVisual()` returns the item to its stowed pose, closes either lid, restores the cap, retracts the guard, clears the call display and resets windlass and wrap fit. Physical input and a seated or single-control equivalent can drive the same setters.

## Case and anatomy

`FieldInstrument.Create("kit", parent)` creates a case with its base on the parent's XZ plane at local zero. The user faces the case from −Z. Leave clearance behind the case. The hinge is on the +Z edge. `LidGrip` follows the orange handle, `LidPivot` locates the axis, and `SetOpen(fraction)` travels from closed to 104° around +X. The same methods work on `preserve`.

`Slot(0)` through `Slot(5)` return transforms for existing tool pivots in two rows. Each row runs left to right. The front row is first. X centers are −.202, 0 and +.202 m. Z centers are −.094 and +.094 m. The pivot is .114 m above the base, placing the art on the .031 m deck. Parent tools at local identity **before** their return poses are captured, or explicitly update gameplay's home poses. Keep individual pickup targets inside their slots. The large recovery container and winter layers sit separately. The lid and pockets are visual surfaces. The caller decides how to expose a handle and its accessible equivalent without delaying urgent aid.

Use `FieldInstrument.Create("tourniquet_applied", parent)` or `"pressure_applied"` on an arm-centered socket. Local +Y follows the limb toward the shoulder. The hardware faces local −Z. One possible alignment is `Quaternion.LookRotation(-outward, towardShoulder)` with orthogonal nonzero axes. Keep the socket at unit world scale. Pass **radius in metres** to `FitArm` with a clamp of .025–.120 m. The fabric changes radius while rigid hardware retains its dimensions. The default radius is .046 m. The simulation owns wound-relative placement and safeguards against joint placement.

For both tourniquet models, `Windlass` is the control pivot. `SetWindlass(totalTurns, locked)` lifts the rod clear of the clip during motion and seats it under the time tab when locked. The blank tab does not record a time. The caller must store that separately. No turn count or duration is a medical rule.

## Reproducing the artwork

Use a Python environment with Blender's `bpy` 5.3.1 module, NumPy and Pillow. The supplied FBXs, atlas and material need no Python in the game. Commands below run from the repository root. Replace `python` with the path to that environment. Blender operations use the current Python process only. The studio selects CPU rendering with two render threads.

```sh
python scripts/InstrumentArt/check.py --source
python scripts/InstrumentArt/build.py --preview
python scripts/InstrumentArt/preview.py trainer case
```

The preview commands write under ignored `tmp/instrument`. To deliberately regenerate repository outputs, preserve any hand-edited master first. The Python descriptions are the source for the FBXs. Changes made directly to the assembled Blender file must be carried back to the generator to survive regeneration.

```sh
python scripts/InstrumentArt/build.py
python scripts/InstrumentArt/preview.py --pack-only catalog
python scripts/InstrumentArt/check.py --source
python scripts/InstrumentArt/preview.py --publish --full catalog trainer case closed trauma windlass recovery winter tools hands
```

The exporter writes geometry in metres. `form.py` describes metric surfaces in millimetres with +Z up, and a one-metre basis on each FBX marks the intended Unity +X, +Y and +Z. The adapter rectifies axis conversion and file units at load. `printwork.py` authors the strokes, pictograms and textile patterns. UV0 addresses the shared 2048² sRGB print atlas. UV1 carries roughness and screen light. Runtime materials point to `EquipmentPrint.shader`. The exporter keeps existing Unity GUIDs. When a new asset needs importer defaults it reads the checkout's Unity metadata schema only.

The optional offline compiler and shader checks use the repository's [PracticeQA](../PracticeQA/README.md) tooling. They require locally available Unity reference assemblies and glslang. Unity Editor validation, controller testing, legibility and device performance remain separate checks.
