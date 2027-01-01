"""Hinged equipment case and opaque recovery container with an isolated cooling pocket."""
import numpy as np

from form import Item, cross_section, perimeter

ALONG=(0,90,0)
FRONT=(90,0,0)
INSIDE=(180,0,0)


def shell(a, w,d,r,t,z1,z2,tint,e=2,seg=4):
    """A radiused wall, with an unoccupied interior all the way down to the deck."""
    e=min(e,.44*t,.44*(z2-z1))
    ring,vectors=perimeter(w*.5,d*.5,r,seg)
    ring=np.vstack((ring,ring[0]))
    vectors=np.vstack((vectors,vectors[0]))
    section=np.array([(-e,z1),(0,z1+e),(0,z2-e),(-e,z2),
                      (e-t,z2),(-t,z2-e),(-t,z1+e),(e-t,z1)])
    normals=cross_section(section)
    def loft(points,width):
        return np.array([np.column_stack((width*ring+vectors*b,np.full(len(vectors),z)))
                         for b,z in np.vstack((points,points[0]))])
    a.grid(loft(section,1),loft(normals,0),tint)


def joint(a, x, y, z, width=104, radius=8.7):
    """Body sleeves at either side, lid sleeve centered on their shared axle."""
    a.disc((x,y,z),radius*.62,width+6,'metal',ang=ALONG,n=14,edge=.85)
    for sign in (-1,1):
        a.disc((x+sign*width*.355,y,z),radius,width*.29,'rubber',ang=ALONG,n=16,edge=1.15)
        a.box((x+sign*width*.355,y-radius,z-radius),(width*.28,radius*2,radius*2.5),'ink',3,1)
    with a.at(parent='Lid'):
        a.disc((x,y,z),radius,width*.39,'carbon',ang=ALONG,n=16,edge=1.2)
        a.box((x,y-radius,z+radius),(width*.375,2.4*radius,2.5*radius),'ink',3.7,1.6)


def hasp(a, x, y, z, scale=1):
    with a.at((x,y,z)):
        s=scale
        a.box((0,0,-22*s),(54*s,9*s,42*s),'rubber',4,2)
        a.box((0,-5*s,-20*s),(43*s,5*s,32*s),'gunmetal',2,1)
        a.box((0,-7*s,-20*s),(39*s,4*s,23*s),'orange',1.8,1)
        for zz in (-24,-19,-14):
            a.box((0,-9.24*s,zz*s),(31*s,2*s,2*s),'amber',.52,.37,seg=1)
        with a.at(parent='Lid'):
            a.box((0,0,13*s),(54*s,8*s,25*s),'rubber',3.5,1.5)
            a.box((0,-4*s,8*s),(42*s,5*s,8*s),'gunmetal',2,1)


def handle(a, y, z, width=165, r=10):
    for i in (-1,1):
        x=width*.5*i
        a.box((x,y,z-r*1.31),(r*3.75,r*3.18,r*4.12),'ink',r*.89,r*.39,seg=3)
        a.disc((x,y,z),r*1.18,r*3.48,'metal',ang=FRONT,n=14,edge=r*.25)
        a.disc((x,y-r*1.75,z),r*.69,r*.44,'gunmetal',ang=FRONT,n=12,edge=.7)
    a.disc((0,y,z),r,width,'rubber',ang=ALONG,n=16,edge=2.1)
    a.disc((0,y,z),r*1.26,width*.75,'orange',ang=ALONG,n=20,edge=r*.43)
    for i in range(-4,5):
        a.disc((i*width*.077,y,z),r*1.29,r*.23,'rust',ang=ALONG,n=16)
    a.mark('Handle',(0,y,z))


