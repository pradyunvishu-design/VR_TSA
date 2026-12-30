"""A fine terrazzo band, coffered perimeter and naturally lit oculus fitted to the 32-sided room."""
from math import tan,pi
from survey import CENTER,TRUNK,X,Y,Z,vec
from geometry import CLOTH,CONCRETE,ENAMEL,LENS,OAK,PAINT,SIGN,STEEL,STONE
from materials import (BAY,BIRCH,BLACKENED,BRASS,BRONZE,CERAMIC,CHAMPAGNE,CHROME,GROUND,INK,
                       INLAY,OAK_DARK,OAK_GOLD,OYSTER,TEAK,WARM,radial,ribbon,trim,wrap)


def paving(d,site):
    with d.at("Limestone paving",CENTER):
        # The veneer sits 2 mm over the inset floor. Both original guide strips and the
        # charcoal runner remain higher. The walking and teleport surfaces do not change.
        d.panel((0,.002,0),X*28.828,Z*28.828,GROUND,CONCRETE,mapped=True,tex=1.292)
        for radius,width,tone,material in ((7.823,.031,BRONZE,STEEL),(7.86,.174,INLAY,STONE),
                                           (8.036,.018,BRASS,STEEL),(9.234,.025,BRONZE,STEEL),
                                           (12.875,.327,INLAY,STONE),(13.236,.022,BRASS,STEEL)):
            ribbon(d,radius,radius+width,.004,tone,material)
        for i,portal in enumerate(site.exhibits):
            with d.at(yaw=portal.yaw):
                for s in (-1,1):
                    d.panel((1.203*s,.006,9.762),X*.024,Z*1.003,BAY[i],STEEL)
                    d.panel((1.198*s,.006,8.683),X*.016,Z*1.111,BRASS,STEEL)
                for k in range(3):
                    d.panel((0,.0055,9.817+k*.106),X*(.652-.142*k),Z*.027,BAY[i],ENAMEL)
    with d.at("Planter border",TRUNK):
        for r,w,tone in ((2.76,.155,BLACKENED),(2.924,.035,BRONZE),(3.131,.013,BRASS),
                         (4.238,.013,BRONZE),(4.275,.129,INLAY),(4.419,.035,BRONZE)):
            ribbon(d,r,r+w,.005,tone,STONE if tone==INLAY else STEEL)
    with d.at("Linen runner details"):
        for x in (-1.948,1.948):
            d.panel((x,.009,-7.4),X*.023,Z*5.551,BRASS,STEEL)
        for z in (-10.15,-4.644):
            d.box((0,.009,z),(4.085,.011,.036),CHAMPAGNE,STEEL)
        for j in range(4):
            d.panel((0,.010,-5.024-.061*j),X*(3.806-.126*j),Z*.018,"445455",CLOTH)


def oculus(d,art):
    with d.at("Oculus daylight",CENTER):
        # The original frosted diffuser is directly behind this disc.
        uv=art["dome"]
        span=uv[2]-uv[0]
        def coord(pt):
            return uv[0]+span*(.5+.5*vec((pt[0],pt[2]))/4.316)
        center=Y*7.455
        for k in range(64):
            a=center+4.304*radial(k*360/64)
            b=center+4.304*radial((k+1)*360/64)
            d.face((center,b,a),"ffffff",SIGN,uv=(coord(center),coord(b),coord(a)))
    with d.at("Clerestory and oculus metalwork",CENTER):
        trim(d,4.207,4.678,7.119,.071,BLACKENED,STEEL)
        wrap(d,4.212,7.179,.293,BRONZE,STEEL,inside=True)
        trim(d,4.233,4.415,7.084,.04,CHAMPAGNE,STEEL)
        trim(d,4.422,4.512,7.095,.031,WARM,LENS)
        trim(d,1.369,1.454,7.361,.105,CHROME,STEEL)
        trim(d,2.861,2.919,7.393,.074,CHROME,STEEL)
        for i in range(12):
            with d.at(yaw=30*i):
                d.box((0,7.379,2.851),(.084,.134,2.873),CHROME,STEEL)
                d.box((0,7.294,2.857),(.049,.041,2.877),BLACKENED,STEEL)
                d.box((0,7.275,4.184),(.135,.247,.111),BRASS,STEEL)
        d.lamp((0,6.893,0),6.419,.27,"fff3df")


def molding(d,y,r,h,depth,tone,finish,mapped=""):
    """True 5.625 degree mitres prevent coplanar overlaps at the 32 panel joints."""
    near,far=r-depth*.5,r+depth*.5
    w=near*tan(pi/32)
    v=far*tan(pi/32)
    d.panel((0,y,near),X*2*w,Y*h,tone,finish,mapped="s" in mapped)
    d.panel((0,y,far),-X*2*v,Y*h,tone,finish)
    for side in (-1,1):
        yy=y+side*h*.5
        d.panel((0,yy,r),X*2*w*side,Z*depth,tone,finish,mapped=side<0 and "d" in mapped)
        for edge in (-1,1):
            pts=[(w*edge,yy,near),(w*edge,yy,far),(v*edge,yy,far)]
            d.face(pts if side*edge>0 else pts[::-1],tone,finish)


