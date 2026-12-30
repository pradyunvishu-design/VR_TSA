"""Ordinary moments in the five scenes. All placements are Unity world metres."""

from interior import bpy, camera, daylight, region, repeat, sky, sunshine, world
from occupants import actor
from routines import dispatch, pickup, register, toolrail, trays
from equipment import indicator, north_benches


def switchback(room):
    camera((-1.046, 1.755, -2.215), (-3.263, 1.393, 5.56), 37.5)
    daylight("Window side", (7.71, 3.41, 2.5), (-3.4, 1, 3.63), 1025, (5, 4), (.928, .969, 1))
    daylight("Café pendants", (-5.14, 3.33, 5.121), (-4.83, .78, 5.78), 382, (5.4, .81), (1, .831, .66))
    daylight("Tables", (-1.84, 3.775, 1.624), (-1.74, .64, 3.24), 367, (3.52, 2.118))
    daylight("Counter fill", (-7.81, 3.11, 2.05), (-5.022, 1.075, 5.826), 272, (2.12, 1.14))
    sunshine((-1, -.182, .327), 3.24)
    daylight("Direct afternoon", (15.8, 4.56, -2.31), (-4, .245, 3.716), 1175, (.72, .46), (1, .83, .65))

    pickup()
    # Lengthen the four counter pendants' cords here only to clear the subtitle.
    lamps = room["Spun brass pendants"]
    for v in lamps.data.vertices:
        if abs(v.co.y + 5.22) < .235 and v.co.z < 3:
            v.co.z -= .191

    actor("Amara", (-4.71, 0, 6.55), 184, "Cafe", joints=(
        ("Spine", 3), ("Head", -3), ("Head", 6, "Z"), ("UpperArm_R", -10),
        ("Forearm_R", -53), ("UpperArm_L", -19), ("Forearm_L", -64)))
    actor("Olivia", (-4.698, 0, 4.61), 26, joints=(
        ("Head", -4), ("Head", 21, "Z"), ("UpperArm_R", -10), ("Forearm_R", -42),
        ("UpperArm_L", 8), ("Forearm_L", -18)))

    near = actor("Marcus", (-.05, .5005, 3.13), -101, pose="sit", joints=(
        ("Spine", 4), ("Head", -9), ("Thigh_R", 5), ("Thigh_L", 5),
        ("UpperArm_L", -14), ("Forearm_L", 5), ("Forearm_L", 24, "Z"),
        ("UpperArm_R", -8), ("Forearm_R", -16), ("Forearm_R", -20, "Z")))
    near += actor("Maya", (-1.98, .5005, 3.08), 97, pose="sit", joints=(
        ("Head", -6), ("Head", -6, "Z"), ("Thigh_R", 12), ("Thigh_L", 11),
        ("Foot_R", 19), ("Foot_L", 17), ("UpperArm_L", 2), ("Forearm_L", 12),
        ("Forearm_L", 29, "Z"), ("UpperArm_R", 3), ("Forearm_R", 19), ("Forearm_R", -37, "Z")))
    seats = room["Espresso seating"]
    near += [region(seats, "Conversation", (-2.51, -.1, 2.19), (.46, 1.03, 3.74), move=True)]
    near += [region(lamps, "Dining shade", (-1.51, 2., 2.44), (-.49, 4.9, 3.46), move=True)]
    for i, (x, z, yaw) in enumerate(((-1.464, 2.956, 160), (-.578, 2.87, 9))):
        near += [repeat(room["Window booths"], f"Coffee {i}", (8.53, .736, -16.418), (x, .76, z),
                        ((.121, .0001, .121), (.121, .135, .121)), yaw)]
    near += [repeat(seats, "Plant", (7.92, .76, 4.61), (-1.031, .76, 3.259),
                    ((.19, .0001, .19), (.19, .287, .19)), 19)]
    return near, (-1, .76, 2.95), (-5.032, 3.426, 8.522)


