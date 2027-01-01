# PULSE immersive practice branch | development log

This log records Codex-assisted work for the team's practice copy. The team's independent design, testing, sources, permissions, and reflection need their own records. Do not treat this log as student-authored evidence. Times are UTC.

## 01 • 2026-12-30 | Baseline and regression protection

**Change.** Created `codex/pulse-immersive-practice` from `b92bd2c`. Preserved the original six practice scenes, additive lobby, and serialized GUIDs. Replaced the deprecated object lookup calls for the unique active room, player, controller rig, and hub connection. Existing searches that already used an unsorted list now use the unsorted overload.

**Why.** A scene can import without compiler errors and still have missing treatment sockets or a broken entrance. [Development checks](../../../scripts/PracticeQA/README.md) validate the connections and compile C# using Unity 6000.5.10f1 managed assemblies without launching the Editor. The unmodified baseline produced 182 deprecation warnings counted across five conditional configurations. Some warnings repeated across targets.

**Evidence.** All seven build scenes passed serialized checks, including five entrances, 15 clinical actor records, 66 tool instances across both stations in each venue, 135 anatomical target groups and five returns to the hub. Seven structural tests passed, including simulated broken references, missing equipment and missing hand poses. The updated application and Editor scripts compiled under the five configurations with zero reported warnings under the documented compiler filters.

**Limits.** An active macOS Screen Time restriction stopped the Editor before the initial import. No new Unity screenshot, Play Mode result, Mac player or headset test is claimed. The source archive and results on the prior branch are historical evidence only. The Editor screenshot for this checkpoint should show `TrainingHub` in Play Mode, with the additional `FIRST180_Lobby` scene expanded in Hierarchy. Click a numbered gallery exhibit in Hierarchy to show its runtime `PracticePortal` component. Also keep a Console capture after import. Record the actual Editor version and test device.

**Student review.** Check the navigation labels and portal locations in the actual Editor. Confirm the chapter's eligibility and which prototype ideas can inform an original student submission before preparing competition materials.

## 02 • 2026-12-30 | Voice input foundation and requirements review

**Change.** Added a single opt-in microphone owner and local speech backends for a macOS player, Windows and supported Android devices. A permission prompt cannot start a delayed capture. Requests expire on timeout, pause, focus loss, cancellation or scene exit. Player speech is kept out of persistent files. The Mac Editor uses controls. This checkpoint covers the transport layer. Witness interactions and spoken NPC playback are separate work.

**Why.** Speech availability varies with headset software and installed languages. Optional controls remain necessary. Read the [speech checks](Speech/Validation.md), [practice design research](DesignDecisions.md) and [competition review](EventReview.md). The team must assess eligibility separately.

**Evidence.** Rebuilt the two-architecture macOS native plug-in from the supplied Objective-C source and compared the binary. The local verification script passed 18 session and app metadata checks, the missing-privacy-description guard, six conditional compile paths and a macOS callback compile. The five full-project compiler configurations and serialized checks also passed. No microphone was opened and no external speech service was called.

**Still to capture.** After the Editor is usable, select `Assets/Plugins/PulseSpeech/macOS/libPulseSpeech.dylib` in Project and capture its platform selections in Inspector. Record a separate real player test of first-use permission, denied permission, one command, cancellation on pause and controller fallback. An import screenshot alone cannot establish accurate speech recognition.

## 03 • 2026-12-30 | Switchback Coffee and one adult rig

**Change.** Added a café finish layer to the original scene, with windows, a staffed service area, a reading island, a pastry counter, booth seating and a pram. The existing surfaces and collision volumes stay available for fallback. Prepared Amara from the team's resting cast and attached the new model to an existing walking and incident animation driver. Added independent face controls, a lower-detail mesh, medical contact locations, and safeguards for missing or mismatched assets. The first café visit at this checkpoint is the Amara pilot.

**Why.** Test one room and one adult before scaling. Early work exposed hand intersections in distress poses, reference-pose differences, and eyelids that did not close fully. Revised the hand reach, neutral pose capture and eyelids. The gallery remains the starting point.

**Evidence.** Compare the [previous recorded café visit](../ScenarioRoutines/01-cafe-pickup.jpg) and [previous incident](../ScenarioRoutines/02-cafe-incident.jpg) with the [new offline review set](Evidence/03-Cafe/Readme.md). An FBX round trip checked the café's 23 meshes, 84,082 triangles, 787 sampled route clearances, 135 pram probes and four seat surfaces. The portable C# tests passed 5,120 roster draws, all 120 orderings, and the practice rules checks. Eight serialized-scene tests and 120 HLSL stage checks passed. Shader checks do not measure frame rate.

**Still to capture.** Open `Cafe_Anaphylaxis` in Play Mode. Expand `Location art → Venue finishes` in Hierarchy and use Game view to show the entrance and counter. Select `Patient A → Amara | animated cast` on the pilot visit and capture its `PulseCastActor` and skinned meshes. Save a separate view of the thigh target during care and the Console after import. In Blender, capture the Armature with the Outfit and Body meshes visible. Verify the real scale, grip, eyelids and materials under the actual project lighting. The team should choose changes to the room and author its own performance and permissions record.

## 04 • 2026-12-30 | Desktop and headset input paths

**Change.** Preserved the global desktop input setting, added a separate Android OpenXR manager with Quest device selections, scoped the Android build settings, and added guarded profile preparation and validation menus. Routed the desktop keyboard, pointer and Escape reads through `PracticeInput` so an Input System-only player can run the same code when no keyboard or mouse is present. Existing arrows, WASD, Tab, right-drag look and middle-drag strafe still use the previous bindings. Controller tracking remains separate.

**Why.** Android does not support the project's desktop setting for simultaneous legacy and new input. The missing Android build module also prevents profile creation on this Mac. The menu creates the profile only when its support is available and never activates it for the user.

**Evidence.** Checked 34 XR bindings against the pinned package sources, six manifest fixtures, registered loaders, platform-specific options and the Editor's profile API. Added an Input System-only Mac compilation configuration alongside the standalone Android flags. See [platform checks and capture list](Platform/Quest-and-desktop.md). No build, device test or frame-rate claim is made.

**Still to capture.** In the Editor, capture XR Plug-in Management with Android OpenXR, the dedicated Quest profile with its input override, then the desktop settings separately. Test pause, selection, loss of controller tracking, active and absent keyboard/mouse, then verify the merged manifest and actual controller input on the team's hardware. Decide which device will be presented before treating any device checklist as complete.

## 05 • 2026-12-30 | Relay Hall food court and station

**Change.** Extended the venue art layer into the original dining scene. Added separate food counters, hot and cold kitchens, signage, communal tables, platform glazing, a station clock with moving hands, and a passing train. The motion pauses with the exercise. See [venue credits](Places/ArtSources.md) for design influences. The geometry, layout, branding and lighting are Codex-assisted practice work.

**Why.** Give a food hall its own routine. A route probe caught a tray rail intruding on the pickup path. The rail was recessed and the geometry checked again.

**Evidence.** The [historical dining view](../ScenarioRoutines/03-dining-routine.jpg) predates this revision. [Arrival](Evidence/05-Relay/RelayHall-Arrival.png), [table spacing](Evidence/05-Relay/RelayHall-Tables.png), [hot kitchen](Evidence/05-Relay/RelayHall-Grill.png) and [platform](Evidence/05-Relay/RelayHall-Platform.png) are approximate offline art previews. The asset round trip covered 29 meshes and 60,250 triangles with expected orientation, finish assignments and textures. All eight discovery marks, 691 route probes, four seat locations and 135 pram checks passed for the added geometry. This does not test Unity player collisions.

**Still to capture.** In `Dining_ObstructedAirways` Play Mode, expand `Location art → Venue finishes` and select `VenueMotion`. Capture a Game view from the communal tables looking across the server line, then a second view toward the track after the train moves. Check the safety of the route between pass and table with desktop controls and in a headset. Decide whether the passing train competes with the first emergency cue.

## 06 • 2026-12-30 | Resting Cast and incident assignment

**Change.** Rigged the 12 supplied characters and set up seven possible adult leads. Preserved the original sources and animation fallback. The café and dining hall each have 12 movement roles, four seated guests and one supervised infant in a stationary pram when all resources load. Industrial jobs use adult appearances. Repeated extras wear different upper-garment colours. The incident director chooses a point of service, eight possible discovery positions per venue, an eligible lead, timing, initial condition, and an independent label. It varies early relief only in the two cases with supported branches. It keeps the response order and instruction arrays aligned.

**Why.** The old alternating pair and fixed reactions made the event predictable. The playthrough should vary without assigning an adult pathway to a child, repeating the subject elsewhere, or changing treatment order at random. A wide jacket hem on Evelyn picked up wrist weights during early testing. The revised weighting and covered-arm fit leave 3.5 mm of clearance in the tightest sampled pose. Small clothing intersections and bootie contact still need visual review.

**Evidence.** See [25 actual Blender reimport frames and the source record](Cast/README.md) and [per-person measurements](Cast/Verification.md). All 24 staged model/texture hashes matched the tested outputs. The geometry verifier exercised 16,741 poses across the 12 people, evaluating both mesh levels. Reproducible C# tests covered 5,120 roster draws, 10,000 visits and all 120 orders. The six code configurations compiled and all seven scene links passed for the staged candidate. These tests do not run an Editor or certify clinical validity.

**Still to capture.** In Play Mode expand `Scenario systems → Seated guests` and `People in the venue`. Frame Isla with the attending adult and the pram, a reader with a book, a diner and a walking customer. Select `PulseCastStage` and an actor's LOD group and inspect the face blendshapes. Re-enter a case and capture a second eligible adult in a different area. Check ankle/sole contact, clothing seams, torso intersections and hand positions in motion before choosing the team's final staging.

## 07 • 2026-12-30 | Independent room interactions

**Change.** Defined one optional room-specific activity layer behind the shared manager. A physical prop can accept a short-range click or E press on desktop and the same trigger action in VR. Both use the same reach and pause checks. Simultaneous selections have a short debounce. The shared medical equipment and patient inputs remain separate. See [the five scene hooks and ownership map](SceneActivity.md).

**Why.** Separate local environmental work from shared medical rules. A scene should remain loadable while an individual feature is being built or reviewed. This change defines the integration points. The specific room activities have their own checkpoints.

**Evidence and capture.** The new partial methods and both input paths passed the managed compiler checks. Select `Assets/Practice/Scenarios` in Unity's Project window to document the shared base components. Once a local layer is present, capture an actual `ScenarioProp` in Inspector beside Game view, then verify it at both sides of its reach limit with keyboard and controllers. No runtime interaction result is claimed here.

## 08 • 2026-12-30 | Parcel Exchange

**Change.** Reworked the original service road setting into a covered freight building with two van bays, a dock office, a check-in desk, route-specific cartons and a guarded parcel transfer system. The office schedule links the other four locations. Moving cartons use a concealed return section. A first check caught an office column crossing the sign. It was moved clear. Existing injury and care points remain part of the same scene.

**Evidence.** Compare the [earlier service road](../ScenarioRoutines/05-road-routine.jpg) with the [arrival](Evidence/08-Parcel/ParcelExchange-Arrival.png), [crossing](Evidence/08-Parcel/ParcelExchange-Crossing.png), [office](Evidence/08-Parcel/ParcelExchange-Office.png) and [transfer bridge](Evidence/08-Parcel/ParcelExchange-Bridge.png) offline art previews. Blender reimport checked 35 meshes and 34,164 triangles. The layout checks covered 708 route probes, three seat surfaces and 1,690 carton motion samples across 13 cartons. The serialized check now verifies the nested `Road rescue hall` anchor. See [materials and design references](Places/ArtSources.md).

**Still to capture.** Open `Road_Hemorrhaging` in Play Mode. Expand `Location art → Venue finishes`, select `VenueMotion` and photograph the marked pedestrian crossing with the vans facing opposite directions. Capture cartons moving at the guarded bridge and the same area during the incident. Verify the inset signs, stop behavior and unrestricted care approach in the real exercise. The team should decide whether the incident is sufficiently audible amid the normal dispatch activity.

## 09 • 2026-12-30 | Physical equipment art

**Change.** Replaced the visual concept of a row of generic controls with a six-slot, hinged practice case, legible trainer markings, a simulated phone and fitted dressing and tourniquet visuals. The component is ready to mount. It does not grade treatment or place real calls. All 17 sources remain editable in the [Blender project](../../../scripts/InstrumentArt/FieldKit.blend).

**Evidence.** The [before-and-after capture instructions and ten actual Blender reimports](FieldKit/Review.md) cover the kit, cold and bleeding supplies, training devices and hand poses. The offline recheck tested 105 lid positions, 90 cap positions, both wraps across eight arm radii and 360 windlass poses. All 23 Unity metadata IDs were unique. Six managed compiler configurations passed. Unity import, reach, instructional wording and in-game hand contact still need review.

**Capture next.** Frame the closed and open equipment case in Unity's Scene and Game views with the six slots expanded in Hierarchy. Inspect the injector cap, guard and tip. Record a second shot from the learner’s perspective while grasping the tool. The team should check whether color, shape, text and audio work independently at headset resolution.

## 10 • 2026-12-30 | Bystander sight, sound and movement

**Change.** The former fixed-distance crowd stop is replaced with different reactions to hearing an incident, actually seeing it, or learning about it later. Nearby people react at different times, glance at the responder, and leave space. Families remain together and seated visitors stay in their chairs. Added routes for eligible adults to meet responders and bring a case. The player commands and handoff into usable equipment are separate integration steps.

**Evidence.** Try the [interactive approach survey](Evidence/10-Routes/FloorSurvey.html). It reads the output of the C# route tests. For each of 40 incident positions, choose from 12 angles. Nine angles were blocked across all five locations. Each position retained at least eight open directions. All 45 crowd lanes and 20 designated helper-to-entrance paths passed the static survey. The portable tests also exercised 11,000 randomized witness plans and 1,000 seated observers. The six compiler configurations passed. These are diagnostic measurements from the saved scenes, with live people and extra scenery excluded.

**Capture next.** In a populated Play Mode scene, frame one customer who turns, a farther observer who continues their activity, and a seated person. Expand `People in the venue` in Hierarchy. Record the same angle at onset and a few seconds later, then select a helper and inspect the delivery route. Check interruption by the player and a blocked path. Decide whether helpers are easy to identify through their natural actions alone.

## 11 • 2026-12-30 | Spoken requests

**Change.** Added a [shared set of US English requests](Speech/Grammar.md) for communication controls. A single recognized utterance produces at most one of 13 intentions. A simulated emergency call does not handle real phone calls. The local grammar stores no transcripts. Only a valid gameplay request may change a case.

**Evidence.** All 620 accepted phrases, mixed intentions and refusal examples passed the portable language tests. Six managed compiler paths passed. This checkpoint covers text recognition rules only. An operating system that drops a word from a negative request can still change its meaning.

**Capture next.** Show the manual command choices and a simulated bystander reply. Verify push-to-talk, permissions, cancellation, offline availability, negation and recognition accuracy separately on each intended platform. Do not include personal information or a raw transcript in documentation.

## 12 • 2026-12-30 | Fabrication Workshop

**Change.** Added a staffed-looking fabrication floor with lockout signage, tool boards, a supervisor office, a parts island and a jointed inspection arm in a sealed cell. The new practice art keeps power equipment out of the learner's role. A bracket drawing on the center island refers to a trail sign at North Ridge. [Source and license notes](Places/ArtSources.md) describe retained CC0 models and reference-only examples.

**Evidence.** Compare the [earlier room](../ScenarioRoutines/07-workshop-routine.jpg) with the separate offline previews of the [fitting bay](Evidence/12-Fabrication/Fabrication-North.png), [machinery](Evidence/12-Fabrication/Fabrication-Machine.png), [drawing surface](Evidence/12-Fabrication/Fabrication-Island.png) and [guarded arm](Evidence/12-Fabrication/Fabrication-Window.png). Blender reimport checked 25 meshes and 53,684 triangles. The geometry review checked 713 route probes and 1,084 more approaches across 288 assignments, plus three seats, four worktop anchors and 360 poses with at least 62 mm of gauge clearance. Six compiler configurations, seven scene checks and eight scene-validation tests passed.

**Capture next.** In Unity open `Workshop_LostLimb` in Play Mode. Expand `Location art → Venue finishes` and select the inspection cell under `VenueMotion`. Capture the island sightline toward the supervisor office, active inspection through the window and incident response with machinery isolated. Verify that every eligible patient location has a credible cause and safe responder access.

## 13 • 2026-12-30 | Patient changes and correctable decisions

**Change.** The old scorer locked the first assessment in Certification and required a diagnosis before actions. Players can now revise a choice, start a simulated emergency call early and begin safe care before naming the condition. The first choices stay on record. Clinical and timing measures are separated in [practice scoring](PracticeScoring.md). The scripted patient changes breathing, responsiveness, blood loss and cold exposure according to the case. A recheck cannot cure an injury. Certification uses a manual handoff to avoid confirming the final step.

**Evidence.** The portable suite checked 800 adult case courses, safe concurrency, early relief, late or mistaken care, all five clinical pathways and rejection of repeated case results. The staged project passed six compiler configurations and seven scene checks. The [adult first-aid reference review](ClinicalReview.md) covers the baseline, individual sources and outstanding clinician review. No clinical validity or device performance is inferred from these tests.

**Capture next.** Select the affected adult's `PatientManager` in Play Mode. Frame breathing, airway and stability first at onset and then after care. Record the same condition in the VR case panel and a correction in the desktop assessment. Repeat with delayed action. In the final review, compare recognition, diagnosis and first intervention times. A qualified instructor should verify every branch before educational use.

## 14 • 2026-12-30 | Role-specific clothing

**Change.** The shared cast now wears fitted café aprons for adult standing staff, work gear for industrial roles and winter layers on the trail. Infant bodies keep their own outfit. A separate UV channel preserves the clinical cues. Body and shadow masking require both clothing levels to be mounted, so a missing garment leaves the actor intact.

**Evidence.** [35 Blender renders and outfit matrix](Cast/Wardrobe.md) and [fit and export checks](Cast/WardrobeChecks.md) cover 25 combinations in 11 FBX files with a shared atlas. The offline checks scanned 17,349 clothing poses and 16,741 body poses. All 36 exported asset hashes match the staged build. Six compiler configurations, 48 shader stages and 611,141 offline assertions passed. A follow-up motion review flagged wrist intersections in older neutral animation clips. None of these checks establishes Unity playback.

**Capture next.** In Unity Play mode, expand PulseCastStage, select a worker's CloseClothing and capture the Scene view and SkinnedMeshRenderer. Then select the actor's LODGroup and capture the transition in the Game view. Repeat for café staff and a hiker as described in the outfit matrix. Editor captures are pending.

## 15 • 2026-12-30 | Switchback service and spill

**Change.** Optional ticket printing and collection, a second espresso cycle, cup lifts and the impact of the dropped mug connect the ordinary café routine to the emergency. The order is optional. Clinical actions, timing and evaluation stay with the shared room.

**Evidence.** [Café checks, Foley and views](Rooms/Cafe/Checkpoint.md). The integrated layer passed 9,794 assertions over 384 simulated runs, the six offline compiler configurations and the seven-scene check. Reimported geometry passed all 48 rays and 288 route assignments. These [ticket](Rooms/Cafe/Switchback-Ticket.png), [extraction](Rooms/Cafe/Switchback-Shot.png), [table](Rooms/Cafe/Switchback-Window.png) and [splash](Rooms/Cafe/Switchback-Spill.png) views show the actual assets staged outside Unity. The café artist's original tests used a separate base revision.

