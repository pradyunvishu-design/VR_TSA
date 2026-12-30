"""Selected pre-incident configuration for a static inspection. Pivots use the project scripts' metre grid."""
from functools import cache
import re
import numpy as np
import yaml

from layout import ASSETS, guids, xyz
from reimport import (Piece, affine, in_frame, material, obj_mesh, primitive, read_fbx, text_plate)


@cache
def props():
    raw = (ASSETS/"Resources/RoutineProps.asset").read_text().split("MonoBehaviour:")[1]
    return yaml.load(raw, Loader=yaml.CSafeLoader)


def palette(key):
    return material(guids()[props()[key]["guid"]])[0]


def prop(index, at, floor=None, roll=0):
    item = props()["items"][index]
    file = guids()[(item["mesh"] if "mesh" in item else item["model"])["guid"]]
    source = obj_mesh(file)
    local = source[:, :, :3].reshape(-1, 3)
    box = np.stack((local.min(0), local.max(0)))
    # MeshRenderer.bounds encloses the rotated local axis-aligned mesh bounds.
    pose = affine(rotation=xyz(item["tilt"]))
    longest = (abs(pose[:3,:3])@(box[1]-box[0])).max()
    scale = item["length"]/longest
    transform = affine(at, (0,0,roll), scale) @ pose @ affine(-box.mean(0))
    if floor is not None:
        transform[1,3] += floor+.5 * (abs(transform[:3,:3]) @ (box[1]-box[0]))[1]-at[1]
    color, tex = material(guids()[item["finish"]["guid"]])
    data = in_frame(source, transform)
    data[:, :, 10:14] = color
    return Piece("RoutineProps/"+file.stem, data, "lit", tex)


def block(name, at, size, key, rotation=(0,0,0), wheel=False):
    data = in_frame(primitive(10206 if wheel else 10202), affine(at, rotation, size))
    data[:, :, 10:14] = palette(key)
    return Piece("RoutineStations/"+name, data)


def sign(name, at, em, ink=(1,1,1,1)):
    plate, scale = text_plate(name, em)
    data = in_frame(primitive(10210), affine(at) @ scale)
    data[:, :, 10:14] = ink
    return Piece("RoutineStations/"+name, data, "ink", plate)


def cart(at, words):
    pos = np.array(at)
    for x in (-.77,.77):
        for z in (-.31,.31):
            yield block("Tubular upright", pos+(x,.51,z), (.045,.84,.045), "metal")
            yield block("Trolley wheel", pos+(x,.09,z), (.16,.032,.16), "charcoal", (0,0,90), True)
    yield block("Utility deck", pos+(0,.24,0), (1.68,.055,.76), "metal")
    yield block("Service top", pos+(0,.92,0), (1.72,.065,.81), "linen")
    yield block("Enamel strip", pos+(0,.78,-.37), (1.56,.20,.04), "enamel")
    yield sign(words, pos+(0,.78,-.399), .093)


@cache
def north_anchors(index):
    source = (ASSETS/"Scripts/ScenarioRoutine.cs").read_text()
    points = []
    for field in ("counterProp", "otherItem"):
        matches = re.findall(field+r"\s*=\s*new Vector3\(([^)]*)\)", source)
        assert len(matches)==5, field
        points.append(np.array([float(x.strip().rstrip("f")) for x in matches[index].split(",")]))
    return points


def lunch():
    pieces = read_fbx(ASSETS/"Scenarios/Dining/Resources/RelayLunchService.fbx")
    yield from (pieces[n] for n in ("Hot queue", "Cold queue", "Grill queue"))
    yield from cart((-6.87,0,5.42), "TRAY RETURN")
    for i in range(4):
        yield prop(1, (-7.28,.965+i*.026,5.43))
    for at, waiting in zip(north_anchors(1), [(-6.33,.953,5.638), (6.29,1.185,7.407)]):
        yield prop(1, at)
        yield prop(2, np.array(at)+(0,.029,0))
        yield pieces["Sandwich sleeve"].place(affine(at))
        yield pieces["Clementine"].place(affine(np.array(at)+(.092,.044,-.059)))
        yield pieces["Market roll"].place(affine(waiting))
    for at, yaw in (((-6.39,1.185,7.415),0), ((-5.96,1.064,-24.665),180)):
        rail = affine(at,(0,yaw,0))
        yield pieces["Order rail"].place(rail)
        yield pieces["Garden roll"].place(rail @ affine((.15,.016,0),(0,4,0)))
        yield pieces["Market roll"].place(rail @ affine((-.15,.016,0),(0,-5,0)))
        yield pieces["Enamel tray"].place(rail @ affine((.531,0,0), size=.77))
    yield pieces["Enamel tray"].place(affine((-8.781,1.077,-6.524),(0,-90,0)))


