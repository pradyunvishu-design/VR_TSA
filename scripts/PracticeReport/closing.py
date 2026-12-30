"""How to use the desktop rehearsal, test on devices and review original work."""

from layout import BOLD, FULL, HEAVY, INK, SEA, M


def rehearsal(r):
    r.start("Presentation", "A 150-second rehearsal", "Rehearse the 150-second demo")
    r.para(
        "In the desktop gallery, press Esc and select Rehearse 2:30. Four uncredited cases run before the countdown. Start an external recording for the timed section. The sequence does not save a movie.",
        M,
        121,
        FULL,
        11.3,
        15.6,
        limit=158,
    )
    r.photo("ShowcaseLens/Blender-hub_preview.jpg", M, 171, 260, 151)
    r.photo("FollowStudy/Blender-cafe_cross.jpg", 312, 171, 260, 151)
    r.caption(
        "BLENDER CAMERA STUDIES   /   From the gallery preview to a view across the café. These verify the framing of the meshes in Blender. The Unity camera and timing still need a live test.",
        335,
        limit=362,
    )
    for t, (time, title, body) in enumerate(
        (
            (
                "0:00 - 0:12",
                "Enter",
                "Introduce the gallery. Show one entrance at eye level.",
            ),
            (
                "0:12 - 1:25",
                "Learn",
                "Watch Amara change after a drink. Keep the training mistake, ROOK’s correction and the replay in the sequence.",
            ),
            (
                "1:25 - 2:05",
                "Decide",
                "Find Evelyn in Relay Hall. Show one assessment without coaching. The demo controls the actions.",
            ),
            (
                "2:05 - 2:20",
                "Visit",
                "Allow five seconds each for the service road, workshop and outdoor trail. These are location views.",
            ),
            (
                "2:20 - 2:30",
                "Review",
                "Preserve the actual outcome of all five scored cases, including any failures. The coached case is separate.",
            ),
        )
    ):
        y = 380 + t * 55
        r.line(y)
        r.txt(time, M, y + 22, 11, BOLD, SEA, 86)
        r.txt(title, 140, y + 23, 17, HEAVY, INK, 71)
        r.para(body, 224, y + 21, 347, 10.3, 13.3, limit=y + 49)
    r.bottom(
        "Record at 1080p with sound. Keep the automatic rehearsal label visible and time the entire clip. Check for overruns, subtitles over faces and loading pauses. Verify that learner progress is unchanged.",
        ("Framing and timing", "ShowcaseStudy/README.md"),
    )


def tests(r):
    r.start("Verification", "Live checkpoints", "What still needs a live test")
    r.para(
        "Six managed code configurations compile against Unity assemblies. Separate checks simulate the case decisions, inspect the saved scenes and measure the exported meshes. Only Unity can show how these systems behave together.",
        M,
        121,
        FULL,
        11.3,
        15.3,
        limit=157,
    )
    for i, (step, title, body, ref, url) in enumerate(
        (
            (
                "01",
                "Mac import and lobby",
                "Open TrainingHub in 6000.5.10f1. Save any existing work first. Check the Console after import. Enter Play Mode, walk to a window, visit each place and return. Keep both the active scene name and the controls in view.",
                "Input review",
                "InputReview/notes.md",
            ),
            (
                "02",
                "Mouse and keyboard",
                "Use Tab for mouse look, WASD to walk and the arrow keys to turn. Try I and K for vertical aim. Use E to inspect or pick up an object and F to check or use it. Test C for a conversation, T for the simulated phone and H for a Training reminder.",
                "Equipment checks",
                "Hands/README.md",
            ),
            (
                "03",
                "Guided and independent visits",
                "Try a wrong action and record the robot’s correction. Repeat until the best score is 100% at every entrance. Start an assessment. Check for coaching leaks, an unobstructed approach and changing patient cues. Capture a failed case as carefully as a success.",
                "Score criteria",
                "PracticeScoring.md",
            ),
            (
                "04",
                "Headset and controllers",
                "Test in both eyes, seated and standing. Move, turn, aim, grip, release and recover a dropped tool. Try an interrupted hold, a tracking loss and a controller reconnect. Check speech with permission denied and verify the button fallback.",
                "OpenXR checklist",
                "Platform/Quest-and-desktop.md",
            ),
            (
                "05",
                "Sound, performance and recovery",
                "Test the quietest patient against a full room, with and without headphones. Run the separate frame benchmark without recording. Note the device, display rate, scene, worst pauses and memory use. Relaunch and verify saved progress.",
                "Benchmark guide",
                "FrameStudy/README.md",
            ),
        )
    ):
        y = 182 + i * 100
        r.line(y)
        r.txt(step, M, y + 26, 20, HEAVY, SEA, 34)
        r.txt(title, 81, y + 26, 18.3, HEAVY, INK, 336)
        r.link(ref, url, 451, y + 25, 9.4, 120)
        r.para(body, 81, y + 46, 488, 10.4, 13.5, limit=y + 90)
    r.line(684)
    r.tag("Evidence for every test", M, 704)
    r.para(
        "Keep the original capture. Record the revision, device, mode, action, expected result, observed result and any fix. Retest on the same hardware and keep the new capture beside the first one.",
        M,
        722,
        FULL,
        10.2,
        13.4,
        limit=737,
    )