def relay_hall(room):
    camera((.874, 1.733, -3.343), (.12, 1.971, 7.8), 49.7)
    sky((.991, 1.284, 1.55), (.153, .683, 1.559), 1.35)
    bpy.context.scene.view_settings.exposure = -.755
    sunshine((-.361, -1, .263), 2.86, (1, .923, .742), 1.6)
    daylight("Clerestory", (0, 4.681, 2.77), (0, .52, 4.03), 706, (4.11, 7.54), (.756, .869, 1))
    for s in (-1, 1):
        x = 6.25 * s
        daylight("Serving lights", (x, 2.394, 7.571), (x, 1.104, 8.09), 218, (3.83, .629))
        daylight("Prep kitchen", (x, 3.27, 10.51), (x, 1.29, 10.93), 293, (3.31, 1.14), (.728, .884, 1))
        daylight("Tables and menu", (x * .804, 3.899, 3.73), (x * .77, .861, 5.508),
                 363, (3.12, 3.18), (.912, .977, 1))
    daylight("Front hall", (.319, 3.28, -.67), (0, 1.18, 5.8), 380, (4.15, 1.73), (.837, .959, 1))
    daylight("Morning", (9.377, 2.811, 3.41), (3.2, 1.216, 3.663), 324, (3.12, 1.89), (.864, .949, 1))

    trays()
    actor("Ethan", (-6.736, .012, 8.836), 161, "Cafe", joints=(
        ("Spine", 7), ("Head", 11), ("UpperArm_L", -25), ("UpperArm_R", -17),
        ("Forearm_L", -30), ("Forearm_R", -32)))
    actor("Amara", (6.312, .012, 8.818), -161, "Cafe", joints=(
        ("Chest", -6, "Z"), ("Head", 2), ("UpperArm_R", -21), ("Forearm_R", -50),
        ("UpperArm_L", -19), ("Forearm_L", -50)))
    actor("Sofia", (4.583, .005, 6.534), 26, joints=(
        ("Head", -4), ("UpperArm_R", -12), ("Forearm_R", -26), ("UpperArm_L", 7), ("Forearm_L", -21)))
    near = actor("Daniel", (-4.41, .49, 3.05), 86, pose="sit", joints=(
        ("Spine", 4), ("Head", -7), ("Thigh_L", 8), ("Thigh_R", 7),
        ("UpperArm_L", -8), ("Forearm_L", -19), ("Forearm_L", 12, "Z"),
        ("UpperArm_R", -7), ("Forearm_R", -9), ("Forearm_R", -13, "Z")))
    near += actor("Noah", (-2.49, .49, 3.208), -97, pose="sit", joints=(
        ("Spine", 2), ("Head", -8), ("Thigh_L", 7), ("Thigh_R", 9),
        ("UpperArm_L", 2), ("Forearm_L", 13), ("Forearm_L", 27, "Z"),
        ("UpperArm_R", 4), ("Forearm_R", 16), ("Forearm_R", -34, "Z")))
    near += actor("Evelyn", (5.82, .49, 5.41), 169, pose="sit", joints=(
        ("Spine", 11), ("Head", 20), ("Thigh_L", 15), ("Thigh_R", 17), ("Foot_L", 24), ("Foot_R", 26),
        ("UpperArm_L", -8), ("Forearm_L", -23), ("Forearm_L", 24, "Z"),
        ("UpperArm_R", -7), ("Forearm_R", -20), ("Forearm_R", -19, "Z")))
    near += actor("Olivia", (.416, .005, 3.084), -98, pose="walk",
                  joints=(("Head", 9, "Z"), ("Forearm_L", -3), ("Forearm_R", -7)))
    dining = room["Long communal tables"]
    near += [region(dining, "West table", (-5.01, -.02, 1.98), (-1.927, 1.05, 5.52), move=True),
             region(dining, "East table", (3.54, -.02, 2.92), (6.91, 1.05, 5.98), move=True)]
    for i, (x, z) in enumerate(((-3.69, 3.045), (-3.21, 3.059), (5.627, 4.673))):
        near += [repeat(dining, f"Tea service {i}", (-8.199, .74, -1.232), (x, .76, z),
                        ((.278, .0001, .197), (.278, .173, .197)), (-90, 90, 0)[i])]
    return near, (-3.45, .76, 3.65), (0, 3.396, 7.381)


def parcel_exchange(room):
    camera((3.956, 1.521, -4.279), (-2.925, 1.966, 4.693), 41.4)
    sky((.861, 1.179, 1.719), (.248, .594, 1.436), 1.435)
    bpy.context.scene.view_settings.exposure = -.475
    sunshine((-.402, -1, -.865), 6.12, (1, .867, .656), 1.27)
    for x in (-5.614, 1.57, 6.891):
        for z in (-1.643, 5.23):
            daylight("Loading strip", (x, 5.16, z), (x, .371, z+.76), 377, (.51, 2.23), (.972, .977, 1))
    for side in (-1, 1):
        daylight("Receiving", (6.41*side, 4.161, 7.8), (6.51*side, .661, 6.438),
                 279 - 7*side, (2.963, .75), (.836, .931, 1))
    daylight("High window", (4.55, 5.675, 1.07), (-.991, 1.117, 3.63), 719, (4.13, 2.45), (.78, .88, 1))
    daylight("Fill", (3.841, 3.41, -2.93), (1.423, 1.189, .31), 315, (3.817, 2.7), (.831, .961, 1))

    dispatch()
    actor("Marcus", (-6.489, .006, .484), 49, "Work", joints=(
        ("Chest", 7, "Z"), ("Head", 6, "Z"), ("UpperArm_L", -9),
        ("Forearm_L", -44), ("UpperArm_R", -18), ("Forearm_R", -64)))
    actor("Ethan", (-5.078, .006, 1.303), -113, "Work", joints=(
        ("Head", 1), ("Forearm_R", -17), ("UpperArm_L", -4), ("Forearm_L", -21)))
    actor("Amara", (1.478, .027, 6.564), -12, "Work", pose="walk")
    yaw = 193
    near = actor("Sofia", (1.931, .011, .572), yaw, "Work", pose="carry",
                 joints=(("Head", -13, "Z"), ("Head", 3)))
    p = near[0].parent.matrix_world @ world((0, .893, .371))
    near += [repeat(room["Cross-dock parcels"], "Small freight", (-7.9, .015, 1.85), (-p.x, p.z, -p.y),
                    ((.223, .001, .223), (.223, .386, .223)), yaw - 186)]
    return near, (1.931, 1.02, .572), (0, 4.94, 8.729)


