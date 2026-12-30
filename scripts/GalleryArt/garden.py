"""A copper-gold ginkgo canopy, living understory and original seating around the response tree."""
from math import pi,cos,sin
import numpy as np
from survey import TRUNK,Y,ZERO,vec
from geometry import CLOTH,ENAMEL,LENS,OAK,PAINT,STEEL,STONE,unit
from materials import BARK,BARK_SUN,BLACKENED,BRASS,BRONZE,INK,LEAF,MARBLE,TEAK,WARM,radial,trim

COPPER=("bb632b","e69432","f4b644","db7f31","cf6130","f4bd4f","facd67","bc5028")
FOLIAGE=("203e31","304933","344f38","49643d","325944","578154","537547","6a8a4a")


def bilateral(d,points,tone,back=None):
    d.face(points,tone,PAINT)
    d.face(points[::-1],back or tone,PAINT)


def golden_fan(d,p,axis,across,length,tone):
    """A fan with a central cleft and two folded lobes."""
    out=axis*length
    edge=across*length
    n=unit(np.cross(axis,across))*length
    pit=p+out*.782
    mid=p+out*.408
    for side in (-1,1):
        a=p+out*.398+edge*.226*side+n*.058
        b=p+out*.756+edge*.483*side+n*.108
        c=p+out*.951+edge*.335*side+n*.071
        tip=p+out+edge*.099*side+n*.022
        bilateral(d,(p,a,mid),tone)
        bilateral(d,(mid,a,b,c),tone)
        bilateral(d,(mid,c,tip,pit),tone)


def canopy(d,site):
    rng=d.rng
    ends=[]
    with d.at("Copperwood branch forks"):
        for p in site.gallery:
            if p.name.startswith(("Primary Branch","Secondary Branch")):
                a,b=p.at(-Y),p.at(Y)
                ends.extend((a+(b-a)*.62,b))
                if p.name.startswith("Primary"):
                    d.rod(a-Y*.184,a+(b-a)*.452,.144,TEAK,OAK,9,top=.077)
                    d.rod(a+(b-a)*.422,b,.081,BARK_SUN,OAK,7,top=.043)
        for p in site.gallery:
            if not p.name.startswith("Amber Leaf Cluster "): continue
            # Every original cluster receives a real twig. Avoid a new stem through the upper crown.
            base=min(ends,key=lambda e:np.linalg.norm(e-p.center))
            if np.linalg.norm(base-p.center)>.141:
                elbow=base+(p.center-base)*rng.uniform(.38,.69)-Y*.051
                d.rod(base,elbow,.025,BARK_SUN,OAK,6,top=.017)
                d.rod(elbow,p.center,.017,"975837",OAK,5,top=.01)
    for p in site.gallery:
        if not p.name.startswith("Amber Leaf Cluster "): continue
        side="West" if p.center[0]<0 else "East"
        with d.at("Ginkgo "+side):
            bias=unit(vec((p.center[0],0,p.center[2]-3.75)))
            inverse=np.linalg.inv(p.basis).T
            count=23
            offset=rng.uniform(0,pi*2)
            major=rng.choice(COPPER)
            for k in range(count):
                t=offset+2.399963*k
                y=-.96+1.846*k/(count-1)
                radius=(1-y*y)**.5
                direction=vec((sin(t)*radius,y,cos(t)*radius))
                n=unit(inverse@direction)
                point=p.at(direction*.5)
                normal=unit(.57*n+.28*bias+vec((sin(t)*.73,-.42,cos(t)*.75)))
                across=unit(vec((cos(t),rng.uniform(-.44,.43),-sin(t))))
                across=unit(across-normal*np.dot(across,normal))
                tone=major if rng.random()<.373 else rng.choice(COPPER)
                length=rng.uniform(.212,.409)
                if point[1]>6.894 and normal[1]>0: normal[1]*=-1
                golden_fan(d,point-.051*normal,normal,across,length,tone)


def trunk(d):
    """Tapered bark around the existing cylindrical trunk and eight buttress roots."""
    count=27
    rows=[]
    for h,r,offset in ((.406,.847,.0),(.524,.729,.01),(.683,.612,.029),(1.145,.477,.057),
                       (1.973,.398,.088),(2.976,.36,.047),(3.373,.348,.028),(3.691,.386,.009),
                       (3.874,.411,.005),(4.073,.341,.0)):
        row=[]
        for k in range(count):
            a=k*pi*2/count
            full=1+.053*sin(7*a+offset)+.047*cos(5*a+.2*h)
            radius=r*full
            lean=.034*sin((h-.643)*1.216)
            row.append(vec((radius*sin(a+offset)+lean,h,radius*1.119*cos(a+offset))))
        rows.append(row)
    for i in range(count):
        j=(i+1)%count
        tone=d.rng.choice(("563825","704834","64432f","704835","714b37","66432d"))
        for prev,nxt in zip(rows,rows[1:]):
            a,b,c,e=prev[i],prev[j],nxt[j],nxt[i]
            d.face((a,b,c,e),tone,OAK,uv=vec(((a[1],0),(a[1],.143),(e[1],.143),(e[1],0))))
    for i in range(8):
        a=radial(i*45+11)
        turn=radial(i*45+32)
        b=Y*.517+a*.811
        d.rod(a*.291+Y*1.037,b,.129,BARK,OAK,7,top=.117)
        d.rod(b,turn*1.571+Y*.464,.114,BARK,OAK,7,top=.041)


