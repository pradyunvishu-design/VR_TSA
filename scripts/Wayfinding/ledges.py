"""Five lower cabinets, trail map surround and register. The usable shelf faces stay clear."""
from waypoints import LEDGES, LAYOUT, LOG, CHART
from equipment import badge, PEWTER, SEAL, BRONZE
from geometry import OAK, PAINT, STEEL, ENAMEL, SIGN

BLUE="274455"
ELM="b9885b"
WALNUT="745036"
PINE="936444"
SEA="194839"
IRON="253638"
LINEN="e7e1cb"


def drawer_pull(d, x, y, front, w, ink):
    for side in (-1,1):
        d.box((x+side*(.5*w-.026),y,front-.006),(.027,.038,.025),"334245",STEEL)
    d.rod((x-w*.5,y,front-.019),(x+w*.5,y,front-.019),.012,ink,STEEL,8)


def console(d,atlas,i):
    key=LEDGES[i]
    with d.at("Proxy Public ledge "+key,LAYOUT[key],yaw=-90):
        d.box((0,.91,0),(1.32,.065,.68),LINEN,STEEL)
        for x in (-.52,.52):
            d.box((x,.445,0),(.095,.87,.53),PEWTER,STEEL)
    with d.at(key,LAYOUT[key],yaw=-90):
        wall=(SEA,BLUE,"3c5155","294847",PINE)[i]
        trim=(BRONZE,PEWTER,"e1a43b","b95232","ac8561")[i]
        panel=(WALNUT,BLUE,"263c45","293531","845d41")[i]
        finish=OAK if i in (0,4) else ENAMEL
        # Adjustable feet, recessed kick, boxed ends around the original supports, stone edge and shadow gap.
        for side in (-1,1):
            for dz in (-.218,.218):
                d.rod((side*.53,.002,dz),(side*.53,.095,dz),.047,IRON,ENAMEL,10)
            d.box((side*.52,.064,0),(.117,.122,.552),IRON,STEEL)
        d.curved((0,.109,0),(1.178,.111,.56),.022,IRON,STEEL,2,.006)
        d.curved((0,.493,0),(1.213,.685,.581),.029,wall,finish,3,.005)
        d.curved((0,.178,0),(1.224,.047,.59),.034,trim,STEEL,3,.004)
        d.curved((0,.847,0),(1.242,.035,.605),.031,panel,finish,2,.003)
        d.box((0,.867,0),(1.206,.024,.572),SEAL,STEEL)
        d.curved((0,.903,0),(1.328,.027,.688),.012,trim,STEEL,2,.004)
        for side in (-1,1):
            # Recessed end panels with protected upper lip.
            with d.at(yaw=side*90):
                d.box((0,.519,-.605),(.453,.549,.014),panel,finish)
                if i in (0,4):
                    for j in range(6):
                        d.box(((j-2.5)*.069,.520,-.615),(.059,.538,.016),
                              ELM if (j+i)%3==1 else PINE,OAK,faces="wesud")
                elif i==1:
                    badge(d,(0,.52,-.612),.436,.511,.014,.028,ELM,OAK)
                    for y in (.319,.367,.415):
                        d.box((0,y,-.622),(.274,.012,.009),IRON,STEEL)
                else:
                    for row in range(6):
                        d.box((0,.327+row*.057,-.614),(.339,.018,.014),SEAL,ENAMEL)
                    d.box((0,.767,-.618),(.402,.033,.016),trim,PAINT)
        badge(d,(0,.698,-.294),1.035,.252,.027,.026,trim,STEEL)
        d.sign((0,.698,-.312),.997,.228,atlas[str(i)])
        # The wall side is accessible from the narrow outside aisle.
        d.box((0,.521,.289),(1.078,.562,.017),panel,finish,faces="wenu")
        for side in (-1,1):
            d.box((side*.517,.523,.3),(.031,.569,.022),trim,finish)
            d.box((side*.556,.511,-.293),(.029,.614,.022),trim,STEEL)
        if i==0:
            # Coffee bar detailing matches the turned staves on the espresso counter.
            for j in range(19):
                d.box(((j-9)*.055,.378,-.296),(.025,.297,.029),ELM if j%3 else WALNUT,OAK)
            d.box((0,.533,-.295),(1.035,.024,.037),BRONZE,STEEL)
        elif i==1:
            # Twin service drawers, each with a recessed grip.
            for side in (-1,1):
                x=side*.259
                badge(d,(x,.381,-.293),.501,.317,.022,.021,"396078")
                d.box((x,.441,-.305),(.314,.044,.009),SEAL,ENAMEL)
                drawer_pull(d,x,.44,-.306,.267,PEWTER)
                d.box((x,.308,-.304),(.099,.039,.014),PEWTER,STEEL,faces="sud")
        elif i==2:
            # Reinforced parcel hatch. The sign names this stop only.
            badge(d,(0,.38,-.293),1.019,.317,.024,.017,"233745")
            d.box((0,.438,-.306),(.874,.104,.009),SEAL,ENAMEL)
            d.box((0,.473,-.319),(.892,.036,.017),PEWTER,STEEL)
            for j in range(8):
                d.box((-.444+j*.127,.283,-.315),(.080,.032,.022),trim,PAINT)
        elif i==3:
            for j in range(2):
                y=.298+j*.162
                badge(d,(0,y,-.294),1.026,.143,.023,.018,"9f422c")
                d.box((0,y+.03,-.309),(.919,.044,.023),IRON,ENAMEL)
                d.box((0,y+.047,-.32),(.923,.018,.021),PEWTER,STEEL)
                d.box((-.391,y-.026,-.309),(.156,.038,.012),LINEN,PAINT)
        else:
            for j in range(6):
                d.box(((j-2.5)*.17,.382,-.293),(.163,.328,.031),PINE if j%3 else ELM,OAK)
            for side in (-1,1):
                for y in (.283,.471):
                    d.rod((side*.455,y,-.302),(side*.455,y,-.317),.017,IRON,STEEL,8)
            d.box((0,.542,-.307),(1.044,.026,.029),WALNUT,OAK)


