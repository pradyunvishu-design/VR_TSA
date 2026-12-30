"""Reusable workshop hardware at human scale. All dimensions in metres."""
from math import cos, sin, pi
from geometry import X, Y, Z, ZERO, OAK, STONE, CLOTH, STEEL, GLAZE, ENAMEL, PAINT, PRINT, SIGN, LENS

GRAPH = "273841"
STEEL_BLUE = "466271"
LIGHT = "a9b8be"
PAPER = "ede9de"
HAZARD = "e5a73d"
RUBBER = "262c33"
RED = "ad3929"


def staff_chair(d, x, z, yaw, textile="345b64"):
    """Suspended office chair, five-star swivel base. Seat top .495 m, face local +Z."""
    with d.at(pos=(x,0,z),yaw=yaw):
        for i in range(5):
            with d.at(yaw=i*72):
                d.rod((0,.063,.271),(0,.129,.271),.022,GRAPH,STEEL,7)
                d.rod((-.027,.041,.262),(.027,.041,.262),.039,RUBBER,CLOTH,8)
                d.beam((0,.17,0),(0,.116,.279),.041,.047,GRAPH,ENAMEL)
        d.turn(ZERO,((.046,.129),(.051,.173),(.042,.204),(.042,.31)),GRAPH,ENAMEL,10)
        d.rod((0,.261,0),(0,.403,0),.031,LIGHT,STEEL)
        d.curved((0,.405,0),(.503,.064,.464),.084,GRAPH,ENAMEL,3,.019)
        d.curved((0,.456,.012),(.485,.078,.453),.081,textile,CLOTH,3,.023)
        d.beam((0,.384,-.101),(0,.402,-.262),.071,.036,GRAPH,ENAMEL)
        d.beam((0,.395,-.25),(0,.857,-.305),.068,.04,GRAPH,ENAMEL)
        with d.at(pos=(0,.777,-.228),pitch=-8):
            d.curved(ZERO,(.449,.392,.067),.029,GRAPH,PAINT,2,.016)
            d.curved((0,0,.041),(.411,.359,.057),.025,textile,CLOTH,2,.016)
        d.rod((.078,.373,0),(.263,.341,.049),.008,GRAPH)
        d.rod((.258,.342,.049),(.293,.342,.049),.019,RUBBER)


def staff_screen(d, pos, graphic, yaw=0):
    """LCD, adjustable stem, keyboard rows and mouse. Viewed from local -Z."""
    with d.at(pos=pos,yaw=yaw):
        d.curved((0,.012,0),(.237,.024,.143),.016,GRAPH,ENAMEL,2)
        d.box((0,.134,.029),(.061,.252,.046),GRAPH,ENAMEL)
        with d.at(pos=(0,.304,0),pitch=5):
            d.box(ZERO,(.525,.367,.045),GRAPH,ENAMEL)
            d.sign((0,.006,-.024),.498,.337,graphic)
            d.box((.19,-.174,-.024),(.013,.003,.002),"95ffc7",LENS)
        d.curved((0,.013,-.195),(.335,.025,.127),.011,GRAPH,ENAMEL,2)
        for r in range(4):
            d.box((0,.027,-.172+r*.023),(.314,.009,.017),STEEL_BLUE,CLOTH)
        d.box((-.015,.027,-.234),(.133,.009,.019),STEEL_BLUE,CLOTH)
        d.ovoid((.22,.014,-.218),(.031,.018,.051),GRAPH,ENAMEL,9,4)


def clipboard(d, pos, paper, yaw=0):
    with d.at(pos=pos,yaw=yaw):
        d.box((0,.007,.0),(.34,.014,.255),"996c41",OAK)
        d.panel((0,.015,0),X*.303,Z*.215,PAPER,PRINT,paper)
        d.box((0,.020,.108),(.113,.014,.031),LIGHT,STEEL)
        with d.at(pos=(.13,.023,-.033),yaw=18):
            d.rod((0,0,-.08),(0,0,.053),.008,GRAPH,ENAMEL,6)
            d.rod((0,0,-.08),(0,0,-.096),.008,LIGHT,STEEL,6,.002)


