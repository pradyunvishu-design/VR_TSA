"""Reimport the deployed X-frame, original case, gloves and wrist units. Millimetres."""
import argparse
import bpy
import numpy as np

from stand import TARGET,TEMP,RES
from kit import imported,split,mesh_data,triangles,transform,turn
from survey import surface,glove,finger_states,attachment,prop_seat


def inspect(folder):
    parts,refs=split(imported(folder/'Stand.fbx'))
    assert set(parts)=={'Body'}
    assert len(parts['Body'].data.uv_layers)==2
    for key,ref in dict(Origin=[0,0,0],Right=[1000,0,0],Up=[0,0,1000],Forward=[0,1000,0],
                        Seat=[187,0,895],CarryLeft=[-394,0,796],CarryRight=[394,0,796]).items():
        assert np.allclose(refs[key],ref,atol=.001),key
    v,f=mesh_data(parts)
    p,t=v['Body'],f['Body']
    assert np.isfinite(p).all() and len(t)<4000
    assert np.allclose(p.min(0),[-410,-215,0],atol=.001)
    assert np.allclose(p.max(0),[410,215,895],atol=.001)
    a,b,c=p[t].transpose((1,0,2))
    assert min(np.linalg.norm(np.cross(b-a,c-a),axis=1))>1.e-6
    # Verify real floor contact and no hardware across the front approach.
    for sx in (-1,1):
        for sy in (-1,1):
            foot=p[(p[:,0]*sx>290)&(p[:,1]*sy>125)&(p[:,2]<.01)]
            assert len(foot)>=4
    assert not np.any((np.abs(p[:,0])<285)&(p[:,1]<-50)&(p[:,2]<800))
    print('One stand mesh,',len(t),'triangles, 4 planted feet. Bounds',np.ptp(p,axis=0).round(2))
    return surface(p,t),refs


class Kit:
    def __init__(self,seat,desk):
        models,anchors=split(imported(RES/'FieldCareArt/Recovery.fbx'))
        self.v,self.f=mesh_data(models)
        self.points=anchors
        self.seat=seat
        self.desk=desk

    def lid(self,xyz,angle):
        h=self.points['Hinge']
        return (xyz-h)@turn('x',-angle).T+h

    def mesh(self,key,p,clear_top=False):
        return surface(p+self.seat+[0,0,.01 if clear_top else 0],self.f[key])

    def verify(self):
        p,q=self.v,self.points
        minimum=np.full(3,np.inf)
        maximum=-minimum
        def check(key,xyz):
            # Allow support-plane contact and only 0.01 mm numerical slack.
            assert xyz[:,2].min()>-.01,key
            assert not self.desk.overlap(self.mesh(key,xyz,True)),key
            minimum[:]=np.minimum(minimum,(xyz+self.seat).min(0))
            maximum[:]=np.maximum(maximum,(xyz+self.seat).max(0))

        cold=p['Coolant']+q['CoolantHome']-q['CoolantGrip']
        check('Coolant',cold)
        for key,pts in p.items():check(key,pts)
        resting={key:self.mesh(key,p[key]) for key in ('Body','Board','Coolant')}
        for k in ('Body','Board'):
            for point in p[k][p[k][:,2]<.01]:
                # The support must reach the deck across the entire contact patch.
                assert self.desk.ray_cast(point+self.seat+[0,0,.5],(0,0,-1))[3]<.51
        for degree in range(101):
            lid=self.lid(p['Lid'],degree)
            check('Lid',lid)
            solid=self.mesh('Lid',lid)
            for key in ('Covered','Wrapped','Sealed'):
                loaded=p[key]+q['Bay']-q['Home']
                part=self.mesh(key,loaded)
                assert not solid.overlap(part) and not resting['Coolant'].overlap(part)
            assert not solid.overlap(resting['Coolant']) and not solid.overlap(self.mesh('Coolant',cold))
        opened=self.mesh('Lid',self.lid(p['Lid'],100))
        # The recognized milestones and two clear lift, traverse and lower paths.
        for kind,keys in [('Sealed',('Home','Bay')),('Coolant',('CoolantHome','CoolantGrip'))]:
            a,b=(q[k] for k in keys)
            base=p[kind]-q['Home' if kind=='Sealed' else 'CoolantGrip']
            route=[a,[a[0],a[1],165],[b[0],b[1],165],b]
            guards=[opened,resting['Body'],resting['Board']]
            if kind=='Sealed':guards.append(resting['Coolant'])
            else:guards.append(self.mesh('Sealed',p['Sealed']+q['Bay']-q['Home']))
            for start,end in zip(route,route[1:]):
                for target in np.linspace(start,end,41):
                    carry=base+target
                    check(kind,carry)
                    assert not any(self.mesh(kind,carry).overlap(item) for item in guards),(kind,target)
        assert minimum[0]>=-373 and maximum[0]<=372 and minimum[1]>=-169 and maximum[1]<191
        assert maximum[2]<1190
        print('101 lid angles, all milestones and two 123-sample transfers clear')
        print('Case envelope',minimum.round(1),maximum.round(1))

    def environment(self,angle):
        q=self.points
        obstacles={'Stand':self.desk}
        for key in ('Board','Folded','Body','Covered','EmptyBag','Coolant','Lid'):
            p=self.v[key]
            if key=='Lid':p=self.lid(p,angle)
            if key=='Coolant':p=p+q['CoolantHome']-q['CoolantGrip']
            obstacles[key]=self.mesh(key,p)
        return obstacles


