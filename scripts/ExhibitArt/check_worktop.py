"""Check actual shipped case / counter clearances and held controller reach. Units in mm."""
from pathlib import Path
import re
import sys
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/"PersonalKit"))
from kit import RES, ASSETS, mesh_data, split, imported, turn


def read(file, marker):
    objects, points=split(imported(RES/file))
    v,f=mesh_data(objects)
    origin=points[marker[0]]
    basis=np.column_stack([points[i]-origin for i in marker[1:]])
    basis=np.linalg.inv(basis)*1000
    def local(p):
        return (p-origin)@basis.T
    return {k:local(p) for k,p in v.items()}, f, {k:local(p) for k,p in points.items()}


def tree(mesh,indices):
    return BVHTree.FromPolygons(mesh.tolist(),indices.tolist(),all_triangles=True)


def main():
    scripts=ASSETS/'Scripts'
    source=(scripts/'FieldKit/TreatmentManager.Kits.cs').read_text()
    label=re.search(r'ResponseKit.Install\(hub,counter,new Vector3\(([^)]+)\),0\)',source)
    assert label
    seat=np.array([float(s.strip().strip('f')) for s in label[1].split(',')])[[0,2,1]]*1000
    assert 'AngleAxis(104f * Mathf.Clamp01(fraction)' in (scripts/'FieldKit/FieldInstrument.cs').read_text()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    desk,faces,_=read('ExhibitArt/EquipmentCounter.fbx',('Survey Origin','Survey East','Survey North','Survey Sky'))
    mesh,tri,refs=read('FieldKit/kit.fbx',('Origin','Right','Forward','Up'))
    collision={k:tree(v,faces[k]) for k,v in desk.items()}
    pad=mesh['Body']+seat
    base=tree(pad,tri['Body'])
    assert all(not base.overlap(s) for s in collision.values())
    contacts=pad[pad[:,2]<pad[:,2].min()+.01]
    assert len(contacts)>12
    for p in contacts:
        depth=collision['Equipment worktop'].ray_cast(p,(0,0,-1),3)[-1]
        assert depth and abs(depth-2)<.05
    h=refs['Hinge']
    minimum=np.ones(3)*np.inf
    maximum=-minimum
    for degree in np.linspace(0,104,209):
        def swing(points):
            return (points-h)@turn('x',-degree).T+h+seat
        lid=swing(mesh['Lid'])
        obstruction=tree(lid,tri['Lid'])
        assert all(not obstruction.overlap(s) for s in collision.values()), degree
        minimum=np.minimum(minimum,lid.min(0))
        maximum=np.maximum(maximum,lid.max(0))
        grip=swing(refs['Handle'])
        assert 850<grip[2]<1480 and abs(grip[0])<200
    # The handle and six slot boxes can be approached from the clear aisle with the desktop ray.
    for i in range(6):
        point=seat+refs['Slot'+str(i)]+[0,0,-25]
        for y in (1050,1220,1520,1820):
            eye=np.array([point[0],-865,y])
            assert all(not s.ray_cast(eye,point-eye,np.linalg.norm(point-eye))[0] for s in
                       list(collision.values())+[obstruction])
            assert np.linalg.norm(point-eye)<1950
    assert minimum[1]>-410 and maximum[1]<385
    gap=desk['Equipment display'][:,0].min()-max(pad[:,0].max(),maximum[0])
    assert gap>190
    print(f'Case anchored {seat.round(2)}. {len(contacts)} sole contacts have 2 mm stand-off. '
          f'209 lid poses clear, 24 unobstructed approaches, {gap:.1f} mm lateral display clearance.')


if __name__=='__main__':
    main()
