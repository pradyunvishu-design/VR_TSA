using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor : ITrailDisplay
    {
        // Shoulder clearance and fingertip reach in metres. Measured on the
        // winter outfits and both mesh levels by scripts/TrailGrip.
        Vector3 ITrailDisplay.LayerOffset(bool drape, Vector3 outward)
        {
            var (coat, tip) = character switch
            {
                "Amara"  => (.1210f, .0604f),
                "Daniel" => (.1099f, .0623f),
                "Ethan"  => (.1201f, .0665f),
                "Evelyn" => (.1185f, .0567f),
                "Marcus" => (.1305f, .0666f),
                "Olivia" => (.1156f, .0584f),
                "Sofia"  => (.1159f, .0569f),
                _ => (0f, 0f)
            };
            if (coat == 0f) return default;
            if (drape)
            {
                var shoulder = Bone("UpperArm_L");
                var neck = Bone("Neck");
                if (!rightUpperArm || !shoulder || !neck || !torsoSocket) return default;
                var across = rightUpperArm.position - shoulder.position;
                var side = Vector3.ProjectOnPlane(across, Vector3.up).normalized;
                var rise = neck.position - torsoSocket.position;
                return side * (across.magnitude * .35f) + rise * .64f + outward * coat;
            }
            if (!wristSocket || !leftHand) return default;
            var hand = wristSocket.position - leftHand.position;
            float bend = Mathf.Clamp(.68f * hand.magnitude - Vector3.Dot(hand, outward), 0f, .02f);
            return outward * (tip - .6f * bend);
        }
    }
}