def review(r):
    r.start(
        "Review", "Sources and team decisions", "What students still need to decide"
    )
    r.para(
        "This record describes an AI-assisted practice prototype. Students must verify eligibility and document the design, programming, testing and creative decisions they made themselves.",
        M,
        121,
        FULL,
        11.3,
        15.6,
        limit=157,
    )
    r.tag("01   /   Eligibility", M, 186)
    r.section(
        M,
        214,
        253,
        "Confirm the current event",
        "Check the challenge, timing, audio, student contribution, permissions and regional submission route with the chapter advisor. The current national guide calls for a recording link and a documentation PDF at preliminary review.",
        350,
        10.65,
    )
    r.section(
        317,
        214,
        254,
        "Keep an honest record",
        "AI assisted the code, visuals, rigging, studies, practice speech and this report. The team still needs its own sketches, decisions, source records and work log. Do not present this record or its tests as evidence of independent student work.",
        350,
        10.65,
    )
    r.link("VR event guide", "https://www.pca-tsa.org/HS/HS%20-%20VR.pdf", M, 365)
    r.link(
        "National updates",
        "https://tsaweb.org/competitions/competition-updates",
        145,
        365,
    )
    r.link(
        "Texas AI policy",
        "https://texastsa.org/wp-content/uploads/2026/10/Copyright-AI-and-Uniqueness-of-Student-Work.pdf",
        317,
        365,
    )
    r.link("Team checklist", "EventReview.md", 435, 365)
    r.line(386)
    r.tag("02   /   Independent review", M, 410)
    r.section(
        M,
        439,
        253,
        "Check the adult cases",
        "The adult first-aid scenarios draw on American Red Cross and American Heart Association guidance. Ask a qualified instructor to review the cues, gestures, simplified outcomes and feedback before using them to teach. Calls are simulated.",
        568,
        10.65,
    )
    r.section(
        317,
        439,
        254,
        "Check every contribution",
        "Confirm the source and permission for each supplied model, inherited prop, texture, recording and reference. Exclude purchased content. Keep the temporary Gemini recordings private. Obtain permission for replacement performances.",
        568,
        10.65,
    )
    r.link("Clinical sources and limits", "ClinicalReview.md", M, 586)
    r.link("Source and rights inventory", "Sources/README.md", 317, 586)
    r.line(606)
    r.tag("03   /   Record and tools", M, 631)
    r.para(
        "The ZIP preserves the earlier Windows material, full Mac Blender captures, selected comparison plates and checksums. The development log lists changes and open tests. Linked files live on the practice branch. This report uses ReportLab, DM Sans and Barlow Condensed. Both typefaces use SIL OFL 1.1.",
        M,
        655,
        FULL,
        10.6,
        14.1,
        limit=704,
    )
    r.link("Development log", "Checkpoints.md", M, 727)
    r.link("Art and font sources", "Places/ArtSources.md", 174, 727)
    r.link("Original sound brief", "AudioList/README.md", 329, 727)
