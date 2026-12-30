// Force the same seated response used when the witness notices an incident.
// Isolate the arm motion from emergency timing, visibility and diagnosis.
using System;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        static int testedReactions;
        static float maximumRotation, maximumStep;

        static partial void VerifyRest(PulseCastActor[] actors, int[] keep, StreamWriter samples)
        {
            foreach (int k in keep)
            {
                var a = actors[k];
                if (!a.restHands) continue;
                a.room.EmergencyActive = true;
                var lead = new Transform { position = a.Anchor.position + a.Facing * 1.9f + Vector3.up * 1.13f };
                float resting = a.rightHand.position.y, peak = resting;
                var joints = new[] { a.venueLeft.elbow, a.venueRight.elbow, a.leftHand, a.rightHand };
                var last = Array.ConvertAll(joints, t => t.rotation);
                var wrist = a.rightHand.position;
                a.Act(VenueActivity.Startle, 1.25f, lead);
                for (int i = 1; i <= 96; ++i)
                {
                    a.Pose();
                    a.align();
                    peak = Mathf.Max(peak, a.rightHand.position.y);
                    maximumStep = MathF.Max(maximumStep, Vector3.Distance(wrist, a.rightHand.position));
                    wrist = a.rightHand.position;
                    for (int j = 0; j < joints.Length; ++j)
                    {
                        var d = joints[j].rotation * Quaternion.Inverse(last[j]);
                        float angle = 2f * Mathf.Rad2Deg * MathF.Acos(MathF.Min(1f, MathF.Abs(d.w)));
                        Require(float.IsFinite(angle), "Invalid reaction pose.");
                        maximumRotation = MathF.Max(maximumRotation, angle);
                        last[j] = joints[j].rotation;
                    }
                    if (i is 2 or 5 or 8 or 12 or 29 or 73 or 79 or 84 or 93) a.Print(samples, i);
                }
                Require(peak > resting + .13f, $"Seated reaction failed to lift {a.character}’s hand.");
                Require(Mathf.Abs(resting - a.rightHand.position.y) < .014f, "Reaction failed to settle.");
                ++testedReactions;
            }
        }

        static partial void SummarizeRest()
        {
            Require(testedReactions == 13 * 7, "Missing resting guests.");
            Require(maximumStep < .08f && maximumRotation < 25f, "Discontinuity in the seated startle.");
            Console.WriteLine($"Reactions for {testedReactions} resting assignments. Largest wrist step " +
                $"{maximumStep * 1000:F1} mm, largest arm step {maximumRotation:F2} degrees at 60 Hz.");
        }
    }
}
