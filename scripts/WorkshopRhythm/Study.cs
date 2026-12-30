using System;
using First180.Practice;
using UnityEngine;
using Pt = System.Numerics.Vector3;

internal static partial class VisitStudy
{
    static void Main()
    {
        float shortest = float.MaxValue;
        for (int pass = 0; pass < 2; ++pass)
        {
            var director = new EmergencyDirector(180 + 3 * 37 + pass);
            for (int n = 0; n < 4096; ++n)
            {
                var plan = director.Next(3, pass > 0, Bounds[3]);
                var marks = new Pt[3];
                for (int i = 0; i < 3; ++i) marks[i] = Marks[3][plan.marks[i] * 2 + plan.variants[i]];
                var first = Journey(3, 0, marks, plan.firstCounter ? 0 : 1);
                var second = Journey(3, 1, marks, plan.firstCounter ? 1 : 0);
                SpaceCrossingPaths(first, second);
                float ready = Math.Max(first.startDelay + first.Duration, second.startDelay + second.Duration);
                float bound = Math.Max(plan.openingSeconds, ready + ActivityCadence.MinimumActivity(3, plan.reactionSeconds));
                shortest = Math.Min(shortest, bound);
                int hz = (n % 3) switch { 0 => 15, 1 => 72, _ => 90 };
                ScenarioRoutine.Trial(plan, hz, Math.Min(bound, 16f));
            }
        }
        ScenarioRoutine.Report(shortest);
    }
}

namespace First180.Practice
{
    public enum VenueActivity { Idle, Working, Listening, Talking, Drinking, Reading, Startle, MakeSpace }
    public class PulseCastActor : MonoBehaviour
    {
        public bool Seated, IsTalking;
        public int reaches;
        public Transform Head = new(), target;
        public VenueActivity Activity;
        public void LookAt(Transform attention, float time) => target = attention;
        public void EndActivity() {}
        public void Act(VenueActivity activity, float time, Transform look = null)
        {
            if (activity == VenueActivity.Working) ++reaches;
        }
    }

    public class TestRoom
    {
        public class Hierarchy
        {
            public readonly GameObject root = new("Location art");
            public GameObject[] GetRootGameObjects() => new[] { root };
        }
        public readonly Hierarchy scene = new();
    }

