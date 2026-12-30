"""Needle-free practice device, simulated phone and neutral assessment props."""
import numpy as np

from form import Item

BARREL = (-90,0,0)


def trainer():
    a=Item('epinephrine')
    h=13.68
    a.grips((0,-1,h),(0,82,h))
    a.mark('CapGrip',(0,-71,h))
    with a.at((0,0,h)):
        # Main handle. The side flats, concentric collar and open grip seam break up the cylinder.
        a.lathe((0,0,0),[(9,-61),(11.5,-60.5),(12.4,-58.5),(12.4,-54),
                         (12.1,-53),(12.1,46),(12.6,48),(12.6,58),(11.8,61),(10,61.6)],
                'grey',ang=BARREL,n=32)
        a.disc((0,-1,0),12.28,77.5,'trainer',ang=BARREL,n=32,edge=.25)
        for spin in (0,180):
            a.decal((0,-1,0),12.47,77,114,'barrel',spin=spin-11,n=20)
        for side in (-1,1):
            a.box((side*12.18,-.9,0),(5.1,75,.9),'stone',2,.31,ang=(0,90,0))
            for y in np.arange(-31,32,6.25):
                a.box((side*12.74,y,0),(3.8,1.45,.43),'grey',ang=(0,90,0))
        for y,w,r,paint in [(-55,1.3,12.75,'gunmetal'),(-51,2,12.4,'trainer'),(-47,.8,12.4,'stone'),
                              (-43,.8,12.4,'stone'),(40,2,12.35,'stone'),(46,3.1,12.64,'orange'),
                              (54,.8,12.75,'stone'),(57,1.5,12.78,'gunmetal')]:
            a.disc((0,y,0),r,w,paint,ang=BARREL,n=28,edge=.16)
        a.disc((0,-60.7,0),9.4,.8,'ink',ang=BARREL,n=28,edge=.2)
        a.disc((0,-61.1,0),7.1,.55,'grey',ang=BARREL,n=24,edge=.1)
        a.disc((0,-61.36,0),2.8,.32,'night',ang=BARREL,n=16)
        with a.at(parent='Cap'):
            a.lathe((0,0,0),[(9.9,-82),(11.2,-81.3),(12.8,-79.5),(13.3,-77.1),
                              (13.3,-63),(12.8,-61.3),(10.7,-60.9)],'blue',ang=BARREL,n=28)
            a.disc((0,-81.9,0),9,1.1,'deepblue',ang=BARREL,n=24,edge=.27)
            for spin in (0,180):
                a.decal((0,-70.8,0),13.49,14.4,64,'pull',spin=spin-11,n=10)
            for sign in (-1,1):
                a.box((sign*12.1,-72,0),(12.5,15.8,3.4),'blue',3,1.1,ang=(0,90,0))
                for i in range(4):
                    a.box((sign*14.08,-76.5+i*3.,0),(10,1.5,.85),'deepblue',.6,.34,ang=(0,90,0),seg=2)
            a.disc((0,-63.2,0),13.65,1.3,'deepblue',ang=BARREL,n=28,edge=.24)
        with a.at(parent='Guard'):
            # Travel exposes the long ribbed orange section and a dark witness ring. The tip is solid.
            a.lathe((0,0,0),[(9.1,43.8),(10.4,45),(10.4,63),(11.1,66.3),(10.8,72.5),
                              (10,79.3),(9.4,81),(8.1,82)],'orange',ang=BARREL,n=28)
            a.disc((0,48.0,0),10.69,1.6,'rust',ang=BARREL,n=28,edge=.2)
            for j in range(12):
                with a.at(angles=(0,j*30,0)):
                    a.box((0,55.7,10.32),(1.1,8.1,.53),'amber')
            for y in (66,68.8,71.6):
                a.disc((0,y,0),11.38,1.48,'orange',ang=BARREL,n=28,edge=.55)
            a.band((0,81.85,0),6.1,7.9,.3,'rust',ang=BARREL,n=24,edge=.08)
    return a