def case():
    a=Item('kit')
    a.grips((0,-167,189),(0,-215,70))
    a.mark('Hinge',(0,212,76))
    for x in (-246,246):
        for y in (-152,152):
            a.box((x,y,5.5),(132,69,11),'rubber',16,4.25)
    a.box((0,0,16.5),(658,414,22),'ink',38,9,seg=5,soft=2)
    shell(a,667,419,40,18,19,74,'sea',4)
    shell(a,668,422,41,17,63,74,'ink',2.6)
    shell(a,666,420,40,13,72,76,'mint',1.25)
    a.box((0,0,27.7),(632,385,6.6),'carbon',26,2.1,seg=4)
    # A low, rounded tray. It has no physical colliders to trap equipment or hands.
    for i in range(6):
        x=(i%3-1)*202
        y=(i//3*2-1)*94
        a.mark('Slot'+str(i),(x,y,114))
        with a.at((x,y,0)):
            shell(a,192,181,17,2.8,30.9,31.8,'stone',.22,seg=3)
            a.panel((-73,-68,31.26),(24,16.73),'slot'+str(i))
            for sign in (-1,1):
                a.box((sign*80,71,31.45),(9,2,.76),'mint')
    for x in (-101,101):
        a.box((x,0,37),(6,376,14),'ink',2.8,2.3)
    a.box((0,0,36.1),(610,6.9,13.7),'ink',2.5,1.92)
    for sign in (-1,1):
        joint(a,sign*185,212,76)
        hasp(a,sign*214,-210,76)
        for y in (-133,133):
            a.box((sign*332,y,40),(6,42,43),'ink',2.8,2)
        for x in (260,287):
            a.disc((sign*x,-210,42),3.4,2.4,'metal',ang=FRONT,n=9)
    a.box((0,-209,42),(186,7,37),'ink',3,2)
    a.panel((0,-212.75,42),(147,31.9),'case',FRONT)

    with a.at(parent='Lid'):
        shell(a,668,421,41,16,76,91,'ink',3)
        shell(a,661,414,38,16,87,139,'ivory',5)
        shell(a,663,416,39,5,96,101,'sea',1.6)
    with a.at((0,0,25),parent='Lid'):
        a.box((0,0,121),(657,410,23),'ivory',37,9.8,seg=5,soft=2)
        a.box((0,0,131.6),(579,337,5.4),'ice',31,2.3,seg=5)
        # Reinforcing flutes terminate before the hinged spine and the grip.
        for side in (-1,1):
            x=side*219
            a.box((x,0,136),(20,290,8),'sea',8,3,seg=2)
            a.box((x,0,140),(11,268,5),'gunmetal',4,1.9,seg=2)
            for y in (-104,104):
                a.box((x,y,143),(11,24,2),'amber',1,.6,seg=1)
            a.box((side*106,98,136),(173,12,6),'ivory',5,2.4,seg=2)
        a.box((0,7,135.1),(384,136,3.5),'rubber',20,1.2,seg=3)
        for x in (-259,259):
            for y in (-103,103):
                a.box((x,y,135.2),(30,104,4.2),'rubber',12,2.03)
                a.disc((x,y,137.7),4.3,1.6,'metal',n=10)
        a.box((0,7,136.6),(371,122,4),'sea',19,1.48)
        a.panel((0,7,138.77),(344,78.6),'brand')
        handle(a,-167,164)
        # The inner working face has an inset equipment index panel and shallow elastic pockets.
        a.box((0,0,107),(614,367,8),'ink',26,2.5,seg=5)
        a.box((0,-63,101.2),(513,166,7),'carbon',22,3)
        a.box((0,-63,98),(489,147,6),'ink',19,2.1)
        a.panel((0,-63,94.87),(416,90.2),'case',INSIDE)
        for x in (-202,0,202):
            a.box((x,95,100),(161,92,11),'sea',11,4.5)
            a.box((x,88,96),(157,63,12),'flap',9,4)
            a.box((x,96,89.6),(114,2,1.5),'stitch')
            a.box((x,59,87.1),(55,18,1.9),'rubber',3,.7,seg=2)
            a.box((x,59,89.4),(157,11,3),'web',4,1.25)
            a.box((x,59,86.9),(46,14,2.7),'amber' if x==0 else 'mint',3.6,.8)
            for i in (-1,1):
                a.disc((x+i*65,59,87),2.65,3,'metal',n=10)
    return a


def recovery():
    a=Item('preserve')
    a.grips((0,-62,160),(0,90,36))
    a.mark('Hinge',(0,95,93))
    a.box((0,0,9),(366,189,18),'rubber',23,7,soft=2)
    shell(a,366,189,23,12,11,93,'sea',3.4)
    shell(a,368,191,24,12,74,90,'ink',3.4)
    a.box((0,0,20),(341,165,12),'ice',14,5)
    # One fully separated channel for the outer coolant. The sealed parcel remains opaque.
    a.box((0,-28,54),(341,9,72),'ice',4,2)
    a.box((0,-54,52),(331,42,55),'seal',12,9,soft=2)
    a.box((0,-54,76),(320,39,13),'cold',12,5.7)
    for i in (-1,1):
        for j in (61,82,103,124):
            a.box((i*j,-54,82.5),(7,28,2),'bottle',3,.82)
    a.panel((0,-54,82.67),(82,29.4),'icebag')
    a.box((0,29,52),(332,96,60),'teal',15,11,soft=2)
    a.box((0,29,78),(323,89,13),'ice',12,6.15)
    for y in (57,63):
        a.box((0,y,85),(295,3,2.9),'teal',1.4,1.12)
    a.box((112,60,87),(24,14,5),'ink',4,2.4)
    a.panel((0,19,84.64),(117,41.8),'bag')
    for x in (-121,121):
        joint(a,x,95,93,width=69,radius=5.5)
        hasp(a,x,-94,93,scale=.69)
    a.box((0,-94,47),(141,7.1,57),'ink',3,1.9)
    a.panel((0,-97.73,47),(121,43.35),'carry',FRONT)
    with a.at(parent='Lid'):
        shell(a,365,189,23,12,93,113,'ivory',3.6)
        a.box((0,0,117),(364,187,19),'ivory',23,8,soft=2)
        a.box((0,12,126.1),(319,111,6),'teal',17,2.8)
        a.panel((0,12,129.24),(185,66.25),'carry')
        handle(a,-62,151,124,7.4)
        a.box((0,0,108),(327,155,10),'ice',14,4.9)
        a.box((0,0,101),(263,108,12),'pad',12,5.3)
        for x in (-106,106):
            a.box((x,0,96),(28,131,8),'web',5,3.4)
        a.panel((0,0,94.78),(149,53.4),'cloth',INSIDE)
    return a
