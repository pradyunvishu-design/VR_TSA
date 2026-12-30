"""Images and checks behind the guided and unassisted cases."""

from layout import BOLD, FULL, HEAVY, INK, SEA, SLATE, M


def discovery(r):
    r.start("Recognition", "Seeing the incident", "Look around before choosing")
    r.para(
        "The visitor loop is the same for every patient. Players can use its two optional stops or walk their own route. Looking around does not spend assessment points.",
        M,
        121,
        FULL,
        11.4,
        15.6,
        limit=160,
    )
    for top, file, label, title, blurb in (
        (
            169,
            "07-Threshold.png",
            "07   /   The entrance",
            "Choose a location",
            "The gallery names each practice topic. Assessment visits run in a shuffled order. An adult gets an ordinary task before the emergency. No marker identifies who will need help.",
        ),
        (
            372,
            "08-Arrival.png",
            "08   /   Café arrival",
            "Follow the change",
            "Training waits for a nearby view of the affected person. Assessment can also begin within hearing range when sound is enabled. A muted visit requires a view. Talking or previewing travel defers onset.",
        ),
    ):
        r.photo("BlenderScreens/" + file, M, top, 289, 182)
        r.tag("Mac Blender     " + label, 349, top + 16, 222)
        r.section(349, top + 43, 221, title, blurb, top + 180, 10.6)
    r.line(576)
    r.para(
        "The old directions could advance after a straight-ahead look. The revision invites a slow scan across both sides. At the new stopping radius, all 41,160 sampled combinations had a clear static view after a turn. Crowds and human attention still need a live check.",
        M,
        598,
        FULL,
        10.7,
        14.4,
        SLATE,
        limit=652,
    )
    r.bottom(
        "Compare a northern and southern incident from seated height. Save an example with the sound off, then a second pass with an audible cue while looking away.",
        ("Discovery study", "DiscoveryStudy/notes.md"),
    )


def contact(r):
    r.start("Equipment", "The trainer click", "Make the click match contact")
    r.para(
        "In an early desktop test, the timer began while the trainer was still moving through the air. A completed case could hide the problem. Checking the frame of the sound event exposed it.",
        M,
        121,
        FULL,
        11.3,
        15.6,
        limit=158,
    )
    r.photo("CafeContact/TrainerClick.jpg", M, 166, FULL, 322)
    r.caption(
        "BLENDER REIMPORT   /   Same start pose and camera on both sides. The lower row shows each moment from the front. The measurement describes the virtual prop.",
        504,
        limit=533,
    )
    r.section(
        M,
        559,
        250,
        "Before the change",
        "At 60 frames per second, the tip was about 369 mm from the target when the old logic requested the sound. The hold was already counting.",
        649,
        10.6,
    )
    r.section(
        316,
        559,
        255,
        "After the change",
        "The click now starts the three-second practice hold at contact. All 588 sampled approaches across seven adults reached the site on both detail levels.",
        649,
        10.6,
    )
    r.bottom(
        "Pause on the activation frame with the contact transform selected. Record a full hold at normal speed, then interrupt before contact and try an early release after the click.",
        ("Contact study", "CafeContact/README.md"),
    )


def hands(r):
    r.start(
        "Equipment", "Clinical contact comparisons", "Does the gear follow the person?"
    )
    r.para(
        "These Blender comparisons use the exported characters and equipment. A test can accept the right action even when a glove floats above a shirt or a pack obscures the hand.",
        M,
        121,
        FULL,
        11.3,
        15.6,
        limit=158,
    )
    r.photo("DinerFit/DinerContact.jpg", M, 167, 262, 195)
    r.tag("01   /   Relay Hall", 321, 182, 248)
    r.section(
        321,
        208,
        248,
        "Fit the moving glove",
        "A single hand position left a gap at one person’s back and entered another person’s jacket. The assisted glove now follows the wearer’s pose. Tests covered 2,674 fitted placements.",
        327,
        10.6,
    )
    r.link("Glove checks", "DinerFit/README.md", 321, 344)
    for x, file, tag, one, ref in (
        (
            M,
            "WorkerFit/PressureHandoff.jpg",
            "02   /   Pressure handoff",
            "The resting hand stays visible once the pack transfers to the worker.",
            "WorkerFit/README.md",
        ),
        (
            314,
            "TrailGrip/WinterLayers.jpg",
            "03   /   Winter layers",
            "The wrap clears the sleeve. The gauze sits along the raised fingers.",
            "TrailGrip/README.md",
        ),
    ):
        r.photo(file, x, 378, 257, 203)
        r.link(tag, ref, x, 602, 10, 255)
        r.para(one, x, 622, 250, 10.2, 13.3, limit=651)
    r.bottom(
        "Check the moving team models from both sides. Show the controller hand as well as the garment. Repeat slowly, then at normal speed with an interrupted action.",
        ("Equipment visibility", "RestView/README.md"),
    )


