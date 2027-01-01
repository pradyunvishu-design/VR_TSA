// Offline transform fixture. These are world metres, with one row per visual update.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace First180.Practice
{
    enum Uniform { Everyday, Cafe, Work, Cold }
    public sealed partial class ScenarioRoutine : MonoBehaviour
    {
        internal Transform viewer;
        internal readonly StepRoom room = new();

        internal sealed class Witness
        {
            public bool face;
            public float lastStep;
            public RoutineWalker walker;
        }
    }

    sealed class StepRoom
    {
        public int scenarioId;
        public bool Suspended;
        public Vector3 heel;
        public int frame = -1;
        public void EmitLocalCue(string key, Vector3 point)
        {
            if (key != "footstep" || frame == Time.frameCount || Mathf.Abs(point.y) > .00003f)
                throw new InvalidDataException("Unexpected, duplicate or elevated step");
            frame = Time.frameCount;
            heel = point;
        }
    }

    public sealed partial class PulseCastActor
    {
        // The two optional hooks are the only entry points into the production partial.
        partial void CaptureFeet();
        partial void FitFeet(float dt);
        readonly string character, source;
        readonly float standingHeight;
        readonly Transform Anchor = new();
        readonly RoutineWalker walker;
        readonly Dictionary<string, Transform> driver, rig;
        readonly JointLink[] links;
        readonly Uniform uniform;
        bool withdrawn, seated;
        bool mirrored;
        (bool Infant, string name) Member => (character == "Isla", character);
        Vector3 Facing => walker.Facing;
        VenueArmPose armPose => withdrawn ? default : walker.ArmPose;
        Transform Bone(string name) => rig[name];
        Transform LeftHand => Bone("Hand_L");
        Transform RightHand => Bone("Hand_R");

        static readonly Dictionary<string, Dictionary<string, Transform>> poses = new();
        static readonly string[] keys = { "Thigh_L","Shin_L","Foot_L","Thigh_R","Shin_R","Foot_R",
            "Hips","Spine","Chest","Hand_L","Hand_R","AssessmentTarget" };
        readonly ScenarioRoutine routine = new();
        static string take;
        static StreamWriter steps, contacts;
        static void Require(bool pass, string message)
        {
            if (!pass) throw new InvalidDataException(message);
        }

        static void Load()
        {
            foreach (var line in File.ReadLines("rig.tsv"))
            {
                var v = line.Split('\t');
                if (!poses.TryGetValue(v[0], out var row))
                    poses.Add(v[0], row = new() { ["floor"] = new() });
                var t = new Transform { name = v[1], parent = row[v[2]] };
                float F(int i) => float.Parse(v[i]);
                t.SetPositionAndRotation(new(F(3),F(4),F(5)), new(F(6),F(7),F(8),F(9)));
                row[v[1]] = t;
            }
        }

        Vector3 Parity(Vector3 v) => mirrored ? new Vector3(-v.x,v.y,v.z) : v;
        Quaternion Parity(Quaternion q) => mirrored ? new Quaternion(q.x,-q.y,-q.z,q.w) : q;
        Dictionary<string, Transform> Copy(string which)
        {
            var d = new Dictionary<string, Transform> { ["floor"] = Anchor };
            foreach (var (k,t) in poses[which])
            {
                if (k == "floor") continue;
                var b = new Transform { name = k, parent = d[t.parent.name ?? "floor"],
                    localPosition = Parity(t.localPosition), localRotation = Parity(t.localRotation) };
                d[k] = b;
                Anchor.parts.Add(b);
            }
            return d;
        }

        PulseCastActor(string[] row)
        {
            character = row[0];
            standingHeight = float.Parse(row[1]);
            source = row[2];
            uniform = Enum.Parse<Uniform>(row[8]);
            mirrored = row[9] == "mirror";
            bool direct = source == "Gallery";
            driver = Copy(direct ? character : source);
            walker = new RoutineWalker(Anchor, Anchor);
            walker.FitBody(standingHeight);
            rig = direct ? driver : Copy(character);
            links = rig.Where(k => k.Key != "floor" && driver.ContainsKey(k.Key)).Select(k =>
            {
                var d = driver[k.Key];
                var bind = new Pose { position = d.localPosition,
                    rotation = direct ? Quaternion.identity : d.localRotation };
                return new JointLink(direct ? null : d, k.Value, bind, k.Key == "Hips" || k.Key == "Root");
            }).ToArray();
            CaptureFeet();
        }

        // One unobstructed counter and cross-aisle path. The nested Start, Advance
        // and Pose methods are extracted from the live ScenarioRoutine.Errand.
        Errand Counter()
        {
            var job = new Errand {
                actor = Anchor, prop = new(), walker = walker, support = false, startDelay = 0f, halfHeight = .06f,
                pickup = Parity(new Vector3(-4.35f,0,4.73f)), item = Parity(new Vector3(-4.12f,1.204f,5.10f)),
                path = new[] { new Vector3(-4.35f,0,2.48f), new(-4.35f,0,-1.62f),
                    new(.75f,0,-1.62f), new(.75f,0,.75f) }.Select(v => Parity(v)).ToArray()
            };
            job.mark = job.path[^1];
            job.SetStart(Parity(new Vector3(-6.45f,0,4.28f)));
            job.Start();
            return job;
        }

        void IdleClip(int i, int fps)
        {
            float frame = i * 30f / fps;
            int index = (int)frame;
            float fraction = frame - index;
            var clip = poses["driver_" + (index % 111 + 1)];
            var next = poses["driver_" + ((index + 1) % 111 + 1)];
            foreach (var (k,t) in driver)
            {
                if (k == "floor" || !clip.TryGetValue(k,out var b)) continue;
                t.localPosition = Parity(Vector3.Lerp(b.localPosition, next[k].localPosition, fraction));
                t.localRotation = Parity(Quaternion.Slerp(b.localRotation, next[k].localRotation, fraction));
            }
        }

        void Turn(int frame, int fps, float speed, float dt)
        {
            if (frame < 2*fps) walker.Walk(Vector3.back*20,speed,dt);
            else if (frame < 3*fps) walker.Rest(dt);
            else if (frame < 4*fps) { walker.Face(Vector3.forward,dt); walker.Rest(dt); }
            else if (frame < 6*fps) walker.Walk(Vector3.forward*20,speed,dt);
            else if (frame < 7*fps) walker.Walk(Parity(Vector3.right)*20 + Anchor.position,speed,dt);
            else walker.Rest(dt);
        }

        // The player briefly crosses the aisle after the first short step,
        // leaves, then blocks it long enough for the gallery visitor to reverse.
        bool reversed;
        void Gallery(GalleryWalkPlan plan, float time, float dt)
        {
            var stop = plan.Destination;
            var goal = new Vector3(stop.x,0,stop.z);
            var leg = goal - walker.Position;
            if (leg.sqrMagnitude < .00015f) { plan.Arrive(); walker.Rest(dt); return; }
            bool ahead = (time >= .3f && time < .56f) || (time >= 1.8f && time < 4.05f);
            var player = walker.Position + leg.normalized * (ahead ? .3f : -.3f);
            bool blocked = GalleryVisits.Crossing(walker.Position.x, walker.Position.z, stop, player.x, player.z);
            Require(blocked == ahead, "trigger direction");
            float speed = plan.Step(dt, blocked, Vector3.Dot(leg.normalized, walker.Facing) >= .87f);
            reversed |= plan.Reversed;
            if (speed <= 0)
            {
                walker.Rest(dt);
                if (plan.Browsing) walker.Face(-walker.Position.normalized,dt);
                else if (!blocked) walker.Face(leg,dt);
            }
            else if (walker.Walk(goal,speed,dt)) plan.Arrive();
        }

        void Route(BinaryWriter output, string route, int fps, float speed, bool fit)
        {
            float dt = 1f/fps;
            var job = route == "counter" ? Counter() : null;
            var tour = route == "gallery" ? new GalleryWalkPlan(0,180) : null;
            if (tour != null)
            {
                var first = GalleryVisits.Lanes[0][0];
                Anchor.position = new Vector3(first.x,0,first.z);
                walker.Face(new Vector3(tour.Destination.x,0,tour.Destination.z) - Anchor.position,1f);
                ClearStep(Anchor.position,Quaternion.LookRotation(Facing));
            }
            int frames = fps * (job == null ? 8 : 16);
            int serialSeen = 0;
            bool direct = source == "Gallery";
            float previousTick = 0f;
            var room = routine.room;
            room.scenarioId = source switch
            {
                "Gallery" => -1, "PracticeBoy" => 4, "DiningMan" => 1,
                "PracticeWorkshopMan" => 3, "PracticeGirl" => 2, _ => 0
            };
            foreach (string key in keys) Require(rig.ContainsKey(key), key);
            for (int i = 0; i < frames; i++)
            {
                Time.frameCount++;
                Require(!TryFootfall(out _,out _,out _,out _,out _), "stale print");
                walker.Restore();
                if (job != null) { IdleClip(i,fps); job.Advance(dt); }
                else if (tour != null) Gallery(tour,i*dt,dt);
                else if (route == "turn") Turn(i,fps,speed,dt);
                else if (route == "flat") walker.Walk(Vector3.back*20,speed,dt);
                else throw new InvalidDataException(route);

                if (direct) foreach (var link in links) link.Apply();
                if (job != null) job.Pose();
                else
                {
                    bool carrying = speed == 1.39f;
                    walker.Pose(carrying,null,carrying,carrying ? 0f : .35f);
                }
                if (!direct) foreach (var link in links) link.Apply();
                var grip = Grip(this, true);
                if (fit) FitFeet(dt);
                bool strike = room.frame == Time.frameCount;
                if (strike) Require(fit && !direct && (route != "turn" || i < 2*fps ||
                    i >= 4*fps && i < 7*fps), "cue outside walking period");
                bool old = !direct && walker.Distance - previousTick >= standingHeight * .39f;
                if (old) previousTick = walker.Distance;
                if (fit && (strike || old))
                {
                    var at = Parity(room.heel);
                    contacts.WriteLine($"{take}\t{i}\t{(old?1:0)}\t{(strike?1:0)}\t{at.x:R}\t{at.z:R}\t{(stance == leftFoot ? 0 : 1)}");
                }
                Require(grip == Grip(this, true), "changed carry point");
                job?.AlignGrip(this);

                if (TryFootfall(out var serial,out var mark,out var dir,out var left,out var length))
                {
                    Require(fit && uniform == Uniform.Cold && serial == ++serialSeen, "print lifecycle");
                    Require(Mathf.Abs(mark.y) < .0001f && Mathf.Abs(dir.y) < .0001f &&
                        Mathf.Abs(dir.magnitude - 1f) < .0001f && length > .15f && length < .32f, "footprint");
                    Require(route != "turn" || i < 2*fps || i >= 4*fps && i < 7*fps, "paused print");
                    if (!mirrored && fps == 60)
                        steps.WriteLine($"{character}\t{route}\t{fps}\t{i}\t{serial}\t{(left?1:0)}\t" +
                            $"{mark.x:R}\t{mark.y:R}\t{mark.z:R}\t{dir.x:R}\t{dir.y:R}\t{dir.z:R}\t{length:F3}");
                }
                void V(Vector3 p) { output.Write(p.x); output.Write(p.y); output.Write(p.z); }
                void Q(Quaternion r) { output.Write(r.x); output.Write(r.y); output.Write(r.z); output.Write(r.w); }
                output.Write(walker.Distance);
                output.Write(job?.Collected == true ? 1f : 0f);
                V(Parity(Anchor.position));
                V(Parity(Facing));
                foreach (string k in keys)
                {
                    var t = Bone(k);
                    V(Parity(t.position));
                    Q(Parity(t.rotation));
                }
            }
            if (tour != null) Require(reversed, "visitor did not reverse");
            if (job != null)
            {
                Require(job.Ready && job.Collected, "missed timed pickup");
                job.Interrupt();
                job.Release(.4f);
                Require(Anchor.position == job.mark && !walker.ArmPose.Valid, "clinical handoff");
            }
            if (fit && uniform == Uniform.Cold && fps == 60) Require(serialSeen >= 5, "too few steps");
        }

        void Profile()
        {
            const int samples = 12000;
            const float dt = 1f/60;
            walker.Pose(true, null, true);
            void Tick()
            {
                Time.frameCount++;
                Anchor.position += Facing * dt;
                FitFeet(dt);
            }
            for (int i = 0; i < 6000; i++) Tick();
            long start = GC.GetAllocatedBytesForCurrentThread();
            long time = Stopwatch.GetTimestamp();
            for (int i = 0; i < samples; i++) Tick();
            long elapsed = Stopwatch.GetTimestamp() - time;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Require(bytes == 0, "warm frame allocation");
            Console.WriteLine($"Managed fixture, {character}, {samples} moving frames, {bytes} B, " +
                $"{elapsed * 1e6 / samples / Stopwatch.Frequency:F2} us per frame");
        }

        void Guard()
        {
            const float dt = 1f/60;
            walker.Walk(Vector3.back*20,1.16f,dt);
            walker.Pose(false);
            foreach (var link in links) link.Apply();
            var original = keys.Select(k => Bone(k).rotation).ToArray();
            void Unchanged()
            {
                FitFeet(dt);
                for (int i=0;i<keys.Length;i++)
                    Require(Quaternion.Angle(original[i], Bone(keys[i]).rotation) < .08f, "pose guard");
            }
            withdrawn = true; Unchanged(); withdrawn = false;
            seated = true; Unchanged(); seated = false;
            var room = routine.room;
            room.Suspended = true;
            routine.SoundStep(Vector3.zero);
            room.Suspended = false;
            routine.viewer = new Transform();
            routine.SoundStep(Vector3.forward * 8f);
            Require(room.frame < 0, "seated, withdrawn, paused or distant cue");

            // A discontinuous placement cannot drag an old world-space pin.
            Anchor.position += Vector3.forward * 9f;
            FitFeet(dt);
            Require(!walking && !TryFootfall(out _,out _,out _,out _,out _), "warp");
            Require(room.frame < 0, "warp cue");
            foreach (var f in new[] { leftFoot,rightFoot })
                Require(Vector3.Distance(f.mark, Anchor.position + Quaternion.LookRotation(Facing)*f.rest) < .004f,
                    "stale mark");
            routine.SoundStep(Vector3.forward * 7.99f);
            Require(room.frame == Time.frameCount, "nearby cue missing");

            // Feed the same real walker into the distance branch first mounted,
            // then unmounted, then stationary after its first fallback cue.
            Time.frameCount++;
            routine.viewer = null;
            var witness = new ScenarioRoutine.Witness { face = true, walker = walker };
            walker.Walk(Anchor.position + Facing * 4f, 1f, 1f);
            routine.Fallback(witness);
            Require(room.frame != Time.frameCount, "mounted witness emitted distance cue");
            witness.face = false;
            routine.Fallback(witness);
            Require(room.frame == Time.frameCount, "missing fallback");
            Time.frameCount++;
            routine.Fallback(witness);
            Require(room.frame != Time.frameCount, "repeat fallback cue");
        }

        static void Main()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Load();
            using var log = new StreamWriter("steps.tsv");
            using var heelLog = new StreamWriter("contacts.tsv");
            contacts = heelLog;
            steps = log;
            steps.WriteLine("name\troute\tfps\tframe\tserial\tleft\tx\ty\tz\tdx\tdy\tdz\tlength");
            var seen = new HashSet<string>();
            foreach (var line in File.ReadLines("cases.tsv"))
            {
                var s = line.Split('\t');
                take = s[6];
                var actor = new PulseCastActor(s);
                using var bin = new BinaryWriter(File.Create(s[6]));
                actor.Route(bin,s[3],int.Parse(s[4]),float.Parse(s[5]),s[7] == "after");
                if (seen.Add(s[0])) new PulseCastActor(s).Guard();
                if (s[2] == "PracticeBoy" && s[3] == "flat" && s[4] == "60" && s[7] == "after"
                    && !actor.mirrored && s[0] is "Amara" or "Noah")
                    new PulseCastActor(s).Profile();
            }
        }
    }
}
