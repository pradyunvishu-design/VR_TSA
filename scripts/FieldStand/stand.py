"""Original portable recovery bench in its operating position. Millimetres, Y toward hinge, Z up."""
from pathlib import Path
import sys

import numpy as np
import bpy

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'scripts/PersonalKit'))
from kit import Item,ASSETS,RES,meta,mesh_part,export

CODE=ASSETS/'Scripts/FieldStand'
TARGET=RES/'FieldStand'
TEMP=ROOT/'tmp/field-stand'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/FieldStand'
TOP=895.
OFFSET=187.


def tray(a):
    # Flat wipeable surface, rounded corners and an inset bumper. There is no raised
    # rail in the pickup area or behind the hinge.
    a.box((0,0,869.),(803,414,21),'ink',29,0,seg=3)
    a.box((0,0,878.),(820,430,14),'sea',32,4.5,seg=5)
    a.box((0,0,882.),(819,429,4.3),'teal',31.5,0,seg=5)
    a.box((0,0,888.),(812,422,14),'ice',29,4.4,seg=6)
    # Hollow carry slots underneath the short sides. Open between the returns.
    for s in (-1,1):
        path=np.array([[394,-92,861],[394,-92,810],[394,-87,800],
                       [394,-77,796],[394,77,796],[394,87,800],[394,92,810],[394,92,861]])
        path[:,0]*=s
        a.tube(path,8.5,'gunmetal',up=(1.,0.,0.),n=7)
        a.disc((394*s,0,796),12.6,136,'rubber',ang=(90,0,0),n=10,edge=2.5)
        a.mark('CarryRight' if s>0 else 'CarryLeft',(394*s,0,796))
    # Two broad channels capture the top rails of the detachable X-frame.
    for s in (-1,1):
        a.box((0,167*s,855),(744,43,21),'carbon',7,0,seg=1)
        a.disc((0,167*s,838),12,730,'metal',ang=(0,90,0),n=10)
        for side in (-1,1):
            a.box((side*337,167*s,848),(81,45,32),'rubber',8,0,seg=1)
            a.box((side*337,187*s,847),(56,9,18),'sea',4.,0,seg=1)
            a.box((side*337,192*s,846),(28,4,12),'amber',1.6,0,seg=1)


def rail(a,side,front):
    # Adjacent, independent frames meet only through the pivot spindle.
    # Front foot belongs to the inner-frame member, rear foot to the outer.
    x=side*(319 if front else 352)
    s=-1 if front else 1
    rise=838.-30.
    tilt=np.degrees(np.arctan2(334.,rise))*s
    length=np.hypot(rise,334.)
    with a.at((x,0,434),(tilt,0,0)):
        a.box((0,0,0),(25,31,length),'metal',6,0,seg=2)
        # Turned collars conceal the extrusion ends and retain the rubber shoes.
        for end in (1.,-1.):
            a.box((0,0,end*(length/2-24)),(28,34.5,61),'gunmetal',6,0,seg=1)
            a.box((0,0,end*(length/2-53)),(28.6,35,8),'sea',5,0,seg=1)
        # Boss on both faces of the load-bearing tongue.
        a.box((0,0,0),(29,37,74),'ink',7.,0,seg=1)
    # Flat skid pads sit on the floor. The feet remain inside the worktop footprint.
    with a.at((x,s*167,0)):
        a.box((0,0,10.5),(49,72,21),'rubber',12.,3.,seg=2)
        a.box((0,0,20.),(44,57,10),'sea',8,0,seg=1)
        a.box((0,0,29),(35,46,16),'gunmetal',7,0,seg=1)
        for k in (-1,0,1):
            a.panel((side*24.6,10*k,10.),(6,4),'stone',(0,90*side,0))


def pivots(a):
    # A single transverse axle ties the two side frames. Leave the front open below it.
    a.disc((0,0,434),11.5,728,'gunmetal',ang=(0,90,0),n=9)
    for side in (-1,1):
        face=(0,90*side,0)
        for x,r,depth,coat,edge in ((303,17,9,'carbon',1.5),(335.5,17.5,4.3,'metal',0),
                                     (367,22,9,'rubber',2.),(372,16,4.5,'sea',1.),
                                     (375,7.8,4.,'metal',.8),(377,3.6,1.,'gunmetal',0)):
            a.disc((side*x,0,434),r,depth,coat,ang=face,n=10 if r>=10 else 6,edge=edge)
    # Cross brace on the far side keeps the near side clear for shoes and knees.
    y=167.*(1.-2.*(148.-30.)/808.)
    a.box((0,y,148),(702,19,26),'metal',5,0,ang=(22.46,0,0),seg=1)
    for side in (-1,1):
        a.box((side*338,y,148),(34,29,38),'carbon',5,0,ang=(22.46,0,0),seg=1)


def fixture():
    a=Item('Stand')
    tray(a)
    for side in (-1,1):
        for front in (True,False):rail(a,side,front)
    pivots(a)
    a.mark('Seat',(OFFSET,0,TOP))
    return a


def build(folder):
    folder.mkdir(parents=True,exist_ok=True)
    model=fixture()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects=[mesh_part(key,(v,f)) for key,v,f in model.batches()]
    for name,p in model.pivots.items():
        ob=bpy.data.objects.new(name,None)
        ob.location=p*.001
        ob.empty_display_size=.023
        bpy.context.scene.collection.objects.link(ob)
        objects.append(ob)
    path=folder/'Stand.fbx'
    export(objects,path,False)
    if folder==TARGET:
        for source in (TARGET,CODE,path,*CODE.glob('*.cs')):meta(source)


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--preview',action='store_true')
    args=parser.parse_args()
    build(TEMP if args.preview else TARGET)
