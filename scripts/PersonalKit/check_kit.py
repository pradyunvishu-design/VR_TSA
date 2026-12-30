"""Check reimported personal kit FBXs against the actual hand and equipment exports."""
import argparse
from itertools import product
import bpy
import numpy as np

from kit import ADULTS,OUTFITS,TARGET,TEMP,imported,split,mesh_data,transform,turn,triangles,unit
from pouch import HINGE,HANDLE,SLIDE,DEVICE,pose
from survey import attachment,glove,finger_states,prop,prop_seat,TOOLS,injector,pull_pose,surface


def load(folder,name):
    models,refs=split(imported(folder/(name+'.fbx')))
    assert all(len(ob.data.uv_layers)==2 and not ob.data.shape_keys for ob in models.values())
    v,f=mesh_data(models)
    for k,p in v.items():
        assert np.isfinite(p).all() and len(f[k])
        a,b,c=p[f[k]].transpose((1,0,2))
        assert (np.linalg.norm(np.cross(b-a,c-a),axis=1)>1.e-7).all(),k
    for k,p in dict(Origin=(0,0,0),Right=(1000,0,0),Up=(0,0,1000),Forward=(0,1000,0)).items():
        assert np.allclose(refs[k],p,atol=.001)
    print(name,len(f),'meshes,',sum(map(len,f.values())),'triangles')
    return v,f,refs


def panels(v,f,t):
    return {k:surface(transform(v[k],m),f[k]) for k,m in pose(t).items()}


def bag_fixture(v,f,refs):
    keys=[a+'_'+s for a,s in product(ADULTS,OUTFITS)]
    assert set(v)=={'Body','Slide','Flap'}|{'Belt_'+k for k in keys}
    for k in keys:
        assert abs(np.linalg.norm(refs[k]-refs['Axis_'+k])-100)<.005
    for k,p in dict(Fold=HINGE,Zip=HANDLE,ZipEnd=np.asarray(HANDLE)-[SLIDE,0.,0.],Socket=DEVICE).items():
        assert np.allclose(refs[k],p,atol=.001),k
    tools,g=prop('epinephrine')
    device,tris=mesh_data(tools)
    seat=injector(refs['Socket'],g)
    points={k:transform(p,seat) for k,p in device.items()}
    still={k:surface(p,tris[k]) for k,p in points.items()}
    # Check all fractions of travel and the unimpeded path straight out of the open cradle.
    for t in np.linspace(0.,1.,101):
        shell=panels(v,f,t)
        for k,part in shell.items():
            for name,item in still.items():
                assert not part.overlap(item),(t,k,name)
    for distance in range(1,151):
        for name,p in points.items():
            item=surface(p-[0,distance,0],tris[name])
            for k,part in shell.items():
                assert not part.overlap(item),(distance,k,name)
    print('Trainer clear across 101 opening positions and 150 mm of straight withdrawal')
    # Occlusion sample in the closed state. The runtime owner can additionally disable the
    # stowed renderer when the zip is shut to avoid near-plane cuts from impossible views.
    closed=panels(v,f,0.)
    rng=np.random.default_rng(180)
    starts=refs['Socket']+rng.uniform([-80,-5,-5],[80,5,5],size=(4096,3))
    directions=unit(rng.normal(size=starts.shape))
    for pt,ray in zip(starts,directions):
        assert any(part.ray_cast(pt,ray)[0] is not None for part in closed.values()),(pt,ray)
    print('Closed shell blocked',len(starts),'sample rays')
    return closed


def watch_fixture(v,f,refs):
    assert set(v)=={'Body','Key'}
    lens=surface(v['Body'],f['Body'])
    height=[]
    for x in np.linspace(-21.,21.,15):
        for y in np.linspace(-13.,13.,9):
            hit=lens.ray_cast(refs['Screen']+[x,y,0.],(0,0,-1))
            assert hit[0] is not None and .15<hit[-1]<1.,(x,y,hit)
            height.append(hit[-1])
    print('Safe screen rectangle 42 x 26 mm. Clearance',np.round([min(height),max(height)],3))
    touch=surface(v['Key'],f['Key'])
    assert touch.ray_cast(refs['Control'],(0,0,-1))[-1]<.15
    gear={}
    for key,tilt in TOOLS.items():
        models,grip=prop(key)
        points,tris=mesh_data(models)
        gear[key]={k:surface((p-grip)@turn('x',tilt).T,tris[k]) for k,p in points.items()}
    for left in (True,False):
        hand,marks=glove(left)
        states=finger_states(hand)
        forms={k:surface(pts,triangles(hand)) for k,pts in states.items()}
        for press in (0.,1.):
            for name,matrix in attachment(left,press).items():
                p=transform(v[name],matrix)
                housing=surface(p,f[name])
                for shape,tree in forms.items():
                    assert not housing.overlap(tree),(left,name,shape,press)
                for tool,parts in gear.items():
                    rotation,origin=prop_seat(marks,tool)
                    at_tool=surface((p-origin)@rotation.T,f[name])
                    for k,part in parts.items():
                        assert not at_tool.overlap(part),(left,name,tool,k,press)
        print('Left' if left else 'Right',len(forms),'glove forms and',len(gear),'tools clear at both key limits')


def exercise(tab,closed,wrist,faces):
    gaps=[]
    for left in (True,False):
        hand,marks=glove(left)
        vertices=finger_states(hand)['Pinch']
        tri=triangles(hand)
        for yaw in (70,80,90):
            align,tips=pull_pose(vertices,marks['Pinch_Pinch'],left,tab,yaw)
            p=transform(vertices,align)
            for i in tips:gaps.append(closed['Slide'].find_nearest(p[i])[-1])
            hand_and_watch={'Glove':(p,tri)}
            for k,m in attachment(left).items():
                hand_and_watch[k]=transform(wrist[k],align@m),faces[k]
            # The hand and pull translate together along the straight track.
            for name,(xyz,polys) in hand_and_watch.items():
                assert not closed['Slide'].overlap(surface(xyz,polys)),(left,name,yaw)
                for x in np.linspace(0.,SLIDE,9):
                    handmesh=surface(xyz-[x,0.,0.],polys)
                    for member in ('Body','Flap'):
                        assert not closed[member].overlap(handmesh),(left,name,member,yaw,x)
    assert .35<min(gaps)<=max(gaps)<.50,gaps
    print('Two glove pinches, 3 orientations and 9 track samples. Finger clearance',
          np.round([min(gaps),max(gaps)],3),'mm')


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--preview',action='store_true')
    args=p.parse_args()
    folder=TEMP if args.preview else TARGET
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bag,f,marks=load(folder,'Pouch')
    w,g,r=load(folder,'Wrist')
    closed=bag_fixture(bag,f,marks)
    watch_fixture(w,g,r)
    exercise(marks['Zip'],closed,w,g)
