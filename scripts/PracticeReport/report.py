"""Rebuild the illustrated review on the practice branch from the existing evidence."""

import closing
import evidence
from layout import (
    BOLD,
    FULL,
    HEAVY,
    INK,
    SKY,
    SOFT,
    WHITE,
    M,
    Report,
    W,
)
from rooms import ROOMS


def cover(r):
    r.start(
        "Field notes     /     December edition", "PULSE development record", dark=True
    )
    r.txt("PULSE", M, 166, 123, HEAVY, SKY)
    r.txt("FIRST AID IN VR", W - M, 123, 20, HEAVY, WHITE, 203, True)
    r.txt(
        "Unity 6000.5.10f1   /   Blender 5.3.1", W - M, 144, 10.5, BOLD, SOFT, 203, True
    )
    r.txt("Mac practice branch", W - M, 161, 10.5, BOLD, SOFT, 203, True)
    r.photo("ShowcaseLens/Blender-hub_approach.jpg", 0, 197, W, 345)
    r.txt(
        "BLENDER REIMPORT     /     The gallery and its five entrances",
        M,
        560,
        9.2,
        BOLD,
        SOFT,
    )
    r.txt("Who needs help?", M, 613, 41, HEAVY, WHITE)
    r.para(
        "A customer collects a drink. A diner waits for lunch. Someone in the room begins to struggle. The first decision is where to look.",
        M,
        640,
        FULL,
        15,
        19.6,
        SOFT,
        limit=688,
    )
    r.line(704, color="#34535A")
    r.txt(
        "Five venues     /     Twelve characters     /     Training and assessment",
        M,
        726,
        11.2,
        BOLD,
        SKY,
        FULL,
    )


def overview(r):
    r.start("Orientation", "The project on this Mac", "Start at the gallery")
    r.para(
        "Open the practice branch in Unity Hub, select New Unity Project and load TrainingHub.unity. The existing lobby loads with the five practice entrances when you press Play.",
        M,
        121,
        FULL,
        11.5,
        16,
        limit=157,
    )
    r.photo("BlenderScreens/06-Gallery.png", M, 166, FULL, 335)
    r.caption(
        "MAC BLENDER   /   06   The inspection scene shows the tree, daylight ring and signs. Live portals still need a Play Mode check.",
        518,
        limit=543,
    )
    for i, (label, title, body) in enumerate(
        (
            (
                "01",
                "Earlier gameplay",
                "29 Windows Unity captures preserve the previous baseline and its test records.",
            ),
            (
                "02",
                "Mac inspection",
                "11 full Blender windows show the actual exported meshes, rigs and materials.",
            ),
            (
                "03",
                "Offline tests",
                "Code and geometry checks verify specific cases. Unity and device testing remain open.",
            ),
        )
    ):
        x = M + i * 182
        r.tag(label, x, 564)
        r.section(x, 588, 162, title, body, 653, 10.2)
    r.bottom(
        "Save the full Editor window with the Game tab, the TrainingHub and FIRST180_Lobby scenes in the Hierarchy and a visible entrance. Enter one room and return.",
        ("Screenshot register", "BlenderScreens/README.md"),
    )


def cast(r):
    r.start("People", "The cast and ROOK", "A familiar face in a different role")
    r.para(
        "Each visit assigns an eligible adult to an ordinary job before the incident. The same adult never fills two patient roles on one visit. Children stay in family groups away from the industrial floors.",
        M,
        120,
        FULL,
        11,
        15.6,
        limit=153,
    )
    r.photo("BlenderScreens/09-Amara-Rig.png", M, 171, 297, 187)
    r.tag("09   /   Mac Blender", 356, 186, 212)
    r.section(
        356,
        211,
        211,
        "A movable cast",
        "Inspection copies protect the 12 supplied originals. The character pipeline checks bone alignment, two levels of mesh detail, clothing and points where equipment meets the body.",
        351,
        10.5,
    )
    for x, file, cap in (
        (M, "10-Face-Controls.png", "10   /   Amara’s facial controls"),
        (312, "11-ROOK.png", "11   /   ROOK’s three poses"),
    ):
        r.photo("BlenderScreens/" + file, x, 373, 261, 164)
        r.caption("MAC BLENDER   " + cap, 554, x, 262)
    r.para(
        "ROOK uses short written instructions and gestures in Training. After a patient gives permission, the instruction advances. In assessment the robot stays silent and out of view.",
        M,
        587,
        FULL,
        11,
        15,
        limit=635,
    )
    r.link("Character checks", "Cast/Verification.md", M, 648)
    r.link("ROOK animation", "RookMotion/README.md", 169, 648)
    r.bottom(
        "Select the active adult and expand the bones in the Hierarchy. Capture a second visit with a different adult, then the ROOK card open during a correction.",
        ("Cast gallery", "Cast/README.md"),
    )


def room(r, num, record):
    name, subject, png, caption, before, heading, delta, action, capture, ref = record
    r.start(f"Location   {num:02d} of 05", name, name)
    r.tag(subject, M, 120)
    r.photo("BlenderScreens/" + png, M, 136, FULL, 335)
    r.caption(f"MAC BLENDER   /   0{num}   " + caption, 487, limit=504)
    r.photo(
        "../ExpandedVenues/" + f"{num:02d}-routine.jpg", M, 520, 202, 114, link=False
    )
    r.caption("WINDOWS PLAY MODE   /   " + before, 647, M, 205)
    r.txt(heading, 260, 531, 19.4, HEAVY, INK, 307)
    r.para(delta, 260, 550, 310, 10.2, 13.25, limit=594)
    r.para(action, 260, 609, 310, 10.2, 13.25, limit=652)
    r.bottom(capture, ("Room notes", ref))


def main():
    r = Report()
    cover(r)
    overview(r)
    cast(r)
    for num, record in enumerate(ROOMS, 1):
        room(r, num, record)
    evidence.discovery(r)
    evidence.contact(r)
    evidence.hands(r)
    evidence.speech(r)
    evidence.analytics(r)
    closing.rehearsal(r)
    closing.tests(r)
    closing.review(r)
    r.done()


if __name__ == "__main__":
    main()
