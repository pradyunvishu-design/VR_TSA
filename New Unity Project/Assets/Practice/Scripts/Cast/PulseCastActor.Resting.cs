using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        bool restHands;

        // Only plain seated visitors opt in. No gallery guests, children,
        // patients, seated conversations or accessory holders use this pose.
        internal void RestHands() =>
            restHands = seated && !patient && Member.Adult && venueLeft.upper && venueRight.upper;

        // Build the initial pose here so the existing reaction layers remain free
        // to lift the hands after a guest notices an incident.
        bool PoseRestingHands(Vector3 right, float reaction = 0f)
        {
            if (!restHands) return false;
            // Re-solve against the same six-degree chest recoil as the standing guest.
            if (reaction > 0f)
            {
                var lean = Vector3.Cross(Vector3.up, Facing);
                chest.rotation = Quaternion.AngleAxis(-6f * reaction, lean) * chest.rotation;
            }

            // Metres from the thigh axis to the support point at each palm.
            // Measured independently on the two mesh levels and both hands.
            var depth = character switch
            {
                "Amara" => new Vector2(.1275f, .130f),
                "Daniel" => new Vector2(.121f, .118f),
                "Ethan" => new Vector2(.1265f, .129f),
                "Evelyn" => new Vector2(.1248f, .123f),
                "Marcus" => new Vector2(.126f, .130f),
                "Olivia" => new Vector2(.115f, .117f),
                _ => new Vector2(.120f, .119f)
            };
            // Leave room for Evelyn’s padded cuff and keep the longest hand
            // short of the round espresso table even in the closest seat.
            float cuff = character != "Evelyn" ? .022f :
                uniform == Uniform.Cold ? .044f : .022f + reaction * .018f;
            float reach = character == "Marcus" ? .57f : .63f;
            Support(venueLeft, -right, Bone("Thigh_L"), Bone("Shin_L"), .60f, depth.x, cuff);
            Support(venueRight, right, Bone("Thigh_R"), Bone("Shin_R"), reach, depth.y, .022f);
            return true;

            void Support(VenueArm arm, Vector3 side, Transform thigh, Transform knee,
                float fraction, float offset, float width)
            {
                Vector3 along = (knee.position - thigh.position).normalized;
                Vector3 normal = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
                Vector3 palm = Vector3.Lerp(thigh.position, knee.position, fraction) + side * width + normal * offset;
                var fingers = along * .68f - side * .72f - normal * .13f;
                var inward = -normal - side * .24f;
                if (reaction > 0f && arm.upper == rightUpperArm)
                {
                    var up = Vector3.up;
                    var chestHold = chest.position + right * .143f + Facing * .253f + up * .103f;
                    palm = Vector3.Lerp(palm, chestHold, reaction) +
                        (right * .048f + up * .061f) * Mathf.Sin(reaction * Mathf.PI);
                    // Pull back briefly so the fingers clear the round café tables.
                    if (room.scenarioId == 0)
                    {
                        float clear = Mathf.Sin(Mathf.PI * Mathf.Clamp01(reaction / .60f));
                        palm += (right * .068f - Facing * .091f) * clear;
                    }
                    var from = Quaternion.LookRotation(fingers, inward);
                    var to = Quaternion.LookRotation(up * .82f - right * .47f + Facing * .31f, -right - Facing * .12f);
                    var turn = Quaternion.Slerp(from, to, reaction);
                    fingers = turn * Vector3.forward;
                    inward = turn * Vector3.up;
                }
                arm.Restore();
                SeatPalm(arm, palm, fingers, inward, side * 1.26f - Vector3.up + Facing * .24f, float.NegativeInfinity);
            }
        }
    }
}