def speech(r):
    r.start("Sound and response", "Witnesses and sound", "Ask someone what happened")
    r.para(
        "A bystander can describe a change they witnessed or take on a job. Their response depends on what they could see or hear. Assessment avoids telling the learner what treatment to choose.",
        M,
        121,
        FULL,
        11.3,
        15.6,
        limit=158,
    )
    r.photo("SpeechFit/Attention.jpg", M, 168, 268, 301)
    r.tag("Blender reimport", 327, 181, 241)
    r.section(
        327,
        206,
        242,
        "Give the speaker a location",
        "A response follows the speaker’s head. The character looks toward the listener, blinks and moves their jaw with the recording. The image shows isolated pose checks.",
        312,
        10.6,
    )
    r.section(
        327,
        346,
        242,
        "Give the player a choice",
        "Tap C to choose a question or request. Supported builds also accept push-to-talk. The Mac Editor uses the controls. Voice input requires a separate signed player and a permission check.",
        461,
        10.55,
    )
    r.line(484)
    r.section(
        M,
        509,
        247,
        "What the team can record",
        "Start with the room beds, five incident sounds and five patient effects. A single 96-second music master supplies the gallery and final review. Keep the emergency rooms free of music.",
        630,
        10.5,
    )
    r.section(
        314,
        509,
        253,
        "What stays on the Mac",
        "The rehearsal has 665 temporary generated lines for seven adult voices. Those takes stay outside Git and the player. Human recording, permissions and listening checks remain open.",
        630,
        10.5,
    )
    r.link("Sound and music brief", "AudioList/README.md", M, 644)
    r.link("Dialogue sheet", "DialogueList/README.md", 314, 644)
    r.link("Listening notes", "DialogueList/Listening.md", 429, 644)
    r.bottom(
        "Capture one direct question and a bystander’s reply with captions visible. Record a separate travel and headset check with the patient card open. Verify that the voice stays with the speaker."
    )


def analytics(r):
    r.start("Debrief", "Reading a practice result", "Read the decisions behind a score")
    r.para(
        "Five error-free Training completions unlock the assessment. A later attempt cannot lower a previous best. In assessment, the first priority and diagnosis choices matter.",
        M,
        121,
        FULL,
        11.2,
        15.6,
        limit=157,
    )
    r.tag("Layout test only     /     Synthetic decisions and scores", M, 181)
    r.photo("ReviewStudio/QA-Summary.png", M, 195, 488, 300)
    r.caption(
        "OFFLINE LAYOUT   /   This example tests whether a high numeric score can be shown beside a failed case. It contains no player or headset results.",
        514,
        limit=545,
    )
    stats = (
        ("20%", "Priority"),
        ("15%", "Identification"),
        ("45%", "Treatment quality"),
        ("20%", "Efficiency"),
    )
    for i, (weight, category) in enumerate(stats):
        x = M + i * 137
        r.txt(weight, x, 578, 25, HEAVY, SEA, 115)
        r.txt(category, x, 595, 10.4, BOLD, INK, 125)
    r.para(
        "A score and a pass are separate. All five cases must satisfy the safety and completion rules. Review the timeline for delays, errors and missed checks. The result applies only to this practice exercise.",
        M,
        620,
        FULL,
        10.5,
        14.2,
        limit=652,
    )
    r.bottom(
        "Run an independent assessment. Capture the actual summary, open the case with the most errors and show a matching event in the detail view. Keep the player’s real result separate from this test.",
        ("Scoring rules", "PracticeScoring.md"),
    )
