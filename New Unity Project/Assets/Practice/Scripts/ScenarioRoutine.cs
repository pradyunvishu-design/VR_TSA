using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    [DefaultExecutionOrder(300)]
    public sealed partial class ScenarioRoutine : MonoBehaviour
    {
        PracticeRoom room;
        System.Random crowd;
        float Between(float a, float b) => Mathf.Lerp(a, b, (float)crowd.NextDouble());
        Errand lead, peer;
        Witness[] witnesses;
        bool forCare;
        Transform viewer;
        Transform publicCast;
        public bool ReadyForIncident => lead != null && peer != null && lead.Ready && peer.Ready;
        public bool HasCollectedProp => lead != null && lead.Collected;
        public bool PeerHasCollectedProp => peer != null && peer.Collected;
        public int WitnessCount => witnesses == null ? 0 : witnesses.Length;
        public float LeadDistanceTravelled => lead == null ? 0f : lead.walker.Distance;
        public float PeerDistanceTravelled => peer == null ? 0f : peer.walker.Distance;
        public Transform GetWitnessTransform(int index) => witnesses[index].walker.Actor;
        public Transform Lead => room.patients[0].transform;
        public Transform ActiveProp => lead?.prop;
        public Vector3 TreatmentMark => lead == null ? Vector3.zero : lead.mark;

        // All coordinates are on the authored floor, with the counter pickup just inside arm's reach.
        public static ScenarioRoutine StartFor(PracticeRoom room)
        {
            if (room.scenarioId < 0 || room.scenarioId > 4) return null;
            Animator rig = room.patients[0].GetComponentInChildren<Animator>();
            if (!rig) return null;
            var routine = room.gameObject.AddComponent<ScenarioRoutine>();
            routine.enabled = false;
            routine.room = room;
            routine.crowd = new System.Random(room.Visit.crowdSeed);
            routine.ConfigureVenue(rig);
            routine.enabled = true;
            return routine;
        }

        static Vector3 Floor(float x, float z) => new Vector3(x, 0f, z);

        void ConfigureVenue(Animator rig)
        {
            viewer = Camera.main ? Camera.main.transform : null;
            publicCast = new GameObject("People in the venue").transform;
            publicCast.SetParent(transform, false);
            var art = Resources.Load<RoutineProps>("RoutineProps");
            Animator adult = null, child = null;
            foreach (var patient in room.patients)
            {
                if (patient.patientId == 0) continue;
                var figure = patient.GetComponentInChildren<Animator>();
                if (figure.name.Contains("Boy") || figure.name.Contains("Girl")) child = figure;
                else adult = figure;
            }
            var alternateChild = child.name.Contains("Boy") ? art.girl : art.boy;
            Witness Service(string name, Vector3 start, Vector3 end) =>
                AddWitness(adult.gameObject, adult.transform.localRotation, null, name, start, end, .91f, 1.65f);
            Witness Visitor(string name, Vector3 start, Vector3 end) =>
                AddWitness(alternateChild, child.transform.localRotation, art.cast, name, start, end, .79f, 1.25f);

            Vector3 start, aisle, pickup, counterProp;
            switch (room.scenarioId)
            {
                case 0:
                    start = Floor(-6.45f, 4.28f); pickup = Floor(-4.35f, 4.73f);
                    counterProp = new Vector3(-4.12f, 1.204f, 5.10f); aisle = Floor(-4.35f, 2.48f);
                    witnesses = new[] { Service("Barista | espresso pass", Floor(-7.35f,6.71f), Floor(-3.85f,6.71f)),
                        Visitor("Guest | window walk", Floor(5.88f,5.60f), Floor(5.88f,-1.75f)) };
                    break;
                case 1:
                    start = Floor(-8.06f, 4.52f); pickup = Floor(-6.56f, 4.66f);
                    counterProp = new Vector3(-6.33f, .979f, 5.06f); aisle = Floor(-6.28f, 2.38f);
                    witnesses = new[] { Service("Server | salad pass", Floor(.85f,6.78f), Floor(.85f,4.08f)),
                        Visitor("Student | commons aisle", Floor(-.85f,5.6f), Floor(-.85f,2.75f)) };
                    break;
                case 2:
                    start = Floor(-8.32f, -.15f); pickup = Floor(-6.30f, .62f);
                    counterProp = new Vector3(-6.12f, 1.1185f, 1.02f); aisle = Floor(-6.02f,-.45f);
                    witnesses = new[] { Service("Dispatcher | loading shoulder", Floor(.88f,2.40f), Floor(3.65f,2.40f)),
                        Visitor("Pedestrian | shoulder walkway", Floor(7.46f,-2.3f), Floor(7.46f,2.03f)) };
                    break;
                case 3:
                    start = Floor(-1.89f, 2.94f); pickup = Floor(-3.6f, 3.75f);
                    counterProp = new Vector3(-3.39f, .9875f, 4.265f); aisle = Floor(-2.48f,2.66f);
                    witnesses = new[] { Service("Technician | bench inspection", Floor(-.31f,4.7f), Floor(-.31f,7.01f)),
                        Visitor("Visitor | observation aisle", Floor(7.34f,-1.54f), Floor(7.34f,2.42f)) };
                    break;
                default:
                    start = Floor(1.55f, 4.13f); pickup = Floor(3.69f, 2.8f);
                    counterProp = new Vector3(3.90f, 1.025f, 3.18f); aisle = Floor(3.27f,2.12f);
                    witnesses = new[] { Service("Hiker | refuge approach", Floor(-.83f,2.50f), Floor(-.83f,5.81f)),
                        Visitor("Walker | eastern trail", Floor(7.18f,.66f), Floor(7.18f,-3.05f)) };
                    break;
            }
            Vector3 otherStart, otherPickup, otherItem, otherAisle;
            switch (room.scenarioId)
            {
                case 0:
                    otherStart = Floor(8.45f,2.12f); otherPickup = Floor(7.93f,3.57f);
                    otherItem = new Vector3(7.85f,.814f,3.99f); otherAisle = Floor(5.71f,1.72f); break;
                case 1:
                    otherStart = Floor(8.48f,6.23f); otherPickup = Floor(6.76f,6.89f);
                    otherItem = new Vector3(6.72f,1.212f,7.34f); otherAisle = Floor(7.52f,6.03f); break;
                case 2:
                    otherStart = Floor(8.59f,1.56f); otherPickup = Floor(6.78f,2.73f);
                    otherItem = new Vector3(6.94f,1.1185f,3.12f); otherAisle = Floor(5.70f,2.08f); break;
                case 3:
                    otherStart = Floor(5.63f,2.94f); otherPickup = Floor(3.16f,3.45f);
                    otherItem = new Vector3(3.32f,.9875f,3.92f); otherAisle = Floor(4.62f,2.38f); break;
                default:
                    otherStart = Floor(-8.30f,-1.46f); otherPickup = Floor(-7.04f,-.83f);
                    otherItem = new Vector3(-6.85f,.976f,-.42f); otherAisle = Floor(-6.78f,-1.49f); break;
            }
            var stations = new RoutineStations(transform, art);
            SetUpPublicArea(stations, art, rig, adult, child, alternateChild);
            if (room.scenarioId == 2)
                witnesses[0].trolley = stations.DispatchTrolley(witnesses[0].first);
            var firstProp = stations.Create(room.scenarioId, counterProp);
            var secondProp = stations.CreateAlternate(room.scenarioId, otherItem);
            var adultPatient = adult.GetComponentInParent<PracticePatient>().transform;
            bool clinicalAtFirstStation = room.Visit.firstCounter;
            var first = clinicalAtFirstStation ? Lead : adultPatient;
            var second = clinicalAtFirstStation ? adultPatient : Lead;
            // The tool must lie along the shallow lip in front of the D04 guard.
            // Keep the southern counter orientation unchanged when this errand moves there.
            if (room.scenarioId == 3 && second.position.z >= -11f)
                secondProp.rotation = Quaternion.Euler(0f,90f,0f);
            Vector3 wingCounter = stations.PublicCounter(room.scenarioId);
            var firstErrand = Prepare(first, clinicalAtFirstStation ? rig : adult, start, pickup, counterProp, firstProp, aisle, -1.62f, wingCounter);
            var secondErrand = Prepare(second, clinicalAtFirstStation ? adult : rig, otherStart, otherPickup, otherItem, secondProp, otherAisle,
                room.scenarioId == 1 ? .72f : .30f, wingCounter);
            firstErrand.Start();
            secondErrand.Start();
            SpaceCrossingPaths(firstErrand, secondErrand);
            lead = clinicalAtFirstStation ? firstErrand : secondErrand;
            peer = clinicalAtFirstStation ? secondErrand : firstErrand;
            DressCast(art);
        }

        // Give crossing pedestrians a natural head start when their randomized assignments
        // share an aisle. This also protects players running the simulation at low frame rates.
        static void SpaceCrossingPaths(Errand first, Errand second)
        {
            const float sampleSeconds = .12f;
            const int maxWait = 25;
            int frames = Mathf.CeilToInt(Mathf.Max(first.Duration, second.Duration) / sampleSeconds) + maxWait + 1;
            var a = new Vector3[frames];
            var b = new Vector3[frames];
            for (int i = 0; i < frames; i++)
            {
                a[i] = first.PositionAt(i * sampleSeconds);
                b[i] = second.PositionAt(i * sampleSeconds);
            }
            float bestClearance = -1f;
            int bestFirst = 0, bestSecond = 0;
            for (int delay = 0; delay <= maxWait; delay++)
            {
                for (int turn = 0; turn < (delay == 0 ? 1 : 2); turn++)
                {
                    int da = turn == 0 ? delay : 0, db = turn == 0 ? 0 : delay;
                    float clearance = float.MaxValue;
                    for (int i = 0; i < frames; i++)
                        clearance = Mathf.Min(clearance, (a[Mathf.Max(0,i-da)] - b[Mathf.Max(0,i-db)]).sqrMagnitude);
                    if (clearance > bestClearance) { bestClearance = clearance; bestFirst = da; bestSecond = db; }
                    if (clearance >= .98f) { first.startDelay = da*sampleSeconds; second.startDelay = db*sampleSeconds; return; }
                }
            }
            first.startDelay = bestFirst * sampleSeconds;
            second.startDelay = bestSecond * sampleSeconds;
        }

        Errand Prepare(Transform actor, Animator rig, Vector3 start, Vector3 pickup, Vector3 item, Transform prop,
            Vector3 aisle, float lane, Vector3 wingCounter)
        {
            float halfHeight = item.y - prop.GetComponentInChildren<MeshRenderer>().bounds.min.y;
            Vector3[] path;
            if (actor.position.z < -11f)
            {
                start = Floor(-6.6f,-13.4f);
                pickup = Floor(-7.34f,-16.17f);
                item = wingCounter + Vector3.up * halfHeight;
                prop.position = item;
                // Take the west aisle around the island; the final turn reaches either discovery spot.
                path = new[] { Floor(-5.0f,-16.17f), Floor(-5.0f,actor.position.z), actor.position };
            }
            else path = Approach(actor, pickup, aisle, lane);
            var errand = new Errand {
                actor = actor, walker = new RoutineWalker(actor, rig), mark = actor.position, pickup = pickup, item = item, prop = prop,
                path = path, halfHeight = halfHeight,
                support = room.scenarioId == 1 || room.scenarioId == 2 || room.scenarioId == 4
            };
            // Both routes must be planned while the two adults still occupy their care marks.
            errand.SetStart(start);
            return errand;
        }

        // Stay in the open cross aisle until aligned with the reserved triage spot.
        // Walk around the two other assessed patients when their randomized marks lie in the path.
        Vector3[] Approach(Transform actor, Vector3 pickup, Vector3 aisleEntry, float crossAisleZ)
        {
            var points = new List<Vector3>();
            Vector3 careMark = actor.position;
            Vector3 previous = pickup;
            foreach (var next in new[] { aisleEntry, new Vector3(aisleEntry.x, 0, crossAisleZ),
                new Vector3(careMark.x, 0, crossAisleZ), careMark })
            {
                // A final turn may be only a few centimetres from the care mark.
                // Skip identical points only, so every errand ends on its assigned mark.
                if ((previous - next).sqrMagnitude < .000001f) continue;
                for (int i = 0; i < room.patients.Length; i++)
                {
                    if (room.patients[i].transform == actor) continue;
                    Vector3 person = room.patients[i].transform.position;
                    Vector3 line = next - previous;
                    float t = Mathf.Clamp01(Vector3.Dot(person - previous, line) / line.sqrMagnitude);
                    Vector3 nearest = previous + line * t;
                    if ((person - nearest).sqrMagnitude >= .72f * .72f) continue;
                    Vector3 side = Vector3.ProjectOnPlane(nearest - person, line.normalized);
                    if (side.sqrMagnitude < .0001f) side = Vector3.Cross(Vector3.up, line);
                    Vector3 skirt = person + side.normalized * .95f;
                    points.Add(skirt);
                    previous = skirt;
                }
                points.Add(next);
                previous = next;
            }
            return points.ToArray();
        }

        sealed class Witness
        {
            public RoutineWalker walker;
            public Transform trolley, carried;
            public bool fittedTrolley;
            public Vector3 first, second;
            public float speed, dwell, remaining;
            public bool turn;
            public bool chatting, noticed;
            public float poseCountdown, gesturePhase;
            public int slot, waypoint;
            public PulseCastActor face;
            public CrowdBystander role;
            public WitnessResponse response;
            public readonly List<Vector3> path = new List<Vector3>();
            public readonly List<Vector3> homePath = new List<Vector3>();
            public bool returning, yielding, stationed, atPost;
            public Vector3 resume, detour;
            public float nextAction, blockedTime, decisionDelay, lastStep, yieldCooldown;
            public ContactState stage;
            public Transform delivered;
        }

        Witness AddWitness(GameObject model, Quaternion facing, Material outfit, string name, Vector3 from, Vector3 to,
            float speed, float dwell, string observation = "They turn when you speak and respond clearly.")
        {
            var actor = new GameObject(name).transform;
            actor.SetParent(publicCast, true);
            actor.position = from;
            var copy = Instantiate(model, actor, false);
            copy.transform.localRotation = facing;
            if (outfit)
                foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.sharedMaterial = outfit;
            var clone = copy.GetComponent<Animator>();
            // Background people share the team's rigs and can be examined separately from the scored patients.
            clone.enabled = false;
            var walker = new RoutineWalker(actor, clone);
            if (from != to) walker.Face(to - from, 1f);
            var bystander = actor.gameObject.AddComponent<CrowdBystander>();
            bystander.Configure(observation, walker.Height);
            return new Witness { walker = walker, first = from, second = to, speed = speed, dwell = dwell };
        }

        sealed class Errand
        {
            public Transform actor, prop;
            public RoutineWalker walker;
            public Vector3 mark, pickup, item;
            public Vector3[] path;
            public bool support;
            public float halfHeight, startDelay;
            int leg;
            float pickupSeconds, dropSeconds;
            Vector3 start, startDrop, endDrop;
            public float Duration { get; private set; }
            public bool Ready { get; private set; }
            public bool Collected { get; private set; }

            public void SetStart(Vector3 start) => this.start = start;

            public void Start()
            {
                actor.position = start;
                walker.Face(pickup - start, 1f);
                Duration = Vector3.Distance(start, pickup) / 1.16f + 1.10f;
                Vector3 from = pickup;
                foreach (var to in path) { Duration += Vector3.Distance(from, to)/1.18f; from = to; }
            }

            public Vector3 PositionAt(float time)
            {
                float approach = Vector3.Distance(start, pickup) / 1.16f;
                if (time <= approach) return Vector3.MoveTowards(start, pickup, 1.16f*time);
                time -= approach + 1.10f;
                if (time <= 0f) return pickup;
                var from = pickup;
                foreach (var to in path)
                {
                    float travel = Vector3.Distance(from, to)/1.18f;
                    if (time <= travel) return Vector3.MoveTowards(from, to, time*1.18f);
                    time -= travel; from = to;
                }
                return mark;
            }

            public void Advance(float dt)
            {
                if (startDelay > 0f)
                {
                    float held = Mathf.Min(dt, startDelay);
                    startDelay -= held;
                    dt -= held;
                }
                while (!Ready && dt > .00001f)
                {
                    if (leg == 1)
                    {
                        float spent = Mathf.Min(dt, 1.10f - pickupSeconds);
                        walker.Rest(spent);
                        walker.Face(item - actor.position, spent);
                        pickupSeconds += spent;
                        Collected = pickupSeconds >= .68f;
                        if (pickupSeconds >= 1.09999f) leg++;
                        dt -= spent;
                    }
                    else if (leg == 0 || leg - 2 < path.Length)
                    {
                        Vector3 destination = leg == 0 ? pickup : path[leg - 2];
                        float speed = leg == 0 ? 1.16f : 1.18f;
                        float spent = Mathf.Min(dt, Vector3.Distance(walker.Position, destination)/speed);
                        if (walker.Walk(destination, speed, spent)) leg++;
                        dt -= spent;
                    }
                    else { Ready = walker.Settle(dt); break; }
                }
            }

            public void Pose()
            {
                walker.Pose(Collected, leg == 1 && !Collected ? item : (Vector3?)null, support);
                if (Collected && walker.Hand)
                {
                    var grip = walker.GripCenter(support);
                    prop.position = leg == 1 ? Vector3.Lerp(item, grip, Mathf.SmoothStep(0f, 1f, (pickupSeconds - .68f) / .4f)) : grip;
                }
            }

            public void AlignGrip(PulseCastActor person)
            {
                if (!Collected || !prop) return;
                var grip = Grip(person, support);
                prop.position = leg == 1
                    ? Vector3.Lerp(item, grip, Mathf.SmoothStep(0f, 1f, (pickupSeconds - .68f) / .4f))
                    : grip;
            }

            public void Interrupt(Vector3? landing = null)
            {
                walker.ReturnToMark(mark);
                startDrop = prop.position;
                endDrop = landing ?? (mark + new Vector3(.46f, halfHeight, .32f));
            }

            public void Release(float dt)
            {
                if (!Collected || dropSeconds >= .38f) return;
                dropSeconds += dt;
                float t = Mathf.Clamp01(dropSeconds / .38f);
                prop.position = Vector3.Lerp(startDrop, endDrop, t*t);
            }
        }

        static Vector3 Grip(PulseCastActor person, bool twoHands)
        {
            var right = person.Bone("GripTarget_R");
            Vector3 palm = right ? Vector3.Lerp(person.RightHand.position, right.position, .72f) :
                person.RightHand.position + person.Facing * .052f;
            if (twoHands)
                return (palm + Vector3.Lerp(person.LeftHand.position, person.Bone("ColdHandTarget").position, .72f))
                    * .5f + Vector3.up * .045f;
            return palm;
        }

        internal void AlignCastProp(PulseCastActor person)
        {
            if (!forCare && person.Anchor == lead.actor) lead.AlignGrip(person);
            else if (!forCare && person.Anchor == peer.actor) peer.AlignGrip(person);
            int index = person.Slot - CastRoster.FirstWitness;
            if (index < 0 || index >= witnesses.Length) return;
            var witness = witnesses[index];
            if (witness.delivered)
                AlignSupplyCase(witness, Grip(person, true));
            if (witness.carried)
                witness.carried.position = Grip(person, room.scenarioId == 1 || room.scenarioId == 2 || room.scenarioId == 4);
            if (witness.trolley && !witness.noticed)
            {
                var handle = Grip(person, true);
                witness.trolley.position = new Vector3(handle.x, witness.walker.Position.y, handle.z);
            }
        }

        void AlignSupplyCase(Witness w, Vector3 grip)
        {
            // Carry the closed case in both hands. Its pivot sits on the base.
            w.delivered.SetPositionAndRotation(grip - Vector3.up * .1f + w.walker.Facing * .105f,
                Quaternion.LookRotation(w.walker.Facing));
        }

        void Update()
        {
            if (lead == null || peer == null) return;
            if (!forCare) { lead.walker.Restore(); peer.walker.Restore(); }
            if (room.Paused || room.result != null) return;
            Advance(Time.deltaTime);
        }

        public void Advance(float dt)
        {
            if (dt <= 0f || room.Paused || room.result != null) return;
            if (navigation == null) ConnectCast();
            sceneTime += dt;
            if (!forCare)
            {
                lead.Advance(dt);
                peer.Advance(dt);
                ErrandGestures();
            }
            else
            {
                lead.Release(dt);
                peer.Release(peerFace ? .72f * dt : dt);
                ObservePeer(dt);
            }
            foreach (var witness in witnesses)
            {
                if (witness == null) continue;
                Observe(witness, dt);
                MoveWitness(witness, dt);
                // Only a fallback rig needs a distance estimate. The fitted cast
                // supplies the actual shoe contact later in the same frame.
                if (!witness.face && witness.walker.Distance - witness.lastStep >= witness.walker.Height * .39f)
                {
                    witness.lastStep = witness.walker.Distance;
                    SoundStep(witness.walker.Position);
                }
            }
        }

        internal void SoundStep(Vector3 point)
        {
            if (room.Suspended || room.scenarioId < 0) return;
            if (!viewer || (point - viewer.position).sqrMagnitude < 64f)
                room.EmitLocalCue("footstep", point);
        }

        void LateUpdate()
        {
            if (lead == null || peer == null || room.Paused || room.result != null) return;
            if (!forCare) { lead.Pose(); peer.Pose(); }
            foreach (var witness in witnesses)
            {
                // Distant people keep moving each frame; their smaller joint motions can update less often.
                witness.poseCountdown -= Time.deltaTime;
                if (witness.poseCountdown > 0f) continue;
                bool far = viewer && (viewer.position - witness.walker.Position).sqrMagnitude > 14f * 14f;
                witness.poseCountdown = far ? 1f / 24f : 0f;
                bool pushing = witness.trolley && !witness.noticed;
                bool twoHands = pushing || witness.delivered || (witness.carried && (room.scenarioId == 1 || room.scenarioId == 2 || room.scenarioId == 4));
                float gesture = witness.chatting && !witness.noticed
                    ? Mathf.SmoothStep(0f, .9f, .5f + .5f * Mathf.Sin(sceneTime * 1.68f + witness.gesturePhase)) : 0f;
                witness.walker.Pose(pushing || witness.carried || witness.delivered, null, twoHands, gesture);
                if (witness.delivered) AlignSupplyCase(witness, witness.walker.GripCenter(true));
                if (witness.carried) witness.carried.position = witness.walker.GripCenter(twoHands);
                if (!pushing) continue;
                var grip = witness.walker.GripCenter(true);
                witness.trolley.SetPositionAndRotation(new Vector3(grip.x, witness.walker.Position.y, grip.z),
                    Quaternion.LookRotation(witness.walker.Facing, Vector3.up));
                // Keep all four casters on the pavement while matching this character's grip height.
                if (!witness.fittedTrolley)
                {
                    witness.trolley.localScale = new Vector3(1f, Mathf.Clamp((grip.y - witness.walker.Position.y) / .86f, .8f, 1.3f), 1f);
                    witness.fittedTrolley = true;
                }
            }
        }

        public void InterruptForCare()
        {
            if (forCare) return;
            forCare = true;
            lead.Interrupt();
            peer.Interrupt(peerFace ? PeerLanding() : (Vector3?)null);
            Physics.SyncTransforms();
            NoticeIncident();
        }
    }
}
