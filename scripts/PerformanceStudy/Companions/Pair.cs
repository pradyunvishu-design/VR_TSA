// Isolate the two stationary companions. Preserve the production arm, expression,
// head, acknowledgement and gesture code. The fixtures supply neutral driver bones.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        sealed class Walker : MonoBehaviour
        {
            public VenueArmPose ArmPose;
            public VenueArmPose ReadVenueArms(PulseCastActor actor, out Transform item, out VenueArmPose.Load load)
            {
                item = null;
                load = VenueArmPose.Load.Ordinary;
                return ArmPose;
            }
        }

        Walker GalleryWalk, routine = new();
        static int interruptions;
        static float maxStep, largestRelease;
        enum Change { Reply, Nod, Onset, Reduced, End }

        static void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        float Tilt()
        {
            var direction = Bone("Neck").localRotation * Vector3.forward;
            return Mathf.Rad2Deg * Mathf.Atan2(direction.y, direction.z);
        }

        void Step(float sceneTime)
        {
            float before = Tilt();
            float gesture = room.EmergencyActive ? 0f : Gesture(sceneTime);
            routine.ArmPose = new VenueArmPose(0f, false, null, false, gesture);
            Pose();
            float now = Tilt();
            Require(float.IsFinite(now) && MathF.Abs(now) < 14.1f, "Neck exceeded the fitted range");
            maxStep = MathF.Max(maxStep, MathF.Abs(before - now));
        }

        static (PulseCastActor host, PulseCastActor guest) Pair(VisitPlan plan)
        {
            var scene = new PracticeRoom { Visit = plan };
            var host = HostPoint();
            var guest = GuestPoint();
            return (
                new PulseCastActor(scene, plan.cast[CastRoster.FamilyHost], CastRoster.FamilyHost, host, guest - host),
                new PulseCastActor(scene, plan.cast[CastRoster.FamilyGuest], CastRoster.FamilyGuest, guest, host - guest)
            );
        }

        static void Turn(PulseCastActor speaker, PulseCastActor listener)
        {
            speaker.Act(VenueActivity.Talking, 2.2f, listener.Head);
            listener.Act(VenueActivity.Listening, 2.2f, speaker.Head);
        }

        static void Capture(VisitPlan plan, string folder, string mode)
        {
            var (guardian, child) = Pair(plan);
            using var frames = new StreamWriter(Path.Combine(folder,
                $"{mode}-{plan.scenario}-{guardian.character}-{child.character}.tsv"));
            for (int i = 1; i <= 315; ++i)
            {
                if (i == 19) Turn(guardian, child);
                if (i == 166) Turn(child, guardian);
                guardian.Step(i * Time.deltaTime);
                child.Step(i * Time.deltaTime);
                if (i == 1 || i % 15 == 0 || i == 56 || i == 169)
                {
                    guardian.Print(frames, i);
                    child.Print(frames, i);
                }
            }
        }

        static void Interrupt(VisitPlan plan, Change change)
        {
            var (adult, child) = Pair(plan);
            Turn(adult, child);
            for (int i = 1; i <= 56; ++i)
            {
                adult.Step(i * Time.deltaTime);
                child.Step(i * Time.deltaTime);
            }
            Require(adult.Tilt() < -4 && child.Tilt() > 4, "Companions failed to attend in opposite directions");

            foreach (var actor in new[] { adult, child })
            {
                var respondent = new Transform { position = actor.Head.position + actor.Facing * 1.1f
                    + Vector3.Cross(Vector3.up, actor.Facing) * .74f + Vector3.up * .16f };
                switch (change)
                {
                    case Change.Reply:
                        actor.Respond(new Reply("hello", "Yes, I can hear you."), respondent);
                        break;
                    case Change.Nod:
                        actor.Respond(new Reply("", "Nods", ReplyGesture.Nod), respondent);
                        break;
                    case Change.Onset:
                        actor.room.EmergencyActive = true;
                        actor.Act(VenueActivity.Listening, 1.15f, respondent);
                        break;
                    case Change.Reduced:
                        PracticeSession.Instance.reducedMotion = true;
                        break;
                    case Change.End:
                        actor.EndActivity();
                        break;
                }
                float speech = 0, yaw = 0;
                for (int i = 1; i <= 50; ++i)
                {
                    actor.Step((56 + i) * Time.deltaTime);
                    speech = MathF.Max(speech, actor.nearView.weights[talkIndex]);
                    yaw = MathF.Max(yaw, actor.glanceYaw);
                    if (i == 24)
                    {
                        largestRelease = MathF.Max(largestRelease, MathF.Abs(actor.Tilt()));
                        Require(MathF.Abs(actor.Tilt()) < .3f, "Partner tilt persisted during " + change);
                    }
                }
                Require(MathF.Abs(actor.Tilt()) < .01f, "Tilt failed to clear during " + change);
                Require(change == Change.Reply ? speech > 0f : speech == 0f, "Verbal state changed");
                if (change is Change.Reply or Change.Nod or Change.Onset)
                    Require(yaw > 14f && actor.lookAt == respondent, "Failed to attend to responder or event");
                PracticeSession.Instance.reducedMotion = false;
                ++interruptions;
            }
        }

        static void Fixed(VisitPlan plan, bool reduced)
        {
            var (a, b) = Pair(plan);
            PracticeSession.Instance.reducedMotion = reduced;
            Turn(a, b);
            for (int i = 1; i <= 90; ++i)
            {
                a.Step(i * Time.deltaTime);
                b.Step(i * Time.deltaTime);
                Require(a.Tilt() == 0f && b.Tilt() == 0f, "Correction leaked outside a family interaction");
            }
            PracticeSession.Instance.reducedMotion = false;
        }

        static partial void StudyArms(string folder, string mode, ref bool handled);

        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string folder = args[0];
            Import(folder, args);
            bool handled = false;
            StudyArms(folder, args[1], ref handled);
            if (handled) return;
            foreach (int scene in new[] { 0, 1, 4 })
            {
                var seen = new HashSet<string>();
                for (int seed = 180; seed < 2500 && seen.Count < 14; ++seed)
                {
                    var plan = EmergencyDirector.Rehearse(scene, true, seed);
                    var a = plan.cast[CastRoster.FamilyHost];
                    var b = plan.cast[CastRoster.FamilyGuest];
                    Require(a.Adult && b.Child, "Unexpected ages");
                    if (!seen.Add(a.name + "_" + b.name)) continue;
                    Capture(plan, folder, args[1]);
                    if (args[1] == "original") continue;
                    foreach (Change change in Enum.GetValues<Change>()) Interrupt(plan, change);
                    Fixed(plan, true);
                }
                Require(seen.Count == 14, "Missing family combinations");
            }
            foreach (int scene in new[] { 2, 3 }) Fixed(EmergencyDirector.Rehearse(scene, true, 180), false);
            Require(maxStep < 2.5f, "Abrupt neck step");
            Require(interruptions == (args[1] == "original" ? 0 : 420), "Missing interruption samples");
            Console.WriteLine($"{args[1]} covered 42 pairs. {interruptions} interruptions, largest step " +
                $"{maxStep:F3} degrees and largest tilt after 400 ms of release {largestRelease:F3} degrees.");
        }
    }
}
