// The paired role uses the production venue solver, activity overlays and rig marks.
// Isolate the two actors after initial scheduling. No NavMesh or unrelated crowd draws.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        float nextAction;
        Vector3 lastLeft, lastRight;
        static float maxPalmStep;
        static System.Random crowd;
        static float Between(float a, float b) => Mathf.Lerp(a, b, (float)crowd.NextDouble());

        static void Schedule(VisitPlan plan, PulseCastActor host, PulseCastActor guest)
        {
            crowd = new System.Random(plan.crowdSeed);
            // SetUpPublicArea draws speed, dwell and phase, plus heading and
            // route progress for the four walkers. DressCast shuffles five shirts.
            for (int role = 0; role < 7; ++role)
            {
                for (int i = 0; i < 3; ++i) crowd.NextDouble();
                if (role is 0 or 1 or 4 or 5) { crowd.Next(2); crowd.NextDouble(); }
            }
            for (int i = 4; i > 0; --i) crowd.Next(i + 1);
            for (int slot = CastRoster.FirstWitness; slot < CastRoster.FirstWitness + 9; ++slot)
            {
                _ = Between(.12f, .47f);
                float start = Between(.25f, 2.7f);
                if (slot == host.Slot) host.nextAction = start;
                if (slot == guest.Slot) guest.nextAction = start;
            }
        }

        void Advance(PulseCastActor friend, float sceneTime)
        {
            if (sceneTime < nextAction || IsTalking) return;
            // The stationary-chat branch of ScenarioRoutine.Observe.
            bool talk = (Slot == CastRoster.FamilyHost) == (Mathf.Sin(sceneTime * .92f) > 0f);
            Act(talk ? VenueActivity.Talking : VenueActivity.Listening, Between(1.3f, 2.5f), friend.Head);
            nextAction = sceneTime + Between(2.85f, 4.25f);
        }

        float Projection(VenueArm arm)
        {
            float length = Vector3.Distance(arm.upper.position, arm.elbow.position)
                + Vector3.Distance(arm.elbow.position, arm.wrist.position) + arm.span;
            return Vector3.Dot(arm.Palm - arm.upper.position, Facing) / length;
        }

        void Measure(StreamWriter file, int frame)
        {
            if (frame > 1)
            {
                maxPalmStep = MathF.Max(maxPalmStep, Vector3.Distance(venueLeft.Palm, lastLeft));
                maxPalmStep = MathF.Max(maxPalmStep, Vector3.Distance(venueRight.Palm, lastRight));
            }
            lastLeft = venueLeft.Palm;
            lastRight = venueRight.Palm;
            var plan = room.Visit;
            file.Write($"{plan.scenario} {plan.seed} {(plan.certification ? 1 : 0)} {frame} {Slot} {character} {activity} {activityWeight:F5}");
            Joint(venueLeft);
            Joint(venueRight);
            file.WriteLine();

            void Joint(VenueArm arm)
            {
                var a = arm.elbow.position - arm.upper.position;
                var b = arm.wrist.position - arm.elbow.position;
                float elbow = MathF.Acos(Math.Clamp(Vector3.Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
                float length = (a + b).magnitude / (a.magnitude + b.magnitude);
                file.Write($" {elbow:F3} {length:F6} {Projection(arm):F6}");
            }
        }

        static void Cycle(VisitPlan plan, string folder, string tag, StreamWriter log, bool sample = false)
        {
            var (host, guest) = Pair(plan);
            Schedule(plan, host, guest);
            string label = sample ? "sample" : plan.certification ? "exam" : "training";
            using var frames = new StreamWriter(Path.Combine(folder, $"{tag}-{label}-{plan.scenario}-{plan.seed}.tsv"));
            float clock = 0f;
            int stop = sample ? 315 : (int)(plan.openingSeconds * 60);
            for (int i = 1; i <= stop; ++i)
            {
                clock += Time.deltaTime;
                if (sample)
                {
                    // Repeat the three formerly published, deliberately timed turns.
                    if (i == 19) Turn(host, guest);
                    if (i == 166) Turn(guest, host);
                }
                else
                {
                    host.Advance(guest, clock);
                    guest.Advance(host, clock);
                }
                host.Step(clock);
                guest.Step(clock);
                Require(host.companionArms == (tag != "legacy") && guest.companionArms == host.companionArms,
                    "Unexpected source of paired arm poses");
                if (!sample) { host.Measure(log, i); guest.Measure(log, i); }
                bool detail = sample || (plan.scenario == 4 && plan.seed == 190);
                if (i != 1 && i % (detail ? 5 : 30) != 0) continue;
                host.Print(frames, i);
                guest.Print(frames, i);
            }
        }

        enum Cue { SpokenReply, Nod, Onset, End, Reduced, Answer, Call, MakeSpace, Startle }

        static void InterruptArm(VisitPlan plan, bool hostSpeaks, Cue cue)
        {
            var (host, guest) = Pair(plan);
            var speaker = hostSpeaks ? host : guest;
            Turn(speaker, hostSpeaks ? guest : host);
            for (int i = 1; i <= 36; ++i) speaker.Step(i * Time.deltaTime);
            Require(speaker.companionArms && speaker.Furthest() > .36f, "No gesture to interrupt");
            var viewer = new Transform { position = speaker.Head.position + speaker.Facing * 1.1f
                + Vector3.Cross(Vector3.up, speaker.Facing) * .74f + Vector3.up * .16f };
            bool duty = cue >= Cue.Answer;
            switch (cue)
            {
                case Cue.SpokenReply:
                    speaker.Respond(new Reply("hello", "Yes, I can hear you."), viewer);
                    break;
                case Cue.Nod:
                    speaker.Respond(new Reply("", "Nods", ReplyGesture.Nod), viewer);
                    break;
                case Cue.End:
                    speaker.EndActivity();
                    break;
                case Cue.Reduced:
                    PracticeSession.Instance.reducedMotion = true;
                    break;
                default:
                    speaker.room.EmergencyActive = true;
                    speaker.Act(cue switch
                    {
                        Cue.Answer => VenueActivity.Talking, Cue.Call => VenueActivity.Phone,
                        Cue.MakeSpace => VenueActivity.MakeSpace, Cue.Startle => VenueActivity.Startle,
                        _ => VenueActivity.Listening
                    }, 1.15f, viewer);
                    break;
            }
            float speech = 0f;
            for (int i = 1; i <= 30; ++i)
            {
                speaker.Step((36 + i) * Time.deltaTime);
                Require(speaker.companionArms == !duty, "Wrong arm layer after " + cue);
                if (!duty && i >= 22) Require(speaker.Furthest() < .19f, "Lingering gesture after " + cue);
                speech = MathF.Max(speech, speaker.nearView.weights[talkIndex]);
            }
            if (cue != Cue.End && cue != Cue.Reduced)
                Require(speaker.lookAt == viewer && speaker.glanceYaw > 14f, "Lost focus after " + cue);
            Require(cue == Cue.SpokenReply ? speech > 0f : speech == 0f, "Changed speech state");
            PracticeSession.Instance.reducedMotion = false;
            ++interruptions;

            // Also exercise the guard independently of the walker or a real prop.
            foreach (var pose in new[] { new VenueArmPose(0f, true, null, false, 0f),
                new VenueArmPose(0f, false, Vector3.forward, false, 0f),
                new VenueArmPose(0f, false, null, true, 0f),
                new VenueArmPose(.3f, false, null, false, 0f) })
            {
                speaker.activity = VenueActivity.Idle;
                speaker.armPose = pose;
                bool placed = false;
                speaker.PlaceCompanionArms(Time.deltaTime, speaker.Facing, .39f, ref placed);
                Require(!placed, "A moving or loaded pose was overwritten");
            }
        }

        float Furthest() => Mathf.Max(Projection(venueLeft), Projection(venueRight));

        static partial void StudyArms(string folder, string mode, ref bool handled)
        {
            handled = true;
            using var log = new StreamWriter(Path.Combine(folder, mode + ".txt"));
            foreach (var (scene, seed) in new (int, int)[] { (0, 206), (1, 188), (4, 190) })
                Cycle(EmergencyDirector.Rehearse(scene, true, seed), folder, mode, log, true);
            int visits = 0;
            for (int scene = 0; scene < 5; ++scene)
            foreach (bool cert in new[] { true, false })
            {
                var seen = new HashSet<string>();
                int required = CastRoster.PublicVenue(scene) ? 14 : 7;
                for (int seed = 180; seed < 2500 && seen.Count < required; ++seed)
                {
                    var plan = EmergencyDirector.Rehearse(scene, cert, seed);
                    var a = plan.cast[CastRoster.FamilyHost];
                    var b = plan.cast[CastRoster.FamilyGuest];
                    if (!seen.Add(a.name + (required == 14 ? b.name : ""))) continue;
                    Cycle(plan, folder, mode, log);
                    ++visits;
                    if (mode == "legacy") continue;
                    foreach (Cue cue in Enum.GetValues<Cue>())
                    {
                        InterruptArm(plan, true, cue);
                        InterruptArm(plan, false, cue);
                    }
                }
                Require(seen.Count == required, "Missing companion assignments");
            }
            Require(visits == 112 && interruptions == (mode == "legacy" ? 0 : 2016), "Incomplete cycle coverage");
            Require(mode == "legacy" || maxPalmStep < .04f, "Unexpected palm jump");
            Console.WriteLine($"{mode}: {visits} isolated opening intervals and {interruptions} interruption checks.");
            Console.WriteLine($"Largest step per palm at 60 Hz: {maxPalmStep * 1000f:F2} mm.");
        }
    }
}
