"""Read-only architectural survey of the original Unity scenes.

Use the serialized measurements rather than assuming the Editor generator is up to date.
Checks are geometric approximations, independent of Unity physics or the XR runtime.
"""
from dataclasses import dataclass
from pathlib import Path
import re
import sys
import numpy as np
from scipy.spatial.transform import Rotation
import yaml

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"Places"))
from geometry import ASSETS,ROOT,X,Y,Z,ZERO,vec,rotation

SOURCE=ASSETS.parent/"Scenes/FIRST180_Lobby.unity"
HUB=ASSETS/"Scenes/TrainingHub.unity"
SITE="PULSE - TRAINING LOBBY"
ARCH="01 - Circular Gallery Architecture"
TREE="02 - Living Response Tree"
BAYS="03 - Scenario Exhibitions"
CLINIC="05 - Clinical wayfinding"
PLAYER="Player / desktop and XR-ready origin"
CENTER=vec((0,0,4))
TRUNK=vec((0,0,3.75))
OUT=ASSETS/"Resources/GalleryArt"
WORK=ROOT/"tmp/places-gallery"


@dataclass
class Part:
    name: str
    path: str
    center: np.ndarray
    basis: np.ndarray
    components: dict

    def at(self,local):
        return self.center+self.basis@vec(local)

    @property
    def size(self):
        return np.linalg.norm(self.basis,axis=0)

    @property
    def orientation(self):
        return self.basis/self.size

    @property
    def yaw(self):
        front=self.basis[:,2]
        return np.degrees(np.arctan2(front[0],front[2]))


def xyz(mapping):
    return vec([mapping[k] for k in "xyz"])


def read_scene(path):
    documents={}
    for uid,body in re.findall(r"(?ms)^--- !u!\d+ &(\d+)\n(.*?)(?=^---|\Z)",path.read_text()):
        entry = yaml.load(body, Loader=yaml.CSafeLoader)
        documents[int(uid)]=next(iter(entry.items()))
    def read(pointer): return documents[pointer["fileID"]]
    def visit(t,position,axes,path):
        obj=read(t["m_GameObject"])[1]
        if not obj["m_IsActive"]: return
        key=obj["m_Name"]
        name=path+"/"+key if path else key
        local=Rotation.from_quat([t["m_LocalRotation"][k] for k in "xyzw"]).as_matrix()
        basis=vec(axes@local*xyz(t["m_LocalScale"]))
        world=position+axes@xyz(t["m_LocalPosition"])
        components={kind:obj for ptr in obj["m_Component"] for kind,obj in [read(ptr["component"])]}
        yield Part(key,name,world,basis,components)
        for child in t["m_Children"]:
            yield from visit(read(child)[1],world,basis,name)
    for key,item in documents.values():
        if key=="Transform" and item["m_Father"]["fileID"]==0:
            yield from visit(item,ZERO,np.eye(3,dtype=np.float32),"")


@dataclass
class Obstacle:
    label:str
    center:np.ndarray
    inverse:np.ndarray
    radii:np.ndarray
    round:bool=False

    def gap(self,points):
        local=(vec(points)[:,[0,2]]-self.center)@self.inverse
        if self.round: return np.linalg.norm(local,axis=1)-self.radii[0]
        off=np.maximum(0,np.abs(local)-self.radii)
        return np.linalg.norm(off,axis=1)


def barrier(label,center,w,d,yaw=0,cylinder=False):
    return Obstacle(label,vec(center)[[0,2]],rotation(yaw)[[0,2]][:,[0,2]],vec((w,d))*.5,cylinder)


def along(a,b,step=.05):
    n=int(np.ceil(np.linalg.norm(vec(a)-vec(b))/step))+1
    return np.linspace(a,b,max(n,2))


class Survey:
    def __init__(self):
        self.gallery=list(read_scene(SOURCE))
        self.hub=list(read_scene(HUB))
        self.parts={p.name:p for p in self.gallery}
        self.player=next(p for p in self.hub if p.name==PLAYER)
        self.eye=next(p for p in self.hub if p.name=="Head camera")
        self.exhibits=sorted([p for p in self.gallery if p.path.rsplit("/",1)[0]==SITE+"/"+BAYS],
                             key=lambda p:p.name)
        assert SITE in self.parts and len(self.exhibits)==5
        assert np.allclose(self.parts[SITE].center,ZERO)
        assert np.allclose(self.parts[SITE].basis,np.eye(3))
        assert np.allclose(self.parts["Inset Floor"].center[[0,2]],CENTER[[0,2]])
        assert np.allclose(self.parts["Tree Well"].center[[0,2]],TRUNK[[0,2]])
        assert all(abs(p.yaw-angle)<.001 for p,angle in zip(self.exhibits,(-58,-29,0,29,58)))
        assert all(abs(np.linalg.norm(p.center-CENTER)-11.8)<.001 for p in self.exhibits)
        assert np.allclose(self.player.center,[0,.1,-7]) and np.allclose(self.eye.center,[0,1.75,-7])
        controller=self.player.components["CharacterController"]
        self.radius=controller["m_Radius"]
        assert self.radius==.25 and controller["m_Height"]==1.8
        self.solids=[]
        for p in self.gallery:
            item=p.components.get("BoxCollider")
            if item and item["m_Enabled"]:
                dim=xyz(item["m_Size"])*p.size
                c=p.at(xyz(item["m_Center"]))
                if c[1]+dim[1]*.5<.16 or c[1]-dim[1]*.5>1.83: continue
                self.solids.append(barrier(p.path,c,dim[0],dim[2],p.yaw))
            # LobbyConnections replaces the shallow capsule shapes with mesh colliders.
            if p.name in ("Soil Bed","Tree Well"):
                self.solids.append(barrier(p.name,p.center,p.size[0],p.size[2],0,True))
        self.triggers=[barrier(p.name,p.at((0,1.2,-.8)),3,2,p.yaw) for p in self.exhibits]
        runtime=(ASSETS/"Scripts/LobbyConnections.cs").read_text()
        assert "0,1.2f,-0.8f" in runtime and "3,2.4f,2" in runtime

    def nearest(self,points,extra=(),triggers=True):
        bodies=self.solids+list(extra)+(self.triggers if triggers else [])
        nearest=float("inf"),""
        for body in bodies:
            nearest=min(nearest,(body.gap(points).min(),body.label))
        return nearest

    def report(self):
        print("Source",SOURCE.name,len(self.gallery),"transforms")
        print("Hub",HUB.name,len(self.hub),"transforms")
        print("Eye",self.eye.center,"spawn",self.player.center,"controller radius",self.radius)
        print("Serialized floor obstacles",len(self.solids))
        for p in self.exhibits:
            print("Exhibit",p.name,"at",p.center,"yaw",round(p.yaw,2),"trigger",p.at((0,1.2,-.8)))
        for name in ("Gallery Floor","Inset Floor","Entry Runner","Canopy light diffuser",
                     "Sealed roof","Tree Well","Soil Bed","Radial Bench 01","Radial Bench 02",
                     "Radial Bench 03","SCENARIOS 01-03","SCENARIOS 03-05","Gallery Title","Centre name",
                     "Planter PULSE plaque","Training instruction"):
            p=self.parts[name]
            print(name,p.center.round(4),p.size.round(4),round(p.yaw,2))


if __name__=="__main__":
    Survey().report()
