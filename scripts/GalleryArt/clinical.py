"""Bronze sign hardware, cabinet details and two small educational posters on the side walls."""
from survey import CENTER
from geometry import ENAMEL,LENS,OAK,PAINT,PRINT,SOUTH,STEEL,STONE
from materials import (BIRCH,BLACKENED,BRASS,BRONZE,CERAMIC,CHAMPAGNE,INK,LEAF,OAK_GOLD,
                       PORCELAIN,TEAK,WARM)
from entrances import edge


def welcome(d,site,art):
    src=site.parts["Welcome sign"]
    with d.at("Welcome and institute inscription",src.center,src.yaw):
        # The two original text objects are 10 mm in front of their sign. Frame only its perimeter.
        edge(d,(0,0,-.075),5.869,1.552,.093,.038,.089,CHAMPAGNE)
        for x in (-2.634,-2.482,2.482,2.634):
            d.box((x,.098,-.064),(.061,1.027,.023),BRONZE,STEEL)
            d.box((x,.191,-.078),(.015,.504,.009),"87bcb3",LENS)
        d.box((0,-.813,.056),(5.943,.121,.197),TEAK,OAK)
        d.box((0,-.849,-.063),(5.781,.016,.064),WARM,LENS)
        d.box((0,1.016,.054),(5.951,.519,.207),TEAK,OAK,mapped="s")
        d.box((0,1.286,.006),(6.031,.043,.211),BRASS,STEEL)
        d.box((0,1.024,-.069),(4.853,.465,.071),INK,ENAMEL)
        d.sign((0,1.024,-.108),4.751,.38,art["institute"],tint="e9efec")
        for i in (-1,1):
            for j in range(5):
                d.box((i*(2.491+.104*j),1.019,-.06),(.058,.449,.067),BIRCH,OAK)
            d.box((i*1.21,.011,.271),(.147,1.557,.418),BRONZE,STEEL)
        d.lamp((0,1.067,-.626),2.006,.439,"ade5db")


def cabinet(d):
    # White cross and supply label come from the original scene.
    d.box((0,.051,-.003),(1.687,.083,.518),BLACKENED,STEEL)
    d.box((0,1.313,0),(1.661,.031,.517),BRONZE,STEEL)
    d.curved((0,1.352,.001),(1.692,.051,.536),.044,CERAMIC,STONE,5,.011)
    d.box((0,1.172,-.248),(1.561,.151,.028),LEAF,ENAMEL)
    d.box((0,1.175,-.264),(1.469,.022,.013),BRASS,STEEL)
    for s in (-1,1):
        d.box((s*.819,.697,-.248),(.038,1.219,.033),INK,STEEL)
        for y in (.23,.451,1.206):
            d.rod((s*.819,y,-.257),(s*.819,y,-.272),.009,BRASS,STEEL,8)
        for z in (-.182,.185):
            d.box((s*.827,.701,z),(.023,1.226,.036),BRASS,STEEL)
        for z in (-.249,.249):
            d.box((s*.393,.307,z),(.749,.406,.021),LEAF,ENAMEL,mapped="n" if z>0 else "s")
        for i in range(4):
            d.box((s*.393,.183+i*.041,-.263),(.439,.016,.013),INK,STEEL)
        for x in (.105,.346):
            d.rod((s*x,.426,-.251),(s*x,.426,-.281),.012,BRONZE,STEEL,8)
        d.rod((s*.089,.426,-.28),(s*.363,.426,-.28),.014,CHAMPAGNE,STEEL,9)
    for x in (-.686,.686):
        for y in (.579,1.04):
            d.rod((x,y,-.267),(x,y,-.272),.008,BRASS,STEEL,8)


def stations(d,site,art):
    for key in ("SCENARIOS 01-03","SCENARIOS 03-05"):
        station=site.parts[key]
        with d.at("Clinical station hardware",station.center,station.yaw):
            cabinet(d)
            edge(d,(0,2.23,-.096),4.177,1.113,.079,.037,.187,BRONZE)
            for s in (-1,1):
                d.box((s*2.09,2.23,.002),(.041,1.044,.172),BIRCH,OAK)
                d.box((s*.189,1.555,.058),(.051,.381,.272),BRONZE,STEEL)
                d.box((s*.189,1.562,-.081),(.016,.314,.011),BRASS,STEEL)
            d.box((0,1.675,-.004),(4.018,.044,.173),TEAK,OAK)
            d.box((0,1.644,-.046),(3.574,.017,.067),"ebd4a6",LENS)
            # A quiet reverse face for anyone exploring the perimeter.
            d.box((0,2.261,.091),(3.972,.849,.035),BIRCH,OAK,mapped="n")
            d.box((0,2.326,.119),(3.215,.416,.041),CERAMIC,PAINT)
            d.sign((0,2.326,.143),3.146,.328,art["collection"],facing=SOUTH,finish=PRINT)
            d.lamp((0,1.433,-.376),1.014,.54,WARM)


def posters(d,art):
    for index,yaw in enumerate((-90,90)):
        with d.at("Equipment studies",CENTER,yaw):
            # Inside the projection of the original dark wall rail. No text competes with the door labels.
            d.box((0,2.261,14.299),(2.117,1.229,.113),OAK_GOLD,OAK,mapped="s")
            d.box((0,2.261,14.227),(2.068,1.176,.047),BRONZE,STEEL)
            d.box((0,2.261,14.196),(2.028,1.141,.028),PORCELAIN,PAINT)
            d.sign((0,2.261,14.178),1.971,1.082,art["study"+str(index)],finish=PRINT,mapped=True)
            for x in (-.493,.493):
                d.rod((x,3.072,14.351),(x,3.072,14.128),.021,BRONZE,STEEL,8)
            d.rod((-.677,3.072,14.131),(.677,3.072,14.131),.045,CHAMPAGNE,STEEL,10)
            d.box((0,3.029,14.137),(1.281,.014,.043),WARM,LENS)
            d.lamp((0,2.958,13.882),1.788,.721,"fff1d7")


def fit(d,site,art):
    welcome(d,site,art)
    stations(d,site,art)
    posters(d,art)
