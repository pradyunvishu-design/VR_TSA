#!/usr/bin/env python3
"""Summarise Blender round-trip data created by verify.py."""
import argparse
import json
from pathlib import Path

DOCS = Path(__file__).resolve().parents[2] / 'Design' / 'PracticeDevelopment' / 'Immersive' / 'Cast'


def xyz(row):
    return ', '.join(f'{v if abs(v)>.0005 else 0:.3f}' for v in row)


def bone_map(amara):
    lines = [
        '# PULSE cast joints and sockets',
        '',
        'Measured on a clean Blender reimport of the Amara FBX. Coordinates are in metres in the armature rest frame. The other standing actors retain the same hierarchy and joint axes with positions fitted to their own bodies. The seven unweighted targets carry positions only. The 17 deforming joints exclude the root.',
        '',
        '## Orientation',
        '',
        '- Standing source geometry faces Blender −Y with +Z up. The inherited animation convention assigns _L to −X and _R to +X. Use these names consistently when mapping the original clips.',
        '- Deduce the world-facing direction from Head toward AssessmentTarget projected onto the plane normal to character up. The shoulder direction goes from UpperArm_L toward UpperArm_R. This stays valid after FBX axis conversion, placement and yaw.',
        '- GazeLeft moves the eyes toward the side marked _L. GazeRight moves them toward _R. Unity blendshape weights range from 0 to 100. Default weights are zero.',
        '- For hand poses, aim Hand_R toward GripTarget_R or Hand_L toward ColdHandTarget. These named child vectors follow the mesh fingers even where the preserved practice bone axes differ from the visible limb.',
        '- Isla has an independent supine rest pose. In Blender her head lies toward +Y with her face toward +Z. Use Head minus Hips projected onto the mattress plane for her longitudinal direction. Keep her out of standing, walking and patient logic.',
        '',
        '## Joint centres and local axes',
        '',
        'The parent offset is in the parent bone’s coordinate frame. Each local axis column is the corresponding unit direction expressed in armature space. The coordinates describe the Blender reimport. Unity import and hardware tracking still need an Editor test.',
        '',
        '| Joint | Parent | Rest XYZ | Parent offset XYZ | Local +X | Local +Y | Local +Z |',
        '| --- | --- | --- | --- | --- | --- | --- |',
    ]
    for key, bone in amara['bones'].items():
        values = [key, bone['parent'], xyz(bone['origin']), xyz(bone['local']), *(xyz(axis) for axis in bone['axes'])]
        lines.append('| ' + ' | '.join(values) + ' |')
    lines += [
        '',
        '## Runtime use',
        '',
        '| Socket | Parent | Intended use |',
        '| --- | --- | --- |',
        '| AssessmentTarget | Head | Face and assessment, including gaze reference |',
        '| ThighTarget | Thigh_R | Fallback location for the simulated auto-injector. The fitted runtime interaction uses the outer thigh midpoint. |',
        '| WoundTarget | Forearm_R | Reference for the covered right forearm. Use the centre of the dressing when it is present. |',
        '| UpperArmTarget | UpperArm_R | Right upper arm treatment location |',
        '| ClothingTarget | Chest | Upper body clothing reference |',
        '| ColdHandTarget | Hand_L | Left fingers, cold exposure cue and left palm orientation |',
        '| GripTarget_R | Hand_R | Right palm orientation for reach and prop alignment |',
        '',
        'Unity UV0 contains the atlas. UV2 uses TEXCOORD1.x for right forearm distance, starting at the elbow and reaching one at the wrist. Clinical masking clips values greater than 0.24 inside a capped dressing. UV2.y is a feathered left fingertip tint. Both channels are zero for the five minors. No open wound geometry is present.',
        '',
        'The visible head and hands follow the retargeted rig. Raw legacy distress clips can move wrists through the larger torsos. The arm pass in review.py tests proportion-adjusted reach after the source clip. Recheck the blend-in and blend-out in Unity, including finger contact, clothing and the treatment sockets.',
    ]
    return '\n'.join(lines) + '\n'


def checks(rows):
    lines = ['# Reimport and deformation checks', '',
             'The Python verifier reopened each exported FBX in Blender and checked the hierarchy, skin weights, shape defaults, two UV sets, two mesh levels, atlas and neutral pose. Each pose count includes the rest pose and, for standing characters, a walk and a seated pose. Age-eligible source clips were sampled on both skinned mesh levels. Workshop clearances use the sleeve mask crossing at 24% of the distance from elbow to wrist. The clearance column gives the smallest gap between the clipped edge and the inscribed circle of the 18-sided dressing, using its actual radius profile.',
             '',
             '| Character | Years | Barefoot m | Near tris | Far tris | Source clips | Tested poses | Max cuff edge mm | Min clearance mm | FBX + PNG MiB |',
             '| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |']
    for row in rows:
        radius = row['workshop_radius_m']
        cuff = row['minimum_clearance_m']
        values = [row['name'], row['age_years'], row['barefoot_m'], *row['triangles'], len(row['clips']), row['poses'],
                  f"{radius*1000:.1f}" if radius else '—', f"{cuff*1000:.1f}" if cuff else '—',
                  f"{sum(row['file_bytes']) / 1024**2:.2f}"]
        lines.append('| ' + ' | '.join(map(str, values)) + ' |')
    lines.extend(['', 'The clip count includes separately authored tracks with the same take name in different source rigs. These geometry checks cover deformation and mask clearance in Blender. They cannot establish Unity import correctness, render-pipeline compatibility, headset performance, interaction reachability, clinical accuracy or competition eligibility.', ''])
    return '\n'.join(lines)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('reports', type=Path)
    parser.add_argument('--output', type=Path, default=DOCS)
    options = parser.parse_args()
    options.output.mkdir(exist_ok=True, parents=True)
    results = [json.loads(path.read_text()) for path in sorted(options.reports.glob('*.json'))]
    pilot = next(row for row in results if row['name'] == 'Amara')
    (options.output/'BoneMap.md').write_text(bone_map(pilot))
    if len(results) == 12:
        (options.output/'Verification.md').write_text(checks(results))
        manifest = [f"{digest}  {row['name']}{suffix}\n" for row in results
                    for digest, suffix in zip(row['sha256'], ('.fbx', '_Atlas.png'), strict=True)]
        (options.output/'SHA256SUMS').write_text(''.join(manifest))