**Capture next.** In Play mode frame the till with CafeActivity and Order ticket selected, then the patient's dropped cup at impact and 0.83 seconds later. Verify both controller triggers, desktop use and that an interrupted pour never blocks care. No Unity screenshot yet.

## 16 • 2026-12-30 | Relay Hall at lunch

**Change.** Queue lanes, roll collection at two counters, tray returns, seated diners and a clementine that rolls when the tray hits the floor tie the emergency to an ordinary lunch. Optional tasks stop at incident onset and cannot change care scoring. The privacy check now also scans source and documentation for local account paths.

**Evidence.** [Lunch previews, checks and Foley](Rooms/Dining/Checkpoint.md). Integrated verification covered 192 simulated visits across both modes and eight patient marks, 36 control sightlines, 288 station and mark assignments, and all six offline compiler configurations. The meal views are staged FBX previews.

**Capture next.** With DiningActivity expanded, select the Garden Grill ScenarioProp to show its trigger in Inspector. Capture the north queues and then the same Game view before distress and at tray impact. Confirm real reach, silence during severe obstruction and side and rear access. Unity evidence is pending.

## 17 • 2026-12-30 | Parcel dispatch

**Change.** Players can match slips to receiving pockets from the safe walkway. Dispatch labels and a moving trolley manifest respond to the actual transfer. Both pockets lock immediately at incident onset. The lane and existing care route remain available.

**Evidence.** [Dispatch views, checks and Foley](Rooms/Parcel/Checkpoint.md). The integrated check passed 1,646 assertions across 96 simulated input runs, 12 interruption cases and three extended transfer loops. Geometry checks covered 72 sightlines, 51 trolley poses, 1,690 conveyor samples and every care mark. Six compiler configurations passed offline.

**Capture next.** Select a receiving pocket in the Inspector and frame the walkway, manifest and matched slips. Capture the same location after onset with both triggers disabled, then verify a clear approach to the patient and controls in each mode. Unity and headset checks remain open.

## 18 • 2026-12-30 | Workshop inspection

**Change.** A captive checking fixture and a worker checking a spanner bring the fitting island into use. At onset the bracket locks, a guard indicator opens and the intervention area stays clear. The player never operates the machinery.

**Evidence.** The [workshop handoff](Rooms/Workshop/README.md) includes the reimported hardware view and Foley list. The first integration run found that the isolated fixture did not compile with the shared scoring dependency. After including CaseMetrics, the fixture passed 1,679 assertions across seven adults and eight marks. Offline mesh inspection checked 153 hinge poses, 43 contact poses and 2,440 route and mark samples per assembly. Six compiler configurations passed.

**Capture next.** Frame the east side of the work island with Bracket pivot and its trigger selected. Repeat at the incident, then select the contact indicator and show the care path from the aisle. Verify both controller angles, the loss of grip and the covered injury in Play mode. Unity captures are pending.

## 19 • 2026-12-30 | North Ridge instruments

**Change.** The outdoor junction has a working wind gauge, resettable peak marker, rotor and three wind ribbons. A hiker glances toward strong gusts. The dropped map and then a mitten provide a second location clue for an observant responder.

**Evidence.** [Trail checks, close-ups and Foley](Rooms/Trail/Handoff.md). All five activity layers compiled together in six configurations without warnings. A 256-visit sample covered all seven eligible adults, eight marks and 30 and 90 Hz weather samples. The geometry checks passed 81 nominal rays, 1,027 route samples and eight mitten landing positions. The close-ups are offline views of the exported models.

**Capture next.** In Play mode frame the junction from the lookout, select Loop Plunger pivot, reset the peak and capture the next gust. Then capture the dropped map, the glove landing and the clear approach to the hiker. Verify the back of the gauge cannot be used and the shelter stays quiet. Unity and device captures remain pending.

## 20 • 2026-12-30 | Outdoor refuge and shared weather

**Change.** Follow compacted snow and footprints between benches, a route map, gear racks, the open lookout and a timber shelter. A cable car moves above the route. The gauge, ribbons and three snow fields share one wind reading. The breath emitter follows outdoor actors. Supplemental furniture collisions now sit under the unscaled root in every venue.

**Evidence.** Compare the [earlier trail](../ScenarioRoutines/09-trail-routine.jpg) with offline asset views of the [arrival](Evidence/20-NorthRidge/NorthRidge-Arrival.png), [lookout](Evidence/20-NorthRidge/NorthRidge-Lookout.png), [gondola](Evidence/20-NorthRidge/NorthRidge-Lift.png), [shelter](Evidence/20-NorthRidge/NorthRidge-Inside.png), [equipment](Evidence/20-NorthRidge/NorthRidge-Gear.png), [gauge fit](Evidence/20-NorthRidge/NorthRidge-Mount.png), [reset](Evidence/20-NorthRidge/NorthRidge-Reset.png) and [ribbons](Evidence/20-NorthRidge/NorthRidge-Ribbons.png). [Art and design sources](Places/ArtSources.md). The shared geometry check covered 288 assignments, 1,008 deck probes and 391 cable car poses. The sign was moved to give the dial 39 mm of clearance. Ten scene tests, all five room fixtures, 611,141 rules assertions, six offline compiler configurations and 24 venue shader stage checks passed.

**Capture next.** Open Trail_Frostbite in Play mode. From the junction, expand Location art → Venue finishes and select VenueWeather. Compare the moving instrument and snow during a gust and a pause, then frame the hiker at the lookout, on the deck and inside the refuge. Confirm the door and step in seated and standing play. No Unity or headset evidence yet.

## 21 • 2026-12-30 | Tracked responder gloves and fitted grips

**Change.** The rig creates a left and a right glove only when their controllers are tracked. Fingers follow analog inputs and the selected object. A grip uses the tool seat and its working end. A gesture uses the existing palm. Tool homes move with their tray. A lost controller releases equipment and clears hover. Reacquisition requires a neutral grip and trigger after a loss. Desktop and missing-model fallbacks remain available.

**Evidence.** [Glove geometry, fitting, sources and three Blender views](Hands/README.md). The offline adapter test passed 10,294 checks including 10,000 paired tracking changes, every action in both hands, a moved or closed kit and missing models. Mesh reimport checked 20 tool fits and 642 interpolation samples on this pass. All five room fixtures and six compiler configurations passed. This establishes pose routing and authored fit. It does not prove physical controller calibration or the later two-hand treatment steps.

**Capture next.** Expand the two tracked controllers in Play mode and select Hand frame → Glove. Show the blend weights during grip, pointing and release. In Game view inspect the injector, phone, glove contact, a neutral release after loss of tracking, and the desktop fallback. Record real stereo alignment and controller feedback separately.

## 22 • 2026-12-30 | Portable response kits

**Change.** The ten existing carts keep their original equipment. Each gains a closed six-slot case with matching stock in every scenario. The orange handle supports a physical pull or an assisted click, E or trigger selection. Only a fully open case releases supplies. A helper can claim a closed case, walk it over and look for a free, supported landing spot. An interrupted or failed handoff does not count as a delivery. The witness command interface is a separate checkpoint.

**Evidence.** See the [open case](FieldKit/case.jpg) and [closed case](FieldKit/closed.jpg) from the Blender equipment review. Static examination of all ten serialized surfaces and 66 existing tools found at least 125 mm of edge margin. The 240 handle distances are range checks. The portable tests include ten frame rates, interrupted drags and competing hands. Six compiler configurations, all five room fixtures, ten scene tests, 673,515 rules assertions and 10,294 controller checks passed offline. The new Editor smoke routine is written and compiled. It still needs to run in Unity.

**Capture next.** Select Portable response case → Field instrument kit → Equipment pose → Hinge → Lid grip. Show the BoxCollider and ScenarioProp, then the open case with a removed dressing and the same slot refilled. In the Game view check both carts at seated height. Repeat after an actual witness delivery when commands are connected. Verify that this never blocks immediate care.

## 23 • 2026-12-30 | Fingers visible over outerwear

**Change.** The cast's final arm pose now accounts for a work vest or winter jacket before fitting props and treatment sites. The correction leaves the grip rotation intact. It skips the covered Workshop forearm and does not modify Isla's sleeping pose.

**Evidence.** [Amara in the workshop](Evidence/23-Clearance/Amara-WorkshopNeutral.png) and [Daniel on the trail](Evidence/23-Clearance/Daniel-TrailNeutral.png) compare the same reimported FBX frame and camera in Blender. Across all seven adults at two mesh levels, neither neutral clip had a remaining hand hidden by the central torso in the frontal test. The largest residual on another clip was 2.84% of one hand. The sweep checked 54,802 pose and mesh combinations. All 4,096 numerical comparisons between the Blender and C# methods passed. This test cannot rule out contact from every direction or during a Unity blend.

**Capture next.** In Play mode, select Amara's character in Fabrication Workshop and Daniel's in North Ridge. Pause at the neutral gesture and orbit in Scene view to show the wrists against the gear. Repeat up close and at the mesh-level transition. Inspect a held cup and the Workshop arm cover as the incident begins. Both Editor and headset passes are pending.

## 24 • 2026-12-30 | Switchback trainer and input routing

**Change.** Both tracked hands now contribute to one sample. A user can hold a trainer, pinch and pull its safety top, choose a body site, align the tip, maintain the simulated hold, lift and inspect the guard. The reaction clock begins when the hold completes. One-hand pointing and desktop F/R use the same decision checks. A tracking interruption is distinct from a voluntary early release. Certification gets a neutral acknowledgement. The phone stays engaged when the user looks elsewhere.

