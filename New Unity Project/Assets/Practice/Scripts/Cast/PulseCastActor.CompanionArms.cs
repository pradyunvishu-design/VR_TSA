using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        // Signed so a turn can lift only one hand, even if a partner interrupts.
        float companionLift;

        partial void PlaceCompanionArms(float dt, Vector3 front, float splay, ref bool placed)
        {
            if (Slot != CastRoster.FamilyHost && Slot != CastRoster.FamilyGuest) return;
            if (!room || !routine || patient || heldItem || armPose.Carry || armPose.Support ||
                armPose.Reach.HasValue || Mathf.Abs(armPose.Swing) > .0001f ||
                activity is not (VenueActivity.Idle or VenueActivity.Talking or VenueActivity.Listening))
            {
                companionLift = 0f;
                return;
            }

            int partner = Slot == CastRoster.FamilyHost ? CastRoster.FamilyGuest : CastRoster.FamilyHost;
            var peer = room.CastStage ? room.CastStage.BySlot(partner) : null;
            // Preserve an assigned answer to the responder or a witness calling out.
            if (!peer || (activity == VenueActivity.Talking && interest != peer.Head))
            {
                companionLift = 0f;
                return;
            }

            placed = true;
            float goal = 0f;
            bool reduced = SpeechReduced;
            if (!room.EmergencyActive && !reduced && activity == VenueActivity.Talking &&
                lookAt == peer.Head && localSeconds < glanceUntil && localSeconds < activityEnd)
            {
                // Phase and turn start vary side and timing without advancing any case RNG.
                float style = Mathf.Sin(phase + activityStart * 1.31f);
                float t = localSeconds - activityStart - (.11f + .08f * style);
                float lift = Ease(t / .40f) * Ease((1.23f + style * .18f - t) / .64f);
                lift *= Ease((activityEnd - localSeconds) / .42f) * (.88f + .10f * style);
                goal = style > .07f ? -lift : lift;
            }
            companionLift = Mathf.MoveTowards(companionLift, goal, dt * 3.1f);
            Shape(venueLeft, -1f);
            Shape(venueRight, 1f);

            void Shape(VenueArm arm, float sign)
            {
                arm.Restore();
                Vector3 outward = acrossBody * sign;
                float lift = Mathf.Max(0f, companionLift * sign);
                float drift = reduced ? 0f : .017f * Mathf.Sin(1.73f * localSeconds + phase + sign);
                // Keep the measured sleeve width. Let the elbow sit just behind the
                // shoulder at rest, then lead a short, open-handed conversational beat.
                Vector3 upper = Vector3.down + outward * splay + front * (-.078f + .29f * lift + drift);
                Vector3 lower = Vector3.down * (1f - 1.11f * lift) + front * (.29f + .78f * lift + drift)
                    + outward * (.015f - .235f * lift);
                Aim(arm.upper, arm.elbow, upper, 1f);
                Aim(arm.elbow, arm.wrist, lower, 1f);
                var fingers = lower - outward * .19f - front * (.115f * (1f - lift)) - Vector3.up * .12f;
                var normal = -outward + Vector3.up * (.04f + .87f * lift);
                arm.wrist.rotation = Quaternion.LookRotation(fingers, normal) * arm.align;
            }
        }
    }
}
