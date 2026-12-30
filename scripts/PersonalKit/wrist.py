"""Rounded field unit with a tapered woven cuff and reversible raised thumb key."""
import numpy as np

from kit import Item,unit


def cuff(a):
    # A blended rectangular section matches the rolled glove cuff. Its flattened sides
    # leave room for the small keeper and the ends of the curved display housing.
    th=np.linspace(0,2*np.pi,41)
    def rounded(v):return np.sign(v)*np.abs(v)**.55
    x=rounded(np.cos(th))
    z=rounded(np.sin(th))
    # From the forearm side to the fingers, with the underside of the strap returned.
    path=[(-106.5,.2),(-107.3,.7),(-107.4,2.),(-106.9,2.8),(-105.8,3.6),
          (-103.5,3.85),(-102.4,3.8),(-101.3,3.15),(-93,3.2),(-83.9,3.25),
          (-82.8,3.9),(-81.3,3.9),(-79.9,3.4),(-78.7,2.9),(-78,1.9),(-78.3,.8),
          (-79,.2),(-81.9,.1),(-93,.1),(-103,.1),(-106.5,.2)]
    rings=[]
    taper=np.clip((-z-.32)/.51,0.,1.)
    taper=taper*taper*(3.-2.*taper)
    for y,d in path:
        # Narrow ventral return sits back on the rolled cuff, away from carried goods.
        cy=y-(108.+y)*.73*taper
        rings.append(np.stack(((36.4+d)*x,cy,.9+(23.7+d)*z),axis=1))
    rings=np.array(rings)
    n=unit(np.cross(np.gradient(rings,axis=1),np.gradient(rings,axis=0)))
    for lo,hi,tint in [(0,5,'rubber'),(5,7,'sea'),(7,10,'web'),(10,12,'sea'),(12,16,'rubber'),(16,20,'ink')]:
        if n[8,0,0]<0:
            a.grid(rings[lo:hi+1,::-1],-n[lo:hi+1,::-1],tint)
        else: a.grid(rings[lo:hi+1],n[lo:hi+1],tint)
    with a.at((-40.2,-92.5,2.7),(0,-90,0)):
        a.box((0,0,0),(15,22,3.3),'rubber',3,1.4,soft=2)
        a.box((0,0,1.5),(10,16,1.7),'carbon',2,.7)
        for x in (-3.,0.,3.):
            a.box((x,0,2.37),(1.2,9,.6),'web',.48,.16,seg=1)


def watch():
    a=Item('Wrist')
    cuff(a)
    with a.at((0,-92.5,0)):
        # Soft dark boot, co-moulded corner blocks, warm alloy bezel and bare lens.
        a.box((0,0,29.2),(65,37,9.8),'rubber',8.2,3.6,seg=6,soft=2)
        a.box((0,0,32.7),(62.7,36.7,6.6),'sea',7.8,2.8,seg=6,soft=2)
        a.box((-4.25,0,34.5),(52.6,35.4,4),'gunmetal',6.4,1.4,seg=6)
        a.box((-4.25,0,35.95),(50.7,34.1,2.7),'metal',5.8,1.1,seg=6)
        a.box((-4.25,0,36.9),(49.5,32.7,2.05),'night',5.6,.94,seg=6)
        a.box((-4.25,0,37.87),(46.8,30.2,.88),'glass',4.7,.35,seg=6,soft=2)
        # Physical button with a single tactile bar and a separate activation travel.
        a.box((26,0,35),(10,24,3.3),'ink',4.4,1.3,seg=4)
        a.box((26,0,36.5),(8.9,21.9,1.55),'night',4.2,.61,seg=4)
        with a.at(parent='Key'):
            a.box((26,0,37.65),(7.5,19.7,3.75),'amber',3.4,1.3,seg=4,soft=2)
            a.box((26,0,39.44),(1.48,9,1.),'orange',.68,.4,seg=3)
        for s in (-1,1):
            a.disc((26,13.9*s,35.68),1.45,.93,'ink',n=12,edge=.29)
            a.disc((26,13.9*s,36.1),.92,.43,'metal',n=8,edge=.12)
            a.disc((26,13.9*s,36.3),.52,.11,'gunmetal',n=6)
            a.box((-4.,18.1*s,31.86),(26.,2.1,3.1),'rubber',.99,.8)
            for x in (-12,-8,-4,0,4):
                a.box((x,18.89*s,31.77),(1.6,1.2,2.25),'stone',.51,.41,seg=2)
    a.mark('Screen',(-4.25,-92.5,38.72))
    a.mark('Control',(26,-92.5,39.98))
    return a
