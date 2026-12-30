// Independent assertions for the post-fit trace. These execute in a tiny managed
// transform fixture. No Unity assemblies, connected audio or live camera required.
using System;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        readonly Quaternion[] previousRotation = new Quaternion[4];
        Vector3 previousProp;
        static float fastestRotation, fastestProp;
        static int checkedPoses;
        static string fastestJoint;

        static void Require(bool ok, string failure)
        {
            if (!ok) throw new InvalidOperationException(failure);
        }

        partial void Inspect(int frame)
        {
            bool activeSeat = room.scenarioId == 0 && seatIndex < 2 ||
                room.scenarioId == 1 && (seatIndex == 0 || seatIndex == 1 || seatIndex == 3);
            if (!activeSeat) return;
            Require(tuckFeet == (room.scenarioId == 0 && seatIndex == 1), "Foot reach leaked to another seat.");
            if (Prop.GetValue(guest) is Transform tool)
            {
                if (frame > 1)
                {
                    float change = Vector3.Distance(tool.position, previousProp);
                    fastestProp = MathF.Max(fastestProp, change);
                    Require(float.IsFinite(change) && change < .065f, $"Prop jumped on {character} at {frame}.");
                }
                previousProp = tool.position;
            }
            Joint(venueLeft.elbow, 0);
            Joint(venueRight.elbow, 1);
            Joint(venueLeft.wrist, 2);
            Joint(venueRight.wrist, 3);
            ++checkedPoses;

            void Joint(Transform target, int index)
            {
                if (frame > 1)
                {
                    var d = target.rotation * Quaternion.Inverse(previousRotation[index]);
                    float degrees = 2f * Mathf.Rad2Deg * MathF.Acos(MathF.Min(1f, MathF.Abs(d.w)));
                    if (degrees > fastestRotation)
                    {
                        fastestRotation = degrees;
                        fastestJoint = $"{character}/{room.scenarioId}/{seatIndex}/{index}/{frame}";
                    }
                    Require(float.IsFinite(degrees), $"Invalid rotation on {character} at {frame}.");
                }
                previousRotation[index] = target.rotation;
            }
        }

        static partial void Verify(string folder, string hand)
        {
            Require(checkedPoses == 7 * 5 * 360, $"Expected all 35 working seats but saw {checkedPoses} poses.");
            Console.WriteLine($"Checked {checkedPoses} frames. Largest 60 Hz hand or elbow rotation " +
                $"{fastestRotation:F2} degrees on {fastestJoint}. Largest prop change {fastestProp * 1000:F1} mm.");
            int tests = 0;
            using var file = new StreamWriter(Path.Combine(folder, hand + "-interrupt.tsv"));
            foreach (var (v, s, task) in new[]
            {
                (0, 0, VenueActivity.Reading), (1, 3, VenueActivity.Reading),
                (0, 1, VenueActivity.Drinking), (1, 0, VenueActivity.Eating)
            })
                for (int kind = 0; kind < 4; ++kind)
                {
                    var room = new PracticeRoom { Visit = EmergencyDirector.Rehearse(v, true, 180) };
                    var seats = VenueSeats.For(v);
                    var who = CastRoster.Seated(v, room.RosterSeed, room.Visit.cast, seats.Length,
                        peerAtSecondCounter: room.Visit.firstCounter)[s];
                    var a = new PulseCastActor(room, who, s, seats[s].seat, seats[s].face);
                    var tool = (Transform)Prop.GetValue(a.guest);
                    a.Act(task, 3.7f);
                    for (int i = 0; i < 90; ++i)
                    {
                        a.Pose();
                        a.align();
                    }
                    Require(a.seatedLift > .995f, "Lift never reached mouth or reading pose.");
                    var at = tool.position;
                    room.Paused = true;
                    a.update();
                    a.align();
                    room.Paused = false;
                    a.accumulated = Time.deltaTime;
                    a.localSeconds += Time.deltaTime;
                    a.align();
                    Require(Vector3.Distance(tool.position, at) < .00001f, "Pose changed while paused or throttled.");
                    a.accumulated = 0f;
                    var view = new Transform { position = a.Head.position + a.Facing + Vector3.up * .15f };
                    switch (kind)
                    {
                        case 0:
                            a.Respond(new Reply("hello", "Good morning."), view);
                            break;
                        case 1:
                            a.Respond(new Reply("", "Nods", ReplyGesture.Nod), view);
                            break;
                        case 2:
                            room.EmergencyActive = true;
                            a.Act(VenueActivity.Listening, 1.25f, view);
                            break;
                        default:
                            PracticeSession.Instance.reducedMotion = true;
                            a.EndActivity();
                            break;
                    }
                    float maxMouth = 0f;
                    for (int i = 1; i <= 150; ++i)
                    {
                        var previous = tool.position;
                        a.Pose();
                        a.align();
                        maxMouth = Mathf.Max(maxMouth, a.nearView.weights[talkIndex]);
                        float step = Vector3.Distance(previous, tool.position);
                        Require(float.IsFinite(step) && step < .070f, $"Interruption teleported {who.name}'s prop.");
                        if (i > 25) Require(a.seatedLift < .001f, "Prop did not lower or repeated mid-reply.");
                        if (i <= 25 && i % 2 == 1) a.Print(file, kind * 150 + i);
                    }
                    Require(kind == 0 ? maxMouth > 0f : maxMouth == 0f, "Nonverbal speech mismatch.");
                    PracticeSession.Instance.reducedMotion = false;
                    a.Act(task, 2.5f);
                    for (int i = 0; i < 70; ++i)
                    {
                        a.Pose();
                        a.align();
                    }
                    Require(a.seatedLift > .99f, "The next scheduled lift failed.");
                    a.venueLeft = default;
                    Require(!a.FitSeatedItem(tool, task), "Missing markers must defer to the original path.");
                    ++tests;
                }
            Console.WriteLine($"Checked {tests} seated interruptions, pause, throttling, recovery and missing marks.");
            Require(fastestRotation < 30f, $"Check wrist rotation on {fastestJoint}");
        }
    }
}