    // The actual rig limits yaw to 220°/s. The lane has no slope, so replay
    // only the horizontal rotation and the exact distance and arrival conditions.
    public partial class RoutineWalker
    {
        public Vector3 Position, Facing = Vector3.forward;
        public Transform Actor = new();
        public void Rest(float dt) {}
        public void Face(Vector3 direction, float dt)
        {
            float Angle(Vector3 v) => MathF.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            float yaw = Angle(Facing);
            float delta = (Angle(direction) - yaw + 540) % 360 - 180;
            yaw = (yaw + Math.Clamp(delta, -220 * dt, 220 * dt)) * Mathf.Deg2Rad;
            Facing = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw));
        }
    }

    public sealed partial class ScenarioRoutine
    {
        static int attempts, oldReaches, newReaches, techViews, robotViews, distinct, stopped;
        static float minTech = float.MaxValue, minRobot = float.MaxValue;
        static void Require(bool test, string why)
        {
            if (!test) throw new InvalidOperationException(why);
        }

        void Start(VisitPlan plan, bool prior, bool missing = false)
        {
            control = prior;
            forCare = false;
            room.Visit = plan;
            room.scenarioId = 3;
            crowd = new Random(plan.crowdSeed ^ 837);
            viewer.position = new Vector3(-1.20f, 1.18f, 1.40f);

            Transform Child(Transform parent, string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                return t;
            }
            if (!missing)
            {
                var frame = Child(room.gameObject.scene.root.transform, "Venue finishes");
                var model = Child(frame, "Fabrication");
                foreach (var part in new[] { "Bench and tool issue", "North drilling cell",
                    "Fabrication loading doors", "Inspection lab", "Robot probe" }) Child(model, part);
            }
            BindWorkshop();
            Witness Lane(int slot, float x, float a, float b, float speed, float wait)
            {
                var origin = new Vector3(x, 0, a);
                return new Witness {
                    slot = slot, first = origin, second = new Vector3(x, 0, b), speed = speed, dwell = wait,
                    walker = new RoutineWalker { Position = origin }, response = new WitnessResponse(plan, slot),
                    face = new PulseCastActor(), nextAction = Between(.25f, 2.7f)
                };
            }
            witnesses = new[] { Lane(3, -.31f, 4.70f, 7.01f, .91f, 1.65f),
                                Lane(4, 7.34f, -1.54f, 2.42f, .79f, 1.25f) };
        }

        void Advance(float dt)
        {
            sceneTime += dt;
            if (gauge && !control) gauge.parent.position = ProbeShift(sceneTime);
            foreach (var w in witnesses)
            {
                w.face.target = null;
                Observe(w, dt);
                MoveWitness(w, dt);
            }
        }

        public static void Trial(VisitPlan plan, int hz, float limit)
        {
            var now = new ScenarioRoutine();
            var prior = new ScenarioRoutine();
            prior.Start(plan, true);
            now.Start(plan, false);
            float tech = 0, robot = 0;
            for (int i = 1; i <= limit * hz; ++i)
            {
                float dt = 1f / hz;
                prior.Advance(dt);
                now.Advance(dt);
                for (int j = 0; j < 2; ++j)
                {
                    var a = now.witnesses[j];
                    var b = prior.witnesses[j];
                    Require(a.walker.Position == b.walker.Position && a.remaining == b.remaining &&
                            a.turn == b.turn && a.nextAction == b.nextAction, "walk or schedule changed");
                    var t = a.face.target;
                    if (!t) continue;
                    Require(a.remaining > 0, "target during walking");
                    var d = t.position - a.walker.Position;
                    d.y = 0;
                    if (Vector3.Dot(d.normalized, a.walker.Facing) < .94f) continue;
                    if (j == 0) tech += dt;
                    if (t == now.gauge) robot += dt;
                    distinct |= t == now.bayNumber ? 1 : t == now.isolationNotice ? 2 :
                        t == now.hookBoard ? 4 : t == now.drillGuard ? 8 : t == now.cellStatus ? 16 :
                        t == now.gauge ? 32 : 0;
                }
            }
            ++attempts;
            minTech = Math.Min(minTech, tech);
            minRobot = Math.Min(minRobot, robot);
            if (tech > .45f) ++techViews;
            if (robot > .1f) ++robotViews;
            oldReaches += prior.witnesses[0].face.reaches;
            newReaches += now.witnesses[0].face.reaches;
            if (attempts > 24) return;

            // A local interruption gets no new landmark instruction.
            foreach (var w in now.witnesses)
            {
                for (int test = 0; test < 4; test++)
                {
                    w.face.target = null;
                    w.remaining = 1.1f;
                    now.forCare = test == 0;
                    w.face.IsTalking = test == 1;
                    w.face.Activity = test == 2 ? VenueActivity.MakeSpace : VenueActivity.Idle;
                    now.viewer.position = test == 3 ? w.walker.Position + Vector3.up : new Vector3(-1.2f, 1.18f, 1.4f);
                    now.InspectWorkshop(w, .02f);
                    Require(!w.face.target, "unwanted attention");
                    ++stopped;
                }
            }
            var fallback = new ScenarioRoutine();
            fallback.Start(plan, false, true);
            for (int i = 0; i < 9 * hz; ++i) fallback.Advance(1f / hz);
            foreach (var w in fallback.witnesses)
                Require(!w.face.target && w.face.reaches == 0, "missing art");
            var original = now.gauge.position;
            var change = new Vector3(0, -.1f, .24f);
            now.gauge.parent.position += change;
            Require(now.gauge.position == original + change, "gauge detached");
        }

        public static void Report(float shortest)
        {
            Console.WriteLine($"PASS {attempts} visits, shortest opening {shortest:F2} s. " +
                $"Reaches {oldReaches} before and {newReaches} after, {stopped} interruptions.");
            Console.WriteLine($"Technician {techViews}, gauge {robotViews}. " +
                $"Minimum aligned seconds {minTech:F2} and {minRobot:F2}. Landmark bits {distinct}.");
            Require(techViews == attempts && robotViews == attempts && oldReaches >= attempts &&
                    distinct == 63 && newReaches == 0, "incomplete inspection coverage");
        }
    }
}
