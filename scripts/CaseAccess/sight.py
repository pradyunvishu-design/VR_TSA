"""Portable case sight lines in metres, using the frozen room and stock readers."""
import sys
from pathlib import Path

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"StockStudy"))
from survey import (Cart,CASE_STOCK,HEIGHTS,PLAN,case_items,station,UP,TURN,CASE_AT,
                    NORMAL,Model,Box,FACES,Rays,boundary,Item,sites,apron,results,
                    routes,Room,scenes,CARTS,concatenate,lid,norm,np,gaps)
from layout import SCRIPTS,read,tilt,check_scene

FRONT=.026
BACK=.104
ANGLE=13.
WIDTH=.169
DEPTH=.116


def riser(seat,amount,r):
    height=amount-.003
    support=boundary("stem",seat+UP*(height*.5),(.127,height,.018),180,False)
    top=Box("shelf",seat+UP*amount-r @ UP*.003,np.array([WIDTH,.006,DEPTH])*.5,r)
    return support,top


class Access(Cart):
    def __init__(self,models,front,back,floor=False,state="open",whole=False,angle=ANGLE,legacy=None):
        slots,shell=case_items(models,state)
        shift=UP*(.003-CASE_AT[1]) if floor else np.zeros(3)
        self.items=[]
        geometry=[]
        if not floor:
            fixed=station(models) if legacy is None else legacy
            self.items+=fixed
            for entry in fixed:
                if entry.stock:geometry.append((entry.key,entry.art))
                if entry.plate is not None:geometry.append((entry.key,entry.plate.vertices[FACES]))
        self.centres={}
        for j,item in enumerate(slots):
            lift=0 if not j else front if j<=3 else back
            delta=UP*lift+shift
            seat=item.hit.center-.036*UP
            local=tilt(-angle if j>3 and lift else 0)
            r=TURN @ local
            rotate=r @ TURN.T
            item.hit.center=seat+delta+rotate @ (item.hit.center-seat)
            if j:item.hit.axes=r
            item.art=seat+delta+(item.art-seat)@rotate.T
            if not j:
                self.centres["lid"]=item.art
            else:
                geometry.append((item.key,item.art))
                if lift:
                    for body in riser(seat,lift,r):
                        geometry.append(("support",body.vertices[FACES]))
            self.items.append(item)
        self.targets={item.key:item.hit for item in self.items}
        self.centres.update({item.key:item.focus for item in self.items if item.key!="lid"})
        geometry.extend(("shell",v+shift) for v in shell)
        self.ids=np.repeat(np.array([k for k,v in geometry]),[len(v) for k,v in geometry])
        self.art=Rays([v for k,v in geometry])
        self.primitives={key:box.vertices[FACES] for key,box in self.targets.items()}
        self.layout="strip"
        if not whole:self.items=slots
        self.other={obj.key:Rays([v for k,v in self.primitives.items() if k!=obj.key] + [
            boundary("floor",(0.,-.5,0.),(5.,1.,5.)).vertices[FACES]]) for obj in self.items}


def floor_view(item,point,h,axis):
    x,z=np.meshgrid(np.arange(-.45,.451,.15),[.75,.90,1.05,1.20,1.35,1.65,1.90])
    feet=np.stack((x.ravel()+CASE_AT[0],np.zeros(x.size),z.ravel()+CASE_AT[2]),axis=1)
    eye=feet+h*UP
    return feet,eye,list(routes.hands(eye,point))


def aligned(item,point,y,axis):
    # Test the same footprint across the closed and opened handle and every item.
    feet,_,_=apron(item,CASE_AT,y,axis)
    eyes=feet+UP*y
    hands=list(routes.hands(eyes,point))
    high=[h.copy() for h in hands]
    for values in high:values[:,1]=np.maximum(values[:,1],1.025)
    return feet,eyes,high+hands
