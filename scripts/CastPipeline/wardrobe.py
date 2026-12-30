#!/usr/bin/env python3
"""Fit optional one-renderer garment sets to the actual exported PULSE bodies."""
import argparse
import sys
from pathlib import Path

sys.dont_write_bytecode = True

import bpy
from apron import cafe
from build import DEFAULT_OUTPUT, metas, select
from cloth import Panels, make_atlas
from footwear import boots
from outerwear import cold
from review import load
from rig import CAST
from tailoring import TRAIL_BOOTS, Fit, kinds_for
from workwear import work

GEAR_OUTPUT = DEFAULT_OUTPUT.parent / 'PulseWardrobe'
DRESS = {'Cold': cold, 'Work': work, 'Cafe': cafe}
WALKING = [name for name in CAST if kinds_for(name)]


def dress(name, args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm, meshes = load(args.assets / (name + '.fbx'))
    if 'WardrobeMask' not in meshes['Body_LOD0'].data.uv_layers:
        raise ValueError("Rebuild the body and its clothing masks before fitting.")
    fit = Fit(meshes['Body_LOD0'], arm, name)
    shader = bpy.data.materials.new("PulseWardrobe")
    outfits = []
    for kind in kinds_for(name):
        for lod in (0, 1):
            cloth = Panels(fit, kind, lod)
            DRESS[kind](cloth)
            if (kind == "Cold" and name in TRAIL_BOOTS) or (kind == "Work" and name == "Olivia"):
                boots(cloth)
            outfits.append(cloth.finish(arm, shader))
    select([arm, *outfits])
    fbx = args.output / (name + '_Gear.fbx')
    bpy.ops.export_scene.fbx(
        filepath=str(fbx.resolve()), use_selection=True, object_types={'MESH', 'ARMATURE'},
        axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
        use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
        use_tspace=False, use_custom_props=False, embed_textures=False,
        path_mode='STRIP', use_armature_deform_only=False)
    if args.output.resolve() == GEAR_OUTPUT:
        metas(GEAR_OUTPUT, fbx, GEAR_OUTPUT / 'Gear_Atlas.png')
    print(name, {o.name: len(o.data.loop_triangles) for o in outfits}, fbx.stat().st_size, flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('names', nargs='+', choices=[*WALKING, 'all'])
    parser.add_argument('--assets', type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument('--output', type=Path, default=GEAR_OUTPUT)
    options = parser.parse_args()
    options.output.mkdir(exist_ok=True, parents=True)
    make_atlas(options.output / 'Gear_Atlas.png')
    for person in WALKING if options.names == ['all'] else options.names:
        dress(person, options)
