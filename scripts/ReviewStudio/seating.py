"""A built-in reading bay and a low coat bench on the entrance wall."""
from studio import BACK, BENCH, DOOR, FRONT
from geometry import CLOTH, ENAMEL, GLAZE, LENS, OAK, PAINT, PRINT, STEEL, STONE, X, Y, Z
from materials import BIRCH, BLACKENED, BRASS, BRONZE, CHAMPAGNE, TEAK, WARM
from stations import plate

PINE = "28524d"
SEA = "608c7a"
PUTTY = "e4d7b9"


def seat(d):
    # The bottom 124 mm stays open. End stiles continue the arms down to the floor.
    d.curved((0, .248, -.024), (1.321, .196, .599), .054, TEAK, OAK, 5, .01)
    d.curved((0, .344, -.014), (1.358, .042, .636), .061, BIRCH, OAK, 4, .006)
    with d.at(pos=(0, .637, .232), pitch=10):
        plate(d, (0, 0, .051), 1.358, .68, .067, .075, TEAK, OAK, 7, .012)
    for side in (-1, 1):
        with d.at(pos=(side*.317, 0, 0)):
            # Two fitted seat pads, piping and softly rolled back cushions.
            d.curved((0, .422, -.059), (.629, .139, .571), .064, SEA, CLOTH, 5, .038)
            d.curved((0, .441, -.059), (.632, .006, .575), .064, PINE, CLOTH, 5, .001)
            with d.at(pos=(0, .705, .186), pitch=11):
                plate(d, (0, 0, 0), .629, .471, .143, .068, SEA, CLOTH, 6, .045)
                plate(d, (0, 0, -.008), .634, .475, .006, .068, PINE, CLOTH, 5, .001)
                for x in (-.156, .156):
                    d.rod((x, .044, -.067), (x, .044, -.075), .012, PINE, CLOTH, 10)
        for z in (-.246, .217):
            foot = (side*.677, .017, z*1.183)
            d.rod(foot, (side*.667, .613, z), .024, TEAK, OAK, 10, top=.031)
            d.rod((foot[0], 0, foot[2]), (foot[0], .072, foot[2]), .027, CHAMPAGNE, STEEL, 10)
        d.curved((side*.666, .617, -.025), (.094, .059, .614), .045, BIRCH, OAK, 6, .014)
        d.curved((side*.666, .579, -.026), (.068, .023, .565), .031, BRONZE, STEEL, 4, .004)


def illustration(d, art):
    with d.at(pos=(2.013, 1.782, FRONT)):
        # Carry the backing past the perimeter light to keep bright pinpoints out of the ribs.
        d.box((0, 0, -.079), (1.394, 2.497, .138), "77543d", OAK, mapped="s")
        for i in range(25):
            x = (i-12)*.056
            d.box((x, 0, -.141), (.039, 2.481, .044), "c49261" if i%3 else "c69868", OAK,
                  faces="swe", tex=1.392)
        plate(d, (0, .011, -.177), 1.264, .922, .058, .029, "594230", OAK, 4, .006)
        d.panel((0, .011, -.21), X*1.22, Y*.875, "f4e9d3", PAINT, mapped=True)
        d.sign((0, .039, -.215), 1.083, .637, art["mountain"], finish=PRINT, mapped=True)
        for sign in (-1, 1):
            d.box((sign*.609, .011, -.213), (.012, .868, .014), CHAMPAGNE, STEEL)
            d.box((0, sign*.434+.011, -.214), (1.206, .011, .012), CHAMPAGNE, STEEL)
            d.rod((.277*sign, .571, -.101), (.277*sign, .571, -.381), .016, BRONZE, STEEL)
        d.curved((0, .574, -.371), (.863, .044, .062), .02, BRASS, STEEL, 4, .006)
        d.box((0, .551, -.369), (.802, .013, .041), WARM, LENS, faces="ds")
        d.lamp((0, .487, -.481), 1.309, .472, "ffdfad")


