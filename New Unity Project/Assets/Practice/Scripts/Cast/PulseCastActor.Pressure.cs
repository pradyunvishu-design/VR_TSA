using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        public Vector3 PadNormal { get; private set; }
        public Vector3 BandNormal { get; private set; }
        public bool UpperPlacement { get; private set; }
        internal FieldInstrument AppliedBand { get; private set; }
        FieldInstrument securedPad;
        TreatmentManager equipment;
        bool lastLocked;
        float lastRotation = -1, lastRadius, assistWeight, handSpan;
        Transform assistArm, assistElbow;
        Quaternion palmRest, openingHand;
        Vector3 openingWrist, openingPole;
        bool openingCaptured;
        SleeveFit upperFit;
        BandPractice ActiveBand => equipment ? equipment.band : null;
        internal float SleeveRadius => .084f * Mathf.Max(1f, Member.height / 1.73f);

        // From both mesh levels. Millimetres of lateral offset, inward depth,
        // strap inner radius, palm thickness and wrist clearance beside the vest.
        // Recheck scripts/PressureFit when changing poses, models or clothing.
        readonly struct SleeveFit
        {
            public readonly float Lateral, Depth, Radius, Palm, Opening;

            SleeveFit(float lateral, float depth, float radius, float palm, float opening)
            {
                Lateral = lateral * .001f;
                Depth = depth * .001f;
                Radius = radius * .001f;
                Palm = palm * .001f;
                Opening = opening * .001f;
            }

            public static SleeveFit For(CastMember member) => member.name switch
            {
                "Amara"  => new SleeveFit( -8.9f, 26.5f, 66.5f, 12.6f, 26f),
                "Olivia" => new SleeveFit( -3.9f, 21.3f, 48.2f, 12.0f, 13f),
                "Sofia"  => new SleeveFit( -3.8f, 20.2f, 61.8f, 13.0f, 27f),
                "Evelyn" => new SleeveFit( -3.5f, 19.0f, 72.8f, 12.9f, 56f),
                "Ethan"  => new SleeveFit(-14.0f, 21.5f, 58.1f, 16.8f, 13f),
                "Marcus" => new SleeveFit(-10.0f, 18.6f, 58.6f, 14.8f, 13f),
                "Daniel" => new SleeveFit(-11.3f, 12.8f, 68.5f, 14.7f, 13f),
                _ => new SleeveFit(0f, 0f, 42f * member.height, 9f * member.height, 13f)
            };
        }

        void PrepareInstruments()
        {
            upperFit = SleeveFit.For(Member);
            assistArm = Bone("UpperArm_L");
            assistElbow = Bone("Forearm_L");
            // Capture the open palm before the first animation sample changes
            // the wrist roll. The hand marker lies partway down the fingers.
            Vector3 fingers = wristSocket.position - leftHand.position;
            Vector3 across = rightUpperArm.position - assistArm.position;
            handSpan = fingers.magnitude;
            if (handSpan > .001f)
                palmRest = Quaternion.Inverse(Quaternion.LookRotation(fingers, across)) * leftHand.rotation;

            equipment = room.GetComponent<TreatmentManager>();
            if (!equipment || room.Visit.earlyResolution) return;
            AppliedBand = FieldInstrument.Create("tourniquet_applied",Anchor);
            if (AppliedBand) AppliedBand.gameObject.SetActive(false);
        }

        static Vector3 SurfaceNormal(Vector3 direction, Vector3 outward)
        {
            var n = Vector3.ProjectOnPlane(outward,direction);
            if (n.sqrMagnitude < .002f) n = Vector3.ProjectOnPlane(Vector3.up,direction);
            if (n.sqrMagnitude < .002f) n = Vector3.ProjectOnPlane(Vector3.right,direction);
            return n.normalized;
        }

        static Vector3 Tangent(Vector3 axis, Vector3 normal, Vector3 side)
        {
            var tangent = Vector3.Cross(axis, normal).normalized;
            return Vector3.Dot(tangent, side) < 0f ? -tangent : tangent;
        }

        void PositionBleedingSites(Vector3 start, Vector3 end, Vector3 forward)
        {
            Vector3 middle = (start+end)*.5f;
            Vector3 elbow = rightForearm.position;
            Vector3 forearm = (rightHand.position-elbow).normalized;
            Vector3 across = (rightUpperArm.position - assistArm.position).normalized;
            Vector3 front = SurfaceNormal(forearm, forward);
            PadNormal = (front + .63f * Tangent(forearm, front, -across)).normalized;
            Vector3 pad = middle + PadNormal * (SleeveRadius + .004f);
            if (wound) wound.position = pad;

            bool strapped = underPressure && room.Visit.earlyResolution;
            if (securedPad)
            {
                if (securedPad.gameObject.activeSelf != strapped) securedPad.gameObject.SetActive(strapped);
                if (strapped)
                    securedPad.transform.SetPositionAndRotation(middle,Quaternion.LookRotation(-PadNormal,forearm));
            }

            PositionBand(middle, elbow, forearm, forward, across);
            SupportCover(middle, end, forearm, forward, across);
        }

        void PositionBand(Vector3 middle, Vector3 elbow, Vector3 forearm, Vector3 forward, Vector3 across)
        {
            // Correct eccentricity only in the strap plane. The wound-relative
            // distance and elbow exclusion remain entirely with BandPosition.
            var fit = new BandPosition(Vector3.Distance(middle,elbow));
            UpperPlacement = fit.aboveElbow;
            Vector3 toward = UpperPlacement ? (rightUpperArm.position-elbow).normalized : forearm;
            float radius = UpperPlacement ? upperFit.Radius : .031f * standingHeight;
            var centre = elbow + toward * fit.fromElbow;
            BandNormal = SurfaceNormal(toward,forward);
            if (UpperPlacement)
            {
                BandNormal = (BandNormal + .60f * Tangent(toward, BandNormal, across)).normalized;
                centre += Tangent(toward, BandNormal, across) * upperFit.Lateral - BandNormal * upperFit.Depth;
            }
            if (upperArm) upperArm.position = centre + BandNormal * (radius+.012f);
            Vector3 edge = toward * BandPosition.HalfWidth;
            var mechanism = ActiveBand;
            bool installed = bandSecured || mechanism != null && mechanism.Attached;
            controlBand.Place(installed && !AppliedBand,centre - edge,centre + edge,BandNormal);
            if (AppliedBand && AppliedBand.gameObject.activeSelf != installed)
                AppliedBand.gameObject.SetActive(installed);
            if (AppliedBand && installed)
            {
                AppliedBand.transform.SetPositionAndRotation(centre,Quaternion.LookRotation(-BandNormal,toward));
                float gap = mechanism != null && mechanism.Phase == BandPractice.Step.Pull ?
                    .012f*(1-mechanism.Stroke) : 0;
                if (Mathf.Abs(lastRadius - radius - gap) > .0001f)
                {
                    lastRadius = radius+gap;
                    AppliedBand.FitArm(lastRadius);
                }
                bool locked = bandSecured || mechanism != null && mechanism.Locked;
                float rotation = mechanism != null ? mechanism.Tension*.5f : 0f;
                if (lastLocked != locked || !Mathf.Approximately(lastRotation,rotation))
                {
                    lastLocked = locked;
                    lastRotation = rotation;
                    AppliedBand.SetWindlass(rotation,locked);
                }
            }
        }

        void RestSupportHand(bool workshop, Vector3 end, Vector3 forearm, Vector3 forward, Vector3 across)
        {
            Vector3 wrist, hint, arc;
            Quaternion turn;
            if (workshop)
            {
                // Cup the rounded end from below, leaving the front visible.
                var lateral = Tangent(forearm, PadNormal, -across);
                // Roll the grip forward to clear the safety vest.
                lateral = (lateral - .85f * Vector3.Cross(lateral, forearm)).normalized;
                var heel = Vector3.Cross(lateral, forearm);
                wrist = end + forearm * (upperFit.Palm + .0072f) + handSpan * (.673f * lateral + .385f * heel);
                hint = (forward - Vector3.up * .50f - across * .36f).normalized;
                turn = Quaternion.LookRotation(-lateral - .071f * forearm, -forearm - .052f * heel) * palmRest;
                arc = forward * .18f + forearm * .15f;
            }
            else
            {
                // Hold the free hand in front of the vest until help arrives.
                var up = (Bone("Neck").position - hips.position).normalized;
                var front = Vector3.Cross(across, up).normalized;
                if (Vector3.Dot(front, forward) < 0f) front = -front;
                var length = Vector3.Distance(assistArm.position, assistElbow.position);
                wrist = chest.position + length * (front * .95f - across * .50f - up * .38f);
                hint = (front * .65f - up * .72f - across * .60f).normalized;
                turn = Quaternion.LookRotation(across * .70f + front * .04f - up * .35f, -front) * palmRest;
                arc = forward * .12f - across * .04f;
            }
            float ease = Mathf.SmoothStep(0f, 1f, supportWeight * 1.025f);
            if (ease < 1f)
            {
                // Capture once. Blending the unmodified clip each frame would
                // pull the fingers through the moving cover during the startle.
                var origin = assistArm.position;
                if (!openingCaptured)
                {
                    var start = leftHand.position - origin;
                    var pole = Vector3.ProjectOnPlane(assistElbow.position - origin, start).normalized;
                    openingWrist = Anchor.InverseTransformDirection(start);
                    openingPole = Anchor.InverseTransformDirection(pole);
                    openingHand = Quaternion.Inverse(Anchor.rotation) * leftHand.rotation;
                    openingCaptured = true;
                }
                // A wider cuff needs a little elbow bend as it passes the vest.
                var from = origin + Anchor.TransformDirection(openingWrist) - across * upperFit.Opening;
                from += Vector3.up * Mathf.Max(0f, upperFit.Opening - .030f);
                arc -= across * ((upperFit.Opening - .013f) * 1.5f);
                wrist = Vector3.Lerp(from, wrist, ease) + Mathf.Sin(ease * Mathf.PI) * arc;
                if (openingPole.sqrMagnitude > .5f)
                    hint = Vector3.Slerp(Anchor.TransformDirection(openingPole), hint, ease);
                turn = Quaternion.Slerp(Anchor.rotation * openingHand, turn, ease);
            }
            Reach(assistArm, assistElbow, leftHand, wrist, hint, 1f);
            leftHand.rotation = turn;
        }

        void SupportCover(Vector3 middle, Vector3 end, Vector3 forearm, Vector3 forward, Vector3 across)
        {
            if (handSpan <= .001f) return;
            bool workshop = room.scenarioId == 3;
            RestSupportHand(workshop, end, forearm, forward, across);

            assistWeight = Mathf.MoveTowards(assistWeight,
                underPressure && !condition.bleedingControlled && condition.consciousness > .4f ? 1f : 0f,
                Time.deltaTime*2.6f);
            if (assistWeight <= 0f) return;

            // Sweep around the sleeve. Solve the wrist in metres, then orient
            // the open palm against the wrap.
            var origin = assistArm.position;
            var start = leftHand.position;
            var rotation = leftHand.rotation;
            var direction = Vector3.ProjectOnPlane(middle - origin, PadNormal).normalized;
            if (direction.sqrMagnitude < .5f) direction = forearm;
            float ease = Mathf.SmoothStep(0f, 1f, assistWeight);
            // Offset from the marker axis to put the heel of the palm on the wrap.
            var heel = Vector3.Cross(PadNormal, direction);
            var goal = middle + PadNormal * (SleeveRadius + upperFit.Palm)
                + handSpan * (.375f * heel - .605f * direction);
            var arc = workshop ? PadNormal * .060f + forearm * .041f : PadNormal * .090f - forearm * .065f;
            var wrist = Vector3.Lerp(start, goal, ease) + Mathf.Sin(ease * Mathf.PI) * arc;
            var pole = Vector3.ProjectOnPlane(assistElbow.position - origin, start - origin).normalized;
            var hint = (Vector3.down + forward * .48f - across * .58f).normalized;
            if (pole.sqrMagnitude > .5f) hint = Vector3.Slerp(pole, hint, ease);
            Reach(assistArm, assistElbow, leftHand, wrist, hint, 1f);
            leftHand.rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(direction, -PadNormal) * palmRest, ease);
        }
    }
}