def frond(d,base,forward,h,w,tone):
    out=unit(forward)
    lateral=unit(np.cross(Y,out))*w
    a=base+out*h*.319+Y*h*.544
    b=base+out*h*.773+Y*h*.748
    tip=base+out*h+Y*h*.576
    for sign in (-1,1):
        left=a+lateral*sign-Y*h*.047
        right=b+.679*lateral*sign-Y*h*.044
        bilateral(d,(base,left,a),tone)
        bilateral(d,(a,left,right,b),tone)
        bilateral(d,(b,right,tip),tone)


def understory(d):
    rng=d.rng
    with d.at("Limestone mulch",TRUNK):
        d.turn(ZERO,((2.39,.411),(2.382,.456)),"584e3d",STONE,58)
        for k in range(64):
            a=radial(137.508*k)
            r=rng.uniform(.736,2.369)
            size=rng.uniform(.046,.194)
            tone=rng.choice(("918671","958d77","d3c7a9","655d50","70695d"))
            d.ovoid(a*r+Y*.456,(size,size*rng.uniform(.41,.735),size*.816),tone,STONE,7,3,smooth=False)
        trunk(d)
    with d.at("Fern bed",TRUNK):
        for k in range(47):
            angle=137.508*k
            r=rng.uniform(.944,2.113)
            base=radial(angle)*r+Y*.448
            style=rng.randrange(3)
            length=rng.uniform(.476,.849) if r<1.7 else rng.uniform(.3,.539)
            for j in range(9):
                direction=radial(j*131.62+rng.uniform(-15,15)+angle)
                tone=rng.choice(FOLIAGE[style:style+6])
                size=length*rng.uniform(.561,1.063)
                frond(d,base,direction,size,size*(.141-.038*style),tone)
        for i in range(9):
            a=radial(i*40)
            p=a*2.211+Y*.465
            d.rod(p,p+Y*.048,.086,BLACKENED,STEEL,10)
            d.rod(p+Y*.047,p+Y*.053,.062,WARM,LENS,10)
            if i%3==1: d.lamp(p+Y*.197,1.138,.366,"ffe6b7")


def rim(d):
    with d.at("Garden ledge",TRUNK):
        trim(d,2.393,2.795,.338,.092,TEAK,OAK)
        trim(d,2.385,2.792,.432,.063,MARBLE,STONE)
        trim(d,2.748,2.76,.116,.222,BLACKENED,STEEL)
        trim(d,2.756,2.78,.292,.023,"7ab7ad",LENS)
        trim(d,2.773,2.788,.375,.018,BRASS,STEEL)
    with d.at("Planter lettering frame",(0,0,1.01)):
        d.box((0,.179,0),(1.64,.303,.111),INK,ENAMEL)
        d.box((0,.063,0),(1.938,.13,.212),BRONZE,STEEL)
        # A small recessed diffuser behind the original plaque. Soft spill reaches the plinth.
        d.box((0,.208,-.061),(1.753,.066,.041),BLACKENED,STEEL)
        d.box((0,.193,-.083),(1.591,.014,.009),"86c7be",LENS)
        for x in (-.591,0,.591):
            d.lamp((x,.18,-.104),.496,.765,"98e2d9")
        for x in (-1.026,1.026):
            d.box((x,.573,-.025),(.034,.667,.096),BRASS,STEEL)
            d.box((x,.236,.374),(.077,.217,.814),BRONZE,STEEL)
        for y in (.258,.898):
            d.box((0,y,-.036),(2.072,.031,.084),BRASS,STEEL)
        for x in (-.821,.821):
            d.box((x,.586,-.069),(.084,.517,.018),BLACKENED,STEEL)
            for y in (.399,.789):
                d.rod((x,y,-.078),(x,y,-.086),.015,BRASS,STEEL,6)


def seating(d,site):
    with d.at("Curved leather seating"):
        for bench in (p for p in site.gallery if p.name.startswith("Radial Bench ")):
            with d.at(pos=bench.center,yaw=bench.yaw):
                d.curved((0,-.434,-.18),(.738,.092,.564),.063,BLACKENED,STEEL,3,.013)
                d.curved((0,-.379,-.18),(.676,.028,.502),.051,BRASS,STEEL,3)
                d.box((0,-.269,-.18),(.641,.277,.469),TEAK,OAK)
                d.curved((0,-.093,0),(1.883,.029,.677),.075,BRONZE,STEEL,4,.009)
                for x in (-.461,.461):
                    d.curved((x,.102,0),(.905,.024,.689),.079,LEAF,CLOTH,6,.008)
                d.box((0,-.051,.384),(1.829,.051,.017),BRONZE,STEEL)
                for x in (-.691,-.234,.234,.691):
                    d.rod((x,-.052,.392),(x,-.052,.397),.009,BRASS,STEEL,7)


def fit(d,site,art):
    rim(d)
    seating(d,site)
    understory(d)
    canopy(d,site)