def hand_check(stand,kit):
    wrist,_=split(imported(RES/'PersonalKit/Wrist.fbx'))
    w,f=mesh_data(wrist)
    env={n:kit.environment(n) for n in (0,55,100)}
    for left in (True,False):
        hand,refs=glove(left)
        poses=finger_states(hand)
        tri=triangles(hand)
        gear=[(transform(w[k],at),f[k]) for k,at in attachment(left).items()]
        # The side rails align with the original glove's curved Handle blendshape.
        # Calibrate to the center of the cylindrical free space in the curled fingers.
        align,center=prop_seat(refs,'preserve')
        for sign in (-1,1):
            mark=stand['CarryLeft' if sign<0 else 'CarryRight']
            for roll in (-20,-10,0,10,20):
                orient=turn('z',90*sign)@turn('x',roll)
                pieces=[(poses['Handle'],tri),*gear]
                for v,t in pieces:
                    at=((v-center)@align.T+[0.,1.926,6.809])@orient.T+mark
                    assert not kit.desk.overlap(surface(at,t)),(left,sign,roll)
        # Surface hovers with the actual pointer and the attached housing. This is
        # an approach-space test, not an instruction to snap the learner's wrist.
        for key,z in (('WrapGrip',32.),('SealGrip',18.2),('Home',69.),('CoolantHome',66.),
                      ('Bay',105.),('Handle',None)):
            for angle in ((0,55,100) if key=='Handle' else (100,)):
                point=kit.points[key].copy()
                if key=='Handle':
                    point=kit.lid(point,angle)+[0,0,11]
                else:point[2]=z
                for tilt in (-60,-75,-90):
                    for p,t in [(poses['Point'],tri),*gear]:
                        xyz=(p-refs['Pointer'])@turn('x',tilt).T+kit.seat+point
                        for rise in (10,40,90):
                            test=surface(xyz+[0,0,rise],t)
                            for name,tree in env[angle].items():
                                assert not test.overlap(tree),(left,key,angle,tilt,rise,name)
        print('Left' if left else 'Right','glove and wrist clear both side grips and eight surface approaches')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--preview',action='store_true')
    args=parser.parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    desk,stand=inspect(TEMP if args.preview else TARGET)
    kit=Kit(stand['Seat'],desk)
    kit.verify()
    hand_check(stand,kit)
