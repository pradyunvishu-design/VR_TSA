using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        CasePatientAnimation cafeDriver;
        float cafeDepth, cafeWeight;

        // The initial reach and the open hand on the other side stay on their
        // authored clips. Let one hand rest with the moving ribs during the loop.
        partial void SettleCafeHand()
        {
            if (room.scenarioId != 0 || patient.patientId != 0 || !room.EmergencyActive ||
                uniform != Uniform.Everyday || !venueLeft.marker) return;
            if (!cafeDriver)
            {
                cafeDriver = patient.GetComponent<CasePatientAnimation>();
                // Wrist depth in metres, fitted to both everyday mesh levels.
                // Remeasure after garment changes with scripts/CafePosture.
                cafeDepth = character switch
                {
                    "Amara" => .13625f,
                    "Daniel" => .105f,
                    "Ethan" => .11625f,
                    "Evelyn" => .126f,
                    "Marcus" => .1225f,
                    "Olivia" => .130f,
                    "Sofia" => .1225f,
                    _ => 0f
                };
            }
            if (!cafeDriver || !cafeDriver.DrivesVisual || cafeDepth <= 0f) return;

            // PoseTime respects pauses, holds and the speed of the breathing
            // clip. It continues across loop boundaries. Only ease in once.
            float weight;
            switch (cafeDriver.CurrentBeat)
            {
                case CasePatientAnimation.Beat.Distress:
                    weight = cafeWeight = Mathf.SmoothStep(0f, 1f, cafeDriver.PoseTime / .46f);
                    break;
                case CasePatientAnimation.Beat.Relief:
                    weight = cafeWeight * Mathf.SmoothStep(1f, 0f, cafeDriver.PoseTime / .40f);
                    break;
                default:
                    cafeWeight = 0f;
                    return;
            }
            if (weight <= 0f) return;

            var arm = venueLeft;
            Vector3 side = (rightUpperArm.position - arm.upper.position).normalized;
            Vector3 up = (Bone("Neck").position - chest.position).normalized;
            Vector3 front = Vector3.Cross(side, up).normalized;
            if (Vector3.Dot(front, Facing) < 0f) front = -front;
            if (front.sqrMagnitude < .5f) return;

            // Leave the sternum visible and the collar clear. The blue jacket
            // needs extra room for its sleeve beside the body.
            bool jacket = character == "Evelyn";
            Vector3 rest = chest.position + front * cafeDepth +
                (up * .040f - side * (jacket ? .124f : .108f)) * standingHeight;
            Vector3 wrist = arm.wrist.position;
            // The two longest reaches start slightly lower to keep a seated
            // sightline open. A deeper dip catches the other customers' tops.
            float drop = character is "Ethan" or "Marcus" ? .12f : 0f;
            Vector3 goal = Vector3.Lerp(wrist, rest, weight) -
                (side * .25f + front * .065f + up * drop) * (weight * (1f - weight));
            Vector3 pole = Vector3.ProjectOnPlane(arm.elbow.position - arm.upper.position,
                wrist - arm.upper.position).normalized;
            Vector3 hint = Vector3.Lerp(pole, -up - side * (jacket ? .96f : .50f) + front * .18f, weight);
            var palm = Quaternion.LookRotation(side + up * (jacket ? .84f : .95f) + front * .12f,
                -front + side * .30f - up * .17f) * arm.align;
            Quaternion grip = Quaternion.Slerp(arm.wrist.rotation, palm, weight);
            Reach(arm.upper, arm.elbow, arm.wrist, goal, hint, 1f);
            arm.wrist.rotation = grip;
        }
    }
}