def phone():
    a=Item('call')
    a.grips((0,-14,6),(0,-36,12.92))
    a.box((0,0,6.2),(78,157,12),'rubber',11,3,seg=6,soft=2)
    a.box((0,0,6.3),(78.4,157.4,4.6),'sea',11,.6,seg=6)
    a.box((0,0,11.45),(74,153,2.5),'ink',10,1,seg=5)
    a.box((0,0,12.55),(70.6,149,.54),'glass',8,.23,seg=5)
    a.panel((0,-.2,12.94),(65.2,128.1),'phone')
    with a.at(parent='Connected'):
        a.panel((0,-.2,13.18),(65.2,128.1),'live')
    # Speaker, lens, home bar, charging recess and ribbed power key.
    a.box((0,69.3,12.91),(15.3,1.6,.34),'carbon',.68,.13)
    for x in range(-6,7,2):
        a.disc((x,69.3,13.09),.47,.14,'night',n=7)
    a.disc((12.8,69.2,12.92),2.05,.35,'carbon',n=12)
    a.disc((12.8,69.2,13.15),1.45,.21,'glass',n=12)
    a.box((0,-69.1,12.93),(20,1.3,.2),'ice',.55,.09)
    a.box((0,-78.73,5.94),(10.6,3.8,.45),'night',1.6,.2,ang=(90,0,0))
    for i in (-1,1):
        for j in range(5):
            a.disc((i*(13+3*j),-78.76,5.94),.68,.45,'night',ang=BARREL,n=7)
        for y in (-52,52):
            a.box((i*38.85,y,6),(1.14,19,4.85),'carbon',.51,.35)
    a.box((39.34,12,6),(2.3,24,4.5),'amber',1,.9)
    for y in (12,32):
        a.box((-39.35,y,6),(2.3,15,4.5),'metal',1,.7)
    a.box((0,0,.32),(72,151,.64),'sea',10,.3,seg=5)
    a.panel((0,-8,-.09),(54,12.35),'brand',(180,0,0))
    a.box((0,61,.28),(56,21,1.1),'rubber',8,.34)
    for x in (-16,0):
        a.disc((x,61,-.44),7.3,.76,'gunmetal',edge=.3)
        a.disc((x,61,-.87),5.9,.32,'glass')
        a.disc((x-1.3,60,-1.07),1.7,.17,'carbon',n=10)
    a.disc((18,61,-.56),3.25,.95,'pale',edge=.26)
    for x in (-30,30):
        for y in (-66,66):
            a.disc((x,y,-.34),3.7,1.94,'rubber',edge=.7,n=12)
    # The inset camera feet define the table contact plane.
    for group in a.groups.values():
        for data,_ in group: data[:,2]+=1.32
    a.pivots['Grip'][2]+=1.32
    a.pivots['Contact'][2]+=1.32
    return a


def observation():
    # A paper observation pad. There is no diagnosis display or fictional scanner.
    a=Item('monitor')
    a.grips((0,-33,6),(0,83,4))
    a.box((0,0,3),(113,165,6),'teal',7,1.6)
    a.box((0,-3,7),(99,142,5.4),'edge',3,.76)
    for i in range(3):
        a.box((0,-3,9.72+i*.47),(99-i,142-i,.44),'pale',2,.14)
    a.panel((0,-9,10.98),(89,104),'form')
    a.box((0,65,11.9),(64,20,4),'gunmetal',4,1.05)
    a.box((0,64,14.4),(56,8,2.7),'metal',3,.83)
    for i in (-1,1):
        a.disc((i*25,64,15.99),2,1,'chrome',n=10,edge=.36)
    a.disc((56,-7,10.4),4,121,'ink',ang=BARREL,n=12,edge=1.1)
    a.disc((56,45,10.4),4.3,19,'amber',ang=BARREL,n=12,edge=.71)
    for y in (27,-34):
        a.box((55,y,8),(14,9,16),'teal',3,2)
    return a


def water():
    a=Item('water')
    a.grips((0,-14,29),(0,85.5,29))
    with a.at((0,0,29)):
        a.lathe((0,0,0),[(21,-86),(26,-84.8),(28,-81),(28,-61),(26,-57),
                          (26,22),(28,28),(28,46),(26,52),(23,55),(15,61),(12,67)],'bottle',ang=BARREL,n=24)
        a.disc((0,-76,0),29,9,'seal',ang=BARREL,n=24,edge=2.2)
        a.disc((0,-16,0),26.5,64,'pale',ang=BARREL,n=24,edge=1)
        a.decal((0,-16,0),26.88,61,55,'summer',n=8)
        for y in (31,38,45):
            a.disc((0,y,0),28.6,4,'cold',ang=BARREL,n=24,edge=1.3)
        a.disc((0,72,0),13,17,'seal',ang=BARREL,n=24,edge=.8)
        a.disc((0,77,0),15,17,'sea',ang=BARREL,n=24,edge=1.5)
        for j in range(14):
            with a.at(angles=(0,j*360/14,0)):
                a.box((0,77,15),(1.8,11,.7),'teal',.64,.27,seg=1)
    return a