**Evidence.** [Trainer model](FieldKit/trainer.jpg) and [clinical review and device sources](ClinicalReview.md#1-café--suspected-anaphylaxis). Nine frame rates, two-handed and single-controller samples, incorrect position and axis, wall occlusion, pause, interrupted tracking, early release, handoff, single-use state and a reset confined to Training are covered in the [managed input tests](../../../scripts/PracticeQA/Fixtures/care/InjectorChecks.cs). The 13,031 checks include frame-level assertions. All 677,577 portable assertions, five scenario tests, 10,294 controller checks, ten scene tests and six compile configurations passed offline. Angular and distance tolerances are simulator inputs only.

**Capture next.** In Cafe_Anaphylaxis, compare the held model's Cap grip and guard before and after activation. Show the selected TreatmentManager, the Game view at lift and side inspection, the silent correction after a wrong site, and the absence of coaching during Certification. Check timing, audible click, tip alignment and haptics on real hardware. This checkpoint covers control events. Final sound, comfort settings and patient-owned equipment are separate integrations.

## 25 • 2026-12-30 | Recovery case and fitted trail care layers

**Change.** The Workshop now has an available recovery board with an opaque parcel, folded cloth, pouch, hinged insulating case and a separate external cooling compartment. The trail has three fitted layers per adult for insulation, finger separation and a loose covering. The adapters preserve the cast skeleton and the original equipment material. This asset checkpoint precedes the player interactions.

**Evidence.** [Six FBX reimport views, measurements and reproduction steps](FieldCareArt/README.md). Offline checks covered 1,743 authored frames at both mesh levels, 101 lid angles for three parcel shapes and 123 positions along the assisted transfer. All six assembly configurations and the seven-scene serialized audit passed. Free movement, skinning through Unity blends and comfort are unverified.

**Capture next.** After connecting inputs, select Recovery station in the Workshop Hierarchy. Show its open bay and the transfer without removing the opaque cover. In North Ridge, capture the separators and then the covered hand in Game view. Select the dressing and root bone in the Inspector. No Editor image is claimed.

## 26 • 2026-12-30 | Recognizable lobby with daylight and bay trim

**Change.** LobbyConnections now mounts an optional gallery child after connecting the original windows and signs. Its floor, oak and bronze details, framed roof light, planting and five surrounds share the venue material system. The original scene file, portal destinations and physical walking surfaces remain intact. If the source layout changes or the model fails validation, the existing lobby stays available.

**Evidence.** [Arrival](GalleryArt/Gallery-Arrival.png) · [Five entrances](GalleryArt/Gallery-Window.png) · [Planting](GalleryArt/Gallery-Planter.png) · [Survey and sources](GalleryArt/README.md). These are approximate offline renders with proxy scenery. The installed FBX reimport, 137,849 geometric probes across 39 tests, both proposed station spaces, six managed configurations and offline shader checks passed. The tests cannot establish final lighting or frame rate. The central tree still obscures part of the middle entrance from the arrival line. The paths to either side reveal the whole row.

**Capture next.** Enter Play mode in TrainingHub. Expand FIRST180_Lobby → PULSE - TRAINING LOBBY → Gallery finishes → Gallery, then frame the tree from the arrival line and the portals from the side aisle. The Editor smoke checks verify the five portal rays, one fitted child and no extra decorative colliders when run. Unity and headset checks remain pending.

## 27 • 2026-12-30 | Gallery visitors and player space

**Change.** Five distinct adults from the supplied cast can visit the hub. Two walk independently along measured outer aisles, slow for stops and wait or turn around when someone steps in front. A pair take turns gesturing and a seated visitor reads a workbook. A closer player-path audit caught a 219 mm overlap risk on the café approach. The west walk now ends farther out and the conversational pair stand nearer the tree. Visitors never own a portal or act as patients.

**Evidence.** [Revised waypoints](GalleryArt/README.md#mounting-and-activity-coordinates) and [portable tests](../../../scripts/PracticeQA/Tests/GalleryTests.cs). The serialized survey now compares the C# destinations to all five entrances and six station approaches. The minimum centre-line separation over 55 player and guest combinations was 1.174 m. The portable tests exercised repeated walking, waiting, turning and yielding at seven frame rates and 180 cast seeds. All 678,277 rules assertions and six compiler configurations passed. The survey measures reference routes and cannot guarantee clearance if the learner deliberately walks through a person.

**Capture next.** In TrainingHub Play mode, expand FIRST180_Lobby → PULSE - TRAINING LOBBY → Visitors. Show both walkers, one conversational exchange and the reader on the rear cushion. Step into an aisle, confirm the visitor yields or turns and check that all five portals still work. No Unity or headset image is available yet.

## 28 • 2026-12-30 | Relay Hall support and separate gestures

**Change.** The supported diner bends at the waist and both targets follow the pose. A separate, controlled motion and release are required for each rehearsal contact. Holding one trigger cannot repeat a set. An assisted press and release offers a second route. A lost tracking signal cancels the gesture without deducting points. The response follows the encounter's hidden relief point. Continuing after relief records an unsafe decision. These are small virtual inputs in empty space. Never strike or thrust against a person during play.

**Evidence.** The [three Blender pose views](Evidence/28-RelayHall/README.md) compare the same frame at successive support weights. All 910 mesh samples passed across seven adults. The nine-rate gesture checks and 200 input-driven cases covered all ten scripted relief variants. The 19,103 managed input checks, 685,023 portable assertions, five room suites, ten scene tests and six compile configurations passed. [AHA and American Red Cross references for this limited responsive-adult branch](ClinicalReview.md#2-dining-hall--severe-airway-obstruction) still need an instructor's review.

**Capture next.** In Dining_ObstructedAirways, frame the diner and both virtual hands from the side. Inspect the upper-back and abdomen targets during the posture change. Show one release, an early relief variant and a full first set in separate runs. Capture a missed support in Training and the neutral record in Certification. Confirm controller clearance and reach without moving toward another person. No Unity capture yet.

## 29 • 2026-12-30 | Maintained pressure and handoff

**Change.** Direct pressure on the covered forearm now affects the simulated progression before an action is scored. A supported handoff lets the learner change equipment without abandoning pressure. With an early response in Parcel Exchange the dressing is secured. Otherwise the alert worker helps maintain pressure. The second trigger, desktop R or upper face button of the active controller can confirm support. The controller debounce is never presented as a real treatment duration. The next equipment site is derived from wound position, strap width and a joint exclusion.

**Evidence.** The [patient input tests](../../../scripts/PracticeQA/Fixtures/care/PressureChecks.cs) exercised 288 guided and assessment variants, a deliberate release, sensor loss, one-hand mode, desktop and tracked recovery. The [clinical scope and sources](ClinicalReview.md#3-service-road--life-threatening-forearm-bleeding) describe the simplifications. The code passed six compile targets, 687,792 portable assertions and 20,913 managed procedure checks. A separate mesh review is needed to verify the worker's assisting hand and the device fitting. The controller did not run in Unity.

**Capture next.** Select TreatmentManager in each worker room. In Scene view frame the wound target from the front and side. In the Inspector watch PatientManager through direct contact, interruption and handoff. Check the dressing in an early-control Parcel visit and the intact hand in a Workshop visit. Confirm reach across actor sizes and with one controller.

## 30 • 2026-12-30 | Parcel Exchange and Fabrication Workshop • windlass trainer

**Change.** The physical band now seats on an arm site. The player draws the strap taut, turns the rod in separate grips, watches for loss of fresh flow, clips the rod and marks the application time. The two-hand path uses measured relative pull and signed wrist rotation. The desktop and seated path uses separate pointer contacts. The patient, visible band and event timeline now distinguish flow stopping from secure placement and recording. An already controlled wound in a Parcel variation avoids this sequence. The distances and rotation thresholds tune the game inputs only.

**Evidence.** Six staged managed compile paths passed. 688,417 rules assertions, 26,823 procedure assertions and 10,294 controller assertions passed offline. Checks cover mirrored turns, early release, tracking dropout, pushing into the arm, sensor jumps, early clips, preserving the actual lock timestamp and suppressing coaching in assessment. The tests found and fixed two defects in the neutral release and assisted orientation paths. Garment clearance remains under review. There is no Unity screenshot or headset validation for this step.

**Capture next.** In the Workshop Game view with the patient selected in the Scene hierarchy, frame the attached strap before tension. Repeat with the clipped rod and the events panel showing the lock time. Include the Inspector for TreatmentManager. Check an early-control Parcel run with no band. A qualified instructor should review the clinical representation.

## 31 • 2026-12-30 | North Ridge • insulation and the hand

**Change.** A player can unfold the dry layer, seat it at the jacket, support the affected hand, place gauze between the fingers and place the outer dressing in a separate contact. Grip changes retain completed steps. The patient's exposed fingers keep their cold appearance through the first gauze step. The case still describes numbness after coverage. Here the return route presents refreezing risk. The portable wrap stands in for shelter in this drill.

**Evidence.** [The fitted clothing and hand layers](FieldCareArt/README.md) are Blender reimports. Offline tests passed across desktop, one-hand and both controller assignments. They check the two contacts, dropped tracking, recovery after a misplaced wrap, preserving pads and no Certification help. The staged candidate passed 688,633 rule assertions, 29,781 procedure checks, 10,294 controller checks and six compile paths. An Editor exercise now checks the three fitted layers at separate milestones. Running it is pending Screen Time clearance.

**Capture next.** North Ridge in Play mode, Game and Hierarchy side by side. Capture the drape on the hiker with pale fingers, then the four gauze folds and finally the outer dressing. Expand the patient's animated cast and Trail care layers, then select the dressing's Skinned Mesh Renderer. Confirm the hiker remains outdoors and the dressing follows the animated hand.

## 32 • 2026-12-30 | Workshop • when recovery is safe

**Change.** All Workshop visits require treating the worker first. Training includes a safely recovered package. A seeded assessment variant has no available part to retrieve. The case rules distinguish an unavailable package from a performed action. They allow safe handover with a blocked delivery and withhold training mastery if that drill could not run. The lid, wrapping, seal, transfer and indirect cooling logic and the table placement search are ready for the scene adapter.

**Evidence.** The [clinical sources](ClinicalReview.md) include [MedlinePlus on traumatic amputation](https://medlineplus.gov/ency/article/000006.htm). Across the eight serialized Workshop positions, 128 trials reached a safe worktop approach even after rejecting three placements in each trial. Tests cover packing order, lifting clear of the rim, interrupted transfers and unavailable material. The staged check passed six compile paths and 700,138 rules assertions. These are model and geometry checks, not a Unity run.

**Capture next.** The scene attachment comes next. In Play mode, capture a no-recovery assessment with the worker and blank floor after control, then its handoff timeline. Compare it with the covered-package variant. Do not present model tests as gameplay.

## 33 • 2026-12-30 | Workshop • a reachable worktop

**Change.** The ordinary scene hides the previous recovery prop that travelled with the patient. Where an item is safely available, after the urgent care sequence the new stand appears beside the worker. The case has a movable lid, separate wrap and seal grips, two compartments, a constrained carry path and a closable latch. A desktop or single-controller user can select and place the package using separate contacts. The full tracked path measures the lift and checks release at the bay. The handoff currently represents a coworker delivery with a placement cue. A physical stand-carry animation is pending. The new fitted pouch and wrist housings were included for the glove clearance checks. Their interaction wiring follows separately.

**Evidence.** [Stand, approach and packed position](FieldStand/README.md) and [personal gear fit checks](PersonalKit/README.md) are based on Blender reimports. The stand recheck used both real glove meshes, 101 lid angles and two transfers. 30,960 managed interaction checks include rotating the worktop and rejecting reaches through a wall or the back of the lid. The staged build passed six C# configurations, 700,138 rule assertions and 10,294 controller checks. All five separate room test programs passed. The live Editor and hardware exercise remains outstanding.

**Capture next.** In the Workshop Game view capture ordinary work with no parcel, then the safe stand beside the worker. Expand Workshop | covered recovery kit and Recovery station in Hierarchy. Capture the bag held over the empty bay, then the closed lid after the separate cooling pouch is seated. Show both hands in one view and the game's own handoff record separately.

## 34 • 2026-12-30 | Switchback • a customer's own device

**Change.** After the simulated safety and permission check, reach for the orange pull at the customer's waist. With two controllers, grip and draw along the real zipper track, release and take the device. A single controller or desktop pointer selects the pouch and then the trainer. The same closed pouch appears on two ordinary adult witnesses. Their possessions remain private. Only a successful owner fit displaces shelf copies for the visit. A released unused trainer returns to its cradle. A used trainer is retained for the handoff and cannot be taken again.

**Evidence.** See [seven component and character views](PersonalKit/README.md). The 8,078-pose fit review and 4,096-ray closed-pouch visibility test are offline. The production controller and gesture paths also passed 31,828 managed procedure checks, including mirrored pulls, walking, consent, pause, a blocked line of sight, dropout and a completed trainer sequence. Six compile paths, 700,516 rule assertions, all five scenario fixture programs and the separate 10,294 controller checks passed. The Editor exercise now opens the pouch before the placement error test.

**Capture next.** In Switchback Game view, frame three standing adults before the event. After consent, show the zipper opened and Hips → Personal zip pouch → Device seat expanded. Select the trainer, show the tiny cap pull, then the guarded device in hand and empty pouch after use. Confirm the wearer can turn and breathe without moving the zipper on their own. These live checks have not run.

## 35 • 2026-12-30 | Gallery furniture and lighting texture budget

**Change.** Two original housings fit the clear area on either side of the lobby tree. Their screens are deliberately empty in this geometry pass. Seven daylight atlas import profiles use BC7 on Standalone and ASTC 4×4 on Android. Opaque surface shaders skip grain or reflection work on materials which do not use it. The atlas artwork, resolutions and original lobby scene are unchanged.

**Evidence.** [Four pre-interface Blender views](ExhibitArt/README.md) and [the rendering budget and codec test report](Places/RenderBudget.md). Both reimported cabinets passed the spacing check and 81,897 checks along the original gallery approaches. The estimated texture reduction is 16 MiB for one room and 20 MiB for the gallery plus the stations on supported hardware. Unsupported formats can require more memory. The independent codecs, shader syntax tests and 65 authoring cameras cannot establish Unity shading quality or frame rate. The staged code compiled in six configurations and 700,516 rules assertions passed.

**Capture next.** After mounting the screens, photograph both stations from the entrance in Game view. Capture each daylight atlas in the Texture Importer with the platform override expanded, then use the target-device Profiler to measure actual texture memory and frame cost.

## 36 • 2026-12-30 | A working training record and equipment counter

**Change.** The counters now install after the original additive lobby opens. The west display reads five best scores, opens individual rooms and uses the 100% gate for assessment. The east display follows the instrument you are holding, with desktop and hand controls for opening the case and examining all six items. The optional floating menu stays available with H or the secondary controller button. Exploring equipment cannot award points.

**Evidence.** The new [worktop check](../../../scripts/ExhibitArt/check_worktop.py) reimported the FBXs, measured 136 contact vertices 2 mm above the surface, cleared the 104° swing in 209 poses and found 211.5 mm of space beside the display. The housing survey checked 81,897 gallery rays. Six code configurations compiled without warnings. The offline rules passed 700,681 assertions, including all 32 mastery combinations. All five room fixtures, 31,828 procedure checks and 10,294 controller checks passed with simulated input. A new Play Mode test exercises the actual grip and score widgets. It has not run in Unity.

**Capture next.** In Play Mode start in the practice hub. Frame the west training record and its five score bars with the Hierarchy expanded to **Gallery | training record → Live training record**. Then open the east case and lift the practice phone. Capture the monitor reading **Training phone**, the lifted model and the remaining five slots. Show the player view again after returning the phone and closing the case.

## 37 • 2026-12-30 | ROOK on the training floor

**Change.** ROOK keeps the team's ceramic silhouette and heart. A fourteen-joint rig animates the original 66 mesh islands, eyelids, hands and badge. In Training the robot attends, explains, points, corrects and celebrates without speaking. The existing written card and portrait remain usable where there is no safe space for the 3D character. H or the VR panel recall requests the previous instruction. The pointing rule excludes assessment, search, diagnosis and an unresolved patient selection. The existing inactive carrier stays off during Certification.

**Evidence.** [Reimported poses in Blender](RookMotion/RookMotion.jpg) show studio lighting, not a Unity screenshot. [Rig notes](RookMotion/README.md) include the export path and team source. The C# sampler passed 34,939 pose samples, 20,030 target checks and 10,000 measured point/blend steps with no managed allocation in that loop. The new guidance tests cover six eye heights, 73 fields of view and blocked positions. All 714,714 rules assertions, the six code configurations, 24 shader stage checks and controller/care fixtures passed offline. Unity lighting, the live grip view and user comfort remain untested.

**Capture next.** In Café Training select **ROOK / medical training companion → ROOK | hover → ROOK | articulated shell**. Keep the Shell renderer and Game view visible when an incorrect placement prompts the hand gesture and caption. Press H to replay. Take a second capture at mastery with the smiling eye shape. In a Certification run capture the same carrier inactive and the view without hints.

## 38 • 2026-12-30 | Worker hand, wrap and band fit

**Change.** Measurements for each of the seven eligible adults now set the arm cover, hand path and band centre for both worker scenarios. The supporting hand crosses clear of the vest and keeps the treatment face accessible. The old pose let the hand sink 11.4–23.9 mm into the cover. Only the two worker patient poses changed.

**Evidence.** [Six Blender reimports](PressureFit/WorkerFit.jpg) and [fit measurements](PressureFit/README.md) document 8,176 sampled frames and 2,632 transition samples. No penetration on the tested treatment surfaces. The palm was within 1.64 mm of the intended surface and the strap clearance was at least 0.83 mm. Circular straps can leave small visible gaps. The underlying neutral sleeves can still brush the vest before the incident. Six offline code configurations and staged rule, controller and care fixtures passed. Live skinning, runtime occlusion and interaction still need review.

**Capture next.** Open Parcel Exchange and Fabrication Workshop in Play Mode. In Scene view pause on the palm pressing the covered arm, then on the raised windlass and the locked strap. Frame both hands and the vest, expand the fitted patient in the Hierarchy and show the selected applied band in Inspector. Repeat at both mesh detail levels.

## 39 • 2026-12-30 | Asking for help, interviewing people and calling from the scene

**Change.** Look toward a person and press C or tap A for the same choices available through push-to-talk. Questions about choking, permission, pain and medication receive context-specific answers or visible gestures. An obstructed diner can nod. Only a witness who saw the event describes it. Adults can accept calls, collect a stocked case, make room or meet responders. The café medication reply changes when the trainer is removed. ROOK never speaks.

A helper may be too far away. **T** or **Training phone** opens an independent, simulated US keypad with a venue confirmation. No actual number is dialled. A connected call counts only once, even if help was also delegated. A successful reassessment can count while a call connects, but completing the exercise still requires a confirmed connection. [Controls and limitations](Speech/Grammar.md) and [clinical basis](ClinicalReview.md).

**Evidence.** Offline checks passed for all 1,000 keypad inputs, 624 accepted phrases and 14 intents. 2,380 checks across 210 simulated conversations covered early requests, occlusion, loss of input, changing recipients, pending calls and helper refusal. 727,289 rule checks, all five room fixtures, all six code configurations, the controller and procedure fixtures passed. These checks inject device states and text callbacks. They do not verify microphone access, human speech accuracy, hearing the eventual recordings, or the headset display.

**Capture next.** In Relay Hall, open **Conversation controls**, address the diner and ask for permission. Capture the nod, caption and selected Room Talk component. On a different visit, capture an actual witness taking a call, the training phone's venue confirmation and the single connection in the event log. The Mac Editor uses the manual path. Test speech in a properly signed standalone player.

## 40 • 2026-12-30 | First contact, patient records and diner clearance

**Change.** A sight check now accepts a visible animated head, chest or torso at the appropriate range. Reviewing a condition across the room shows the earlier record for that person. Delayed assessment retains scenario-specific signs and adds deterioration, while effective care updates the findings. An urgent witness request can interrupt a conversation without interrupting an actual job. One Relay Hall position moved 70 cm after a bent diner overlapped the response cart.

**Evidence.** Compare [the first route survey](Evidence/10-Routes/FloorSurvey.html) with [the updated projection](Evidence/40-Approach/FloorSurvey.html). 474 of 480 approaches passed, up from 471. Each site has at least nine tested paths. The clinical fixtures exercised 200 additional patient courses, including review from a saved record. 728,580 rules assertions, all five input fixtures and six staged compile configurations passed. These checks do not guarantee a clear live hand pose or a comfortable angle on the headset.

**Capture next.** In Relay Hall place the lead at the second west aisle mark, x −4.4 m, z −0.95 m. From the side show the supported forward lean and distance to the cart. From seated height inspect the face, then step away as symptoms change. Photograph the last recorded finding in the UI followed by the new near-patient reading, with the patient's head and chest bones visible in the Hierarchy.

## 41 • 2026-12-30 | Two-handed communication and sightline checks

**Change.** Personal menus and captions stay visible from either hand. The keypad tests six placements to keep the conversation partner visible. Someone pressing a button cannot also activate a world object behind it. An ongoing pressure hold remains possible with the opposite hand. The end-of-case message only mentions connected help when a call actually connected.

**Evidence.** 42,768 local ray tests covered both hands, head heights and button positions. The controller fixture included trigger release, hand routing and menu priority. The [reimport review](FirstContact/notes.md) found at least 47 cm from the cart to the nearest sampled diner vertex over 196 poses. Of 315 vertical sightline checks, 58 missed with the old fixed point and zero missed with the additional points. All six managed compile targets, 771,565 rules assertions, 31,828 procedure checks, 10,294 controller checks and the room fixtures passed. These are offline results.

**Capture next.** In a room open the phone with the patient close by. Show the pointer on a digit in the Game view alongside the active communication canvas in the Hierarchy. Use the other hand to maintain pressure. Record both a connected call and a separate interrupted case without a call to document the difference in the debrief.

## 42 • 2026-12-30 | Silent guidance that follows the learner's hands

**Change.** ROOK uses [20 demonstration stills](RookLessons/README.md) in the existing instruction card. Each image corresponds to the current grip or treatment step. Briefly losing contact cannot advance an image to withdrawal of the practice injector. An inaccessible recovery never prompts collection. H or the right secondary button recalls the guidance. The portrait remains available if the atlas is absent. The instructor, photographs and pointing remain disabled in Certification.

**Evidence.** The [contact sheet](RookLessons/ContactSheet.jpg) is Blender output. All 20 atlas crops matched their source renders. The live-state rules reached all 20 frames and added 836 automated checks, including the hold boundary, an interrupted device, unavailable recovery and hidden guidance. 772,401 rules assertions, controller and procedure fixtures, scene checks and six managed compile configurations passed. The Editor smoke test now checks the live image before deliberately attempting an incorrect placement. It is awaiting an Editor run. Clinical review of these examples remains open.

**Capture next.** In Switchback Coffee, use the correct customer’s training device. Select **ROOK instructor display → Guidance → Live technique**. Capture the cap grip, the hold with the orange end against clothing, then the guard check, with the active Raw Image and Game view visible. Check H replay and a missing atlas. Show the corresponding Certification attempt without the card. Include both eyes in the VR comfort review.

## 43 • 2026-12-30 | Through the gallery windows

**Change.** Each existing entrance now looks into an ordinary moment in its destination. Foreground and room views shift slightly with head position. Reduced motion holds the view still. The original lobby, entry controls and destination photos survive, with **Use Scene Photos** available on Lobby Connections. A missing or unsupported view falls back to the older photograph or exhibit symbol.

**Evidence.** [All five views and source register](WindowArt/README.md) include actual Blender texture composites. The offline shader simulation covered 279,180 eye positions. All crops stayed inside the source margins and the largest left-to-right difference was 1.059 source pixels. The shader passed 24 offline stage variants. Seven serialized scenes, 652 unique asset identifiers and all six managed compile configurations passed. A new Editor smoke check verifies correct destination material and that the view does not block the entrance.

**Capture next.** Open **TrainingHub** in Play mode. Expand **FIRST180_Lobby → PULSE - TRAINING LOBBY → 03 - Scenario Exhibitions** and select a location window. Capture both material layers beside the Game view, then the same window from a side angle with reduced motion on. Walk across each original threshold. Eye comfort and headset performance require hardware.

## 44 • 2026-12-30 | A fair place to meet the supply runner

**Change.** Requesting a case no longer gives the helper a route to the hidden priority patient. The recorded destination is beside the caller or the nearby person they selected. It stays put if the selection changes while the runner is walking. The handle turns toward that meeting point. After an interrupted pickup the helper can take another assignment without walking back through furniture. An assigned job alone gives a bystander no knowledge of the incident's location.

**Evidence.** The [delivery fixture](../../../scripts/PracticeQA/Fixtures/delivery/Runner.cs) exercised the real routing and assignment code with substitute walkers on a controlled floor. 4,480 checks covered five rosters, four selection states, eight frame rates, occupied equipment, cancellation before and after pickup, an obstructed drop and a subsequent delivery. 2,160 approach calculations, 810,868 rules assertions, all six managed compiles and the other integration fixtures passed. Physical hand clearance and the final floor contacts remain Editor checks.

**Capture next.** In an assessment, request the kit before selecting anyone. Capture the runner placing it near the original request. Then choose a different person during a second delivery and show the unchanged destination. In a separate trial open the lid before the runner arrives. Capture the failed request, the same person returning to duty and a fresh request in the event log.

## 45 • 2026-12-30 | Prioritization while facing the panel

**Change.** Turning to a board after checking someone could leave an enabled button that did nothing. Both displays now offer a review of that person's saved record, and the priority decision accepts that same record. The panels distinguish an earlier check from a fresh inspection. A new panel phase also recenters on the learner. Reading a saved finding never refreshes the person's condition, asks permission or completes monitoring.

**Evidence.** All six managed compiles passed. 400 new checks covered unsampled patients, unrelated records and invalid slots. The full rules run reached 811,268 assertions. The opt-in Editor routine also turns around and tries to select someone before and after actually inspecting them. It remains queued for Unity.

**Capture next.** In Play mode, face a patient and inspect them, then turn away. Show **Review patient** and **Last check** in the decision panel. Choose that person and capture their letter next to the recorded finding. Verify an unseen patient still cannot be prioritized.

## 46 • 2026-12-30 | One simulated call path and a manual fallback

**Change.** Holding a cart phone previously awarded immediate call credit. It now opens the same offline keypad as the personal shortcut. An entered number, venue confirmation and simulated connection are distinct events. The handset shows connection only after success. When voice is switched off or fails to begin, releasing the talk button leaves manual choices on screen. Restoring focus with the button held cannot start the microphone.

**Evidence.** 31,882 procedure assertions and 2,730 checks across 210 simulated conversations passed, including held input, manual fallback, no automatic redial, connectivity and controller loss. Six compile configurations and 811,268 rules assertions passed. The opt-in Editor practice run now enters digits, confirms the venue and waits for the connection via the same local controls. Microphone access and real input hardware remain untested.

**Capture next.** Select a phone from the response kit in Play mode. Capture the simulation keypad and the uncredited call in the event log, then the confirmed connection with the named location. Switch voice input off. Hold and release the conversation button to show that the menu is still visible. All numbers remain local to this exercise.

## 47 • 2026-12-30 | Fitted pickups, arm swing and meals

**Change.** The walking rig now accounts for each cast member's arm length, outer layers and the item being carried. The tray stays on the supporting palm while the opposite hand lifts the sandwich. Diagonally facing walkers carry full-size items. The west pickup moved 20 cm, and a second visitor interrupted mid-errand can release their prop instead of dragging it along with a reaction.

**Evidence.** A denser meal test caught Evelyn's forearm cutting through the cardigan. A 30 mm forward adjustment cleared all 602 sampled lifts on seven adults at both body detail levels. The wider Blender reimport run reported no flagged contacts across 11,550 counter poses, 98 loaded grips, 252 eating and reading poses, and 70 resets. All five venue reimports and their route checks passed with the new pickup coordinate read directly from the runtime. The six managed compile configurations and 811,268 rules assertions also passed. This is a sampled model check. Moving real-time transitions and the second visitor's release still need Play mode.

**Capture next.** In Relay Hall select the adult's hand, forearm, tray and Sandwich. Capture reaching at the west counter, a bite in side view and the interrupted meal at onset. At Parcel Exchange select the kit-carrying helper and show the loaded hands. In the café turn the camera toward the second visitor as the incident begins.

## 48 • 2026-12-30 | Check the surroundings, get permission and look again

**Change.** A free trigger or F now surveys the scene, then checks the selected patient's face and chest in either order. A spoken response or nod from this patient counts as permission. After care the learner checks again, including the dressing once it is visible and bleeding has stopped. Training updates ROOK's repeat message when permission or the checked areas change. Certification withholds those prompts. Previously a tool held against one point could complete the check. The two assessment actions now require live observation.

**Evidence.** Six managed compile configurations, seven serialized scenes, all five room fixtures, 37,876 procedure checks and 823,893 rules assertions passed. The tests included blocked sight, the wrong responder, a stale finding, switched hands, interrupted contact, both modes and nine frame rates. A room fixture initially omitted the new cancellation hook. The double was updated and the full suite rerun. See [clinical scope](ClinicalReview.md). Timing and aim are game settings. No clinical or physical device validation is implied.

**Capture next.** In the Training scene capture the Hierarchy with TreatmentManager and the right inspector during a scan. In Game view record a nod, ROOK's changed guidance, the chest check and the later dressing check. Repeat in Certification and show that the same controls work without guidance. Compare the earlier single-site check in a separate baseline workspace if available.

## 49 • 2026-12-30 | Deliberate assisted controls and approach angles

**Change.** Losing aim with a trigger held used to operate the tool's second control. The upper face button or R now performs the secondary action explicitly. Assisted and direct airway practice check the responder's position relative to the diner, independent of height. Moving in front ends support. The Editor smoke route now changes viewpoint for each maneuver.

**Evidence.** The original one-hand test depended on pointing off the patient. Revised traces confirm that losing aim can neither remove the cap nor log an inspection. Both hands-off pointer paths rejected frontal positioning, then allowed seated practice from the intended side or rear. Six managed compile configurations, 40,510 procedure checks and 823,893 rules assertions passed. [The targeting study](SurveyFit/notes.md) documents seven close seated sightlines worth retesting. Picking only unchecked targets created undeserved credit from a stationary ray, so the closest region remains selected. The [movement comparison](NeutralFit/README.md) records checkpoint 47's Blender reimports and limits.

**Capture next.** With one-hand controls, aim away while holding the trigger at the café. Show the cap still attached, then the result of pressing the upper face button. In Relay Hall show ROOK correcting a front approach and the supported action from the side. Check a seated view and both controller choices. The attached comparisons are from Blender.

## 50 • 2026-12-30 | The phone and conversation own the cursor

**Change.** During a conversation the desktop releases mouse look, prevents moving or using other objects and keeps the case buttons inactive. Esc closes the open control first. New actions wait for neutral input on close. An ongoing pressure or trainer hold can continue at its original aim while the player talks. Release is still observed. After closing, pressure can transfer without an artificial break. Loss of application focus pauses the case.

**Evidence.** All five room fixtures passed, including 1,760 dispatch checks. An early fixture had no release frame after loading. It now verifies the held click is ignored and the first new click after release works. The 42,304 care assertions include pressure and trainer behavior during a dialog. Six managed builds, 1,643,162 rule assertions and the conversation fixture passed. Real cursor lock, input focus and device transitions still need Unity.

**Capture next.** In Parcel Exchange point at a slip, open Talk, click and close. Capture the unchanged pocket and visible cursor, then the first deliberate transfer. Open the training phone while maintaining pressure and capture the relevant component in the Inspector. Change window focus and show the pause panel when you return.

## 51 • 2026-12-30 | The cursor selects the body area it is pointing at

**Change.** An exact abdominal aim in Relay Hall could intersect a back marker first. Similar overlaps appeared at an outer thigh, band and hand. The new selector ranks perpendicular miss first and breaks ties by distance. A 12.5 mm allowance smooths an ongoing hold. A released trigger, changed tool, hidden site or new patient drops the selection. The treatment name never selects the answer.

**Evidence.** Reproduced with Amara's two marker positions, then tested both directions, reversed object order, ten separations, trigger and secondary buttons, interrupted grip, visibility and invalid rays. All 44,827 procedure checks, 1,643,162 logic assertions and six managed compile configurations passed. The measured tolerance is an input choice for this practice scene. Live controllers and tracking noise need review.

**Capture next.** In Relay Hall show a Scene view with both sites selected and the Game view from the same position. Aim from 0.60 m behind the diner at an eye height of 1.65 m. Verify that releasing, then aiming at the other site changes selection. Repeat with an occluder and with either hand.

## 52 • 2026-12-30 | Local settings and reachable pause controls

**Change.** The pause menu now has Movement, Access and Sound sections. Fifteen preferences live separately from progress. Voice commands default off, captions on. The desktop controls change pointer speed and pace. The spatial menu uses the player's eye height, draws above the room and accepts either hand through its own local plane. This targets cases where a wall hid the old pause controls. Sound settings include master level and four channels. Muting room or patient cues requires visible onset. Saved eye-height fallback, automatic single-controller layout and dialogue level await their respective integrations.

**Evidence.** Validation covered legal values, default restoration, traversal, input ranges and text-length limits. Six managed compile configurations, 661 unique asset GUIDs, all room fixtures, 2,730 conversation checks and 1,645,193 rules assertions passed. A controller double needed a fallback endpoint. The opt-in Editor check now targets the Resume rectangle via the same panel plane. A full launch and saved round trip still need Unity.

**Capture next.** In the hub press Esc and show the Access page before enabling voice. In a case stand near the south wall, face it, pause and inspect Spatial decision panel → Personal settings. Capture Game with the selected control and the Hierarchy. Repeat seated and standing. Resume, change rooms, reopen and compare the stored preference without changing scores.

## 53 • 2026-12-30 | Witnesses use the handset

**Change.** A witness asked to call can now take out the team's practice phone, glance at it, raise it to the ear and put it away. Each adult has a wrist and ear fit. A change of duty clears the phone, and the visible call state follows the existing simulated connection. The prop never awards points, dials a number or removes a tool from the learner's kit.

**Evidence.** The [Blender reimport sequence](PhoneFit/README.md) shows the lift, hold and release. The first draw path intersected the apron or jacket cuff in some poses. Adjusting the arc and wrist turn cleared the sampled contacts in 7,672 poses. The final source passed 100,217 managed lifecycle checks, six compile configurations and the existing procedure and conversation tests. Real skin and prop motion still need Unity.

**Capture next.** In North Ridge ask a witness to call. Frame the witness's right hand in Scene view with the phone selected in the Hierarchy. Show the screen during dialing, after simulated connection and once the task ends. Repeat in Switchback with an apron. Verify the user's kit is unchanged.

## 54 • 2026-12-30 | One tracking origin for eyes and hands

**Change.** The rig now checks the result of requesting a floor origin and reads back the actual tracking mode. Device mode adds the selected eye height equally to the view and both hands. Floor mode leaves the measured height alone. Reconnecting or recentering preserves horizontal placement. Focus loss interrupts interaction and pauses the case. Leaving XR restores the desktop view and body dimensions. A hand held closed at startup waits for release.

**Evidence.** The [input review](InputReview/notes.md) maps the original defects, landing policy and [Unity origin reference](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/xr/trackingoriginmodeflags). The device doubles exercise accepted and refused requests, delayed provider changes, recenter, both hands, invalid samples, five heights and desktop recovery. All 16,736 controller/placement assertions, six compile configurations, 34 package bindings and room fixtures passed. The 2,093 static landing checks cover only the first pass of destination validation. The headset was not run.

**Capture next.** In a linked headset, inspect the player, stereo camera and two controller children seated, standing and after a recenter. Record origin type and selected device height separately. Remove a controller, check for a vanished glove, return with the trigger held and verify neutral recovery. Disconnect Link and inspect the original desktop camera and capsule values.

## 55 • 2026-12-30 | Re-aim when the diner changes position

**Change.** The diner's back can move over 40 cm while leaning. Both input paths now wait for that motion to settle and require a fresh press if the user started during the transition. Training explains how to reposition. Assisted aim displays neutral body-region names, including incorrect selections, so a hidden contact can be identified from behind. Desktop users can tilt with I and K and look down to 82 degrees. Headset rotation remains entirely user controlled.

**Evidence.** The Editor test route now yields during the live pose change. Managed traces used held presses through that transition, both modes, a too-distant reach, eye and hand inputs, room visibility and nine rates. The 46,914 procedure checks, 1,645,193 rules assertions, six compile configurations, all five room checks and ten scene tests passed. Live sightlines, feel and body reach still need testing. No participant data was used.

**Capture next.** Record Relay Hall from the side with ROOK's wait prompt and the count unchanged. Repeat after releasing and re-aiming. Compare the unassisted region display from behind the diner. At a low dressing, capture a close laptop view tilted with K and compare to the previous camera limit.

## 56 • 2026-12-30 | Move with one controller and preview a clear landing

**Change.** Either controller can work alone. Tilt forward or back to walk and sideways to snap turn. Click either stick to pause or hold for 0.36 s to point at a destination. Release after the ring closes. The ring requires visible supported ground, head clearance, space around people and a fresh check of the last steady point on release. Looking away cancels the move. The nonmodal board and ROOK give way during the hold. A portable tool can travel with an unchanged grip. Treatment, open menus and collisions can block travel. Returning controllers must first come to rest. A button held through an interruption cannot send a voice request.

**Evidence.** Six offline C# configurations without warnings, 1,672,693 rules checks, 354,384 managed landing checks, 46,986 procedure checks, all room dispatch rehearsals and 10 serialized regression cases passed. A three-move carry in each hand used real controller dispatch with a substituted spatial query. The [body reach study](ReachStudy/notes.md) covers 875 sampled Blender poses, 322,700 selector and stance traces and route limits. This is not headset evidence.

**Capture next.** Unity Game and Hierarchy at the parcel rack. Hold an unused dressing, aim down the aisle and capture the teal closed ring, then the crossed marker on the rack. Capture the resulting tool position after release. Repeat with one controller on both sides. Check the panel returns and pressure never starts on its own.

## 57 • 2026-12-30 | Speech, pauses and witness confirmation

**Change.** The supplied cast now blink, glance and form replies with syllables and pauses. A recording can drive the mouth with measured loudness. Silent responses, interrupted lines and age or breathing restrictions clear the previous movement. Call credit arrives at connection time but the witness finishes accepting the task before delivering confirmation. A text fallback remains if playback never starts, stops or is muted.

**Evidence.** [Phrasing](SpeechFit/Phrasing.jpg) and [attention](SpeechFit/Attention.jpg) show Blender FBX reimports. One row uses synthetic loudness, with no claim of recorded audio. The sampler passed 283,973 checks across 140,856 managed frames and 53 voiced lines. The communication fixture passed 124,492 checks including 440 timed call exchanges at five frame rates with pauses, stale callbacks and silent fallback. Six offline compilations and the staged regression suite passed. [Motion limits and reproduction](SpeechFit/README.md).

**Capture next.** In Unity Game and Inspector, watch the caller’s facial blend shapes through acceptance, a pause and confirmation. Check that a diner in severe distress only nods, the sleeping infant remains undisturbed, and new speech interrupts a prior line cleanly. Test face timing with the intended recordings on device.

## 58 • 2026-12-30 | Point with the controller and hold with the glove

**Change.** The controller reads the [OpenXR pointing pose](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/input.html) independently of the physical grip. The provider's pose, rotation, tracking flags, origin and distance are checked. A lost or switched aim during a press cannot silently target a different object. Without a valid pointer the next neutral pose uses the grip ray. Walking with an idle tool remains possible. Active contact or grip transfer inhibits unwanted stick turns. The physical contact sensor, equipment rotation and glove keep the grip transform.

**Evidence.** The road markings and a metal lip on the trail could bury a landing ring under rendered geometry. The preview is raised locally. New exclusions include the five road cones, both trail stations and live cast positions including gallery walkers. 435,512 synthetic landing checks, 23,037 controller checks, 1,673,413 rules assertions, all five room rehearsals and six warning-free offline compilations passed. Test doubles do not establish tracking quality. Review [Unity's pose fields](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.XR.PoseState.html).

**Capture next.** In Unity Play Mode with each physical controller, show a held tool following the wrist while its pointer reaches the phone. Capture the pointer transform and hand in Hierarchy, a closed ring over painted tarmac and a crossed ring near a gallery visitor. Check the ring cancels on loss or side changes.

## 59 • 2026-12-30 | A bedside panel that works next to a wall

**Change.** Replaced the old box-and-text presentation with the existing PULSE personal surface for the gallery menu, observations, patient selection, identification, care and results. The panel stays where opened. Hide it to work close to a patient and use B or Y to bring it back. A new phase opens the next record. The same ray selects the visible button even when a table or wall occupies that space. Grip and trigger presses stay with the surface or treatment that received them. Both displays require a second deliberate press to submit an assessment. An assisted zipper uses the pointing ray while the device still attaches to the wrist. The progress count follows the case's actual required steps. Also included the landing test double needed for the prior checkpoint's live visitor check.

**Evidence.** 1,679,754 rules assertions including card precedence, interrupted handoff, movement and release. A substituted table and two injected triggers exercise the real controller path in Parcel. An angled grip and pointer exercise both pouch modes. All five room rehearsals, six warning-free staged builds of the managed assemblies and the staged fixture suite passed. Added a Unity scene test for the live inspection plane. The Unity test has not run.

**Capture next.** Game view at a counter with a nearby wall and the inspection card open. Capture Hide, B or Y recall, the selected patient and the one remaining handoff confirmation. Compare the saved diagnosis and patient record from both hands. Check optically that the margins leave the patient in sight.

## 60 • 2026-12-30 | Resume at the patient after a dropped grip

**Change.** Buckled tourniquets stay at their fitted landmark. A hand, desktop pointer or assisted controller can resume there after release or tracking loss. A spare from another cart, an obstructed reach or a distant player cannot resume a procedure. The kit can close without retracting an applied device. The workshop hides two legacy shelf pickups during play. Only the delivered work station can operate the recovery procedure. A nearby person has input priority when a cross-body ray would otherwise hit a side control away from where the headset is facing.

**Evidence.** The offline suite passed 51,440 procedure checks including interrupted Pull, Turn, Clip and Time phases, both trauma rooms, seven rates and four input configurations. 1,679,758 rules checks, all five room rehearsals, staged tests and six offline compilations passed. The [teleport survey](TeleportSurvey/notes.md) found 134 active destinations, two archived cart positions and 368 cart transfers reachable. Three optional café points did not connect in a deliberately crowded geometry test. Scope is offline geometry and managed input. Check dynamic crowd timing and re-grip by hand.

**Capture next.** In the service road and workshop, buckle the band, release, show the attachment in Hierarchy, then resume at the patient's upper arm. Check switching hands and pausing mid-turn. Capture the separate work surface at delivery and confirm only that handle can operate the case. Test a close chest check with the opposite controller near the open panel.

## 61 • 2026-12-30 | Wrist clock and local phone shortcut

**Change.** A glance at an empty wrist reveals a clock on the supplied glove's physical display. It uses the left hand when available or the right in a right-only session. An intentional tap of the indicated X or A button opens an empty simulation keypad. Looking at the watch cannot dial or award credit. A long watch press never starts the microphone. Lowering the wrist mid-press cancels. The full-sized controls and the T key remain available. The face is blank during tool use. It adjusts orientation once per glance.

**Evidence.** [Wrist mounting](WristFit/Mounting.jpg) uses actual Blender reimports and orientation guides. No timer text is rendered in that study. 437,331 checks of the mount, 125,052 communication checks including both wrist buttons and canceled gestures, 51,440 simulated care checks, all five room controls, and six warning-free offline compilations passed. A steep approach can hide the small screen, so a second glove never has to touch it. See the [fit measurements](WristFit/README.md).

**Capture next.** In Unity, select the field wrist unit below the left glove and frame the clock in the headset mirror. Show the still-empty practice keypad after a tap, then repeat with the right controller alone. Check the tilt threshold and contrast from a seated position.

## 62 • 2026-12-30 | Pickups and patient anonymity

**Change.** In `ScenarioRoutine` the six northern mug, lunch tray and parcel pickup poses now sit on their work surfaces. Both coffee customers wear the same style of waist pouch. Only the patient's bag has a trainer, which starts inaccessible. `RoutinePlayVerification` now checks both bags before onset.

**Evidence.** [Baseline venue review and 16 inspection views](VenueReview/README.md). [Reimport contact test](../../../scripts/VenueReview/grounding.py) measured 0.76–1.26 mm between each pickup prop and its support, ignoring the cup print. All five room suites and six managed compilation targets passed, along with the staged rule and procedure checks. The new Editor assertion is pending Play Mode.

**Capture next.** In Switchback before onset, frame the two customers side by side in the Scene view, expand both hip attachments in Hierarchy, and show the one hidden trainer. Capture the six stationary pickups from tabletop height before they leave their counters. The baseline Blender reimports are separate from these Unity captures.

## 63 • 2026-12-30 | Read the return door and kit carts from either aisle

**Change.** `VenueWayfinding` installs a second readable face on the exit and both medical carts in every scenario, finishes each public counter, and adds a framed trail map and register. One print atlas, one shared material and no new gameplay colliders. Missing or moved fixtures retain their existing appearance.

**Evidence.** [12 side-by-side mesh reimports](Wayfinding/README.md) show the rear signs and trail labels. Offline tests checked the front and rear lettering, surface clearance, material links and six import records. All six compilation paths, staged rules and simulated input suites passed. Added Editor checks for the art package, four indoor or six outdoor trim meshes, and repeated setup.

**Capture next.** In Play Mode look toward the back of the nearest cart and return door. Show `Location art / Wayfinding` expanded in Hierarchy. At North Ridge, frame both sides of the trail map and the register. Aim through each trim at the original target. Verify the cart still opens and the return door still selects.

## 64 • 2026-12-30 | Smaller visibility groups for the four large environments

**Change.** Added an opt-in `PULSE_VENUE_CELLS` importer under `Editor/VenuePerformance`. It only regroups surveyed static renderer batches when their geometry still matches. Fabrication retains its original import. No option was enabled on the team's project.

**Evidence.** [Camera sweep, limits and rebuild instructions](VenuePerformance/README.md). With the option modeled, mean candidate triangles per sample across four rooms fell by 26.1% in the offline study. Importer tests covered the enabled and disabled symbols for both Editors, actual Blender payloads, fallback on mismatches and rollback. All six default configurations compiled. These are geometry counts, without device frame-time data.

**Capture next.** On an isolated copy, profile a seated turn in Relay Hall with the symbol off, then on after reimport. Capture matching Scene view and Frame Debugger draws, CPU and GPU timings, and any extra batches. Compare upward café views and review the whole workshop before choosing a default.

## 65 • 2026-12-30 | Review data without replaying or rescoring the case

**Change.** `Debrief/ReviewBook` reads the original case history into highlights, corrections and a complete timeline. Unperformed steps have no timestamp. A brief decline and later stabilization can both be recorded. Each timing average carries the number of cases contributing to it. The JSON report includes these totals and preserves the last complete assessment during a subsequent partial run.

**Evidence.** 629 additional portable tests distinguish delegated calls, earliest action, patient recognition, time to care, timeout, corrections, patient changes, repeated cases and missing values. Six managed targets passed and the expanded export round-trip assertion is ready for Play Mode. The review UI is the next step.

**Capture next.** Run a five-case practice assessment in the Editor, capture the final debrief, and verify the matching `totals` and `cases` in the local JSON export. Then start a second attempt and verify that its partial report uses a separate name.

## 66 • 2026-12-30 | Interactive results studio

**Change.** `LobbyConnections` can now mount a dedicated studio in the training shell at debrief, restoring the original additive gallery on return. The shared `ReviewBoard` fits the existing 1.82 by 1.06 m adjustable display. Select a case with either controller, mouse, keyboard or digits 1–5. Use the timeline to review highlights, corrections, missing steps, patient changes and the full record. Saving and the return action stay available on every page. XR recall never turns the user.

**Evidence.** [Room, layout tests and control instructions](ReviewStudio/BoardQA.md). The C# test harness exercised 126 complete, erroneous, partial and expired layouts. An overlap between two summary headings was fixed. The offline geometry and typography tests passed, as did six compiler configurations, 1,897,856 portable rule checks and the staged integration fixtures. Play Mode and headset verification remain open.

**Capture next.** Capture the actual studio from the Game view, a case with an error and its corrections filter, the seated display in Inspector and the return to the five original exhibits. The two labelled offline QA panels use simulated inputs. Keep them separate from human performance records.

## 67 • 2026-12-30 | Let visitors get close enough to notice the incident

**Change.** `OrientationWalk` suggests a neutral route past both wings. `PracticeRoom.Orientation` waits for a nearby view in Training or a nearby sight or sound opportunity in Certification. Visibility checks now account for the cold water dispenser, trail sign, personal panels and ROOK display. Open conversation controls, dictation, teleport previews and a single long frame cannot launch the incident. No player movement or turning is automatic.

**Evidence.** [Original timing problem, route and reproduction](DiscoveryStudy/notes.md). The five-room geometry study checked 41,160 static sight rays and exercised schedules for 10,240 visits. The portable suite passed 1,903,021 checks including repeated scans, sound-only and muted paths, occlusion and a simulated frame hitch. All six managed compilation paths passed. These tests do not measure human attention or real audibility.

**Capture next.** In Play Mode, face a distant customer across the second wing, display the unstarted clock, then walk the visitor loop toward the scene. Repeat on both sides with room sound muted, controls open and ROOK in view. Capture the first visible symptom, and a separate unassisted visit where a localized sound is the first cue.

## 68 • 2026-12-30 | Supported table settings and workshop tools

**Change.** An exact-match Editor processor corrects 17 food settings on the build or Play Mode copy. It suppresses eight redundant outer bowls only for these known pairs. The original scenes and meshes remain untouched. The spare dispatch parcel and two workshop spanners now sit on their measured surfaces, including a quarter turn along the narrow edge of the drilling bench.

**Evidence.** [Ten offline comparisons and the measurements](FixtureFit/README.md). The scene processor passed repeated installation and 550 changed-input tests. The portable pickup check measured all eight moving props and the spare parcel within 2 mm of support. All five room suites, six compilation configurations and staged tests passed. Visible gaps between some layers inside the inherited sandwich mesh remain.

**Capture next.** In Play Mode, select the fitted table settings in Switchback and Relay Hall. Check them at seated eye level, then compare them to a player build after static batching. In Fabrication, frame both hands retrieving a spanner, the new orientation near the guard and the unmodified public counter.

## 69 • 2026-12-30 | Seated hand contact and reading poses

**Change.** `SeatedVisitor` now lets the two hands follow a shared book, cup, menu or meal, with separate placement for the cup at the window and conversation at the dining table. A seated guest tucks their feet to fit under the table. Existing locomotion and unmodified seat poses are retained.

**Evidence.** [Measurements and paired frames](PerformanceStudy/README.md). On 2,555 matched samples, intersections between the prop and furniture fell from 916 to zero, hand and furniture from 1,475 to zero and prop and head from 256 to zero. The mirrored import and lower-detail body also passed, with 6,643 other seat samples unchanged. Six assembly checks and staged fixtures passed. These are sampled poses on reimported geometry.

**Capture next.** Pause Play Mode on a page turn, lifted cup and bite at the café window and Relay Hall. Select the hand chain in the Scene view. Check an interruption and an actual LOD change in motion.

## 70 • 2026-12-30 | Let the incident give itself away

**Change.** A guest’s pre-incident reply, hover hint, animation speed or task timer should never identify the future patient. PracticeRoom, RoomTalk, ActivityCadence and the two clinical panels now separate ordinary conversation from assessment. Certification keeps its clock running underneath. A player can obtain a response from the wrong adult without earning care credit. The visible pre-incident motion has a minimum time to reach the mouth.

**Evidence.** All six managed compile targets passed from the staged project. 1,904,827 rule checks passed with 51,440 care checks and 23,037 controller checks. The mock conversation runs also crossed 400 incident boundaries, including an ordinary reply which must give way to a silent nod. Rechecked 10,240 visit plans offline. These checks do not measure real headset discovery or speech quality.

**Capture next.** Unity Editor, Relay Hall in Certification. Start a conversation during lunch, keep the Game view and Hierarchy visible and record the change in the guest’s body language. Take a second frame after an assessment with the newly visible clock. Verify no earlier caption remains. No Editor screenshot yet.

## 71 • 2026-12-30 | Restore equipment text without giving away patients

**Change.** WorldSignAtlas now restores missing built-in fonts on live scene instances and keeps the original lettering material. The five serialized venue files, their GUIDs and the lobby art are untouched. In Certification, names on the patient board and over a nearby person become available only from that person's own recorded check. Training retains nearby labels.

**Evidence.** The scene survey found 142 labels across five rooms, including 107 with empty font references. Every label is listed once by a binder and has a renderer. Removing one registration now fails the offline scene test. All 11 scene tests, six managed builds and the rule and interaction fixtures passed. Actual glyph rendering still needs Play Mode.

**Capture next.** Focus a Training cart in Game view with an equipment label selected in the Inspector. Also capture a scored scene immediately before and after checking a diner. Their marker should first appear after the check. The new Editor verification checks that original active signs have fonts and materials and no Certification tags appear at onset.

## 72 • 2026-12-30 | Match the contents of all ten Certification carts

**Change.** [StationStock](StockStudy/README.md) installs two matching twelve-choice stations at the start of each scored visit. A player cannot infer the diagnosis by spotting a unique cart item. Personal trainers and injury-specific work surfaces remain separate. The original scene stock remains available in Training and as a fallback if either shelf cannot be built.

**Evidence.** Moving the pressure dressing 52 mm cleared the last long-range blind angle. Every assigned approach sampled at 0.69 m from the cart edge passed at all four eye heights. The geometry survey covered 120 positions and 184 local routes. The managed fixture passed 4,095 checks, including 480 grabs and returns. Six compile targets passed with the new Editor checks. The portable case’s own rear row still needs a seated review.

**Capture next.** In Relay Hall, enter Certification and select Location art → South concourse → South response station → Response cart → Assessment supplies. Frame the pressure dressing alongside the case, then show the same shelf in the café. Capture Training as the comparison. No Unity screenshot was taken during the offline survey.

## 73 • 2026-12-30 | Rehearse actions at the patient’s side

**Change.** The desktop and spatial care cards now include Hand poses. Open the row, then grip a pose with either controller or select it with the mouse. Release the grip or use Q to return it. Both paths reuse the same body landmarks, partner-hand support, approach direction, timing, stop conditions and error tracking as the physical station. Training points to the local control. Certification keeps the same four choices across all five locations without recommending one. Wrong options are deliberate distractors.

**Evidence.** 3,548 hand checks included 200 airway sequences, both modes, both hands, no patient, active lid, pause, simultaneous inputs, pose reuse, interruptions and no extra credit on selection. Controller tests caught trigger and grip leakage behind overlays. All five room fixtures, 54,988 total procedure checks and six managed builds passed. This is synthetic coverage. Grip feel, headset legibility and seated comfort still require hardware.

**Capture next.** Relay Hall Training, after choosing the diner. Show Hand poses in the Game view with the panel selected. Take a second frame with the active hand under the corresponding wrist and the cart still in the background. The Editor verification also exercises pose pickup and release in each room.

## 74 • 2026-12-30 | Trace the practice assets and their sources

**Change.** A [review register](Sources/README.md) now links the indexed files to source chains, licenses, project dependencies, software and questions for the team. It records the open items separately, including the legacy ROOK recordings, a locally installed typeface used by the Trail generator, team character permissions and package version differences. This is an audit. The team and advisor still decide entry suitability.

**Evidence.** The first review links 367 files, 71 source records, 44 Unity dependencies and 18 toolchain items. All 11 inventory checks passed. The staged report matched its inputs, including GUID and source fingerprints. The audit never loads private audio or treats a free download as permission.

**Capture next.** Unity Project window, select a source mesh from Resources → PulseCast with the Model importer visible. Show the matching GUID and source entry beside it. The four CSV files are review documents and carry no claim of being Editor screenshots.

## 75 • 2026-12-30 | Let seated guests rest their hands naturally

**Change.** Thirteen bench and desk positions now use a resting arm pose fitted to each adult, including jacket cuffs. The reaction pose lifts clear of the furniture. The other five seats keep their cup, meal, book and conversation actions. The lobby, children, patients and master Blender files are unchanged.

**Evidence.** [Before and after](PerformanceStudy/Resting/Resting.jpg) shows the project FBXs in Blender with approximate lighting. [Reproduction notes](PerformanceStudy/Resting/README.md) cover both horizontal orientations and detail levels. All 4,732 measured poses passed the clearance checks. The 2,555 earlier active seat samples remained identical. All six managed build targets and clinical fixtures passed again. Full finger articulation is limited by the original rig.

**Capture next.** In the North Ridge scene, watch a seated visitor in the shelter. Keep their lap, cuffs and bench visible in Game view. Capture a second frame as the guest reacts to a nearby sound. Select PulseCastActor in the Inspector to document the live animation. No Editor image was available.

## 76 • 2026-12-30 | Keep legacy narration out of Unity

**Change.** Moved the unused ROOK voice library to the [legacy archive](../../Legacy/README.md). The original Windows utility now writes to a local scratch folder. ROOK’s teaching remains visual. The changes also reserve local preview directories for NPC speech without adding a key, transcript or audio preview to version control.

**Evidence.** The archive audit checks every original Git object. All 31 WAVs and 32 metadata files matched byte for byte. No asset referenced any of those identifiers. The source inventory now shows zero legacy voice clips in Resources. Eleven inventory tests and six managed target builds passed. This does not substitute for inspecting the final Player contents.

**Capture next.** In Unity Project view, open Practice → Resources and search for PracticeVoice. Show the empty search alongside the running ROOK card in a Training case. In the audio profiler confirm no instructor playback. The archive is a preservation folder outside Unity.

## 77 • 2026-12-30 | Replace the local typeface on the wind gauge

**Change.** North Ridge’s dial uses the project’s pinned Barlow Condensed SemiBold source for its 15 labels. The print-only rebuild verifies the font bytes. Geometry, control positions, materials and Unity identifiers stayed fixed. The [source register](Sources/README.md) now checks the rebuilt print before recording the font source.

**Evidence.** The [gauge detail](Rooms/Trail/Dial-checked.png) is an offline model preview. The changed pixels are confined to the lettering. The FBX reimport, 81 selection rays, 1,032 route samples, eight landing marks, 256 visit plans, twelve source tests and seven serialized scene connections passed.

**Capture next.** At the exposed lookout, approach the wind meter from the signposted side. Capture its reset button at seated height before pressing, then display the moving gauge in Game view. Use the [view coordinates](Rooms/Trail/Handoff.md) for a matched shot.

## 78 • 2026-12-30 | Plan the recording session and map sound placement

**Change.** [Cues.csv](AudioList/Cues.csv) gives the team filenames, ownership, recording direction, timing and destination for 96 non-dialogue cues and 77 optional alternate takes. Thirty measured origins share 13 textures. The runtime lookup, rehearsal effects, breath selection, beat clock, occlusion rules and two music regions are ready for the playback integration. The only music slot is a single original master from the team.

**Evidence.** Every key and variant matched the recording list. The [placement study](Acoustics/SpatialAtlas.md) located each source within 0.50 mm of its intended surface. At most two local zones overlapped in the survey. The six managed builds and 1,910,744 portable rule checks passed, including silence during obstruction, recording-only music, clip level bounds and clocks across pauses. No final WAVs were supplied.

**Capture next.** Select CueDirectory and SoundSpots in Unity’s Project window. Actual volume, spatial direction and caption timing require the playback checks in a later milestone. Use the sheet as the team’s recording brief.

## 79 • 2026-12-30 | Raise the rear supplies as the case opens

**Change.** The six portable-case sockets now ride a retractable insert on each cart. The front row rises 26 mm. The rear rises 104 mm and tilts 13 degrees. The existing handle drives the motion. The case rests flat after delivery. The hub and original model are unchanged.

**Evidence.** [Seated access study](CaseAccess/README.md) reports a shared stance for all six items from the desktop and either raised controller across 240 item and eye height combinations in each mode. The older tray reached 120. A 105-angle sweep found no mesh conflicts at the stated tolerance. All 32,818 lifecycle checks, six managed builds and earlier input and procedure tests passed. The test uses sampled rays, without a live headset.

**Capture next.** Set seated eye height and show Response cart → Portable response case → Retracting case insert at half and full opening. Request delivery and capture the same open case at floor level beside a patient. Check that picking up and returning the phone does not catch the moving lid.

## 80 • 2026-12-30 | Make the Editor exercise the nested procedures

**Change.** The Editor verification loop was calling MoveNext without running the nested assessment, phone and airway routines it returned. VerificationSteps now executes those routines, honors frame waits, propagates faults and cleans up cancelled checks. The test session seeds the emergency director as well as the visual random stream. Each isolated Certification case now creates one real practice record under an Editor-only session.

**Evidence.** Regression checks exercise immediate children, nested frame waits, failure, cancellation and unsupported instructions. All 1,910,755 rules and the six managed compile targets passed. This corrects the test harness. A live Editor pass is still required and no earlier check is evidence of a live procedure.

**Capture next.** Run RoutinePlayVerification for Relay Hall in an isolated copy, then capture the Unity Console with the survey, simulated call, airway and single-record assertions and the run seed. If it fails, keep the first failure and full stack trace. Do not rely on a single completion log line.

## 81 • 2026-12-30 | Give each face room

**Change.** `CastRoster` repairs near duplicates without rerolling the people who need help. The assigned service counter now informs the seating pass. Workshop and parcel visitors trade two walking lanes. [East window comparison and validation](PerformanceStudy/Seating/README.md).

**Evidence.** Across 10,000 seeded normal visits, no matching seated and walking pair came within 3 m, and no pair of matching walking paths came within 4 m. This geometric check excludes emergency detours. All seven adult models still appear at every seat across the sample. The separate still is an offline Blender FBX comparison. Six managed compilations, the staged scenes, rules and interaction checks passed.

**Capture next.** In Unity Play Mode, use café visit 180. In Scene view face the east window with Seated guests and the approaching walker expanded. Capture Olivia at the table and Amara in the aisle. Follow the two longer routes through the parcel handoff and the workshop aisle to check sight lines.

## 82 • 2026-12-30 | Hear what happened and where

**Change.** `PracticeAudio` connects the 30 surveyed anchors and local actions to source pools, six group gains, wall filtering, room ducking and a pause-aware heart and breath mix. Complete obstruction has no audible breath. The team can replace [rehearsal cues](AudioList/README.md) individually. [Signal path and settings](Acoustics/Runtime.md).

**Evidence.** 340 managed audio routing checks passed, including every anchor, overlapping footsteps and actions, pauses, occlusion, recovery, team take selection, muted controls, assessment feedback and cleanup. The 30 FBX anchors and 10,240 discovery schedules passed their offline checks. All six staged compilations and the prior suite passed. Level, clarity, spatial rendering and CPU need a live listening pass.

**Capture next.** In Play Mode at the café counter, expand Venue sound. Select the lead character’s Incident sound as the cup lands, show the 3D AudioSource and filter, then include Audio Profiler while approaching from a side aisle.

## 83 • 2026-12-30 | Give an honest case receipt

**Change.** The desktop and headset read the same case-ending text from `ReviewTotals`. A worsening patient or elapsed clock cannot announce a successful handoff. The last receipt opens a review and the backup dashboard can report Incomplete.

**Evidence.** Covered all 16 combinations of escalation, timeout, care completion and stability, five round labels and a partial report. All 126 dashboard projections still fit the reference font in the offline check, including 5,228 elements. All six staged managed configurations passed.

**Capture next.** In the Editor Game view, let an assessment end from escalation, then repeat with an actual handoff. Compare the status words in the room and the matching final timeline. For the fifth case keep the view-results button visible.

## 84 • 2026-12-30 | Keep music out of care

**Change.** Desktop and controller buttons feed one interface channel. An accepted scene change has its own session source and briefly fades the optional gallery music. A single stereo master serves the lobby and review studio with independent loop regions. No music asset was created. [Listening guide](Acoustics/Runtime.md#one-score-and-two-playback-regions).

**Evidence.** Across eleven host frame rates from 12 to 165 Hz, the managed source fixture exercised 415 seconds per region and rate, schedule boundaries, clock resets, mastered volume, leaving a room and optional stingers. All 1,396 sound checks, five room fixtures, six staged compiles and previous checks passed. The schedule test used metadata only. Final playback needs the team's recording.

**Capture next.** In Unity monitor the Audio Profiler on entering and leaving the lobby. Include the persistent transition source and an emergency room with no Music output. Once the team supplies the master, capture the different sample offsets in a lobby and a debrief.

## 85 • 2026-12-30 | Look at the other person

**Change.** A small neck adjustment in `PulseCastActor.Companions` lets a standing adult and child meet each other’s eyes in the café, hall and ridge. It relaxes on interruption. [Matched views and reproducible study](PerformanceStudy/Companions/README.md).

**Evidence.** Median vertical miss dropped from 11.51° to 1.67° across 1,008 settled samples per version. The separate contact study examined 8,064 mesh samples and 840 interruption checks. Six existing seated traces were unchanged. The staged build matrix and managed tests passed. These are sampled poses, without a live headset.

**Capture next.** In Unity choose café visit 206, frame Marcus and Lucas from the side, then select the responding adult as a conversation starts. Show the head and neck nodes in the Inspector. Compare the turn toward the responder with reduced motion enabled.

## 86 • 2026-12-30 | Catch a conversation in progress

**Change.** The `SmallTalk` family offers 20 short exchanges across all five venues and three occasional witness responses. Partners must be nearby, visible to each other and able to stay long enough for a reply. Direct questions, duties, pauses and the incident take priority. [Dialogue points and capture guide](SmallTalk/README.md).

**Evidence.** 29,043 new checks reached all 43 literal lines and rejected all 80 same-character trials. Replaying the same 1,344 movement samples with the dwell check gave 778 answered exchanges from 780 starts, compared with 765 of 1,084 using poses alone. The Blender probe cleared 399 paths. Six staged configurations and the existing suites passed. Playback and natural delivery still need a listening pass.

**Capture next.** Follow the venue-specific coordinates in the guide. Include both speakers and the caption in Game view. Ask a question mid-exchange, then start a new case. Verify the chatter ends when the incident begins.

## 87 • 2026-12-30 | Rehearse the route and check the time

**Change.** Adjusted only the automated gallery test path to pass inside the stations. Added a read-only [recording study](ShowcaseStudy/README.md) to compare openings, time real assisted procedure code against a simulated clock and check camera positions. No lobby geometry changed.

**Evidence.** The new 6 m test arc hits the right trigger first on all five routes and leaves at least 155 mm beyond the capsule. The study ran 40,960 opening estimates, 2,688 assisted trials including two training corrections and 40 static mark checks. The six staged configurations and prior checks passed. Timing excludes real scene loading and is not a recording.

**Capture next.** Run the gallery smoke path in Unity and record the controller passing the progress console with Gizmos on. Check the selected café and Relay Hall camera angles in Game view with the full cast visible.

## 88 • 2026-12-30 | Describe the incident without naming it

**Change.** Each room has a short non-diagnostic caption for its first sound. Both displays use the same priority order for input status, a reply and a sound description. Muting the relevant channels restores the text alternative. The simulated phone plays its key sound only for accepted digits.

**Evidence.** 1,569 caption assertions cover hidden, active and stale sounds, all five rooms, replies and status precedence. Six managed compiles, 128,972 conversation checks, 29,043 ambient checks and all prior suites passed.

**Capture next.** Mute room sounds in the access panel and let a Relay Hall incident start in view. Capture “A chair scrapes sharply across the floor.” Follow with a witness reply to confirm which words appear on the desktop and the floating caption panel.

## 89 • 2026-12-30 | Give the voice to the right person

**Change.** `PracticeAudio.Dialogue` binds each reply to one eligible adult, follows their head, suspends with the visit and passes a measured amplitude envelope to the jaw. [Recording guide](DialogueList/README.md) · [95 active lines and two held definitions](DialogueList/Cues.csv) · [665 possible performer paths](DialogueList/Takes.csv). The loader prefers team recordings. Private temporary speech stays outside Assets and Git, with file access compiled only for the Editor.

**Evidence.** All 1,463 expected combinations of location, actor, key and words dispatched through the managed fixture. 2,698 sound checks covered silence, interruptions, failed reads, corrupt headers, pause and cache ownership. The six target assemblies contain the team loader and only the two Editor configurations contain preview support. 284,975 face rhythm checks passed. Offline tests cannot confirm the actual import, headset mix or microphone permissions.

**Capture next.** In a private Unity Editor rehearsal, frame a speaking adult and show Venue sound → Conversation in the AudioSource Inspector. Record a reply interrupted by the microphone, then a silent diner responding nonverbally. For submission evidence use only eligible team performances.

## 90 • 2026-12-30 | One gesture at a time

**Change.** Fixed the hands seen in the earlier [eye contact comparison](PerformanceStudy/Companions/README.md). The standing pair rests its hands during listening and uses one short gesture on the appropriate turn. Existing carrying and treatment poses take priority. [Cycle comparison](PerformanceStudy/CompanionArms/CompanionCycle.jpg).

**Evidence.** Across 112 opening sequences and 102,912 actor frames, simultaneous forward palm projection fell from 39.67% of adult speaking frames to zero. The trial checked 4,032 interruptions, 16,616 skinned geometry samples and older poses. All six staged builds and prior managed checks passed. Illustration is an offline Blender reimport, not live play.

**Capture next.** Watch Ethan and Lucas in North Ridge visit 190 from the side in Game view for at least eight seconds. Include the change from speaking to listening, then ask a direct question while the arm is raised.

## 91 • 2026-12-30 | Separate rehearsals from learner reports

**Change.** Added `RecordingRun` and `RecordingClock` as the data and timing layer for the desktop presentation. Four assessment cases precede the clock. The timed sequence contains the gallery, the guided café, a Relay Hall assessment, three views and the results. The records come from the matching encounter's own completed run. Only assessment cases count. This layer has no launch button.

**Evidence.** 4,106 additional managed checks covered failed inputs, unrelated and duplicate reports, wrong mode or room, successful and failed verdicts, and cuts at nine host frame rates. A deliberate slow-run trial reports the overrun. All six staged compiles and previous checks passed. No footage was recorded.

**Capture next.** Once the driver is enabled, compare the recording run’s four preparation records, the excluded café coaching case and its fifth assessment in the review scene. Verify the learner's original records and mastery after exiting.

## 92 • 2026-12-30 | Let a failed rehearsal fail safely

**Change.** Both Editor verification paths take a private session snapshot. Smoke tests check the hub before beginning, stop on missing prerequisites or a stalled load, distinguish real controller hand mounts and report blocked recovery clearly. The wrong-site test measures the action itself before waiting. Report checks use a new private directory per run.

**Evidence.** The isolated smoke harness covered partial and interrupted writes, unrelated files, nested failure, cancellation and score restoration. The six compile targets and all prior managed checks passed. This tests the verification code, not a live play session.

**Capture next.** In an open Editor, show the verification log and report path for a successful run. Restore the gallery and confirm the learner's original mastery and report are unchanged.

## 93 • 2026-12-30 | Protect learner profiles during a recorded rehearsal

**Change.** A separate session now owns the scripted visits and read-only review board. It rejects a second driver, ignores training credit, preserves the last report, blocks settings and microphone input and waits for the return scene before releasing controls. The review identifies its automated origin. This checkpoint adds the session boundaries. The playback controls come later.

**Evidence.** All six managed targets compiled from a clean index snapshot with no warnings. The rehearsal fixture made 3,362 checks across full runs, cancellation and a missing scene at each of eleven cuts with both locked and unlocked profiles. Room adapters for all five scenes, 128,972 conversation checks, 126 board layouts and 1,916,452 rules assertions passed offline. These checks use simulated device and scene calls.

**Capture next.** In Unity Play Mode, show the Gallery training record, the separate automated board and the same training record after Escape. Also test disconnecting and reconnecting a controller. No Editor screenshot was taken.

## 94 • 2026-12-30 | Rehearse real grips, contacts and releases

**Change.** Added desktop input sequences for the trainer, hands, dressing, band, recovery kit and winter layers. Each sample re-aims at the moving tool or patient. It passes through the same pointer reach, occlusion, position and procedural checks as live desktop input. A covered-device error uses its own short press. The recording code cannot use a keyboard button accidentally held down by the operator.

**Evidence.** The staged care suite delivered 91,366 input frames at 10–144 Hz with 48 turning worktop trials and blocked and out-of-reach negatives. It checked that a cap slip costs one mistake and leaves the trainer covered, and that scored trials stay silent. 55,985 procedure checks passed in total plus 1,916,452 rules assertions. All six managed targets compiled with zero warnings. The fixtures use simulated transforms and physics.

**Capture next.** In the Unity Game view, show the trainer with its blue cap still attached and ROOK’s correction, then the orange guard and the one-error attempt. In Relay Hall, show the separate grip and contact sequence while the diner changes stance. No Unity image was captured.

## 95 • 2026-12-30 | Close two assessment input gaps

**Change.** The observation card now works at first contact as well as during follow-up. Previously, picking up the card before the first check left the responder repeating a check that could never count. Desktop buttons keep their parent panel’s lock while the phone or conversation is open, including the closing frame.

**Evidence.** The old card logic failed the new first-contact regression. The corrected suite passed 61,439 managed care checks, covering both bare and occupied hands, consent, interrupted scans, walls, the first check and follow-up in all five rooms. A compiled copy of the production IMGUI panel under simulated clicks passed 504 cases. Six managed targets and 1,916,452 rules assertions passed offline.

**Capture next.** In Play Mode show the visitor with the card in hand and the completed initial check. Open the training phone above a populated patient record, verify the disabled buttons and capture that frame. Unity and physical-device verification remain pending.

## 96 • 2026-12-30 | Prevent accidental loss of an assessment

**Change.** A certification return portal opens the pause panel. The same explicit confirmation protects a mid-run visit to the hub, including the screen between completed cases. Both desktop and headset controls now wait for a second press at least 0.65 seconds later, expire after five seconds and cancel on resume. Training portals still take the player home directly. Score reset uses the same two-press guard.

**Evidence.** The new isolated fixture passed 240 exit and reset checks across each round, result screens and both device flags, including repeated portal collisions, resume, contact bounce and timeout. Rebuilding caught a stale reference in the VR panel. The replacement compiled in all six managed configurations without warnings. Rules, care, 504 desktop clicks and 2,688 rehearsal trials passed offline.

**Capture next.** In Unity Play Mode, click a certification return portal with multiple rounds completed. Show the “Confirm leave” warning, resume and retain the same round. Repeat with both grips and with a walked crossing in a headset. No Editor or headset capture yet.

## 97 • 2026-12-30 | Let visible or audible changes drive discovery

**Change.** Facing any person opens the same Questions page. Use Requests to ask for assistance, or open the menu while facing empty space to reach Requests first. This prevents the initial tab from revealing who may need assessment. The neutral visitor route continues to respond to movement while an incident goes unnoticed, without resetting the actual onset or patient clock.

**Evidence.** The new role-blind comparison failed on the old menu and passed after the fix. 131,972 conversation checks, 35 moving orientation tests, 10,240 discovery visits, 1,463 dialogue routes and the staged rules and care suites passed offline. All six managed targets compiled without warnings.

**Capture next.** Show the same opening page when addressing two different people before onset and then capture a scored visit where the walking directions update despite an off-camera cue. The card should change after the first check. No Editor image was captured.

## 98 • 2026-12-30 | Resume inspection after a lost controller

**Change.** If tracking drops after the simulated dose, the used device stays with the responder. Press E or grip again to inspect that same trainer. The action log distinguishes recovery from a second activation. Training can accept the patient’s follow-up check but waits to award mastery until the equipment check is resolved. A deliberate release or handover without inspection still records a technique error.

**Evidence.** Tested six exit paths through the pocket sequence at seven frame rates on desktop, each simulated hand and assisted controls, in both modes. The suite verified repeated disconnects, pause, voluntary release, same-device recovery, a single activation and delayed mastery. The staged 68,047 procedure checks, all five room adapters, 1,916,452 rules assertions and six managed build configurations passed offline.

**Capture next.** With the Editor in Play Mode, pause after the trainer activates, release the grip and resume. Capture the retained-equipment message and the guard coming back to the hand, followed by the event history with just one activation. No Unity or headset capture yet.

## 99 • 2026-12-30 | Survey the desktop camera route

**Change.** [The camera guide](ShowcaseLens/README.md) pairs the gallery, Switchback and Relay Hall approach with three location cutaways. Each camera has measured start and end points in Unity coordinates. The original gallery geometry is unchanged.

**Evidence.** Reimported the project meshes into Blender and repeated the static checks. All 610 sampled poses and 3,682 subject probes cleared, 19 featured head sightlines were unobstructed and ten full-frame 1152 × 648 Blender stills were verified. The selected cast poses approximate the scenes for framing. The guide documents which elements were omitted.

**Capture next.** In Unity, inspect the corresponding Game view at 16:9 and capture the moving cast, actual treatment targets and readable panels. These Blender stills are neither Unity screenshots nor physical headset evidence.

## 100 • 2026-12-30 | Put the trainer against the actual garment

**Change.** A café lead now uses a measured offset on the existing thigh axis, including a small forward correction for Daniel. The earlier height estimate left a visible 21–32 mm air gap. Fallback outfits retain the original placement. [Compare the original and corrected contact](ClinicalFit/TrainerContact.jpg).

**Evidence.** Recompiled the production fit and checked 3,318 placements on the two supplied detail levels. The fitted edge overlaps the cloth by 0.08–1.37 mm. All 66,640 centred rays and 28,560 hand centres passed, with the same measured reach at four eye heights. The staged build, rules and contact checks passed. These are Blender and managed probes, without hardware input.

**Capture next.** Select the outer thigh contact in the Unity Scene view during a hold with Olivia or Ethan, then capture the side view of the orange end against the trousers. Verify both mesh levels and a tracked hand. The linked images show reimported Blender assets only.

## 101 • 2026-12-30 | Build on Mac and check both wings

**Change.** The Editor now has a regular Mac practice build command and separate Mac and Windows timing builds. The opt-in [desktop test](FrameStudy/README.md) samples the gallery and two visits per room, requires visible subjects and a real onset, and distinguishes an invalid test from a missed frame target. It stops on headset activation and preserves personal files. A separate offline CSV reader supports timing exported from hardware.

**Evidence.** The diagnostic and regular desktop targets compiled against the installed Unity assemblies. The clean staged build also passed all six managed configurations, 515 timing and safety checks, and the usual offline suites. Static visibility probes found 4–12 suitable angles at each of 40 patient positions. There is no live frame-rate claim. No actual player has yet been built from this change.

**Capture next.** In the Mac Editor, capture the PULSE build commands and the Console path after a successful build. For a separate performance run, capture the resulting report, hardware, quality preset, display refresh and frame statistics. Measure the headset independently with its native profiler.

## 102 • 2026-12-30 | Rehearsal uses the practice controls

**Change.** Added the shared response sequence and input adapter under `Scripts/Showcase`. The adapter drives the actual phone, talk, clothing and care paths, waits on their state and stops on unexpected outcomes. The desktop view and playback launch are separate work.

**Evidence.** The staged Mac, Windows, Quest and Editor compilation set passed after renaming an ambiguous contact action. The managed harness ran 132 sequences with scene doubles, including uneven frame timing. The longest active dining and café responses lasted 25.39 s and 34.47 s. All 68,579 procedure checks, 1,916,452 rules assertions and 11 scene checks passed. These do not measure graphics or Unity frame time.

**Capture next.** During desktop rehearsal capture the café patient's pouch opening and the closed-cap attempt followed by the corrected grip. Include the Inspector showing the held item in Play Mode.

## 103 • 2026-12-30 | Fit the desktop glove to the diner

**Change.** Fitted the assisted glove to each adult's upper back and abdomen, aligned it with the spine during a lean, and returned it after the final gesture. The fit affects presentation only. The tracked grip, scoring sites, action counts and movement tests are unchanged.

**Evidence.** [Before and after in Blender](DinerFit/DinerContact.jpg) · [Test method](DinerFit/README.md). Across 2,674 sampled placements the old gap reached 78.93 mm. The fitted silhouette overlap now ranges from 0.06 to 3.83 mm. The six managed compilation paths, 196 fitted sets, 42 view checks, 132 simulated runs, procedure checks and scene regressions passed. The 875-pose reach study remained unchanged.

**Capture next.** In Relay Hall Play Mode take a side view of Olivia's upper back, then Evelyn's abdominal gesture and the return to idle. Keep the target gizmo, glove and cast profile in view. Check tracked controls separately.

## 104 • 2026-12-30 | Catch the café turn without losing Amara

**Change.** Linked the measured desktop gallery and venue paths to a strictly timed shot sampler. Added a moving aisle view and a crossing shot to maintain sight of Amara between pickup and the reading tables. Camera data is baked at authoring time. These values are for a desktop rehearsal only.

**Evidence.** [Two stills and measurements](FollowStudy/README.md) · [Ten other Blender angles](ShowcaseLens/README.md). All 533 follow samples kept the head visible. Her shoe passes within 4.5% of frame bottom at the cut, so keep labels high. Two actual Blender reimport stills passed the repeat check. All 12 paths matched the exported tables at 20,894 sampled times across six rates. All staged managed checks passed. No playback or frame-rate claim is implied.

**Capture next.** Compare the desktop Game view at café times 5.25, 9.65 and 14.10 s, with the camera's Transform and field of view in the Inspector. Confirm there is no crossing through tables between shots.

## 105 • 2026-12-30 | Look and pick up supplies in desktop rehearsal

**Change.** The recording view now frames the real actor, aims at the garment, contact and table handles, and uses the same three-metre pickup ray and availability gate as the desktop player. A blocked or stale hit cannot grab equipment. Fixed a first-look null reference before any supply is picked up. A tracked or stereo camera rejects movement.

**Evidence.** The desktop adapter was exercised across 132 synthetic cases in addition to 132 isolated response runs. All 69,115 routing checks, interrupted-pickup, stereo and tracking guards, staged six-target managed compiles and scene regressions passed. The trigger proxies in this test cannot establish the absence of real Unity obstructions.

**Capture next.** Use an unobstructed view of a cart label and the Scene view showing the pointer terminating at the handle. Then put a temporary blocker in the isolated test scene and show that the held reference stays empty.

## 106 • 2026-12-30 | Leave one dressing after the pressure handoff

**Change.** In the dispatch and workshop rooms, a successful pressure transfer now hides the player’s held graphic while the worker takes over or the secured dressing stays in place. The trigger, grip and return are unchanged. Interrupted transfers keep the handheld graphic.

**Evidence.** [Three before and after pairs in Blender](WorkerFit/PressureHandoff.jpg) · [Measurements](WorkerFit/README.md). The isolated transfer test reproduced the duplicate on 480 of 480 baseline cases and zero of 480 with the fix. It retained all 45 early resolutions. The integrated hand, camera and care fixtures and six staged compile configurations passed.

**Capture next.** In Play Mode retain the grip after transfer. Capture the inactive held visual beside the visible assisting palm in Hierarchy and Game view. Repeat after early resolution and verify the next pickup restores the item.

## 107 • 2026-12-30 | Protect the learner during a failed rehearsal exit

**Change.** A completed asynchronous load and a ready lobby owner are both required to restore normal play. A missing or rejected scene leaves the practice report isolated and permits a return retry. Camera movement and scene selection remain disabled during replacement.

**Evidence.** All 3,373 recording-session assertions and 240 controls and progress checks passed. The new tests simulate both an absent load operation and a thrown error during recovery, followed by a delayed additive gallery, and verify that no score or preference was written. All six staged managed compilation targets passed.

**Capture next.** In an isolated Play Mode session, cancel during a transition. Capture the loading state followed by the interactive gallery with the original training marks. Do not remove a shared scene to reproduce the injected test failure.

## 108 • 2026-12-30 | Run the edit on an honest clock

**Change.** Added a rehearsal timeline with a three-second count-in after the four full-speed preparation cases. The 150-second target includes scene loads. Each future shot has a minimum reading time. If care or loading takes longer, the timeline reports the excess and allows the real result to finish.

**Evidence.** 100 synthetic full timelines covered ten frame rates, five simulated load durations and both regular and delayed care. All twelve camera paths and the candidate’s 3,013,349 portable assertions passed. These timed tests do not measure the Mac’s load time.

**Capture next.** Record the count-in, gallery first frame, assessment handoff and last frame of analytics. Compare the displayed elapsed and excess time to the actual recorded duration.

## 109 • 2026-12-30 | Drive the real scenes through one protected session

**Change.** Added a desktop playback controller that loads the existing rooms, waits for their own incident signals and invokes the shared response sequence. The normal review studio owns the final lens. Escape, focus loss, a headset or a camera switch end the rehearsal. The loader now distinguishes an unfinished additive load from a missing lobby owner. The visible menu and captions are the next step.

**Evidence.** All 26 controller exercises passed, including cancellation during every scene load, a failed return, a missing or unready gallery, an active XR display, slow timing and an intentionally blocked procedure. The controller tests use stand-ins for care and scene loading. The separate care fixtures exercised 264 full sequences. The six staged compile configurations and full offline suite passed.

**Capture next.** Show the persistent Practice Session with the director selected in Hierarchy. Record a cancellation in the middle of the café visit, then show the original scores on return and the absence of a director in the normal hub.

## 110 • 2026-12-30 | Keep a moving patient and both hands in the shot

**Change.** The desktop rehearsal keeps its position when the pouch flap rotates, frames the diner from the same side across both gestures, avoids the dispatch cart and moves closer to the fitted windlass. If a bystander briefly obscures an inspection, the input now keeps looking for up to 1.5 extra seconds. It still needs the actual dwell. The old sequence waited for a missing observation until its eight-second timeout.

**Evidence.** All 264 synthetic responses passed, including 66 with intermittent obstructions and uneven frames, and the completely blocked face stopped without credit. The longest active guided and dining cases measured 35.29 and 25.86 seconds. The reoriented pouch check, all 71,386 procedure assertions and staged six-configuration compilation passed.

**Capture next.** Show the two diner gestures from the side in the Game view, then the opened personal pouch and the close view of the windlass. Check that ROOK does not obscure the trainer during guided care.

## 111 • 2026-12-30 | Link the review to the actual guided run

**Change.** Added four review moments drawn from the real guided case's event log. The desktop controller can retain an in-memory Game-view still at each one. It drops the frames on the next scene or exit. It never reads another window, records video, writes a screenshot file or substitutes a stock image. Text remains usable if frame capture fails.

**Evidence.** All 44 synthetic guided attempts sampled each of the four expected moments while the trainer was held. The review linked only entries with the same record identity as the finished report. Cross-attempt evidence was rejected. The 71,914 procedure checks, full managed suite and six compilation targets passed. Actual capture and presentation in the Editor are unverified.

**Capture next.** In the desktop Game view compare the live covered trainer with the first review still and its logged time. Use the Memory Profiler after the next cut to check the four rehearsal textures have been released.

## 112 • 2026-12-30 | Verify camera clearance and conversation timing

**Change.** Added the [desktop care camera guide](CareLens/README.md), four real Blender reimport views and repeatable measurements of the camera, glove silhouettes and worker equipment. The conversation fixture now tries the six rehearsal visits with microphone, keyboard and controller input held across the scripted exchange.

**Evidence.** 99 selected camera placements, 887 static sightlines and 290 pointer trials passed. The measured visible rod area at 1080p grew by about half for both workers. The new camera exposes part of the fist through all 15 sampled diner poses. Earlier geometry and live blends remain distinct. The production conversation logic passed 71,893 rehearsal checks in 42 conversations plus its 131,972 previous assertions. Six temporary negative controls were detected.

**Capture next.** From the side of Evelyn, show the actual glove and the nod caption. Capture the keypad showing the location, then the simulated connection confirmation. In a worker room, frame the final windlass position with the treatment target selected.

## 113 • 2026-12-30 | Keep the North Ridge packs clear of sleeves and fingers

**Change.** Seven per-person visual offsets move the dry wrap toward the shoulder and bring the gauze away from fingertips. Close desktop views ease back on release. The fitted layers, tracked transforms, treatment targets and score checks retain their existing behavior.

**Evidence.** [Before and after in Blender](TrailGrip/WinterLayers.jpg) · [Path measurements and limitations](TrailGrip/README.md). The offline study found no intersections over 2,352 settled placements, 2,352 one-frame motion checks and 29,736 approach and release frames. The stationary placement error stayed within 0.49 mm over 196 exercises. The pack trailed a rapidly moving hand by up to 25.02 mm during a prolonged hold in a stress test. The staged six-target compiles and managed regression suite passed.

**Capture next.** In Play Mode hold and release the wrap close to Amara, then fit gauze on Marcus. Capture the camera and hand in the Scene view alongside the near mesh. Check the high-motion shelter transition at 30 fps, then repeat with tracked hands.

## 114 • 2026-12-30 | Make the desktop rehearsal available

**Change.** In the existing desktop gallery choose **Esc → Rehearse 2:30**. Four uncredited cases prepare the actual assessment records. Start your external recorder at the three-second count-in. The read-only display identifies automated playback, shows witness replies and the simulated phone, and presents only choices already recorded. The guided recap uses the actual attempt's details and score. The assessment report uses the existing review studio. Escape cancels. A headset blocks launch.

**Evidence.** All six staged managed compiles, seven scene references, the full regression suite and 71,950 procedure checks passed. Five deliberate wrong choices proved the label shows the chosen condition in each case, with no prior diagnosis prompt. The 150-second run is an offline-tested target. Capture timing, reading size, scene appearance and headset behavior remain open Editor and hardware checks.

**Capture next.** Save the pause-menu launch, first gallery frame, consent exchange, phone, cap correction and review, and five-case result with the automated label. Confirm the lesson does not award credit. See the next report for the recording and distribution boundaries.

## 115 • 2026-12-30 | Archive native Blender windows

**Change.** Added [11 full-window PNGs and a shot-by-shot guide](BlenderScreens/README.md). Eight location views show the venue geometry, gallery, portal signs and a selection of cast poses. The final three show the café character rig, facial shape keys and ROOK's articulated badge. Inspection copies were staged separately from the supplied Blender masters. The screenshots are distinct from the offscreen Blender studies and previous Windows Unity evidence.

**Evidence.** Blender 5.3.1 reported FINISHED for each screenshot. All eleven files are byte-identical to their 2700 x 1692 source captures. The image archive, 23 local documentation links and reimport setup were checked. The selected pose and face values are explained in the register. They do not verify Unity playback, visual parity or VR performance.

**Capture next.** Use the third column of the [screenshot register](BlenderScreens/README.md) in the Unity Editor after access is available. Keep each new Editor image alongside its corresponding Blender comparison with the platform and build identified.

## 116 • 2026-12-30 | Keep the rehearsal clock on one line

**Change.** Shortened the spacing between time readouts and added a [desktop layout check](TakeLayout/README.md) for pause, preparation, live choices, review and results handoff.

**Evidence.** Each font pair passed 537 layout states across 720p, 900p and 1080p. The wider bold clock now measures an estimated 178 px in 188 px. All six managed builds, serialized scene checks, rehearsal and portable regression suites passed. Font metrics estimate placement only.

**Capture next.** In a 1920 x 1080 Game view, save the countdown, corrected cap with ROOK expanded, selected response and final board. Inspect the recording at full speed for legibility, occlusion and single-line timing.

## 117 • 2026-12-30 | Give the café's window conversations distinct partners

**Change.** Swapped a seated guest only when a nearby speaking role would use the same face and voice. No change to the lead patient, bystander jobs or random draws. The direct speech check also loads the new rehearsal traces again.

**Evidence.** [The seating study](PerformanceStudy/Seating/README.md) covered 10,000 visits. The café's shortest repeated seat-to-walk distance rose from 3.13 m to 3.84 m. [The dialogue check](SmallTalk/README.md) found 0 matching partners in 2,432 assigned samples, down from 80. Both injected same-face failures stayed silent. All six managed compiles, 3,017,445 portable checks, 10,240 discovery draws and the rehearsal tests passed. Occlusion, lip sync and perceived variety still need observation.

**Capture next.** In Play Mode load café visit 180. Frame the window exchange with the actor names expanded, then look toward the nearby aisle and confirm Olivia and Amara have different models. Record a short clip of the look, first line, pause and reply.

## 118 • 2026-12-30 | Make the visitor sweep useful from both ends

**Change.** The optional visitor directions invite a slow look to both sides at each stop. They use broad view sectors and a closer stopping distance. Anyone can leave early. The camera, patient assignment, assessment and emergency trigger remain independent.

**Evidence.** [The route study](DiscoveryStudy/notes.md) found 1,177 out-of-range combinations at the former 1.85 m approach threshold. At the revised 0.80 m and 1 m thresholds, all 41,160 sampled combinations per radius had a clear in-range static view after turning. The six managed builds, 3,018,675 portable checks, 35 interrupted arrival traces and 10,240 discovery draws passed.

**Capture next.** At each stop, record the directions with the player facing straight on, then turning to each side. Show the same directions in Training and a muted assessment. Repeat with a seated headset, 45-degree snap turns and a real crowd crossing the view.

## 119 • 2026-12-30 | Keep the café counter active when someone reaches it

**Change.** The first espresso cycle used to end before a visitor could reach the bar. The barista now notices an approaching visitor, a ticket can request a second shot, and both cup carriers can resume occasional sips or glances. Speech and an emergency interrupt the routine. Removed a second drink timer from the bakery guest.

**Evidence.** [Café counter review](CafeRhythm/README.md) covers 8,192 extended simulated visits and 48 static Blender rays. All staged counter visits included a greeting and a house shot. All 4,096 simulated tickets produced one extra shot. The longest fixture wait for staff attention was 8.7 seconds. A quick visit or an early incident may preempt service. Six managed builds, seven scene references and the existing suites passed.

**Capture next.** In Game view approach both ends of the counter. Show the staff member looking over, a printed ticket tearing off and one customer taking a second sip. Save a separate clip showing a spill interrupting the ordinary gestures. Check both eye heights.

## 120 • 2026-12-30 | Stop asking again after consent

**Change.** When the selected adult agrees or nods, ROOK refreshes the current first-contact prompt. Equipment no longer caches expired contact instructions or an obsolete call status. Caller messages follow the active call and the current task stays on the care card.

**Evidence.** The [consent regression](../../../scripts/ConsentStudy/check.py) passed 1,710 checks across 180 exchanges plus 1,050 equipment checks in 90 additional visits. It covers agreement by gesture or voice, wrong subjects, repeats, revision, warnings, caller handoff and a silent assessment. Reintroducing the missing callback failed the targeted check. All six managed compiles, portable suites, 43 everyday lines and 1,463 dialogue routes passed.

**Capture next.** In Training, finish the scene survey, ask for permission, close the talk panel and keep the equipment visible. Capture ROOK and the current care instruction together. Delegate a call and capture the connected state. Repeat the handoff without ROOK in assessment.

## 121 • 2026-12-30 | Verify the local speech preview and team delivery paths

**Change.** Added a [read-only delivery check and listening notes](DialogueList/Listening.md). The team can check partial sessions before import. The Mac-only rehearsal contains one temporary synthesized take per adult and active line. The human recording log is unchanged.

**Evidence.** All 665 distinct local takes decoded. The real mixer logic passed 3,363 checks with simulated sources. The privacy and legacy archive checks passed. Four local tests exercise both bit depths and reject faulty deliveries. Sixty transcript differences were reviewed by listening. A human listening check is still needed, especially for the failed kit handoff. No generated takes or credentials are in this commit.

**Capture next.** In Editor Play Mode capture an adult speaking with a matching caption and the Conversation source visible in the Audio Profiler. Pause, resume, interrupt with a direct question and then repeat muted. Test a standalone player separately with the team's own recordings.

## 122 • 2026-12-30 | Wait for trainer contact before the activation sound

**Change.** The desktop trainer moves toward the outer-thigh contact over an 80 ms approach and starts the click and game hold together once seated. The patient may move. Releasing before contact cancels the reach. Interruption before contact requires a new press. Early release after activation still spends the trainer. The tracked hand path is unchanged.

**Evidence.** The [contact replay](../../../scripts/CafeContact/reimport.py) and targeted managed checks reproduced a click in mid-air before the fix. Six managed builds, a staged copy of the regression, 72,946 procedure checks and 288 rehearsal sequences including 12 Hz and uneven timing passed. Image comparisons will use the revised desktop grip for both sides. Sound latency and tracking remain unmeasured.

**Capture next.** In Game view, pause on the first click with the trainer and leg visible. Expand the device contact in the Inspector. Record one cancelled reach, one full hold from contact and a separate early-release attempt. Check audio timing during normal-speed playback.

## 123 • 2026-12-30 | Keep the diner’s hands clear of lunch

**Change.** A seated guest in Relay Hall glances between a roll and the queue. Their former standing reach passed through the food or table. The server now looks toward food and listens at the aisle stops. The tray holder checks the clock from the side where the dial is visible. Restored the older seating test after a duplicate fixture method blocked it.

**Evidence.** [Relay Hall review](RelayRhythm/README.md) covers 8,192 visit plans and 72 static sightlines. The earlier table and roll had 633 contacts in 2,408 sampled frames. The revised glances had none in 5,096 frames. The other room choices, six managed builds, serialized scenes, 288 rehearsals and existing procedure and logic suites passed. These tests do not model live crowds.

**Capture next.** Frame the diner and table edge from X -4.15 and Z 1.58 in Game view. Follow the server between menu stops, then the guest checking the clock. Check both eye heights and confirm the routine yields to a nearby conversation.

## 124 • 2026-12-30 | Acknowledge observations without revealing priority

**Change.** An initial observation in assessment used different equipment and feedback text for the priority adult. The same neutral acknowledgement now appears after a completed initial check of any eligible adult. The findings themselves remain distinct. No assessment credit or treatment rule changed.

**Evidence.** The [equipment regression](../../../scripts/ConsentStudy/Equipment.cs) failed on the earlier café case. It now includes 108 acknowledgement comparisons across eligible adults, desktop and both hands, with and without tools. All 1,447 equipment checks, 1,710 consent checks, six managed compiles and the portable regression suites passed.

**Capture next.** Compare two consenting adults in separate assessment attempts with the observation card held. Save the desktop equipment line and the headset care panel after each initial check. Their acknowledgement text should match even when the findings differ.

## 125 • 2026-12-30 | Keep the desktop equipment in sight

**Change.** The right panel previously hid the trainer cap. Aligned ROOK with the desktop display, moved the resting grip into the open space, changed the near wrap angle and shortened the responder bar during close-ups. The tools move with the narrower rehearsal lens. Tracked hands keep their controller anchors.

**Evidence.** [The display study](RestView/README.md) checked 4,645 projections. All 130 landscape pickups and 10 guard checks cleared the tested panels. [The winter sweep](TrailGrip/README.md) found zero mesh contacts in 29,736 routine and 53,508 extended samples. The nearest vertex was about 60.8 mm from the lens. [The regenerated click comparison](CafeContact/README.md) uses the final narrow-lens grip. Both detail levels passed 588 site approaches. The six managed compiles, scene checks and regression suites passed.

**Limit.** The largest aiming label can still obscure up to 9.23% of the folded wrap at 16:9 or 15.05% at 4:3 in the projection study. A vertical window can crop more. The camera, audio and fully rendered handoffs still need testing.

**Capture next.** Show the blue cap beside the care card. Repeat with the orange guard, the changing glove at the diner and the tucked wrap at 0.8 m, including a seated side approach. Compare a 16:9 recording with the Mac laptop window.

## 126 • 2026-12-30 | Brake the trolley before a witness responds

**Change.** In Parcel Exchange the operator turns through the free side of each landing, then parks at the first emergency frame. The helper routing surface reserves the dispatcher and load. Stopping conveys no extra witness information. The normal delivery clock is unchanged.

**Evidence.** [Source and reimport check](ParcelRhythm/README.md). Across 8,192 simulated visits the prior gate allowed 6,029 carts to keep moving at onset and 5,668 restarts. The new gate had zero in both categories. Combining 11,520 potential stops preserved all 163 previously reachable frontal approaches, 160 helper routes and every tested alternate crossing. The static sweep leaves at least 95 mm to fixed artwork. All six managed configurations and serialized scene checks passed.

**Capture next.** In Unity Play Mode frame the two end turns, then interrupt a turn. Save the stopped cart and the responding helper together in Scene and Game views. Cross on foot and with teleport. Record whether a crowd blocks the alternate lane. No live measurement yet.

## 127 • 2026-12-30 | Keep the screenshots and the conclusions together

**Change.** The [16-page report](../ScenarioRoutines/PULSE-development-report.pdf) and [capture archive](../ExpandedVenues/PULSE-documentation-and-screenshots.zip) pair each Windows baseline with the Mac Blender work and connect measured problems to live tests. The [team guide](StartHere.md) opens the correct review branch in a separate clone. The original November report and archive remain under their own Archive folders.

**Evidence.** All pages inspected. The [package checker](../../../scripts/PracticeReport/README.md) verified 16 bookmarks, 25 placed images, 54 link annotations and 61 ZIP entries. The 36 historical files match the old archive byte for byte. All 11 native Mac windows match their capture hashes. Nine additional plates are labeled as studies. Repeated PDF generation gave the same SHA-256. No voices, recordings or credentials were added.

**Capture next.** Keep original Unity windows for each case and the matching Hierarchy, plus the learner’s actual debrief. Record the revision, hardware, action and result. Retain the separate Blender and earlier Windows labels when new evidence arrives.

## 128 • 2026-12-30 | Keep the reply clear of the patient card

**Change.** Headset captions use the visible patient panel and silent coach card to choose an open position. Words remain stationary during ordinary head turns. Recalled panels can trigger a new placement. While aiming a landing, replies move above the horizon and stay clear of the floor preview.

**Evidence.** [Panel study and reproduction](SpeechPanel/README.md). Prior examples covered up to 55.77% of the caption panel. All 287,820 regular placements, 20 travel returns and the 0.55 and 0.80 m forward tests cleared both eyes in the managed study. An extreme 1.15 m approach still obscured part of the caption in 56 of 10,950 eye samples, up to 67.55%. Recalling the panel cleared all 32 affected poses. Six managed configurations compiled. These are projected areas, not comfort or reading measurements.

**Capture next.** Use the headset with ROOK and the case card visible. Trigger a reply while seated. Record a cancelled and completed teleport and step close enough to fill the view. Recall the panel with B or Y on a free controller and check both eyes.

## 129 • 2026-12-30 | Keep a café patient’s hand with the breath

**Change.** During the repeating café distress pose, one hand now settles against the upper ribs. The other hand, the patient’s initial reach and the timing of breathing, speech and treatment are preserved. The hand eases away during relief. The change applies to the seven named adult café rigs.

**Evidence.** [Matched frames from Blender](CafePosture/Reaction.jpg) and [reimport results](CafePosture/README.md). In 6,846 sampled poses the held hand narrowed the former 0–81.37 mm gap to 3.04–6.84 mm. All 383,376 face and chest sightlines cleared the moving arm. The denser 120 Hz check also passed 17,976 poses and 1,006,656 rays. The combined six managed configurations, serialized scenes and procedure checks passed. The source character files were unchanged.

**Capture next.** Open guided Switchback Coffee with seed 41. Select Amara’s animated rig and capture the initial reaction, at least one complete breath and the recovery from the side. Keep the kit, face and chest visible. Check for clipping after Unity import and with real tracking.

## 130 • 2026-12-30 | Keep live documentation from discarding Editor work

**Change.** Scene switching checks the entire open set for unsaved work and refuses to replace a prefab stage. The verification menu restores the saved scene set after a test exception. Its new result goes to the ignored output directory. Local documentation requests have one-use IDs, stay inactive during batch tests and preserve undocked Scene views. The closing test driver runs only in a batch Editor.

**Evidence.** [Managed guard checks and live test steps](../../../scripts/EditorChecks/README.md). The production guard passed 570 checks, including 254 combinations of unsaved scenes, a new edit during verification, a prior receipt and an injected failure. The earlier smoke fixture and the six managed compile configurations passed. No Editor was opened for these checks.

**Capture next.** Use a disposable local review copy. Show an edit in an inactive additive scene, the verification refusal and the unchanged Hierarchy. Then undo the test edit, run the verification from the clean saved setup and capture the original active scene restored alongside the new Console result.

## 131 • 2026-12-30 | Inspect the guard and the moving gauge

**Change.** In Fabrication Workshop the technician now turns toward the tool rack, drill guard, bay number and isolation notice at existing stops. A visitor checks the lab status and watches the moving gauge through glass. Both tasks yield to emergency reactions. No route time or hazard control changed.

**Evidence.** [Workshop study](WorkshopRhythm/README.md). A reach of at most 0.983 m could never reach the original fixtures 1.354 m and 1.971 m away. Across 8,192 controlled visits requests for that unsupported animation fell from 23,874 to zero. The 45 landmark rays, 56 observer rays, 1,536 sightlines through glass and 192 interruptions passed. The shared checks and six managed compiles passed.

**Capture next.** In Unity look toward the technician from X -0.25, Z 2.77, then through the inspection pane from X 5.12, Z -3.50. Compare seated and standing eye heights. Record a turn interrupted by the incident and verify the watchful pause gives way to a response. No live capture yet.

## 132 • 2026-12-30 | Release the hand pose before another check

**Change.** With a virtual hand or tool still selected, the previous Training instruction could make a correct response register as another thrust in Relay Hall. ROOK now says how to free the hand for the current input device. Releasing it refreshes only the relevant part of the card, including after a replay. Questions, safety checks, diagnosis, unassisted scoring and deliberate repeat penalties are unchanged.

**Evidence.** [Training handoff](HandoffPrompts/README.md). All 225 simulated visits passed 4,709 checks across all five places. All 75 clean guided attempts earned 100%, and all 30 deliberate attempts to repeat a maneuver after relief still incurred a critical error. The combined headset layout fixture and six managed configurations also passed.

**Capture next.** Finish the guided Relay Hall maneuver. Record the active hand pose, ROOK’s release prompt and then the new check prompt without an extra action. Test Q on the Mac and either grip on a headset. Repeat on the independent path and confirm there is no prompt.

## 133 • 2026-12-30 | Split a recording session between teammates

**Change.** The [audio workbook](AudioList/PULSE-Audio.xlsx) has a session summary, a sound list and dialogue takes. Filter by voice, place or priority. Dropdowns keep recorded but unaccepted takes open. The two stingers and 77 alternate sounds stay outside the 759 core files. The composer has exact frame cut points for one original score. Temporary speech contributes no credit.

**Evidence.** [Template check](../../../scripts/AudioList/check_workbook.py). The tracker matches the 96 sound rows and 665 actor rows. Reopening the workbook in a spreadsheet engine, changing statuses, clearing a filename and restoring all edits produced the expected subtotals. Visual checks of three tabs, formula checks, style and worksheet structure checks passed. Native Excel and Numbers remain untested.

**Capture next.** In a personal copy, accept one P0 recording and confirm the remaining count changes. In Unity show its importer and its actual trigger in context. Listen again with the visuals hidden and record the muted caption alternative. No audio is embedded in this file.

## 134 • 2026-12-30 | Capture the opening hinge and field instruments

**Change.** Eleven new full Blender windows show the opening case, trainer, pressure equipment, sealed transport container, trail pack and hands. The [capture register](InteractionScreens/README.md) includes the initial shot with a clipped lid and the corrected views. The [archive builder](../../../scripts/BlenderScreens/packet.py) packages all 22 verified Blender windows without editing their pixels.

**Evidence.** The production lid mechanism generated 33 positions at 60 Hz. Pickup remained blocked until the final pose. All 33 hinge positions remained within 0.01 mm of the attachment point. The wider camera left at least 6.97% of the image clear to the nearest edge. The 11 application captures matched their original PNG hashes and dimensions. A clean regeneration verified the eight final inspection files. These are Blender inspections and managed rule checks.

**Capture next.** Open a response case in Unity. Capture the grip, a blocked second-hand pickup during motion, the seated lid and the first permitted pickup. Each individual prop has a matching Game or Inspector view listed in the register.

## 135 • 2026-12-30 | Protect a learner’s run when starting an Editor test

**Change.** The Editor checkpoint and PracticeSmokeTests now require a ready, idle TrainingHub both at queue time and at startup. A rejected request leaves the learner in Play Mode. Running a dedicated test keeps the temporary profile isolated and produces a uniquely named report in output/practice-verification. An accidental component attachment leaves its host object intact.

**Evidence.** [Editor test notes](../../../scripts/EditorChecks/README.md). The managed harness rejected 96 invalid combinations, exercised duplicate requests and failed output, and checked saved scores, old files and interrupted runs. The scene guard passed 570 checks. The staged project compiled across six configurations without warnings. Eleven serialized scene tests, 72,946 care checks and 3,018,675 rule assertions passed offline. The Editor itself has not run this version.

**Capture next.** In a disposable Mac copy show the Console refusing a test while a Training case remains in Play Mode. Then return to the ready gallery, run the accepted test and capture its final result and report name. Confirm ordinary saved scores remain intact.

## 136 • 2026-12-30 | Sole contact and temporary boot prints in the snow

**Change.** `PulseCastActor.Gait.cs` replaces the distance-driven foot sway with a standing-foot solve. Each shoe keeps a flat, world-space contact mark through stance and rolls over its measured sole profile; the other leg swings to the next mark, then settles after a stop. Profiles come from the actual body or fitted winter boots on both mesh levels. A new `TryFootfall` signal publishes the planted centre, toe direction, side and sole length for one frame after actor update order 420. On North Ridge, `Scenarios/Trail/Footing` reads those contacts with `RidgeTracks` and `TrailActivity.Footing.cs` to draw one dynamic mesh of short-lived snow impressions. Prints follow every ordinary walking role, reuse the existing `Spindrift.mat` and `SnowGrain.png`, fade with wind exposure, and stop for seated actors, the player, the refuge deck, the timber lookout, pauses and the onset of the emergency. The layer reads no lead identity, patient status, score or mode, so the tracks do not give the patient away.

**Why.** The previous walking driver could put both shoes above the floor during a normal step, and distance-based footstep cues landed between heel strikes. Boots that appeared to leave the snow without a trace made the trail feel static and could single out the two silent leads.

**Evidence.** [Before and after Blender frames](MotionScreens/README.md) and the [measured study](GaitStudy/README.md); [North Ridge print survey](NorthRhythm/README.md). On the straight 1.18 m/s walk, supported frames rose from 1.04% to 100.00%; across the stop/pivot, gallery and café routes from 24.26–46.44% to 95.59–97.02%. Across 614,592 frame, rate and mesh-level combinations the lowest sole stayed within 6.4 mm of the route plane and the closest hull gap was 0.14 mm. The 260 winter contacts matched measured boot centres within 5.58 mm and lengths within 2.66 mm. Replaying 326 projected soles from 11 rigs gave 1.93 mm maximum longitudinal centre error. All 5,704 vertices of the 124 sampled path impressions registered 3 mm above the reimported snow, and 248 sight lines from both eye heights cleared static art and all eight candidate patient boxes. The impressions faded in 4.61–6.42 seconds across 15–120 Hz and three weather levels, with zero managed allocations in 12,000 warmed field updates. The six managed compiler configurations, 11 serialized scene tests, 7 structural checks and 3,018,675 rule assertions passed offline. These are Blender reimports and managed doubles, not Unity or headset captures.

**Limits.** Abrupt sideways motion can briefly slide a shoe when holding the contact mark would stretch the leg. Trouser clearance on uneven terrain, native vertex uploads and headset frame pacing remain unverified. The local trail fixture emits an unused-field warning for the existing `EquipmentDouble.sideFace` in `ControllerDouble.cs`.

**Capture next.** In `Trail_Frostbite` Play mode, watch the eastern walker from (4.73, 1.18, −1.30) and the refuge approach from (0.97, 1.65, 3.65). Select `TrailActivity | local activity / Fresh boot marks` beside Game view, then capture the same angle after the wind clears the prints. Check both eyes on a headset for ground flicker and confirm the actual draw count in Frame Debugger.

## 137 • 2026-12-30 | Live Unity 6000.5.10f1 verification on this Mac

**Change.** No gameplay code changed. Ran the actual Unity 6000.5.10f1 Editor on this Mac against a disposable copy of this branch (temp working copy outside the repo; no test artifacts committed).

**Evidence.** Batch import completed with no C# compile errors. `PULSE/Verify logic and scene contracts` (`PracticeVerification.Run`) passed with **3,353 logic and serialized-scene assertions** in an isolated batch Editor. `RoutinePlayVerification.Run` completed in an isolated batch Play Mode session with **1,821 routine checks PASS** and final `PULSE_ROUTINES_PASS` (including scene sweep, equipment access/use, simulated call flow, cold-finger protection sequence, observation ordering, and rehearsal-hand checks). The separate managed checks also passed in this session: 6 compile configurations (`compile.py all`), 11 serialized scene tests, 7 structural tests, 3,018,675 rule assertions, NorthRhythm managed+terrain checks, GaitStudy compile, and DialogueList/AudioList/asset-path checks.

**Limits.** This is batch/automated Editor verification on a disposable copy, not a human playthrough. No physical Quest/PC-VR headset test, no microphone/speech-recognition device test, no frame-rate/GPU profiling capture, and no final screenshot package was produced. Desktop screen capture was unavailable in this session (`screencapture` could not create an image). The temporary GUI Editor session was closed before producing a rendered capture.

**Remaining owner actions (not automatable here).** Record final human voice/SFX/music (see [AudioList workbook](AudioList/PULSE-Audio.xlsx)); do live Editor visual QA and capture the listed checkpoint screenshots; run Quest 3/3S standalone + Link/PCVR comfort/performance tests; complete student/team TSA originality/AI reflection and clinical review; rehearse and record the 2:30 presentation. No Google TTS key was used and no TTS spend was incurred.

## 138 • 2027-01-01 UTC | Gallery, controls and movement

**What changed.** The gallery artwork stays intact. The map opens on demand, a first-visit prompt explains movement and an unavailable gallery now leaves the case menu accessible without signaling a successful rehearsal load. The field wing roof has a positive collider size. The pause panel now has one heading. Desktop dialogue moved under Talk after the original placement obscured faces. The spatial menus share a consistent frame and shorter labels. Wrist displays reuse the existing canvas. The desktop player accepts a movement press that begins and ends within one frame. Tools still require the appropriate hold.

**Evidence.** [Unity Game view, pages 1–6](MacReview/PULSE-Unity-Mac.pdf) shows the lobby, settings, ROOK’s response to a deliberately misplaced tool and the unobstructed face in Relay Hall. The desktop equipment visibility test passed 4,645 projections across 14 windows. The wrist fixture exercised 9,000 updates. To document the wrist on a physical device, select the watch frame under each controller and capture its single canvas alongside the Game view.

**Movement and sound.** Cast footsteps now follow the planted shoe contact rather than a stride-distance estimate on compatible rigs. This supersedes the old stride trigger description in the audio list. The recording requirements stay the same. See [gait tests](GaitStudy/README.md). Game view screenshots cannot demonstrate audio synchronization. Capture a walking subject with its AudioSource and the planted foot visible in Scene view, then listen on the target device.

## 139 • 2027-01-01 UTC | Five rooms and both assessment outcomes

**Capture record.** Pages 3–12 cover the café, lunch hall, parcel floor, workshop and outdoor trail. Pages 13–16 show the timed view, a second location without ROOK, successful assessment and the forced timeout result. Unity ScreenCapture produced the Mac Editor Game views. These are AI-assisted practice materials. The scores are automated examples. The screenshot run passed 632 checks. The [last Play Mode log](MacReview/PlayMode.txt) records 631 successful checks after the movement edit. The suite exercises a variable number of interactions depending on the selected case variant.

**Test history.** The first pass caught three stale patient label expectations and two simulated hands pressing Resume in a single frame. The test now compares the actual sentence-case label and checks the hands in separate frames. The reruns passed, including return to the hub and learner record isolation. An isolated batch Editor passed 3,353 logic and scene assertions. Routine playback passed 1,821 checks before the last keyboard change. Unity's internal Quick Search index logged a startup exception in batch mode. The routine suite completed and exited successfully. Six managed compilation configurations, 11 serialized scene tests and 3,018,757 managed rule assertions passed.

## 140 • 2027-01-01 UTC | Standalone Mac player

**Packaging.** The first build produced a malformed property list after the microphone copy was inserted. The speech build callback now emits UTF-8 without a byte order mark and writes the Apple document type without an empty internal subset. The Mac build checks the signature before reporting success. The plist regression fixture, native privacy guard and extracted ZIP signature passed. The rebuilt app launched at 1280 × 720 with all five portals connected. Forward movement, turning and strafing were observed in the player. The training record and mouse look toggle were also exercised during desktop review.

**Limits.** The app is ad hoc signed for local practice. The window title still uses the existing Unity product name. The Mac had no working OpenXR runtime. Headset comfort, tracked controllers, microphone recognition, audible mix, Windows player performance, clinical accuracy and competition eligibility need independent review. Keep ROOK silent. The no-spend statement in checkpoint 137 applies to that verification only. Earlier approved Gemini preview speech stays local to the Editor and is excluded from the player and version control. Use captions or team recordings. The scripted rehearsal still needs a real, timed recording.

## 141 • 2027-01-01 UTC | Settings and pointer

[Captures 01–04](PanelReview/README.md#01--movement-settings) show the settings layout, a simulated right controller hovering and selecting Access, and the training record. In the Practice scripts, the desktop UI and spatial controls now share the dark surface and cyan feedback. Opening the record releases mouse look and blocks world movement. Fixed icons drifting at Retina resolution and the pointer disappearing behind personal controls. The beam switches back to world rendering when the hand leaves panel interaction. No lobby geometry changed.

## 142 • 2027-01-01 UTC | ROOK and care

[Captures 05–10](PanelReview/README.md#05--rook-on-standby) and the [short clip](PanelReview/ROOK-Unity.mp4) document the instructor, Talk, phone, corrections, patient details and mastery. RookInstructor and RookGuide retain a separate facing direction and count turns per room. A Unity probe previously found ROOK facing away at 3.1 seconds and missing at 3.6 seconds with the phone open. On retest it faced the player at both points and remained visible at 16.5 seconds. Arrival plays once. A perfect result earns a second turn. Reduced motion cancels turns and hover. ROOK can step out when no placement is clear, during pause or travel, and stays out of Certification.

The care card opens compactly after assessment. Details expands the record and Collapse returns to care. Spatial routine checks exercised the round trip ten times without a score or error change. Numeric buttons and conversation actions share input ownership with the case panel, preventing a release from selecting something behind the menu.

## 143 • 2027-01-01 UTC | Independent review and Mac player

[Captures 11–13](PanelReview/README.md#11--independent-assessment) cover the timer and both automated results. Removed the duplicate acknowledgement in compact assessment. [Final Play Mode run](PanelReview/PlayMode.txt) passed 632 checks. The earlier screenshot run passed 636 with a different case mix. The final batch suites passed 3,353 assertions and 1,851 routine checks. Unity Search logged an indexing exception during batch startup. The routine suite still completed, and the final live run logged no exception.

Offline checks passed for 648 desktop click cases, 543 layout states, 42,768 panel rays and 34,939 sampled robot poses. The parcel and trail test doubles now support the panel beam material and render order. Layout uses proxy font metrics. The smallest estimated type at 720p is 13.6 pixels. Start at 1600 × 900 or higher for a desktop review.

Verified the Mac archive and the extracted app signature. The local player opened the gallery with all five entrances. This Mac had no OpenXR runtime. Use a headset to test both hands, depth, legibility and comfort during turns. The screenshot sequence uses simulated input. The clip is an Editor frame sequence and does not measure performance. No build, private voices, credentials or capture helper belong in Git.

## 144 • 2027-01-01 UTC | Café and action measurements

[Game views 01–04](SkillReview/README.md) compare the old café at c0d945e with the alignment meter and separate precision result. The baseline and new scripted runs both scored 100% with zero errors. A deliberately offset ray lowered precision to 75%. The recorder in Scripts/Care/TreatmentSkill.cs reads accepted motions and contact time. It has no patient, encounter or unlock reference. The case result gets a copy only after the care outcome is settled.

## 145 • 2027-01-01 UTC | Focus, equipment and hand controls

[Game views 05–11](SkillReview/README.md) show both tray layouts, the wider room and a live helper delivery. Scripts/FocusedCare and PulseCastSurface.shader soften the crowd, keep assigned helpers available and restore inspection when the player steps away. Other potential patients remain available. The optional desktop overview skips obstructions. It does not move the headset. The supply panel borrows existing tools, with separate access checks for a delivered case, the personal pouch and the workbench.

The initial mixed input recording stalled before the café observation. Replaying the same simulated supply ray, right grip, return and desktop trainer with frame logging completed with 100% care and 75% precision. No root cause was established. Monitor controller switches and application focus during headset tests. [Recorded hold](SkillReview/Steady.mp4) contains 61 Game view frames from the repeat. The clip illustrates the motion. It cannot measure rendering performance.

## 146 • 2027-01-01 UTC | Relay Hall

[Game views 12–15](SkillReview/README.md) show a stance correction, two motion directions and the independent display. TreatmentManager.Airway observes discrete motions. The movement indicator resets on release. An airway set that resolves early does not need a second type of motion.

## 147 • 2027-01-01 UTC | Parcel Exchange

[Game views 16–19](SkillReview/README.md) show the pad trace, an interruption, rod rotation and the independent readout. TreatmentManager.Pressure and TreatmentManager.Band use equipment state. The trace samples accepted contact at 25 Hz with fixed storage. Deliberately releasing before transfer produced one care mistake. A controller disconnect cancels the pending sample.

## 148 • 2027-01-01 UTC | Fabrication Workshop

[Game views 20–23](SkillReview/README.md) show an incorrect first action, a partly packed case, the resulting debrief and the independent view. TreatmentManager.Recovery feeds the workbench stages into the diagram. An early seal produced 89% care despite 95% precision. Cases with no recovery task exclude it from the average.

## 149 • 2027-01-01 UTC | North Ridge

[Game views 24–28](SkillReview/README.md) keep the exercise on the outdoor route. TreatmentManager.Trail updates the layers through the four existing stages. A slipped edge and successful retry produced 83% precision while preserving the perfect care score.

## 150 • 2027-01-01 UTC | Separate CPR drill

[Game views 29–33](SkillReview/README.md) show entry, setup, graph, summary and return to the same record. Scripts/RhythmDrill isolates the practice session from case scores. The click is generated locally. Tests cover 90–130 inputs per minute, repeated presses, missed tracking, breaks and empty rounds. The interval target follows [AHA adult basic life support guidance](https://cpr.heart.org/en/resuscitation-science/cpr-and-ecc-guidelines/adult-basic-life-support). The timer, stars and streaks are game settings.

## 151 • 2027-01-01 UTC | Integration review

[Game views 34–36](SkillReview/README.md) show the training correction and both assessment outcomes. ReviewBoard displays Skill separately from Score. The individual Certification captures were restarted for each room. The separate [Play Mode log](SkillReview/PlayMode.txt) covers the linked flow with 635 checks. Unity passed 3,353 logic assertions and 1,943 routine checks. The offline suites passed 30,065 skill checks and 23,109 timing and input checks. Managed compilation included Mac, Windows, Quest and Editor paths. The Mac archive passed unpacking and signature checks.

Unity Search reported an indexing exception in isolated Editor sessions. Unity Connect returned HTTP 403 during refresh. These services are separate from the local player and GitHub. Review headset tracking, left and right reach, comfort, haptics, saved bests after relaunch and performance on the final hardware. No headset or Windows device was tested. A qualified instructor should review the practice cases and confirm the exact trainer instructions before anyone teaches with them. Reference points include [AHA and Red Cross first aid guidelines](https://cpr.heart.org/en/resuscitation-science/2024-first-aid-guidelines) and [MedlinePlus on limb preservation](https://medlineplus.gov/ency/imagepages/8722.htm). This AI-assisted practice version is separate from competition work.
