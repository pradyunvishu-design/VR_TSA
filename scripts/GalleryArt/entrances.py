"""A fitted metal surround. Keep the existing live window, labels and selection surfaces clear."""
from math import pi,sin,cos
from survey import Z,vec
from geometry import ENAMEL,LENS,OAK,STEEL,unit
from materials import BAY,BAY_BRIGHT,BIRCH,BLACKENED,BRASS,BRONZE,CHAMPAGNE,CHROME,INK,OAK_GOLD,TEAK,WARM


def edge(d,center,w,h,radius,band,depth,tone,finish=STEEL):
    """A small-radius, bent sheet-metal frame with open centre and a turned lip."""
    def profile(inset):
        points=[]
        for i,(cx,cy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
            middle=vec(center)+vec((cx*(w*.5-radius),cy*(h*.5-radius),0))
            for j in range(6):
                a=pi*.5*(i+j/5)
                points.append(middle+(radius-inset)*vec((cos(a),sin(a),0)))
        return points
    outer=profile(0)
    inner=profile(band)
    for i,(p,q) in enumerate(zip(outer,inner)):
        a,b=outer[i-1],inner[i-1]
        d.face((a,b,q,p),tone,finish)
        d.face((a,p,p+Z*depth,a+Z*depth),tone,finish)
        d.face((b,b+Z*depth,q+Z*depth,q),tone,finish)


def lamp(d,index):
    # A narrow head aligns with the exhibit's existing spotlight.
    central=index==2
    for s in (-1,1):
        x=s*(1.681 if central else .839)
        d.rod((x,5.544,.338),(x,5.817,.338),.042,BRONZE,STEEL,8)
        d.rod((x,5.789,.342),(x,5.789,-2.142),.035,BLACKENED,STEEL,8)
        d.rod((x,5.536,.103),(x,5.794,-.73),.027,BRONZE,STEEL,8)
        d.rod((x,5.792,-2.112),(x,7.609,-2.112),.011,BRONZE,STEEL,6)
        if central:
            # A split track leaves the existing high PULSE sign open over the central exhibit.
            d.rod((1.456*s,5.784,-2.112),(1.783*s,5.784,-2.112),.049,BLACKENED,STEEL,10)
    if not central:
        d.rod((-.913,5.784,-2.112),(.913,5.784,-2.112),.049,BLACKENED,STEEL,10)
    for x in ((-1.559,1.559) if central else (-.493,.493)):
        with d.at(pos=(x,5.788,-2.112)):
            d.rod((0,0,0),(0,-.31,0),.024,BRONZE,STEEL,7)
            a=vec((0,-.266,0))
            u=unit(vec((-x*.36,-1,.587)))
            d.rod(a,a+.289*u,.101,BLACKENED,ENAMEL,12)
            d.rod(a+.269*u,a+.311*u,.114,BRASS,STEEL,12)
            d.rod(a+.311*u,a+.319*u,.082,WARM,LENS,12)


def blade(d,site,art,index):
    portal=site.exhibits[index]
    tone=BAY[index]
    bright=BAY_BRIGHT[index]
    with d.at(f"Exhibit {index+1:02} trim",portal.center,portal.yaw):
        # Margin to the original glass is 3 cm. The lower frame stops behind the text.
        edge(d,(0,2.786,-.201),3.099,4.85,.128,.061,.162,BRONZE)
        edge(d,(0,2.757,-.215),2.733,4.308,.084,.033,.104,CHROME)
        for s in (-1,1):
            x=s*1.685
            d.box((x,2.800,.029),(.261,5.241,.127),TEAK,OAK,mapped="s")
            d.box((s*1.811,2.791,.246),(.079,5.356,.696),OAK_GOLD,OAK,mapped="we")
            d.box((s*1.813,2.791,-.105),(.109,5.338,.028),BRONZE,STEEL)
            for off in (-.065,0,.065):
                d.box((x+off,2.849,-.037),(.036,5.077,.018),BIRCH,OAK)
            d.box((x,1.356,-.056),(.218,1.941,.047),tone,ENAMEL,mapped="s")
            d.box((x,2.362,-.076),(.22,.036,.017),bright,LENS)
            code="no" if s<0 else "mark"
            d.sign((x,1.559,-.083),.19,.262,art[code+str(index)],tint="e4ece7")
            for y in (.441,2.271):
                d.rod((x,y,-.076),(x,y,-.09),.013,CHAMPAGNE,STEEL,8)
            d.box((x,2.878,-.056),(.196,.898,.044),tone,ENAMEL,mapped="s")
            for k in range(6):
                d.box((x,2.527+k*.054,-.083),(.117,.019,.009),INK,STEEL)
            # Recessed side return to distinguish portals seen from an oblique approach.
            d.box((s*1.857,2.81,.239),(.046,5.201,.443),tone,ENAMEL,mapped="ew")
            d.box((s*1.869,2.816,.027),(.041,5.115,.072),CHAMPAGNE,STEEL)
        d.box((0,5.314,.004),(3.586,.283,.119),INK,ENAMEL,mapped="s")
        d.box((0,5.464,.161),(3.782,.167,.922),OAK_GOLD,OAK,mapped="ds")
        d.box((0,5.507,-.309),(3.794,.067,.059),BRASS,STEEL)
        d.box((0,5.399,-.317),(3.603,.024,.044),bright,LENS)
        d.box((0,.301,.016),(3.561,.26,.115),TEAK,OAK)
        d.box((0,.261,-.058),(3.636,.028,.058),BRASS,STEEL)
        d.box((0,.117,-.151),(3.751,.052,.042),BRONZE,STEEL)
        d.box((0,.049,-.137),(3.633,.046,.019),tone,ENAMEL)
        lamp(d,index)
