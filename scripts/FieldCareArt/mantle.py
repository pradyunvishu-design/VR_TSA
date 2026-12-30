"""Loose open fleece shawl over the existing winter jackets, fitted per adult."""
import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.spatial import ConvexHull,cKDTree

from common import Item,unit
from rig import BONES,coords,smooth
from tailoring import skin_matrix


class Shoulders:
    def __init__(self,cold,body,arm,height):
        self.height=height
        self.h=height*1000
        shoulder=np.array(arm.data.bones['UpperArm_R'].head_local)
        root=np.array(arm.data.bones['Chest'].head_local)
        neck=np.array(arm.data.bones['Neck'].head_local)
        self.collar=neck*1000+[0,-.004*self.h,0]
        self.center=np.array([0,root[1]*.48+neck[1]*.52,shoulder[2]-.055*height])*1000
        points=coords(cold[0].data)*1000
        select=(points[:,2]>.57*self.h)&(points[:,2]<.873*self.h)
        self.tree=cKDTree(points[select])
        self.weights=skin_matrix(cold[0])[select]
        outer=[]
        for piece in cold:
            p=coords(piece.data)*1000
            outer.append(p[(p[:,2]>.585*self.h)&(p[:,2]<.871*self.h)])
        # Include the coat and rear hair, never the face or eyes inside the drape.
        for piece in body:
            p=coords(piece.data)*1000
            outer.append(p[(p[:,2]>.605*self.h)&(p[:,2]<.856*self.h)&(p[:,1]>0)&(np.abs(p[:,0])<self.h*.085)])
        self.planes=ConvexHull(np.vstack(outer)).equations

    def project(self,angles,t):
        h=self.h
        # A parted front, two dropped ends and shortened sides over the armholes.
        slit=.043+.082*(1-t)**2
        a=slit+(2*np.pi-2*slit)*(angles/(2*np.pi))
        theta=np.degrees(np.arccos(np.cos(a)))
        lower=np.interp(theta,[0,16,25,39,48,62,76,97,110,140,165,180],
                        [-.405,-.215,.008,.179,.269,.257,.155,.083,.068,-.368,-.85,-.99])
        lower=gaussian_filter1d(lower,.95,mode='nearest')
        pitch=(1.-t)*lower+t*(1.77-.32*np.cos(a)+.064*np.sin(a*3))
        direction=unit(np.column_stack((np.sin(a)*1.17,-np.cos(a),pitch)))
        distance=self.planes[:,:3]@self.center+self.planes[:,3]
        den=direction@self.planes[:,:3].T
        # Radial projection onto inset jacket planes keeps thick shoulders distinct.
        safety=12.5+.004*h+8.0*smooth(92,115,theta)
        safety-=8.0*smooth(.85,1.,t)
        boundary=safety[:,None]-distance
        extent=np.min(np.where(den>.0002,boundary/np.maximum(.0002,den),1.e6),axis=1)
        extent=gaussian_filter1d(extent,.64,mode='nearest')
        folds=3.9*np.sin(a*12+1.6*t)+2.4*np.cos(a*16-1.4*t)+3.0*np.sin(5*a-.8*t)
        waves=folds*(.44+.56*(1-t)**1.8)
        return self.center+direction*(extent+waves)[:,None]

    def bind(self,xyz):
        distance,index=self.tree.query(xyz,k=14)
        influence=(distance+5.)**-2.2
        w=np.sum(self.weights[index]*influence[:,:,None],axis=1)/influence.sum(axis=1)[:,None]
        w[w<.007]=0
        return w/w.sum(axis=1,keepdims=True)

    def make(self):
        model=Item('ShoulderDrape')
        segments=58
        a=np.linspace(0,2*np.pi,segments+1)
        levels=[0,.019,.045,.08,.109,.125,.151,.196,.252,.333,.41,.49,.57,.65,.73,.81,.87,.92,.965,.988,1]
        outer=np.array([self.project(a,t) for t in levels])
        # Turn a wool lining back down around the jacket collar, filling the visible
        # gap at each shoulder without a strap or covering the patient's mouth.
        rim=outer[-1].copy()
        vec=rim[:,:2]-self.collar[:2]
        norm=np.linalg.norm(vec*(1,1/.91),axis=1)
        f=np.minimum(.975,.0604*self.h/norm)
        tail=rim.copy()
        tail[:,:2]=self.collar[:2]+vec*f[:,None]
        tail[:,2]-=9.
        roll=.48*rim+.52*tail
        roll[:,2]+=4.8
        outer=np.concatenate((outer,np.array((roll,tail))))
        normal=unit(np.cross(np.gradient(outer,axis=1),np.gradient(outer,axis=0)))
        inner=outer-normal*5.2
        # Broad wool field, turned binding, warm double stripe and a narrow woven selvedge.
        bands=[(0,1,'web'),(1,2,'cuff'),(2,3,'wool'),(3,4,'fleece'),(4,5,'pad'),
               (5,6,'wool'),(6,7,'cuff'),(7,9,'wool'),(9,12,'wool'),(12,15,'wool'),
               (15,17,'wool'),(17,18,'cuff'),(18,19,'fleece'),(19,20,'cuff'),(20,21,'wool'),(21,22,'cuff')]
        for lo,hi,colour in bands:
            model.grid(outer[lo:hi+1],normal[lo:hi+1],colour)
        model.grid(inner[:,::-1],-normal[:,::-1],'cuff')
        for path in ([inner[0],outer[0]],[outer[-1],inner[-1]],
                     [outer[:,0],inner[:,0]],[inner[:,-1],outer[:,-1]]):
            points=np.array(path)
            normals=unit(np.cross(np.gradient(points,axis=1),np.gradient(points,axis=0)))
            model.grid(points,normals,'web')
        for side in (0,-1):
            model.tube(outer[:,side]-normal[:,side]*1.7,4.9,'cuff',n=7,up=[1,0,0])
            model.tube(outer[:,side]+normal[:,side]*2.5,1.6,'amber',n=5,up=[1,0,0])
        return model