def dispatch():
    yield from cart((-6.52,0,1.36), "DISPATCH")
    yield from cart((6.9,0,3.48), "OUTBOUND")
    spare = (-6.89,1.1185,1.40)
    assert 'new Vector3(-.37f, 1.1185f, .04f)' in (ASSETS/"Scripts/RoutineStations.cs").read_text()
    for at in [spare, *north_anchors(2)]:
        yield prop(3,at)
    pieces = read_fbx(ASSETS/"Scenarios/Parcel/Resources/ParcelDispatch/RiversideFile.fbx")
    yield from (pieces[n] for n in ("Dispatch folio", "Relay Hall slip", "Route rail", "Route index"))
    offset = affine(rotation=(36,-52,0))[:3,:3] @ (0,0,-.006)
    yield pieces["North Ridge slip"].place(affine(offset))


def hardware():
    yield block("Tool rail",(-4.24,1.26,5.10),(1.75,.5,.045),"enamel")
    for i in range(3):
        x = -4.79+i*.52
        yield block("Marked hook",(x,1.25,5.053),(.055,.07,.08),"metal")
        yield prop(4,(x,1.21,5.01),roll=87)
    first, other = north_anchors(3)
    assert "secondProp.rotation = Quaternion.Euler(0f,90f,0f)" in (ASSETS/"Scripts/ScenarioRoutine.cs").read_text()
    yield prop(4,first)
    yield prop(4,(0,0,0)).place(affine(other,(0,90,0)))
    pieces = read_fbx(ASSETS/"Scenarios/Workshop/Resources/PulseWorkshop/WorkshopHardware.fbx")
    bench = affine((.31,.981,-17.83), (0,-90,0))
    yield pieces["Pin bed"].place(bench)
    yield pieces["Ridge bracket"].place(bench @ affine((0,.043,.072),(76,0,0)))
    guard = affine((4.58,1.70,4.065))
    yield pieces["Contact case"].place(guard)
    yield pieces["Pilot strip"].place(guard)
    yield pieces["Contact arm"].place(guard @ affine((-.066,.030,-.084)))


def fold(at):
    for i in (-1,0,1):
        yield block("Map fold", np.array(at)+(i*.07,0,0),(.071,.005,.17),"linen",(0,0,i*5))
        yield block("Trail print", np.array(at)+(i*.07,.005,.009*i),(.070,.004,.010),"enamel",(0,-16,0))


def trail(scene):
    for x in (3.38,4.62):
        yield block("Trail post",(x,.84,3.5),(.10,1.68,.14),"enamel")
    yield block("Map case",(4,1.41,3.42),(1.56,.83,.085),"enamel")
    yield block("Printed panel",(4,1.42,3.368),(1.45,.71,.014),"linen")
    yield sign("RIDGE LOOP",(3.62,1.65,3.349),.085,palette("enamel"))
    path = np.array([(-.58,1.18),(-.32,1.43),(-.08,1.36),(.11,1.53),(.42,1.46),(.57,1.59)])
    for a,b in zip(path,path[1:]):
        x,y = (a+b)*.5
        turn = np.degrees(np.arctan2(*(b-a)[::-1]))
        yield block("Marked hiking route",(4+x,y,3.353),(np.linalg.norm(b-a),.033,.015),"enamel",(0,0,turn))
    yield block("Map shelf",(4,.99,3.23),(1.36,.055,.32),"metal")
    yield block("Register post",(-6.89,.50,-.17),(.12,1,.12),"enamel")
    yield block("Reading shelf",(-6.89,.94,-.24),(.79,.055,.46),"linen")
    yield block("Register back",(-6.89,1.1,-.04),(.82,.35,.065),"enamel")
    yield sign("TRAIL REGISTER",(-6.89,1.12,-.087),.07)
    for at in (*north_anchors(4), (-8.09,.952,-15.66)):
        yield from fold(at)
    post = scene.find("South concourse/Junction post")
    axis = affine((post.mat @ np.array([0,-.5,0,1]))[:3])
    pieces = read_fbx(ASSETS/"Scenarios/Trail/Resources/NorthRidge/RidgeInstruments.fbx")
    for item in ("Loop Cups", "Enamel case", "Loop Live", "Loop Peak", "Loop Plunger"):
        yield pieces[item].place(axis)


def furnishings(scene):
    # The common ledge is unconditional. Show the branch where both errands stay in the north hall.
    yield block("PublicCounter/Worktop", (-8,.91,-16.1),(.68,.065,1.32),"linen")
    for z in (-16.62,-15.58):
        yield block("PublicCounter/Support",(-8,.445,z),(.53,.87,.095),"metal")
    if scene.index < 4:
        yield prop((0,1,3,4)[scene.index],(-8.09,1,-15.66),floor=.943)
    if scene.index == 0:
        for at in north_anchors(0):
            yield prop(0,at)
    elif scene.index == 1:
        yield from lunch()
    elif scene.index == 2:
        yield from dispatch()
    elif scene.index == 3:
        yield from hardware()
    else:
        yield from trail(scene)
