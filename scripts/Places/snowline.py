"""North Ridge landforming, local talus, mountain profiles and snow-loaded spruce."""
from math import pi, cos, sin
import numpy as np
from geometry import X,Y,Z,ZERO,PAINT,STONE,OAK,STEEL,LENS,vec,unit

SNOW,ICE="cfdeed","9fbdcd"
BARK="60483c"


def facet(d, pts, toward, tone, mat=PAINT, smooth=.0):
    p=vec(pts)
    n=unit(np.cross(p[1]-p[0],p[2]-p[0]))
    if np.dot(n,toward)<0:
        p=p[::-1]; n=-n
    normals=None
    if smooth:
        normals=np.tile(unit(n*(1-smooth)+toward*smooth),(len(p),1))
    d.face(p,tone,mat,normals=normals)


def skyline(d,rings,center):
    """Close the horizon with two glaciated cirques separated by a wooded pass.

    The shape is continuous across the 360-degree seam. Fold crests bend down the slopes,
    with broken cornices on the gentler faces and exposed rock on steep cutaways.
    """
    n=len(rings)
    profile=vec(((0,11),(14,15),(29,22),(39,9),(47,13),(60,17),(71,22),(91,9),
                 (103,12),(114,19),(126,16),(147,11),(157,18),(164,15),(174,9),
                 (185,11),(199,20),(207,16),(217,21),(232,12),(245,16),
                 (269,8),(284,15),(300,11),(312,21),(335,13),(351,8),(360,11)))
    field=[]
    for i in range(n):
        a=2*pi*i/n
        ray=vec((sin(a),0,cos(a)))
        valley=max(0,(-ray[2]-.61)/.39)
        pass_radius=41.65+3.31*cos(6*a)+1.09*sin(17*a)
        peak_radius=67.27+5.74*cos(9*a)+1.82*sin(20*a)
        pass_height=6.32+2.61*cos(4*a)+1.43*sin(9*a)-valley*11.82
        column=[rings[i][-2]]
        for j in range(1,19):
            if j<=5: r=31.523+(pass_radius-31.523)*j/5
            elif j<=14: r=pass_radius+(peak_radius-pass_radius)*(j-5)/9
            else: r=peak_radius+(97-peak_radius)*(j-14)/4
            theta=a+.004*(j-14)*cos(8*a)+.0041*sin(j+i*17)
            h=np.interp((theta%(2*pi))*180/pi,profile[:,0],profile[:,1])
            h+=1.543*sin(19*theta)+.99*cos(47*theta)+.67*sin(78*theta)
            fold=.71*sin(32*theta+.51*j)+.65*sin(53*theta-.83*j)+.31*cos(75*theta)
            if j<=5:
                y=column[0][1]+(pass_height-column[0][1])*j/5
            elif j<=8:
                y=pass_height+(-4.08-.87*valley-pass_height)*(j-5)/3
            elif j<=14:
                y=-4.08-.87*valley+(h+4.08+.87*valley)*((j-8)/6)**1.19
            else:
                y=h-(j-14)*4.73
            r+=.43*fold
            y+=fold*.593+d.rng.uniform(-.652,.68)
            column.append(center+vec((sin(theta)*r,y,cos(theta)*r)))
        field.append(column)
    for i in range(n):
        for j in range(len(field[0])-1):
            a,b=field[i][j:j+2]
            f,c=field[(i+1)%n][j:j+2]
            for pts in ((a,b,c),(a,c,f)):
                normal=unit(np.cross(pts[1]-pts[0],pts[2]-pts[0]))
                slope=abs(normal[1])
                height=(pts[0][1]+pts[1][1]+pts[2][1])/3
                # Slope-dependent snowline. Keep the wooded ridge darker than the high peaks.
                if j<=7 and height<7:
                    tone=d.rng.choice(("637c7b","84979d","768790")) if slope<.8 else "a9bfc9"
                elif height>8 and slope>.43:
                    tone=d.rng.choice(("d1ddeb","c7d6e5","d4dfe4"))
                elif slope>.68:
                    tone="a1b6c8"
                else:
                    tone=d.rng.choice(("627587","536a7e","738799"))
                facet(d,pts,Y,tone,PAINT,.101 if j>=8 else .212)


