// Execute the pre-incident seated subset at 60 Hz. The actor's transforms
// receive a fresh copy of the reimported rest hierarchy before every pose.
using System;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    public readonly struct Vector2
    {
        public readonly float x, y;
        public Vector2(float a, float b) { x = a; y = b; }
    }
    public sealed class SerializeField : Attribute { }
    public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int i) { } }
    public sealed class DisallowMultipleComponent : Attribute { }
    public enum HideFlags { DontSave }
    public class Material : Object { }
    public class Mesh : Object
    {
        public string name; public HideFlags hideFlags; public int subMeshCount;
        public List<Vector3> points;
        public List<int>[] triangles = new List<int>[3];
        public void SetVertices(List<Vector3> v) => points = v;
        public void SetTriangles(List<int> f, int index) => triangles[index] = f;
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        public void UploadMeshData(bool value) { }
    }
    public sealed class MeshFilter : MonoBehaviour { public Mesh sharedMesh; }
    public sealed class MeshRenderer : MonoBehaviour
    {
        public Material[] sharedMaterials;
        public Rendering.ShadowCastingMode shadowCastingMode;
    }
    namespace Rendering { public enum ShadowCastingMode { Off } }
    static class Time { public const float deltaTime = 1f / 60; }
}
namespace First180.Practice
{
    sealed class PracticeSession : MonoBehaviour
    {
        public static PracticeSession Instance = new();
        public bool reducedMotion;
    }
    sealed class PracticePatient : MonoBehaviour { public int patientId; }
    sealed class PatientManager : MonoBehaviour
    {
        public PatientCourse Course;
        public bool CanSpeak => Course == null || Course.CanSpeak;
        public bool treated;
        public PatientStage Stage => Course?.Stage ?? PatientStage.Ordinary;
    }
    sealed class CrowdBystander : MonoBehaviour { public WitnessResponse Response; }
    sealed class RoutineProps : MonoBehaviour
    {
        public Material linen, enamel, charcoal;
        public Transform Create(int index, Transform parent, string label, Vector3 at)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false); t.position = at; return t;
        }
    }
    sealed class PracticeRoom : MonoBehaviour
    {
        public VisitPlan Visit;
        public PracticeRoom CastStage => this;
        public int RosterSeed => Visit.castSeed;
        public bool Paused, EmergencyActive;
        public int scenarioId => Visit.scenario;
        public object result;
        public PracticePatient[] patients = Array.Empty<PracticePatient>();
        public Dictionary<int, PulseCastActor> actors = new();
        public PulseCastActor BySlot(int id) => actors.TryGetValue(id, out var actor) ? actor : null;
    }
    sealed class Face : MonoBehaviour
    {
        public float[] weights = new float[5];
        public void SetBlendShapeWeight(int i, float w) => weights[i] = w;
    }
    public sealed partial class PulseCastActor : MonoBehaviour
    {
        const int talkIndex = 0, blinkIndex = 1, gazeLeftIndex = 2, gazeRightIndex = 3, concernIndex = 4;
        readonly Face nearView = new();
        public readonly Transform Anchor = new();
        public Transform Head => head;
        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public Vector3 Facing => Anchor.forward;
        public int Slot;
        public CastMember Member;
        public bool IsTalking => localSeconds < speakUntil;
        public bool InDistress => false;
        PracticeRoom room;
        Uniform uniform;
        Camera viewer;
        PracticePatient patient;
        PatientManager condition;
        System.Random random;
        Transform head, hips, chest, rightUpperArm, rightForearm, rightHand, leftHand, lookAt;
        float localSeconds, standingHeight, phase, blinkRemaining, glanceUntil, glanceYaw, glancePitch, gestureStrength;
        float expression, talking, speakUntil;
        readonly Dictionary<string, Transform> bones = new();
        readonly List<(Transform bone, Vector3 at)> rest = new();
        public Transform Bone(string name) => bones[name];
        string character => Member.name;
        float accumulated;
        // These paths belong to active walking, phone and patient treatments.
        // A seated bystander never acquires a walking prop or clinical pose.
        void StowWitnessPhone() { }
        bool AnimateWitnessPhone(float t) => false;
        bool AnimateHeldItem(float t, float w) => false;
        const float faceDetail = 1f, walkWeight = 0f;
        bool protectedHand = false;
        void DinerHands(Vector3 side, Vector3 up, Vector3 front, float span) { }
        void PositionDiner(float dt) { }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static readonly Dictionary<string, List<(string key, string parent, Vector3 at)>> imported = new();
        static readonly FieldInfo Prop = typeof(SeatedVisitor).GetField("item", BindingFlags.NonPublic | BindingFlags.Instance);
        Action update, align;
        SeatedVisitor guest;
        int seatIndex;

        internal PulseCastActor(PracticeRoom scene, CastMember member, int position, Vector3 cushion, Vector3 front)
        {
            seatIndex = position;
            room = scene;
            Slot = CastRoster.Nursery + position + 1;
            Member = member;
            standingHeight = Member.height;
            uniform = WardrobePlan.For(room.scenarioId, Slot, Member, true);
            random = new System.Random(unchecked(room.RosterSeed + 4099 * (Slot + 1)));
            phase = Range(0f, 6.283f);
            blinkRemaining = Range(.3f, 4f);
            foreach (var (key, parent, at) in imported[Member.name])
            {
                var t = bones[key] = new Transform { parent = parent == "-" ? Anchor : Bone(parent) };
                t.position = at;
                rest.Add((t, t.localPosition));
            }
            head = Bone("Head"); hips = Bone("Hips"); chest = Bone("Chest");
            rightUpperArm = Bone("UpperArm_R"); rightForearm = Bone("Forearm_R");
            rightHand = Bone("Hand_R"); leftHand = Bone("Hand_L"); CaptureVenueArms();
            Anchor.position = new Vector3(cushion.x, 0, cushion.z);
            Anchor.rotation = Quaternion.LookRotation(front);
            Sit(cushion);
            room.actors.Add(Slot, this);
            guest = new SeatedVisitor();
            guest.Configure(this, room, seatIndex, new RoutineProps());
            Action Link(string name) => typeof(SeatedVisitor).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).CreateDelegate<Action>(guest);
            update = Link("Update"); align = Link("LateUpdate");
        }

        void Pose()
        {
            localSeconds += Time.deltaTime;
            foreach (var (t, at) in rest) t.SetLocalPositionAndRotation(at, Quaternion.identity);
            Express(Time.deltaTime);
            AnimateActivity(Time.deltaTime);
            ClearTorso();
            Acknowledge();
        }

        void Print(StreamWriter file, int frame)
        {
            file.Write(FormattableString.Invariant($"{room.scenarioId} {room.Visit.seed} {seatIndex} {Member.name} {frame} {activity} {activityWeight:F6}"));
            foreach (var w in nearView.weights) file.Write(FormattableString.Invariant($" {w:F4}"));
            void Mark(Transform t)
            {
                var v = t.position; var q = t.rotation;
                file.Write(FormattableString.Invariant($" {v.x:F7} {v.y:F7} {v.z:F7} {q.x:F7} {q.y:F7} {q.z:F7} {q.w:F7}"));
            }
            Mark(Anchor);
            Mark(Prop.GetValue(guest) as Transform ?? Anchor);
            foreach (var (t, _) in rest) Mark(t);
            file.WriteLine();
        }

        partial void Inspect(int frame);
        static partial void Verify(string folder, string hand);
        static partial void VerifyRest(PulseCastActor[] actors, int[] keep, StreamWriter samples);
        static partial void SummarizeRest();

        internal static void Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string folder = args[0];
            foreach (var row in File.ReadAllLines(Path.Combine(folder, "bones.tsv")))
            {
                var values = row.Split('\t');
                if (!imported.ContainsKey(values[0])) imported[values[0]] = new();
                imported[values[0]].Add((values[1], values[2], new Vector3(float.Parse(values[3]) * (args.Contains("mirror") ? -1 : 1), float.Parse(values[4]), float.Parse(values[5]))));
            }
            using (var mesh = new StreamWriter(Path.Combine(folder, "book.obj")))
            {
                var book = OpenBook.Create();
                foreach (var p in book.points) mesh.WriteLine($"v {p.x} {p.y} {p.z}");
                for (int i = 0; i < book.subMeshCount; i++)
                {
                    mesh.WriteLine($"g {i}");
                    var group = book.triangles[i];
                    for (int k = 0; k < group.Count; k += 3) mesh.WriteLine($"f {group[k] + 1} {group[k + 1] + 1} {group[k + 2] + 1}");
                }
            }
            using var file = new StreamWriter(Path.Combine(folder, args[1]));
            using var reactions = args.Length > 3 ? new StreamWriter(Path.Combine(folder, args[3])) : null;
            for (int venue = 0; venue < 5; venue++)
            {
                var seats = VenueSeats.For(venue);
                var seen = new HashSet<(int, string)>();
                var deck = new System.Random(180);
                for (int attempt = 0; attempt < 25000 && seen.Count < seats.Length * 7; attempt++)
                {
                    int seed = attempt == 0 ? 180 : deck.Next();
                    var room = new PracticeRoom { Visit = EmergencyDirector.Rehearse(venue, true, seed) };
                    var roster = CastRoster.Seated(venue, room.RosterSeed, room.Visit.cast, seats.Length,
                        peerAtSecondCounter: room.Visit.firstCounter);
                    var keep = Enumerable.Range(0, seats.Length).Where(k => seen.Add((k, roster[k].name))).ToArray();
                    if (keep.Length == 0) continue;
                    var actors = seats.Select((s, k) => new PulseCastActor(room, roster[k], k, s.seat, s.face)).ToArray();
                    if (seed == 180) Console.WriteLine($"Room {venue} seed 180, onset after {room.Visit.openingSeconds:F2}s. " + string.Join(", ", roster.Select(r => r.name)));
                    for (int frame = 1; frame <= 360; frame++)
                    {
                        foreach (var a in actors) a.update();
                        foreach (var a in actors) a.Pose();
                        foreach (var a in actors) a.align();
                        foreach (int k in keep) actors[k].Inspect(frame);
                        if (frame == 1 || frame % 5 == 0) foreach (int k in keep) actors[k].Print(file, frame);
                    }
                    VerifyRest(actors, keep, reactions);
                }
                if (seen.Count != seats.Length * 7)
                    throw new InvalidOperationException($"Venue {venue} did not cover all seven adults per seat.");
                Console.WriteLine($"Room {venue} observed {seen.Count} seated variants.");
            }
            Verify(folder, args[2]);
            SummarizeRest();
        }
    }
}