def guard(d, pos, width, yaw=0, tone=HAZARD, height=1.018):
    with d.at(pos=pos,yaw=yaw):
        for side in (-1,1):
            x = (width*.5-.083)*side
            d.box((x,.022,0),(.154,.036,.163),GRAPH,STEEL)
            d.turn((x,0,0),((.057,.027),(.057,.23),(.041,.25),(.041,height),
                             (.033,height+.027),(.022,height+.031)),tone,ENAMEL,9)
            d.rod((x,.543,0),(x,.655,0),.042,GRAPH,CLOTH,9)
        for y in (.402,height):
            d.rod((-.5*width+.068,y,0),(.5*width-.068,y,0),.031,tone,ENAMEL,8)


def curb_post(d, x, z):
    with d.at(pos=(x,0,z)):
        d.curved((0,.023,0),(.226,.046,.231),.035,GRAPH,STEEL,2)
        d.turn(ZERO,((.091,.042),(.091,.972),(.084,1.009),(.061,1.031),(.029,1.041)),HAZARD,ENAMEL,12)
        for y in (.56,.797):
            d.rod((0,y,0),(0,y+.126,0),.092,GRAPH,CLOTH,12)


def work_light(d, pos, length=1.48, hue="f5f8fc"):
    """Sealed strip light. Light intensity stays constant for its visible diffuser."""
    with d.at(pos=pos):
        d.box((0,.037,0),(length,.101,.162),STEEL_BLUE,STEEL)
        d.box((0,-.025,0),(length-.078,.04,.145),hue,LENS)
        for x in (-.42,.42):
            d.box((x*length,-.001,0),(.014,.115,.169),LIGHT,STEEL)


def cylinder(d, pos, yaw=0):
    """A wall-mounted fire extinguisher with hose and bracket. Noninteractive furnishing."""
    with d.at(pos=pos,yaw=yaw):
        d.box((0,.89,.104),(.167,.306,.049),RUBBER,STEEL)
        d.turn((0,.46,0),((.075,0),(.092,.025),(.092,.468),(.068,.517),(.032,.532)),RED,GLAZE,12)
        d.rod((0,.982,0),(0,1.046,0),.03,GRAPH,STEEL)
        d.rod((0,1.035,0),(.139,1.023,0),.012,RUBBER,STEEL)
        d.rod((0,1.046,0),(.133,1.069,0),.011,RED,ENAMEL)
        d.turn((0,.631,0),((.094,0),(.094,.149)),PAPER,PAINT,12)
        d.rod((0,1.01,0),(-.135,1.,0),.013,GRAPH,CLOTH)
        d.rod((-.135,1.,0),(-.128,.631,0),.014,GRAPH,CLOTH)
        d.rod((-.128,.631,0),(-.117,.538,0),.019,RUBBER,ENAMEL,8,.035)


def locker(d, pos, number, tone, yaw=0, width=.401):
    with d.at(pos=pos,yaw=yaw):
        total=number*width
        d.box((0,.907,.004),(total,1.702,.502),GRAPH,PAINT)
        d.box((0,.043,0),(total-.082,.086,.419),RUBBER,STEEL)
        d.box((0,1.788,.0),(total+.045,.057,.556),LIGHT,STEEL)
        for i in range(number):
            x=(i-(number-1)*.5)*width
            d.box((x,.914,-.256),(width-.014,1.676,.023),tone,ENAMEL)
            for y in (1.48,1.541,1.602,.245,.297,.349):
                d.box((x,y,-.27),(width*.59,.012,.009),GRAPH,PAINT)
            d.box((x,1.38,-.274),(.156,.072,.013),GRAPH,STEEL)
            d.box((x,1.38,-.282),(.129,.046,.003),PAPER,PAINT)
            d.box((x-.31*width,1.004,-.279),(.049,.143,.028),GRAPH,STEEL)
            d.rod((x-.31*width,1.038,-.293),(x-.31*width,1.038,-.315),.017,LIGHT,STEEL)