def chart(d, atlas):
    with d.at("Proxy Ridge map", LAYOUT[CHART]):
        d.box((0,1.41,.02),(1.56,.83,.085),SEA,ENAMEL)
        d.box((0,1.42,-.032),(1.45,.71,.014),LINEN,PAINT)
        d.box((0,.99,-.17),(1.36,.055,.32),PEWTER,STEEL)
    with d.at(CHART,LAYOUT[CHART]):
        # Align the chart background with the existing five raised path segments. Their front is z=-.0545.
        d.sign((0,1.42,-.042),1.45,.71,atlas["chart"],finish=SIGN,tint="e9ecec")
        for side in (-1,1):
            x=.62*side
            d.box((x,.844,.10),(.116,1.680,.155),PINE,OAK)
            d.box((x,.130,.10),(.134,.256,.161),IRON,STEEL)
            d.box((x,1.399,.085),(.126,.845,.103),WALNUT,OAK)
            d.box((side*.757,1.41,.011),(.063,.835,.113),PINE,OAK)
            for y in (1.093,1.72):
                d.rod((side*.757,y,-.039),(side*.757,y,-.055),.016,IRON,STEEL,8)
            # Tucked inside the projection of the map shelf.
            d.beam((x,.679,.083),(x,.939,-.248),.060,.059,WALNUT,OAK)
            d.box((x,.93,-.143),(.066,.073,.32),PINE,OAK)
        d.box((0,1.795,.014),(1.565,.067,.129),PINE,OAK)
        d.box((0,1.033,-.003),(1.54,.054,.079),WALNUT,OAK)
        d.box((0,1.846,.014),(1.581,.052,.154),WALNUT,OAK)
        d.curved((0,1.882,.011),(1.587,.032,.160),.022,"dce6e5",PAINT,3,.008)
        d.box((0,.981,-.33),(1.365,.067,.018),PINE,OAK)
        for x,y in ((-.58,1.18),(-.32,1.43),(-.08,1.36),(.11,1.53),(.42,1.46),(.57,1.59)):
            d.rod((x,y,-.049),(x,y,-.060),.025,"ede1bd",PAINT,10)
            d.rod((x,y,-.059),(x,y,-.067),.014,"aa522d",ENAMEL,9)


def ledger(d):
    with d.at("Proxy Register back",LAYOUT[LOG]):
        d.box((0,1.10,.16),(.82,.35,.065),SEA,ENAMEL)
        d.box((0,.94,-.04),(.79,.055,.46),LINEN,PAINT)
    with d.at(LOG,LAYOUT[LOG]):
        d.box((0,.457,.03),(.138,.912,.142),PINE,OAK)
        d.box((0,.114,.03),(.149,.227,.153),IRON,STEEL)
        d.box((0,1.268,.156),(.827,.035,.088),PINE,OAK)
        d.box((0,1.294,.151),(.832,.027,.104),WALNUT,OAK)
        d.curved((0,1.313,.150),(.829,.019,.107),.014,"dce5e8",PAINT,2,.004)
        d.box((0,.936,-.269),(.799,.058,.017),PINE,OAK)
        d.box((0,.895,-.044),(.713,.052,.414),WALNUT,OAK)
        for side in (-1,1):
            d.box((side*.396,1.104,.158),(.042,.352,.079),PINE,OAK)
            d.box((side*.392,.952,-.036),(.024,.081,.439),ELM,OAK)
            d.beam((0,.636,.033),(side*.258,.861,.032),.054,.061,PINE,OAK)
            for y in (1.007,1.198):
                d.rod((side*.396,y,.124),(side*.396,y,.11),.011,IRON,STEEL,8)
        # A spare pencil at the far left leaves the active fold and the trigger accessible.
        d.box((-.287,.973,-.011),(.044,.012,.223),WALNUT,OAK)
        d.rod((-.287,.987,-.097),(-.287,.987,.059),.008,"d6a041",PAINT,6)
        d.rod((-.287,.987,.057),(-.287,.987,.075),.008,"d3b993",OAK,6,top=.002)
        d.rod((-.287,.987,-.117),(-.287,.987,-.094),.008,"924b3e",ENAMEL,8)
