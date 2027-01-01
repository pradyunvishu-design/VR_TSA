using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace First180.Practice.Editor
{
    // Run in an isolated batch-mode Editor. Exercise the same scene loading, clocks,
    // visual discovery, patient selection and physical tool handlers used by the player.
    [InitializeOnLoad]
    public static class RoutinePlayVerification
    {
        const string State = "Pulse.RoutinePlayVerification";
        static IEnumerator checks;
        static double deadline;
        static int lastFrame = -1;
        static string runtimeError;

        static RoutinePlayVerification() { EditorApplication.update += Tick; }

        public static void Run()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this closing test in an isolated batch Editor only.");
            PracticeSceneSafety.RequireClean();
            EditorSceneManager.OpenScene(PracticeSceneSafety.PathFor("TrainingHub"));
            SessionState.SetBool(State, true);
            EditorApplication.isPlaying = true;
        }

        static string Argument(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        static void Tick()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(State, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (checks == null)
                {
                    Application.logMessageReceived += RecordRuntimeError;
                    checks = VerificationSteps.Frames(Exercise());
                    deadline = EditorApplication.timeSinceStartup + 540;
                }
                if (runtimeError != null) throw new InvalidOperationException(runtimeError);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Timed out in live routine checks");
                if (lastFrame == Time.frameCount) return;
                lastFrame = Time.frameCount;
                if (checks.MoveNext()) return;
                if (runtimeError != null) throw new InvalidOperationException(runtimeError);
                Application.logMessageReceived -= RecordRuntimeError;
                Debug.Log("PULSE_ROUTINES_PASS");
                SessionState.SetBool(State, false);
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Application.logMessageReceived -= RecordRuntimeError;
                try { (checks as IDisposable)?.Dispose(); }
                catch (Exception cleanup) { Debug.LogException(cleanup); }
                Debug.LogException(error);
                SessionState.SetBool(State, false);
                EditorApplication.Exit(2);
            }
        }

        static void RecordRuntimeError(string message, string trace, LogType type)
        {
            if ((type == LogType.Exception || type == LogType.Error || type == LogType.Assert) &&
                trace.Contains("First180.Practice") && runtimeError == null) runtimeError = message;
        }

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            Debug.Log("ROUTINE PASS " + label);
        }

        static void CheckStock(PracticeRoom room, bool training)
        {
            var art = room.gameObject.scene.GetRootGameObjects().Single(o => o.name == "Location art");
            var stock = art.GetComponentsInChildren<WorldSignAtlas>()
                .Where(r => r.name == "Assessment supplies").ToArray();
            Check(stock.Length == (training ? 0 : 2), "Uniform shelves appear on both Certification carts only");
            if (training) return;
            var care = room.GetComponent<TreatmentManager>();
            string[] ids = { "backblows", "call", "loosen", "monitor", "pressure", "protect",
                "rub", "safety", "shelter", "thrusts", "tourniquet", "water" };
            foreach (var shelf in stock)
            {
                var tools = shelf.GetComponentsInChildren<TreatmentTool>();
                Check(tools.Select(t => t.actionId).OrderBy(t => t, StringComparer.Ordinal).SequenceEqual(ids) &&
                    tools.All(t => t.Accessible && t.Art && t.GetComponent<BoxCollider>().enabled) &&
                    shelf.signs.Length == ids.Length && shelf.signs.All(t => t && t.font && t.gameObject.activeInHierarchy),
                    "Every assessment station carries the same twelve usable choices and lettering");
                var gesture = tools.First(t => t.actionId == "backblows");
                var forms = gesture.Art.GetComponentsInChildren<Renderer>(true);
                Check(forms.Length != 0 && forms.All(r => r.forceRenderingOff), "No spare floating hand at the cart");
                var seat = gesture.transform.parent;
                care.Grab(gesture, Camera.main.transform);
                Check(gesture.Held && forms.All(r => !r.forceRenderingOff), "Grip displays a rehearsal hand");
                care.Release();
                Check(!gesture.Held && gesture.Accessible && gesture.transform.parent == seat &&
                    forms.All(r => r.forceRenderingOff), "Hand returns to a flat gesture key");
            }
            Check(StationStock.Install(room, care) && art.GetComponentsInChildren<WorldSignAtlas>()
                .Count(r => r.name == "Assessment supplies") == 2, "Repeated setup leaves exactly two shelves");
        }

        static IEnumerator Exercise()
        {
            string choice = Argument("-pulseRoutineCase", "all");
            int[] cases = choice == "all" ? new[] { 0, 1, 2, 3, 4 } : new[] { int.Parse(choice) };
            string output = Argument("-pulseEvidenceDir", "");
            var session = PracticeSession.Get();
            using var isolated = new PracticeSession.VerificationScope(session);
            Application.runInBackground = true;
            Time.timeScale = 2f;
            float hubStarted = Time.realtimeSinceStartup;
            var hub = Object.FindAnyObjectByType<LobbyConnections>();
            while (!hub || !hub.Ready || session.loading)
            {
                CheckDeadline(hubStarted, "Training hub and gallery did not finish loading");
                yield return null;
                if (!hub) hub = Object.FindAnyObjectByType<LobbyConnections>();
            }
            int seed = int.Parse(Argument("-pulseSeed", "1847"));
            UnityEngine.Random.InitState(seed);
            session.SeedVerification(seed);
            Debug.Log("PULSE_ROUTINE_SEED=" + seed);
            foreach (int id in cases)
            {
                string firstPerson = null;
                string firstMesh = null;
                bool? previousWing = null;
                for (int visit = 0; visit < (id == 0 ? 3 : 2); visit++)
                {
                    bool training = visit == 0;
                    session.muted = visit == 2;
                    if (training) session.StartTraining(id);
                    else session.VerifySingleCase(id);
                    yield return null;
                    while (session.loading) yield return null;
                    yield return null;
                    var room = Object.FindAnyObjectByType<PracticeRoom>();
                    var routine = room ? room.GetComponent<ScenarioRoutine>() : null;
                    Check(room && room.scenarioId == id && routine, "Loaded routine " + id + " visit " + visit);
                    var atlas = room.GetComponent<WorldSignAtlas>();
                    Check(atlas && atlas.signs.Length > 0 &&
                        atlas.signs.Where(sign => sign && sign.gameObject.activeInHierarchy)
                            .All(sign => sign.font && sign.GetComponent<MeshRenderer>().sharedMaterial),
                        "All active original signs have a font and lettering material");
                    var trim = room.gameObject.scene.GetRootGameObjects().Single(o => o.name == "Location art")
                        .transform.Find("Wayfinding");
                    Check(trim && trim.childCount == (id == 4 ? 6 : 4) &&
                        trim.GetComponentsInChildren<Collider>(true).Length == 0 &&
                        trim.GetComponentsInChildren<MeshRenderer>().All(r => r.enabled && r.sharedMaterial),
                        "Return, ledge and two stations are marked without adding physical obstacles");
                    CheckStock(room, training);
                    VenueWayfinding.Apply(room);
                    Check(trim.parent.Cast<Transform>().Count(t => t.name == "Wayfinding") == 1,
                        "Wayfinding is idempotent");
                    var lead = room.patients[0];
                    var peer = room.patients[id == 1 || id == 2 ? 1 : 2];
                    var eye = Camera.main;
                    var bystanders = Object.FindObjectsByType<CrowdBystander>();
                    Texture Shirt(Component person)
                    {
                        var animated = person.GetComponentInChildren<PulseCastActor>();
                        var skin = animated ? animated.CloseView : person.GetComponentsInChildren<SkinnedMeshRenderer>()
                            .First(s => s.enabled && !s.forceRenderingOff && s.sharedMesh);
                        var properties = new MaterialPropertyBlock();
                        skin.GetPropertyBlock(properties);
                        return properties.GetTexture("_MainTex") ?? skin.sharedMaterial.mainTexture;
                    }
                    var worn = bystanders.Select(w => Shirt(w)).Concat(room.patients.Select(p => Shirt(p))).Distinct().ToArray();
                    int minimumIdentities = Resources.Load<GameObject>("PulseCast/Daniel") ? 7 : 5;
                    Check(worn.Length >= minimumIdentities && worn.All(t => t), "Distinct cast surfaces in this crowd: " +
                        string.Join(", ",worn.Select(t=>t ? t.name : "none")));
                    Check(bystanders.Count(w => !w.Cast || !w.Cast.Seated) == routine.WitnessCount &&
                        bystanders.Length + room.patients.Length >= 12 &&
                        bystanders.All(w => w.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.enabled && !s.forceRenderingOff && s.sharedMesh)),
                        "Twelve or more visible team characters including the three assessable patients");
                    Check(bystanders.Count(w => w.transform.position.z < -11f) >= 5 &&
                        bystanders.Count(w => w.transform.position.z > -9f) >= 2, "Crowd covers both map areas");
                    bool wing = routine.TreatmentMark.z < -11f;
                    Check(visit != 1 || previousWing != wing, "Emergency search area on entry " + visit + ": " + (wing ? "extension" : "original venue"));
                    previousWing = wing;
                    if (training)
                    {
                        EnvironmentRouteChecks.WalkAcrossVenue(Object.FindAnyObjectByType<PracticePlayer>());
                        Capture(output, id + "-arrival", eye, null, 0f, default, eye.transform.position, eye.transform.forward);
                    }
                    var cast = lead.GetComponent<CasePatientAnimation>();
                    string person = cast.ActiveAppearance;
                    Check(!string.IsNullOrEmpty(person) && (visit != 1 || firstPerson != person), "Eligible adult " + person);
                    var body = cast.Cast ? cast.Cast.CloseView :
                        lead.GetComponentInChildren<Animator>().GetComponentsInChildren<SkinnedMeshRenderer>()
                            .First(s => s.enabled && !s.forceRenderingOff && s.sharedMesh);
                    if (Resources.Load<GameObject>("PulseCast/Daniel"))
                    {
                        Check(room.CastStage && room.CastStage.BoundCount >= 12 && cast.Cast && cast.Cast.Member.Adult,
                            "The supplied adult remains the clinical subject");
                        if (id == 0)
                        {
                            var owner = room.CastStage.BySlot(0).GetComponentInChildren<PersonalPouch>(true);
                            var peerBag = room.CastStage.BySlot(CastRoster.OtherErrand(id)).GetComponentInChildren<PersonalPouch>(true);
                            var kit = room.GetComponent<TreatmentManager>();
                            Check(owner && owner.Valid && peerBag && peerBag.Valid && peerBag != owner,
                                "Both coffee customers carry a matching pouch before the emergency");
                            Check(kit && kit.HasPersonalDevice && !kit.PersonalTrainer.Accessible &&
                                owner.GetComponentInChildren<TreatmentTool>(true) == kit.PersonalTrainer &&
                                !peerBag.GetComponentInChildren<TreatmentTool>(true),
                                "Only the owner has a personal trainer and its pouch starts closed");
                        }
                        var seats = VenueSeats.For(id);
                        int nurseryCount = (id == 0 || id == 1) ? 1 : 0;
                        if (Resources.Load<GameObject>("PulseCast/Isla"))
                        {
                            Check(room.CastStage.BoundCount == CastRoster.WalkingCount + seats.Length + nurseryCount,
                                "Every walking, seated and stationary role has a supplied appearance");
                            Check(bystanders.All(w => w.Cast), "No fallback bystander remains");
                            Check(room.patients.All(p => p.GetComponent<CasePatientAnimation>().Cast),
                                "All three assessment models are from Resting Cast");
                            if (nurseryCount == 1)
                            {
                                var infant = room.CastStage.BySlot(CastRoster.Nursery);
                                var host = room.CastStage.BySlot(CastRoster.FamilyHost);
                                var mattress = VenueSeats.PramMattress;
                                Check(infant && infant.Member.Infant && host && host.Member.Adult &&
                                    !infant.GetComponentInParent<PracticePatient>() &&
                                    (host.Anchor.position - mattress).sqrMagnitude < 2.25f * 2.25f,
                                    "Infant in supervised pram, outside clinical role");
                                Check(Mathf.Abs(infant.Head.position.y - infant.Bone("Hips").position.y) < .06f &&
                                    infant.Head.position.y > mattress.y &&
                                    infant.Bone("AssessmentTarget").position.y > infant.Head.position.y,
                                    "Infant is horizontal, supported and face up");
                            }
                            for (int s = 0; s < seats.Length; ++s)
                            {
                                var seated = room.CastStage.BySlot(CastRoster.Nursery + s + 1);
                                Check(seated && seated.Seated &&
                                    Vector3.Dot(seated.Facing, seats[s].face) > .96f &&
                                    (seated.Bone("Hips").position - seats[s].seat).sqrMagnitude < .0256f,
                                    "Guest fits the measured seat " + s);
                            }
                        }
                        foreach (var actor in room.CastStage.Actors)
                        {
                            Check(actor.CloseView.sharedMesh.blendShapeCount >= 5 &&
                                actor.FarView.sharedMesh.vertexCount < actor.CloseView.sharedMesh.vertexCount &&
                                actor.GetComponent<LODGroup>().lodCount == 2, "LOD and face channels for " + actor.Member.name);
                            var expected = WardrobePlan.For(id, actor.Slot, actor.Member, actor.Seated);
                            Check(actor.Clothing == expected, "Weather and role layer fits " + actor.Member.name);
                            if (expected != Uniform.Everyday)
                            {
                                var lods = actor.GetComponent<LODGroup>().GetLODs();
                                Check(actor.CloseClothing && actor.FarClothing &&
                                    lods[0].renderers.Contains(actor.CloseClothing) && lods[1].renderers.Contains(actor.FarClothing),
                                    "Outfit changes with the body at both distances");
                                Check(actor.CloseClothing.bones.All(b => b && actor.Bone(b.name) == b) &&
                                    actor.FarClothing.bones.All(b => b && actor.Bone(b.name) == b),
                                    "Every clothing bone is bound to the current actor");
                                var mask = new MaterialPropertyBlock();
                                actor.CloseView.GetPropertyBlock(mask);
                                var switches = mask.GetVector("_OuterLayer");
                                Check(switches.x == (expected == Uniform.Work ? 1 : 0) &&
                                    switches.y == (expected == Uniform.Cold ? 1 : 0), "Mask matches mounted outfit");
                            }
                            Check(actor.Anchor == lead.transform || actor.Member != cast.Cast.Member,
                                "The subject is recognizable without duplicate appearances");
                            if (id == 2 || id == 3) Check(actor.Member.Adult, "No minors on working floors");
                        }
                    }
                    string bodyPath = AssetDatabase.GetAssetPath(body.sharedMesh);
                    Check(!string.IsNullOrEmpty(bodyPath) && (visit != 1 || firstMesh != bodyPath), "Visible adult uses " + bodyPath);
                    if (training) { firstPerson = person; firstMesh = bodyPath; }
                    Vector3 eyeStart = eye.transform.position;
                    Vector3 away = -Vector3.forward;
                    eye.transform.rotation = Quaternion.LookRotation(away);
                    room.calmTime = 0;
                    bool photographed = false;
                    Transform trolley = id == 2 ? room.transform.Find("Loading lane parcel trolley") : null;
                    Vector3 startingTrolley = trolley ? trolley.position : Vector3.zero;
                    float trolleyTravel = 0;
                    bool picturedTrolley = false;
                    Vector3? collectedAt = null;
                    Vector3 previousFeet = lead.transform.position;
                    float start = Time.realtimeSinceStartup;
                    while (!routine.ReadyForIncident && !room.EmergencyActive)
                    {
                        CheckDeadline(start, "routine approach " + id);
                        CheckStandingSpace(id, lead.transform);
                        CheckStandingSpace(id, peer.transform);
                        if (trolley) trolleyTravel = Mathf.Max(trolleyTravel, Vector3.Distance(trolley.position, startingTrolley));
                        if (training && !picturedTrolley && trolleyTravel > 1.35f)
                        {
                            Capture(output, "2-trolley", eye, trolley, 3.8f, trolley.forward);
                            picturedTrolley = true;
                        }
                        if (routine.HasCollectedProp && !collectedAt.HasValue) collectedAt = lead.transform.position;
                        if (training && !photographed && collectedAt.HasValue &&
                            Vector3.Distance(collectedAt.Value, lead.transform.position) > 1.25f)
                        {
                            Capture(output, id + "-routine", eye, lead.transform, 3.8f, lead.transform.position - previousFeet);
                            photographed = true;
                        }
                        previousFeet = lead.transform.position;
                        yield return null;
                    }
                    Check(routine.WitnessCount >= 9 && routine.LeadDistanceTravelled > .6f && routine.HasCollectedProp &&
                        routine.PeerHasCollectedProp && routine.PeerDistanceTravelled > .6f,
                        "Both eligible adults walked and collected props in the populated scene " + id);
                    if (id == 2) Check(trolley && trolley.Find("Parcel for loading") && trolleyTravel > .6f,
                        "Dispatcher wheeled a loaded trolley along the service lane");
                    Check(Vector3.Distance(lead.transform.position, routine.TreatmentMark) < .04f,
                        "Reached assigned treatment mark " + routine.TreatmentMark + " from " + lead.transform.position);
                    if (!room.EmergencyActive)
                    {
                        var patientPoint = lead.transform.position + Vector3.up * 1.28f;
                        eye.transform.position = wing ? new Vector3(0,1.65f,-4.55f) : new Vector3(.45f,1.65f,-13.7f);
                        eye.transform.LookAt(patientPoint);
                        float arrival = Time.time;
                        while (Time.time - arrival < room.Visit.reactionSeconds + .3f) yield return null;
                        Check(!room.EmergencyActive && room.elapsed == 0, "Across the two wings the clock waits for a readable distance");
                        eye.transform.position = wing ? new Vector3(.45f,1.65f,-13.7f) : new Vector3(0,1.65f,-4.55f);
                        eye.transform.rotation = Quaternion.LookRotation(eye.transform.position - patientPoint);
                    }
                    if (training || session.muted)
                    {
                        for (int f = 0; f < 8; f++) yield return null;
                        Check(!room.EmergencyActive && room.elapsed == 0, "Unseen incident waits without charging clock");
                        room.TogglePause();
                        Vector3 still = lead.transform.position;
                        yield return null;
                        Check(room.Paused && lead.transform.position == still && !room.EmergencyActive, "Pause holds scene");
                        room.TogglePause();
                        eye.transform.LookAt(lead.transform.position + Vector3.up * 1.50f);
                    }
                    else if (room.ArrivalNeedsSight)
                        eye.transform.LookAt(lead.transform.position + Vector3.up * 1.50f);
                    start = Time.realtimeSinceStartup;
                    while (!room.EmergencyActive) { CheckDeadline(start, "natural onset " + id); yield return null; }
                    Check(room.elapsed < 1f, "Recognition clock starts at perceptible onset");
                    Check(room.CaseOpen == training, "Only the training interface opens records at onset");
                    if (!training) Check(room.patients.All(p => !p.transform.Find("Patient marker").gameObject.activeInHierarchy),
                        "No certification marker identifies any potential patient before assessment");
                    var cue = lead.transform.Find("Incident sound")?.GetComponent<AudioSource>();
                    Check(cue && cue.clip && cue.spatialBlend == 1f, "Local incident cue " + (cue ? cue.clip.name : ""));
                    float[] firstBurst = new float[cue.clip.frequency / 3];
                    Check(cue.clip.GetData(firstBurst, 0) && firstBurst.Any(v => Mathf.Abs(v) > .08f) &&
                        Vector3.Distance(eye.transform.position, cue.transform.position) < cue.maxDistance,
                        "Incident has a measurable signal within the listener's range");
                    yield return null;
                    var animation = new SerializedObject(cast);
                    SkinnedMeshRenderer Skin(string field) => animation.FindProperty(field).objectReferenceValue as SkinnedMeshRenderer;
                    if (cast.Cast)
                    {
                        if (id == 0) Check(cast.Cast.VisibleReaction > 0f, "Facial symptoms begin at onset");
                        if (id == 3) Check(cast.Cast.ForearmConcealed, "Closed cloth covers the clinical mask");
                        if (id == 4) Check(cast.Cast.PaleFingers && !cast.Cast.ProtectedHand, "Cold fingers before protection");
                    }
                    else if (id == 3)
                    {
                        var injury = Skin("injured");
                        Check(injury && injury.enabled && !Skin("intact").enabled && injury.sharedMesh &&
                            (person != "PracticeWoman" || AssetDatabase.GetAssetPath(injury.sharedMesh).Contains("WomanWorkshopInjury")),
                            "Workshop injury belongs to the active patient");
                    }
                    if (id == 4 && !cast.Cast)
                    {
                        var cold = Skin("coldFingers");
                        Check(cold && cold.enabled && cold.sharedMesh && !Skin("handDressing").enabled &&
                            (person != "PracticeWorkshopMan" || AssetDatabase.GetAssetPath(cold.sharedMesh).Contains("ManTrailHand")),
                            "Visible hand symptoms match the active hiker");
                    }
                    if (visit == 1)
                    {
                        float poseTime = Time.time + 1.05f;
                        while (Time.time < poseTime) yield return null;
                        Capture(output, id + "-incident", eye, lead.transform, 3.2f);
                    }
                    eye.transform.position = eyeStart;
                    if (visit == 2) continue;
                    var healthy = bystanders.First(w => w.transform.position.z < -11f);
                    PracticeSpatialQa.Approach(healthy.transform);
                    var aim = healthy.GetComponent<CapsuleCollider>().bounds.center - eye.transform.position;
                    Check(Physics.Raycast(eye.transform.position, aim.normalized, out var personHit, 3f, ~0, QueryTriggerInteraction.Collide)
                        && personHit.collider.GetComponentInParent<CrowdBystander>() == healthy, "World ray hits the bystander's inspection collider");
                    PracticeSpatialQa.TriggerInspect(personHit);
                    Check(room.inspected == -1 && room.observation == healthy.Observation && room.CaseOpen,
                        "Checking a bystander can open a record without assigning them medical priority");
                    eye.transform.position = lead.transform.position + Vector3.up * 1.6f + Vector3.back * 9f;
                    room.Inspect(0);
                    room.ChoosePatient(0);
                    Check(room.inspected == -1 && room.encounter.SelectedPatient < 0, "Distant inspection cannot reveal or select the patient");
                    PracticeSpatialQa.Approach(lead.transform);
                    eye.transform.Rotate(0,180f,0);
                    room.Inspect(0);
                    Check(room.inspected == -1, "Turning away prevents reading unseen symptoms from the panel");
                    PracticeSpatialQa.Approach(lead.transform);
                    room.Inspect(0);
                    Check(room.inspected == 0 && room.observation == room.Definition.symptoms, "On-site observation identifies the patient's signs");
                    eye.transform.Rotate(0,180f,0);
                    room.Inspect(0);
                    Check(room.CanPrioritize(0) && !room.CanPrioritize(1) &&
                        room.observation=="Last check · "+room.Definition.symptoms,
                        "A learner facing the panel can review only their own earlier findings");
                    room.ChoosePatient(0);
                    Check(room.encounter.SelectedPatient==0,"A saved record can be prioritized after turning away");
                    PracticeSpatialQa.Approach(lead.transform);
                    room.Diagnose(id);
                    var care = room.GetComponent<TreatmentManager>();
                    PracticeSpatialQa.CheckHandRow(room,care,Check);
                    yield return FocusedCareVerification.Exercise(room,care,Check);
                    foreach (var action in room.Definition.actions)
                    {
                        if (action=="epinephrine")
                        {
                            Check(care.HasPersonalDevice && !care.PersonalTrainer.Accessible, "Waist pouch hides trainer");
                            Check(PracticeSpatialQa.OpenPersonalDevice(care), "Pouch opened by aiming at the zipper");
                        }
                        var tool = action=="preserve" ? PracticeSpatialQa.RequiredRecoveryTool(room,care) :
                            Object.FindObjectsByType<TreatmentTool>().Where(t => t.actionId == action && t.Accessible)
                                .OrderBy(t => (t.transform.position - routine.TreatmentMark).sqrMagnitude).FirstOrDefault();
                        Check(tool, $"Accessible equipment for {action}, room {id}, visit {visit}");
                        if (wing) Check(Vector3.Distance(tool.transform.position, routine.TreatmentMark) < 11f,
                            "Local response cart stocks " + action);
                        var target = Object.FindObjectsByType<TreatmentTarget>().FirstOrDefault(t => t.patientId == 0 && t.Accepts(action));
                        Check(target || action == "call", "Reachable clinical handler " + action);
                        if (action == "monitor")
                        {
                            float settle = Time.realtimeSinceStartup + 5f;
                            while (!room.Primary.stabilized && Time.realtimeSinceStartup < settle) yield return null;
                        }
                        if (action == "preserve")
                        {
                            PracticeSpatialQa.AtRecoveryTable(care);
                        }
                        care.Grab(tool, eye.transform);
                        if (id == 4 && action == "protect" && cast.Cast)
                        {
                            Check(cast.Cast.WindLayer && cast.Cast.PaleFingers && !cast.Cast.FingerPads,
                                "Insulated hiker, exposed fingers retain their symptom");
                            for (int i=0; i<36; ++i) care.Use(target,true,1f/90);
                            care.Use(target,false,1f/90);
                            yield return null;
                            yield return null;
                            Check(cast.Cast.FingerPads && cast.Cast.PaleFingers && !cast.Cast.ProtectedHand &&
                                !room.encounter.Has(action), "Finger spacers precede the loose dressing");
                            for (int i=0; i<36; ++i) care.Use(target,true,1f/90);
                            care.Use(target,false,1f/90);
                        }
                        else if (action is "safety" or "monitor")
                            yield return PracticeSpatialQa.Survey(room,care,Check);
                        else if (action is "backblows" or "thrusts")
                            yield return PracticeSpatialQa.ExerciseAirway(room,care,target,Check);
                        else PracticeProcedureQa.Exercise(care, target);
                        care.Release();
                        if (action=="call") yield return PracticeSpatialQa.ConfirmHandset(room,Check);
                        if (action == "preserve")
                        {
                            Check(care.RecoverySealed && care.RecoveryPacked && care.RecoveryReady, "Packed for handoff");
                            PracticeSpatialQa.Approach(lead.transform);
                        }
                        float next = Time.unscaledTime + .36f;
                        while (Time.unscaledTime < next) yield return null;
                        if (action == "protect" && id == 4)
                            Check(cast.Cast ? cast.Cast.ProtectedHand && !cast.Cast.PaleFingers :
                                Skin("handDressing").enabled && !Skin("coldFingers").enabled,
                                "Protection replaced cold fingers with the fitted dressing");
                    }
                    // A completed treatment loop should have displayed a guide
                    // only for Training. Its empty centre must leave the contact
                    // visible, and no guide geometry may consume a pointer hit.
                    var guide = room.transform.Find("Training • placement guide");
                    Check(training ? guide != null : guide == null, "Placement guide is Training-only " + id);
                    if (guide)
                    {
                        var mesh = guide.GetComponent<MeshFilter>().sharedMesh;
                        Check(!guide.GetComponent<Collider>() && mesh && mesh.vertexCount > 0 &&
                              mesh.vertices.All(point => point.sqrMagnitude > .65f),
                              "Placement guide has a clear centre and no hit area");
                        Check(!guide.GetComponent<Renderer>().enabled, "Guide clears after treatment");
                    }
                    Check(Object.FindObjectsByType<TreatmentTarget>().All(site =>
                        !site.TryGetComponent<Renderer>(out var render) || !render.enabled),
                        "No solid target over the patient");
                    if (room.Assessment) room.Complete();
                    Check(session.results.Count == 1 && session.results[0] == room.result && !session.dashboard,
                        "A single genuine case record, without awarding certification");
                    Check(room.result != null && room.result.completed && room.result.mistakes == 0 &&
                        (room.Assessment || room.result.score == 100) && lead.GetComponent<PatientManager>().stabilized,
                        "Treated and stabilized " + id);
                }
            }
        }

        static void CheckDeadline(float start, string stage)
        {
            if (Time.realtimeSinceStartup - start > 35f) throw new TimeoutException(stage);
        }

        static void CheckStandingSpace(int id, Transform actor)
        {
            Vector3 feet = actor.position;
            var obstacle = Physics.OverlapCapsule(feet + Vector3.up * .51f, feet + Vector3.up * 1.45f,
                .22f, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(collider => !collider.transform.IsChildOf(actor));
            if (obstacle)
            {
                var other = obstacle.GetComponentInParent<PracticePatient>();
                throw new InvalidOperationException("Routine " + id + ", " + actor.name + " crossed " + obstacle.name +
                    " on " + (other ? other.name : obstacle.transform.root.name) + " at " + feet);
            }
        }

        static Vector3 FramePosition(Vector3 subject, Transform lead, float distance, Vector3 front)
        {
            var people = Object.FindObjectsByType<SkinnedMeshRenderer>();
            foreach (float angle in new[] { 18f, -30f, 52f, -58f, 85f, -88f, 140f, 180f })
            {
                Vector3 offset = Quaternion.Euler(0, angle, 0) * front * distance + Vector3.up * .45f;
                Vector3 candidate = subject + offset;
                var ray = new Ray(candidate, -offset.normalized);
                bool blocked = people.Any(skin => skin.enabled && !skin.forceRenderingOff && !skin.transform.IsChildOf(lead) &&
                    skin.bounds.IntersectRay(ray, out float at) && at < offset.magnitude);
                if (blocked || Physics.CheckSphere(candidate, .45f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Raycast(candidate, ray.direction, out var hit, offset.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(lead)) continue;
                return candidate;
            }
            return subject + Vector3.back * distance + Vector3.up * .45f;
        }

        static void Capture(string directory, string name, Camera eye, Transform lead, float distance, Vector3 travel = default,
            Vector3? vantage = null, Vector3? facing = null)
        {
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var subject = lead ? lead.position + Vector3.up * 1.05f : eye.transform.position + eye.transform.forward;
            var go = new GameObject("Documentation camera");
            var camera = go.AddComponent<Camera>();
            var texture = RenderTexture.GetTemporary(960, 540, 24);
            var previous = RenderTexture.active;
            var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                camera.CopyFrom(eye);
                camera.enabled = false;
                camera.stereoTargetEye = StereoTargetEyeMask.None;
                camera.fieldOfView = 54f;
                camera.aspect = 16f / 9;
                Vector3 front = travel.sqrMagnitude > .00001f ? travel.normalized : Vector3.back;
                Vector3 position = vantage ?? FramePosition(subject, lead, distance, front);
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing ?? (subject - position)));
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(directory, name + ".jpg"), frame.EncodeToJPG(89));
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(texture);
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(go);
            }
        }
    }
}