def fabrication(room):
    camera((.587, 1.693, -3.043), (-.156, 1.812, 5.416), 44.6)
    indicator()
    # The vice, issued tools and the fitting station move as one foreground group.
    # The drill press remains behind its glass guard on the opposite side of the aisle.
    near = toolrail() + north_benches()[:-1] + [room["Bench and tool issue"]]
    sky((1.127, 1.384, 1.814), (.321, .721, 1.673), 1.517)
    bpy.context.scene.view_settings.exposure = -.894
    sunshine((.946, -.312, .367), 7.51, (1, .762, .46), 1.39)
    daylight("Morning side", (-9.561, 4.06, 2.78), (-3.83, 1.115, 4.36), 942, (4.221, 1.24), (1, .838, .652))
    daylight("Glazed alley", (9.54, 4.08, 3.32), (2.331, 1.003, 3.05), 738, (3.911, 1.19), (.72, .877, 1))
    daylight("Task", (-4.18, 2.344, 4.873), (-4.16, 1.73, 5.21), 74, (2.86, .123), (1, .879, .669))
    daylight("Locked cell", (3.34, 2.32, 4.22), (3.32, 1.38, 4.51), 116, (1.631, .211), (.711, .959, 1))
    for x in (-3.931, 2.871):
        daylight("Aisle", (x, 4.941, 2.628), (x, .734, 4.84), 573, (.65, 2.23), (.984, .946, .83))
        daylight("Loading", (x, 3.91, 6.86), (x*.843, 2.57, 8.244), 226, (2.1, .61), (1, .774, .573))
    daylight("Soft fill", (-1.521, 3.85, -.492), (-1.377, 1.251, 3.757), 375, (3.141, 2.56), (.756, .874, 1))
    near += actor("Daniel", (-4.831, .008, 3.628), 35, "Work", joints=(
        ("Spine", 11), ("Head", 16), ("UpperArm_L", -27), ("Forearm_L", -33),
        ("UpperArm_R", -12), ("Forearm_R", -18)))
    near += actor("Olivia", (-3.562, .008, 3.613), -99, "Work", joints=(
        ("Spine", 5), ("Chest", 12, "Z"), ("Head", 1), ("Head", -23, "Z"),
        ("UpperArm_L", -16), ("Forearm_L", -67), ("UpperArm_R", -11), ("Forearm_R", -53)))
    actor("Marcus", (1.882, .008, 3.044), 66, "Work", joints=(
        ("Head", 3), ("Chest", -2, "Z"), ("UpperArm_L", -6),
        ("Forearm_L", -13), ("UpperArm_R", -13), ("Forearm_R", -53)))
    actor("Ethan", (-.107, .003, 6.636), -107, "Work", pose="walk", joints=(("Head", 7, "Z"),))
    return near, (-4.15, .97, 4.75), (0, 3.927, 8.641)


def north_ridge(room):
    camera((-2.18, 1.454, -2.87), (-3.766, 2.036, 2.215), 70.7)
    register()
    sky((.609, .976, 1.513), (.046, .321, 1.26), 1.407)
    sunshine((-.643, -.677, .664), 5.674, (1, .841, .66), 2.07)
    bpy.context.scene.view_settings.exposure = -.828
    daylight("Refuge pendant", (-5.14, 2.604, 2.84), (-5.082, .79, 3.46), 284, (1.16, 1.19), (1, .572, .243))
    daylight("Wood stove", (-6.895, .692, 4.47), (-6.51, .693, 2.4), 42, (.48, .45), (1, .347, .095))
    for x in (-6.928, -3.072):
        daylight("Lantern", (x, 1.978, 1.298), (x, 1.566, .519), 21, (.215, .184), (1, .647, .213))
    daylight("Snow bounce", (-2.353, 1.651, -2.121), (-1.792, 1.204, .921),
             54, (2.27, 1.54), (.876, .908, 1))
    actor("Maya", (-4.813, .2, 1.712), 143, "Cold", joints=(
        ("Head", -4), ("Head", 14, "Z"), ("Forearm_R", -13), ("UpperArm_L", -12),
        ("UpperArm_L", 58, "Y"), ("Forearm_L", 103, "Y"), ("Hand_L", 16, "Y")))
    near = actor("Amara", (-1.626, .002, .911), -75, "Cold", pose="walk",
                 joints=(("Head", 14, "Z"), ("Forearm_R", -11), ("UpperArm_L", -4)))
    near += actor("Lucas", (-.677, .002, .721), -69, "Cold", pose="walk",
                  joints=(("Head", -15, "Z"), ("Head", -9), ("UpperArm_L", -15), ("Forearm_L", -17)))
    return near, (-1.626, 1.1, .911), (-5, 3.113, 1.118)


SHOTS = {"Switchback": switchback, "RelayHall": relay_hall, "ParcelExchange": parcel_exchange,
         "Fabrication": fabrication, "NorthRidge": north_ridge}
