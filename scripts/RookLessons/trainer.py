"""Two-hand cap removal and side-on view of the needle-free practice trainer."""
import numpy as np
from studio import Hand,frame,gear,place,print_material,surface,triangles,turn,unit,view,world_points


def cap_grasp(helper,point,alpha,beta):
    # Use matched thumb and index pad vertices from the authored Pinch pose.
    neutral=helper.states['Pinch']-helper.marks['Pinch_Pinch']
    ids=np.argsort(np.linalg.norm(neutral,axis=1))[:2]
    p=helper.pts[ids]
    y=unit(p[1]-p[0])
    w=np.array([0.,-105.,0.])-p.mean(0)
    x=unit(w-np.dot(y,w)*y)
    a,b=np.radians((alpha,beta))
    j=np.array([-np.sin(a),-np.cos(a),0.])
    i=np.array([-np.cos(a)*np.cos(b),np.sin(a)*np.cos(b),np.sin(b)])
    rot=np.array([i,j,np.cross(i,j)]).T@np.array([x,y,np.cross(x,y)])
    helper.move(frame(point-rot@p.mean(0),rot))


def pen(motion,cap=True,pull=0,guard=False):
    mat=print_material()
    parts,q=gear('epinephrine')
    root=Hand(False,'Barrel')
    root.hold('epinephrine',motion)
    for k,ob in parts.items():
        if k=='Cap' and not cap:
            ob.hide_render=True
            continue
        extra=-pull if k=='Cap' else 16. if guard and k=='Guard' else 0.
        place(ob,motion@frame(np.array([0.,extra,0.])-q['Grip']),mat)
    return root,parts


def cap(index,angles=(72.95638,68.66088),camera=(-.35,-1.,.13)):
    pull=56.*index
    primary,parts=pen(frame([0,0,0],turn('x',-90)),True,pull)
    helper=Hand(True,'Cup',.09055)
    cap_grasp(helper,np.array([.31796,-.08651,69.87169+pull]),*angles)
    assert not primary.tree.overlap(helper.tree)
    for key,ob in parts.items():
        target=surface(world_points(ob)*1000,triangles(ob))
        assert not helper.tree.overlap(target) and not primary.tree.overlap(target),key
    view(338,(0,0,30),camera)


def thigh(index,roll=1.65,direction=(.32,-1.,.04)):
    from cast import diner,landmark,skin
    rig,body=diner()
    hip=landmark(rig,'Thigh_R')
    knee=landmark(rig,'Shin_R')
    axis=unit(knee-hip)
    side=hip-landmark(rig,'Thigh_L')
    out=unit(side-axis*np.dot(side,axis))
    # Use the same projected mid-thigh point as PulseCastActor and find the
    # actual cloth surface there. The applicator is normal to the local surface.
    mid=(hip+knee)/2+[0.,-19.,0.]
    mesh=skin(body)
    hit,n,_,depth=mesh.ray_cast(mid+out*198,-out)
    assert hit and depth>28 and np.dot(out,n)>.85
    surface_point=np.array(hit)
    point=surface_point+np.array(n)*(83.8+index*110.)
    y=-np.array(n)
    v=np.array([0.,-.59,-roll])
    x=unit(v-y*np.dot(y,v))
    motion=frame(point,np.stack((x,y,np.cross(x,y)),axis=1))
    root,parts=pen(motion,False,guard=bool(index))
    assert not mesh.overlap(root.tree)
    for key in ('Body','Guard'):
        folded=surface(world_points(parts[key])*1000,triangles(parts[key]))
        assert not mesh.overlap(folded),key
    view(608,surface_point+out*39,direction)
