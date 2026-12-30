"""16:9 desktop camera marks and the time windows used to audit them."""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

ASPECT=16/9


@dataclass(frozen=True)
class Shot:
    id:str
    scene:int
    start:tuple
    end:tuple
    vfov:float
    local:tuple
    preview:float

    def keys(self):
        return self.start,self.end

    def at(self,p):
        q=p*p*(3-2*p)
        lens=(1-q)*np.array(self.start)+q*np.array(self.end)
        return lens[:3],lens[3:],self.local[0]+p*(self.local[1]-self.local[0])


SHOTS=(
    Shot("hub_approach",-1,
         (.16,1.62,-7.85, .04,3.23,3.55),(.06,1.62,-6.80, .02,3.23,3.68),58,(0,5),.40),
    Shot("hub_ring",-1,
         (-4.28,1.58,1.16, -.68,2.30,9.44),(-4.78,1.58,2.11, -.73,2.33,9.64),57,(5,9),.48),
    Shot("hub_preview",-1,
         (-4.49,1.61,5.07, -9.35,2.54,10.28),(-5.14,1.61,5.60, -9.75,2.56,10.21),52,(9,13),.52),
    Shot("cafe_order",0,
         (-2.21,1.60,-5.20, .52,1.75,3.79),(-2.54,1.60,-4.71, .20,1.73,3.74),57,(0,2.1),.97),
    Shot("cafe_pickup",0,
         (-5.41,1.54,-12.68, -7.42,1.22,-16.24),(-5.65,1.54,-13.10, -6.59,1.12,-16.21),48,(2.1,5.25),.28),
    Shot("cafe_arrival",0,
         (5.06,1.56,-23.82, 1.11,1.18,-20.98),(5.86,1.56,-23.76, 2.61,1.15,-20.94),51,(14.1,18.1),.85),
    Shot("relay_lunch",1,
         (-.23,1.60,-4.01, 2.44,1.52,2.95),(.38,1.60,-3.81, 3.13,1.37,2.63),55,(0,12.45),.92),
    Shot("parcel_floor",2,
         (.25,1.59,-3.25, .14,1.49,2.75),(.10,1.59,-2.66, .94,1.48,2.59),55,(0,4),.36),
    Shot("workshop_guard",3,
         (2.51,1.59,-3.92, 1.03,1.55,3.89),(2.02,1.59,-3.48, .92,1.55,3.84),53,(0,4),.48),
    Shot("ridge_refuge",4,
         (3.61,1.61,-5.37, -.88,1.53,4.03),(2.94,1.61,-4.97, -1.04,1.54,4.1),56,(0,4),.52),
)


def basis(eye,look,vfov):
    forward=look-eye
    forward/=np.linalg.norm(forward)
    right=np.cross((0.,1.,0.),forward)
    right/=np.linalg.norm(right)
    up=np.cross(forward,right)
    t=np.tan(np.radians(vfov/2))
    return forward,right*t*ASPECT,up*t


def screen(eye,look,vfov,points):
    forward,r,u=basis(eye,look,vfov)
    offset=points-eye
    z=offset@forward
    if np.any(z<=0):
        raise ValueError("Pin behind camera")
    uv=np.column_stack((offset@r/(r@r),offset@u/(u@u)))/z[:,None]
    return .5+uv*.5


def at_time(path,t):
    step=float(np.clip(t/.05,0,599.999))
    k=int(step)
    return (1-(step-k))*np.array(path["samples"][k])+(step-k)*np.array(path["samples"][k+1])