def table(d, art):
    # Tapered turned oak base, cast shoe and a small limestone top.
    d.turn((0, 0, 0), ((.168, 0), (.183, .007), (.183, .022), (.145, .036)),
           BLACKENED, STEEL, 24)
    d.turn((0, 0, 0), ((.136, .033), (.105, .049), (.081, .097), (.057, .211),
                        (.049, .376), (.068, .465), (.099, .497)), TEAK, OAK, 20)
    d.turn((0, .488, 0), ((.129, 0), (.243, .032), (.251, .041), (.251, .059)),
           CHAMPAGNE, STEEL, 28)
    d.turn((0, .546, 0), ((.25, 0), (.277, .01), (.279, .029), (.272, .037)), PUTTY, STONE, 32)
    with d.at(pos=(-.081, .583, .01), yaw=-17):
        # A single bound notebook and a cloth marker lie on the table.
        for y in (.002, .024):
            d.curved((0, y, 0), (.163, .004, .226), .009, "264f4a", CLOTH, 3)
        d.box((0, .0125, 0), (.154, .019, .217), "f0e5c8", PAINT, faces="swne")
        d.curved((-.078, .013, 0), (.012, .022, .225), .005, PINE, CLOTH, 3)
        d.box((.037, .013, -.112), (.011, .003, .045), "ca8153", CLOTH)
        d.panel((.006, .028, .035), X*.121, Z*.031, "ffffff", PRINT, art["notes"])
    with d.at(pos=(.112, .584, .067)):
        d.turn((0, 0, 0), ((.061, 0), (.061, .006)), TEAK, OAK, 22)
        d.turn((0, 0, 0), ((.03, .005), (.032, .012), (.037, .084), (.034, .087),
                            (.03, .081), (.029, .017)), "f7ead5", GLAZE, 18)
        d.rod((0, .058, 0), (0, .067, 0), .032, "805531", ENAMEL, 18)


def reading(d, art):
    with d.at(BENCH):
        illustration(d, art)
        with d.at(pos=(2.006, 0, 2.205)):
            seat(d)
        with d.at(pos=(2.191, 0, 1.354)):
            table(d, art)
        d.lamp((1.934, 1.617, 1.766), 1.912, .295, "ffefd8")


def coat_bench(d):
    with d.at(DOOR, pos=(-1.645, 0, BACK), yaw=180):
        # A single built-in coat seat distinct from the upholstered pair opposite.
        d.box((0, .237, -.278), (1.799, .312, .433), "71513e", OAK)
        for i in (-1, 0, 1):
            with d.at(pos=(i*.592, .231, -.493)):
                plate(d, (0, 0, 0), .578, .277, .028, .019, BIRCH, OAK, 3)
                d.box((0, .071, -.017), (.199, .026, .012), BRONZE, STEEL)
                d.box((0, .071, -.039), (.212, .012, .049), CHAMPAGNE, STEEL)
        for x in (-.811, .811):
            d.curved((x, .059, -.284), (.092, .122, .39), .026, BLACKENED, STEEL, 4)
        d.curved((0, .384, -.288), (1.878, .061, .505), .041, BIRCH, OAK, 5, .008)
        d.curved((0, .454, -.283), (1.804, .086, .462), .064, "617666", CLOTH, 5, .029)
        d.box((0, 1.108, -.028), (1.873, 1.311, .063), "cbb897", CLOTH, mapped="s", tex=2.281)
        d.box((0, 1.552, -.085), (1.811, .122, .071), TEAK, OAK)
        for i in (-2, -1, 0, 1, 2):
            x = i*.369
            d.rod((x, 1.532, -.117), (x, 1.549, -.209), .013, BRONZE, STEEL, 10)
            d.rod((x, 1.549, -.195), (x, 1.549, -.218), .029, CHAMPAGNE, STEEL, 12)
        d.curved((0, 1.841, -.144), (1.886, .054, .304), .047, BIRCH, OAK, 4, .01)
        d.box((0, 1.801, -.214), (1.686, .027, .047), "805334", STEEL)
        d.box((0, 1.785, -.214), (1.642, .008, .021), WARM, LENS, faces="ds")
        for x in (-.681, .681):
            d.box((x, 1.771, -.151), (.041, .113, .202), BRASS, STEEL)
        d.lamp((0, 1.751, -.266), 1.629, .438, "ffdfac")
