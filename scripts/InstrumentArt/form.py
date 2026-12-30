"""Small Blender mesh authoring helpers. Units are mm, +Y is away from the viewer and +Z is up."""
from collections import defaultdict
from contextlib import contextmanager

import numpy as np

from printwork import atlas

O = (0, 0, 0)
X = np.array((1., 0., 0.))
Y = np.array((0., 1., 0.))
Z = np.array((0., 0., 1.))


def unit(v):
    return v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-10)


def rotation(angles):
    x, y, z = np.radians(angles)
    a, b, c = np.cos((x,y,z))
    d, e, f = np.sin((x,y,z))
    return (np.array([[c,-f,0],[f,c,0],[0,0,1.]]) @
            np.array([[b,0,e],[0,1.,0],[-e,0,b]]) @
            np.array([[1.,0,0],[0,a,-d],[0,d,a]]))


def grid_indices(rows, cols):
    k = np.arange(rows*cols).reshape(rows,cols)[:-1,:-1,None]
    return np.stack([k+[0,1,cols+1], k+[0,cols+1,cols]],axis=-2).reshape(-1,3)


def perimeter(x, y, r, seg=3):
    r = np.clip(r, .002, min(x,y)-.002)
    th = np.linspace(0,np.pi/2,seg+1) + np.arange(4)[:,None]*np.pi/2
    vecs = np.stack((np.cos(th),np.sin(th)),axis=-1).reshape(-1,2)
    centres = np.repeat(np.array([[1,1],[-1,1],[-1,-1],[1,-1]]),seg+1,axis=0)
    points = centres*([x-r,y-r]) + r*vecs
    return points,vecs


def cross_section(path):
    """Normals of a closed, counterclockwise two-dimensional profile."""
    tangent = unit(np.roll(path,-1,axis=0) - path)
    tangent = unit(tangent+np.roll(tangent,1,axis=0))
    return tangent[:,[1,0]]*[1,-1]


