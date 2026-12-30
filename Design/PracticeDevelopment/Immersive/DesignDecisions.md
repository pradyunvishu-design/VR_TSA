# PULSE | design and engineering references

Practice design record, December 30, 2026. External projects below were studied for techniques only. No external game source, prefabs, photographs, sounds or sample assets were imported from this list. Links identify the relevant authors and works. The team must maintain its own citations and rights record for its submission.

## Design brief

A visitor should recognize an ordinary building before noticing an emergency. The café sets the standard. A customer should have a reason to touch a cup, an employee a station to tend, and nearby people a reason to turn or step aside. The first cue is a change in a particular person's behavior. After a learner performs a step, show the effect on that person. Keep the controller and movement language constant across all locations. Reserve instructional text and ROOK demonstrations for Training.

Use the tree and daylight ring as the hub's landmarks. Balance pale mineral surfaces with warm acoustic timber, brushed metal, readable non-glare signs and a dark base under the equipment display. Keep light concentrated near useful objects without drawing attention to the correct tool during Certification. Café detail belongs at eye and hand height. The gallery should be quiet enough to read the room first. Test silhouette and contrast before adding more reflections or textures.

| Source and author | Observation to test in PULSE | Rights decision |
| --- | --- | --- |
| [Center for Health, Dorte Mandrup, via ArchDaily](https://www.archdaily.com/1038913/center-for-health-dorte-mandrup) | Use daylight, planting and places to pause as part of wayfinding around an educational atrium. | Reference only. No photo reuse. |
| [Layers Restaurant & Bakery, Common Ground Workshop, via ArchDaily](https://www.archdaily.com/1015911/layers-restaurant-and-bakery-common-ground-workshop) | Repeat a limited material family at queue, counter and seating. Use a human-scale counter against a taller volume. | Reference only. No building replica. |
| [Mind Storm, VRA on Sketchfab](https://sketchfab.com/3d-models/vr-gallery-mind-storm-upd-122022-e5a86e9d8f584a1992b5bb6d0765d4d2) and [previous room research](../Room-asset-register.md) | Preserve the team's established central tree, gallery circulation and unique window assignments. | Reference only. No download or derivative model. |
| [NewtonVR, Tomorrow Today Labs](https://github.com/TomorrowTodayLabs/NewtonVR) | Tool grip offsets, physical release, interruption when contact is lost. A held tool cannot count through a wall. | MIT repository. Study only. |
| [Vertex Form 3D Starter Kit](https://github.com/Vertex-Form-3D/vertexform3d-unity-vr-starterkit) | Return misplaced supplies safely and test teleport endpoints near storage. | MIT repository. Individual dependencies not cleared. Study only. |
| [Unity XR Interaction Toolkit examples](https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples) and [grab documentation](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.4/manual/xr-grab-interactable.html) | Keep a single tracking origin, distinguish close grip from pointing, and give the secondary hand its own contact role. Use constrained latch and cap actions. | Example licensing separate. No package switch or sample import. |
| [Unity NavMesh Components](https://github.com/Unity-Technologies/NavMeshComponents) | Connect only walkable areas and preserve clear approaches. For this small fixed cast, validate authored destinations and walk segments against geometry and other people. | Legacy MIT examples now superseded by AI Navigation. Study only. |
| [Unity Two Bone IK](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/constraints/TwoBoneIKConstraint.html) | Constrain reach with an elbow hint and limit hand overextension at a greeting, drink or phone gesture. | Concept only. No rig package dependency. |
| [First Hand, Meta](https://github.com/oculus-samples/Unity-FirstHand) | Show contact, hand shape and an object's response in the same sightline. | Mixed sample and SDK terms. No assets or SDK reused. |
| [AviKhunt, emergency drills](https://github.com/AviKhunt/vr-emergency-response-simulator) and [sharnajh, VR CPR Training](https://github.com/sharnajh/VR_CPR_Training) | Keep case data, score decisions and input routing separate. Test movement and observer feedback. These projects do not validate clinical content. | Study only. No code or assets imported. |

## Technical boundary

The project keeps its existing built-in renderer, scene collection, authored case clips, OpenXR and legacy desktop input. The three clinical actor slots keep the treatment bindings. New cast visuals must follow the anatomical sockets independently of randomized names and clothing. Crowd details must be cheaper at a distance. Speech events resolve into the same finite actions as controller commands. The headset remains operable without speech services, microphones or a network.

Treat time limits, severity curves and scoring as practice design choices. Follow the specific simulated trainer’s instructions for device contact times. No real-time physiological prediction or clinical credential is intended. [Event checklist](EventReview.md) and [development record](Checkpoints.md).