def landscape(d):
    # Elliptical skirts follow the original rectangular path perimeter before falling into the valley.
    center=vec((0,0,-8.16))
    rng=d.rng
    n=192
    with d.at("Shoulders of the pass"):
        rings=[]
        for i in range(n):
            a=2*pi*i/n
            ray=vec((sin(a),0,cos(a)))
            r=min(9.71/max(.01,abs(ray[0])),18.04/max(.01,abs(ray[2])))
            drop=max(0,(-ray[2]-.61)/.39)
            top=1.28+.79*sin(6*a)+.47*cos(a*14)
            rings.append([center+ray*(r-.09)-Y*.034,
                           center+ray*(r+.722)+Y*(top*.29-.96*drop),
                           center+ray*(r+3.081)+Y*(top-.51-4.43*drop+rng.uniform(-.212,.352)),
                           center+ray*(r+7.315)+Y*(top*1.38-.44-9.251*drop+rng.uniform(-.864,1.225)),
                           center+ray*31.523+Y*(top-.61-13.564*drop),
                           center+ray*54.361+Y*(-5.902-8*drop)])
        for i in range(n):
            for k in range(4):
                a,b=rings[i][k:k+2]
                e,c=rings[(i+1)%n][k:k+2]
                for pts in ((a,b,c),(a,c,e)):
                    tone=rng.choice(("c0d2df","cfdee2","acbccb","c4d3d9"))
                    facet(d,pts,Y,tone,PAINT,.34)
    with d.at("Snowline and glacier cirque"):
        skyline(d,rings,center)


def talus(d,x,z,w,h,depth,y=-.05):
    with d.at(pos=(x,y,z),yaw=d.rng.uniform(-28,28)):
        rings=[]
        n=d.rng.randrange(6,10)
        for i in range(n):
            a=2*pi*i/n
            point=vec((w*sin(a),0,depth*cos(a)))*d.rng.uniform(.86,1.12)
            rim=point*.883+Y*h*d.rng.uniform(.45,.85)
            rings.append((point*.816-Y*h*.2,point+Y*h*.253,rim,rim+Y*h*.081+point*.044,
                          point*.56+Y*h*d.rng.uniform(.917,1.06)))
        for k in range(n):
            for j in range(4):
                p,q=rings[k][j:j+2]
                s,r=rings[(k+1)%n][j:j+2]
                toward=unit(.5*(p+s))
                for tri in ((p,q,r),(p,r,s)):
                    if j>=2:
                        facet(d,tri,toward,SNOW,PAINT,.22)
                    else:
                        facet(d,tri,toward,d.rng.choice(("525c66","717477","656763","786e68")),STONE)
            facet(d,(rings[k][-1],rings[(k+1)%n][-1],Y*h*1.098),Y,"dce4e8",PAINT,.52)


def limb(d,p,rad,angle,depth,green,ice):
    """A hooked evergreen tip with two smaller side lobes and an undercut needle fringe."""
    out=vec((sin(angle),0,cos(angle)))*rad
    side=vec((cos(angle),0,-sin(angle)))*rad
    end=p+out-Y*depth
    mid=p+.371*out-Y*depth*.078
    low=Y*(rad*.128)
    root=p-low
    for direction in (side,-side):
        a=p+.473*out+.354*direction-Y*depth*.399
        b=p+.744*out+.308*direction-Y*depth*.886
        c=p+.637*out+.14*direction-Y*depth*.714
        for tri in ((p,mid,a),(mid,b,a),(mid,c,b),(mid,end,c)):
            facet(d,tri,Y,ice,PAINT,.22)
        facet(d,(a,b,root),unit(direction-Y),green)
        facet(d,(root,b,b-low*.53),unit(direction),green)
        facet(d,(root,b-low*.53,end-low*.495),-Y,green)
        facet(d,(end-low*.495,end,c),unit(direction),green)
        facet(d,(end-low*.495,c,b-low*.53),unit(direction),green)