class Item:
    def __init__(self, identity):
        self.name = identity
        self.groups = defaultdict(list)
        self.pivots = {'Origin':np.zeros(3),'Right':X*1000,'Forward':Y*1000,'Up':Z*1000}
        self.keys = set()
        self.frame = np.eye(3)
        self.origin = np.zeros(3)
        self.parent = 'Body'

    @contextmanager
    def at(self, pos=O, angles=O, parent=None):
        saved = self.origin,self.frame,self.parent
        self.origin = self.origin + self.frame @ np.asarray(pos)
        self.frame = self.frame @ rotation(angles)
        if parent:
            self.parent = parent
        try:
            yield self
        finally:
            self.origin,self.frame,self.parent = saved

    def mark(self, label, pos):
        if label in self.pivots:
            raise KeyError((label, self.name))
        self.pivots[label] = self.frame @ np.asarray(pos) + self.origin

    def grips(self, grip, contact):
        self.mark('Grip',grip)
        self.mark('Contact',contact)

    def part(self, xyz, normal, uv, triangles, color):
        ink = atlas()[1][color]
        xyz = np.asarray(xyz).reshape(-1,3) @ self.frame.T + self.origin
        norm = np.broadcast_to(np.reshape(normal,(-1,3)),xyz.shape) @ self.frame.T
        st = ink.uv(np.reshape(uv,(-1,2)))
        data = np.column_stack((xyz,norm,st,np.broadcast_to(ink.finish,st.shape)))
        self.groups[self.parent].append((data,np.asarray(triangles,dtype=np.int32)))
        self.keys.add(color)

    def batches(self):
        for key, chunks in self.groups.items():
            offsets = np.cumsum([0] + [len(xyz) for xyz,_ in chunks])
            yield key, np.concatenate([a for a,b in chunks]), np.concatenate([b+n for (_,b),n in zip(chunks,offsets)])

    def grid(self, points, normal, tint, uv=None):
        rows, cols = points.shape[:2]
        if uv is None:
            uv = np.stack(np.meshgrid(np.linspace(0,1,cols),np.linspace(0,1,rows)),axis=-1)
        self.part(points,normal,uv,grid_indices(rows,cols),tint)

    def cap(self, pts, normal, coat, rev=False):
        axis = np.argsort(-np.ptp(pts,axis=0))[:2]
        uv = (pts-pts.min(axis=0))[:,axis]/np.maximum(np.ptp(pts,axis=0)[axis],.001)
        pts = np.vstack((pts,pts.mean(axis=0)))
        uv = np.vstack((uv,uv.mean(axis=0)))
        i = np.arange(len(pts)-1)
        triangles = np.column_stack((i,np.roll(i,-1),np.full_like(i,len(pts)-1)))
        self.part(pts,normal,uv,triangles[:,::-1] if rev else triangles,coat)

    def panel(self, at, size, tint, angles=O):
        w,h=np.asarray(size)*.5
        uv=np.array([[0,0],[1,0],[1,1],[0,1.]])
        with self.at(at,angles):
            self.part(np.c_[(uv*2-1)*[w,h],np.zeros(4)],Z,uv,[[0,1,2],[0,2,3]],tint)

    def box(self, at, size, coat, r=0, edge=None, *, ang=O, seg=3, soft=1):
        x,y,h=np.asarray(size)*.5
        assert min(x,y,h)>0
        if not r:
            with self.at(at,ang):
                for s in (-1,1):
                    self.panel([0,0,s*h],[2*x,2*y],coat,(0,90-90*s,0))
                    self.panel([s*x,0,0],[2*h,2*y],coat,(0,90*s,0))
                    self.panel([0,s*y,0],[2*x,2*h],coat,(-90*s,0,0))
            return
        r=min(r,min(x,y)-.005)
        edge=min(edge if edge is not None else r*.32, h*.98,r*.96)
        path,n=perimeter(x,y,r,seg)
        angles=np.r_[np.linspace(-np.pi/2,0,soft+1), np.linspace(0,np.pi/2,soft+1)] if edge else [0,0]
        rings,normals=[],[]
        for i,a in enumerate(angles):
            z=(h-edge)*(-1 if i<len(angles)//2 else 1)+np.sin(a)*edge
            rings.append(np.column_stack((path - n*edge*(1-np.cos(a)),np.full(len(path),z))))
            normals.append(np.column_stack((n*np.cos(a),np.full(len(n),np.sin(a)))))
        with self.at(at,ang):
            self.grid(np.array([np.vstack((ring,ring[0])) for ring in rings]),
                      np.array([np.vstack((ring,ring[0])) for ring in normals]),coat)
            self.cap(rings[0],-Z,coat,True)
            self.cap(rings[-1],Z,coat)

    def lathe(self, at, rz, coat, *, ang=O, n=20, closed=False):
        """Profile order goes up the outside of a spindle. Closed profiles are hollow bands."""
        rz=np.asarray(rz,float)
        if closed:
            profile=np.vstack((rz,rz[0]))
            normals=cross_section(rz)
            normals=np.vstack((normals,normals[0]))
        else:
            profile=rz
            line=unit(np.diff(rz,axis=0))
            tan=unit(np.vstack((line[0],line[1:]+line[:-1],line[-1])))
            normals=tan[:,[1,0]]*[1,-1]
        t=np.linspace(0,2*np.pi,n+1)
        ring=np.stack((np.cos(t),np.sin(t),t*0),axis=-1)
        def expand(rz):
            return ring[None,:,:]*rz[:,None,:1]+Z*rz[:,None,1:]
        pts=expand(profile)
        with self.at(at,ang):
            self.grid(pts,expand(normals),coat)
            if not closed:
                self.cap(pts[0,:-1],-Z,coat,True)
                self.cap(pts[-1,:-1],Z,coat)

    def disc(self, at, radius, height, coat, *, ang=O, n=16, edge=0):
        h=height*.5
        e=min(h*.92,radius*.7,edge)
        rz=[(radius,-h),(radius,h)] if not e else [(radius-e,-h),(radius,e-h),(radius,h-e),(radius-e,h)]
        self.lathe(at,rz,coat,n=n,ang=ang)

    def band(self, at, ri, ro, h, coat, *, ang=O, n=32, edge=.45):
        h=h*.5
        e=min(edge,(ro-ri)*.39,h*.7)
        self.lathe(at,[(ro-e,-h),(ro,e-h),(ro,h-e),(ro-e,h),(ri+e,h),(ri,h-e),(ri,e-h),(ri+e,-h)],
                   coat,n=n,ang=ang,closed=True)

    def tube(self, path, radii, coat, *, n=9, up=Z, flatten=1):
        """Sweep a softly shaded cord or tube along a curved path."""
        path=np.array(path,float)
        r=np.broadcast_to(np.asarray(radii),len(path))
        tangent=unit(np.gradient(path,axis=0))
        b=unit(np.cross(tangent,up))
        if np.min(np.linalg.norm(b,axis=1))<.98: raise ValueError('Choose a different sweep normal')
        c=unit(np.cross(tangent,b))
        theta=np.linspace(0,2*np.pi,n+1)[None,:,None]
        v=b[:,None,:]*np.cos(theta)+c[:,None,:]*flatten*np.sin(theta)
        dtheta=-b[:,None,:]*np.sin(theta)+c[:,None,:]*flatten*np.cos(theta)
        xyz=path[:,None,:]+v*r[:,None,None]
        normals=unit(np.cross(dtheta,np.gradient(xyz,axis=0)))
        self.grid(xyz,normals,coat)
        self.cap(xyz[0,:-1],-tangent[0],coat,True)
        self.cap(xyz[-1,:-1],tangent[-1],coat)

    def decal(self, at, radius, length, angle, tint, *, spin=0, n=20):
        """Print following a +Y barrel with lettering toward +Y and its normal pointing up."""
        t=np.linspace(-.5,.5,n+1)*np.radians(angle)+np.radians(spin)
        v=np.column_stack((-np.sin(t),t*0,np.cos(t)))[:,None,:]
        pts=radius*v+np.array([[-length*.5],[length*.5]])*Y
        with self.at(at):
            self.grid(pts,np.broadcast_to(v,pts.shape),tint)

    def stitches(self, a, b, tint='stitch', count=12, width=.9, angle=O):
        a,b=np.array(a),np.array(b)
        along=(b-a)/count
        tilt=np.degrees(np.arctan2(along[1],along[0]))
        for i in range(count):
            self.panel(a+along*(i+.5),(np.linalg.norm(along)*.61,width),tint,(*angle[:2],tilt))
