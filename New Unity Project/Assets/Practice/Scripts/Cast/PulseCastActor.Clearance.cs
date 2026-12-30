using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        // Resolve the final authored or activity pose before fitting clinical
        // sockets and props. The next pose starts from the driver again.
        void ClearTorso()
        {
            var leftUpper = Bone("UpperArm_L");
            Vector3 origin = hips.position;
            Vector3 side = (rightUpperArm.position - leftUpper.position).normalized;
            Vector3 up = (Bone("Neck").position - origin).normalized;
            Vector3 front = Vector3.Cross(side, up).normalized;
            if (Vector3.Dot(front, Facing) < 0f) front = -front;
            float depth = uniform == Uniform.Cold ? PalmClearance.Insulated : PalmClearance.Standard;

            ClearHand(leftUpper, Bone("Forearm_L"), leftHand, Bone("ColdHandTarget"));
            // The workshop cover follows its own forearm pose. A hidden hand must
            // never push the dressing away from its support or treatment sockets.
            if (!(room.scenarioId == 3 && patient && patient.patientId == 0 && room.EmergencyActive))
                ClearHand(rightUpperArm, rightForearm, rightHand, Bone("GripTarget_R"));

            void ClearHand(Transform upper, Transform elbow, Transform hand, Transform marker)
            {
                Vector3 wrist = hand.position;
                Vector3 relative = (wrist - origin) / standingHeight;
                Vector3 finger = marker ? (marker.position - wrist) / standingHeight : Vector3.zero;
                float push = PalmClearance.Offset(
                    Vector3.Dot(relative, side), Vector3.Dot(relative, front), Vector3.Dot(relative, up),
                    Vector3.Dot(finger, side), Vector3.Dot(finger, front), Vector3.Dot(finger, up), depth);
                if (push <= .00015f) return;

                // Retain the previous bend plane and world-space grip rotation.
                // A nearly straight arm has no stable elbow pole, so swing it as a unit.
                Quaternion grip = hand.rotation;
                Vector3 root = upper.position;
                Vector3 goal = wrist + front * (push * standingHeight);
                Vector3 pole = Vector3.ProjectOnPlane(elbow.position - root, wrist - root);
                // The arm solver reserves a small bend at full reach. Fade that
                // bend in over the first few millimetres to keep idle elbows still.
                float weight = Mathf.SmoothStep(0f, 1f, push / .005f);
                if (pole.sqrMagnitude < .00001f) Aim(upper, hand, goal - root, weight);
                else Reach(upper, elbow, hand, goal, pole, weight);
                hand.rotation = grip;
            }
        }
    }
}