def petals(d,site):
    with d.at("Rift oak ceiling"):
        for p in site.gallery:
            if not p.name.startswith("Timber Ceiling Petal "): continue
            w,h,l=p.size
            with d.at(pos=p.center):
                d.r=p.orientation
                y=-h*.5
                d.panel((0,y-.009,0),Z*l,X*w,OAK_GOLD,OAK,mapped=True,tex=1.469)
                for x in (-1,1):
                    d.box((x*(w*.5-.023),y-.021,0),(.033,.052,l-.026),TEAK,OAK)
                    d.box((x*w*.287,y-.012,0),(.012,.009,l-.096),OAK_DARK,OAK)
                    d.box((x*.101,y-.012,0),(.008,.008,l-.143),TEAK,OAK)
                # Pin lights are recessed in every third timber petal.
                if int(p.name[-2:])%3==1:
                    for at in (-.626,l*.5-.771):
                        d.rod((0,y-.018,at),(0,y-.065,at),.144,BLACKENED,STEEL,10)
                        d.rod((0,y-.066,at),(0,y-.068,at),.107,WARM,LENS,10)
    with d.at("Walnut soffit",CENTER):
        for i in range(32):
            with d.at(yaw=11.25*i):
                molding(d,7.248,13.768,.361,1.469,BIRCH,OAK,mapped="d")
                molding(d,7.141,13.025,.174,.104,BRONZE,STEEL)
                molding(d,7.069,12.981,.048,.058,WARM,LENS)
                molding(d,7.033,13.427,.081,.048,TEAK,OAK)


def window(d,art,i):
    # Backlit fritted glass breaks the height of this room without cutting the perimeter.
    if i%4==0:
        d.box((0,5.156,14.237),(.487,3.713,.187),OAK_GOLD,OAK,mapped="s")
        for x in (-.169,-.086,0,.086,.169):
            d.box((x,5.186,14.113),(.039,3.628,.087),BIRCH,OAK)
        return
    d.box((0,5.793,14.273),(2.751,2.207,.139),BLACKENED,STEEL)
    with d.at("Frosted clerestory"):
        d.sign((0,5.794,14.198),2.592,2.043,art["haze"])
    for x in (-1.299,1.299):
        d.box((x,5.789,14.15),(.066,2.209,.166),BRONZE,STEEL)
    for x in (-.432,.432):
        d.box((x,5.79,14.163),(.034,2.113,.081),CHROME,STEEL)
    for y in (4.747,6.863):
        d.box((0,y,14.151),(2.743,.064,.197),BRONZE,STEEL)
    d.box((0,5.196,14.162),(2.62,.051,.097),CHROME,STEEL)
    if i%2:
        d.lamp((0,5.396,13.866),3.484,.436,"eff7ff")


def perimeter(d,art):
    with d.at("Porcelain wall and timber ledger",CENTER):
        for i in range(32):
            with d.at(yaw=11.25*i):
                # Keep the source wall base and hand rail. The thin lining stands 25 mm
                # clear of the original wall, just behind its existing rail.
                d.panel((0,3.581,14.344),X*28.688*tan(pi/32),Y*7.128,CERAMIC if i%4 else OYSTER,
                        PAINT,mapped=True,tex=2.6)
                molding(d,.405,14.256,.049,.094,BRONZE,STEEL)
                molding(d,.756,14.298,.644,.067,TEAK,OAK,mapped="s")
                molding(d,1.16,14.27,.03,.121,BIRCH,OAK)
                molding(d,1.205,14.31,.031,.052,BRASS,STEEL)
                molding(d,3.659,14.289,.095,.134,BIRCH,OAK)
                molding(d,4.571,14.248,.142,.173,OAK_GOLD,OAK)
                molding(d,4.464,14.209,.073,.147,BRONZE,STEEL)
                molding(d,4.421,14.166,.017,.041,WARM,LENS)
                for x in (-1.364,1.364):
                    d.box((x,2.838,14.307),(.024,3.147,.062),OYSTER,PAINT)
                if i%4==0:
                    for x in (-1.19,1.19):
                        d.box((x,4.106,14.204),(.117,5.734,.229),TEAK,OAK)
                        d.box((x,4.118,14.075),(.058,5.727,.039),BIRCH,OAK)
                window(d,art,i)
    with d.at("Institute lintel"):
        # Support the existing title quad at Z 17.6. Its mesh and texture stay untouched.
        d.box((0,6.552,17.722),(4.403,1.689,.224),INK,ENAMEL)
        for x in (-2.19,2.19):
            d.box((x,6.554,17.611),(.064,1.712,.061),BRASS,STEEL)
        for y in (5.729,7.37):
            d.box((0,y,17.606),(4.316,.046,.071),BRASS,STEEL)
        for x in (-1.652,1.652):
            d.box((x,6.376,18.011),(.196,1.133,.538),BRONZE,STEEL)
        d.lamp((0,6.712,17.093),1.978,.406,"acf4e8")


def fit(d,site,art):
    paving(d,site)
    perimeter(d,art)
    oculus(d,art)
    petals(d,site)