def spruce(d,x,z,h,y=0,detailed=True):
    rng=d.rng
    palette=rng.choice((("22423d","2e5848","446454"),("25434b","305459","3d6865"),
                        ("26413c","42594d","556e5e")))
    ice=rng.choice(("b8cfdd","ccdce8","c3d7e4"))
    with d.at(pos=(x,y,z),yaw=rng.random()*360):
        d.turn(ZERO,((h*.027,-.477),(h*.021,.36),(h*.012,h*.585),(h*.002,h*.994)),
               rng.choice(("625145","574139","775544")),OAK,7,smooth=False)
        snow=rng.uniform(.361,.784)
        if detailed:
            tiers=rng.choice((9,10,11))
            for i in range(tiers):
                t=i/tiers
                height=h*(.232+.743*t)
                radius=h*(.218-.186*t)
                count=8 if i<7 else 6
                for j in range(count):
                    a=pi*2*j/count+i*1.133+rng.uniform(-.143,.164)
                    p=Y*(height+rng.uniform(-.088,.066))
                    limb(d,p,radius*rng.uniform(.815,1.229),a,h*(.04+.065*(1-t)),
                         rng.choice(palette),ice if rng.random()<snow+.23*t else palette[2])
            for i in range(4):
                limb(d,Y*h*.979,.049*h,i*pi*.5,.063*h,palette[1],ice)
        else:
            for i in range(6):
                t=i*.173
                r=h*(.201-.162*t)
                base=h*(.15+t*.834)
                apex=Y*(base+h*(.277-.123*t))
                points=[]
                for j in range(8):
                    angle=j*2*pi/8+.89*i
                    spread=r*rng.uniform(.586,1.183)
                    points.append(vec((sin(angle)*spread,base+h*rng.uniform(-.045,.036),cos(angle)*spread)))
                for j,p in enumerate(points):
                    q=points[(j+1)%8]
                    out=unit((p+q)*.5-Y*base)
                    facet(d,(p,q,apex),out,palette[(i+j)%3])
                    if rng.random()<snow+.242*t:
                        fraction=rng.uniform(.12,.37)
                        a=p*(1-fraction)+apex*fraction
                        b=q*.72+apex*.28
                        facet(d,(a+out*r*.068,b+out*r*.06,apex+Y*.017),out,ice)


def forests(d):
    rng=d.rng
    for side,label in ((-1,"West"),(1,"East")):
        with d.at(label+" spruce stands"):
            for j,z in enumerate((-22.35,-18.854,-15.133,-11.785,-8.554,-5.33,-2.033,1.667,5.492,8.473)):
                x=side*rng.uniform(11.403,12.641)
                spruce(d,x,z+rng.uniform(-.691,.452),rng.uniform(4.946,8.244),.018,detailed=(j%4!=2))
            for j in range(26):
                x=side*rng.uniform(13.79,22.218)
                z=rng.uniform(-26.415,11.173)
                spruce(d,x,z,rng.uniform(3.765,9.723),.079,False)
        with d.at(label+" verge"):
            for j,z in enumerate((-22.13,-20.873,-18.662,-15.864,-12.827,-11.969,-8.828,-6.218,
                                  -4.719,-2.279,.036,2.468,4.798,7.661,9.833)):
                x=side*rng.uniform(10.154,11.261)
                talus(d,x,z,rng.uniform(.353,1.183),rng.uniform(.619,1.227),rng.uniform(.613,1.244))
                d.ovoid((side*rng.uniform(9.982,10.618),-.062,z+.648),(.713,.423,1.379),
                        rng.choice((SNOW,"cadae5","c2d6e4")),PAINT,10,4)
    with d.at("Upper forest"):
        for j in range(11):
            spruce(d,-10.16+2.318*j,rng.uniform(10.97,14.661),rng.uniform(4.44,8.669),-.148,j%3==0)
        for j in range(27):
            spruce(d,rng.uniform(-20,20),rng.uniform(14.683,22.47),rng.uniform(4.888,9.398),0,False)
        for x in (-9.73,-8.07,-5.883,-1.512,-.162,2.474,5.077,7.199):
            talus(d,x,10.537,rng.uniform(.666,1.333),rng.uniform(.596,1.266),.94)
    with d.at("Lookout escarpment"):
        for k in range(15):
            x=k*1.494-10.619
            talus(d,x,-27.346,rng.uniform(.6,1.327),rng.uniform(.687,1.551),1.286,-.987)
        for k in range(14):
            side=1 if k%2 else -1
            x=side*rng.uniform(10.677,22.943)
            z=rng.uniform(-35.013,-26.158)
            spruce(d,x,z,rng.uniform(4.517,7.212),-.14-max(0,-z-25.381)*.714,False)
