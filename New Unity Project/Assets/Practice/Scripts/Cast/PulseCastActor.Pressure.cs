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
        float lastRotation = -1, lastRadius;
        BandPractice ActiveBand => equipment ? equipment.band : null;

        void PrepareInstruments()
        {
            equipment = room.GetComponent<TreatmentManager>();
            if (!equipment || room.Visit.earlyResolution) return;
            AppliedBand = FieldInstrument.Create("tourniquet_applied",Anchor);
            if (AppliedBand) AppliedBand.gameObject.SetActive(false);
        }
        float assistWeight;

        internal float SleeveRadius => .084f * Mathf.Max(1f, Member.height / 1.73f);

        static Vector3 SurfaceNormal(Vector3 direction, Vector3 outward)
        {
            var n = Vector3.ProjectOnPlane(outward,direction);
            if (n.sqrMagnitude < .002f) n = Vector3.ProjectOnPlane(Vector3.up,direction);
            if (n.sqrMagnitude < .002f) n = Vector3.ProjectOnPlane(Vector3.right,direction);
            return n.normalized;
        }

        void PositionBleedingSites(Vector3 start, Vector3 end, Vector3 forward)
        {
            Vector3 middle = (start+end)*.5f;
            Vector3 elbow = rightForearm.position;
            Vector3 forearm = (rightHand.position-elbow).normalized;
            PadNormal = SurfaceNormal(forearm,forward);
            Vector3 pad = middle + PadNormal * (SleeveRadius + .004f);
            if (wound) wound.position = pad;

            bool strapped = underPressure && room.Visit.earlyResolution;
            if (securedPad)
            {
                if (securedPad.gameObject.activeSelf != strapped) securedPad.gameObject.SetActive(strapped);
                if (strapped)
                    securedPad.transform.SetPositionAndRotation(middle,Quaternion.LookRotation(-PadNormal,forearm));
            }

            // A wound-relative site with a joint exclusion. The two supplied covers have
            // different lengths. Do not reuse the original fixed point on every character.
            var fit = new BandPosition(Vector3.Distance(middle,elbow));
            UpperPlacement = fit.aboveElbow;
            Vector3 toward = UpperPlacement ? (rightUpperArm.position-elbow).normalized : forearm;
            float radius = UpperPlacement ? .042f * standingHeight : .031f * standingHeight;
            var centre = elbow + toward * fit.fromElbow;
            BandNormal = SurfaceNormal(toward,forward);
            if (upperArm) upperArm.position = centre + BandNormal * (radius+.012f);
            Vector3 edge = toward * BandPosition.HalfWidth;
            var mechanism = ActiveBand;
            bool installed = bandSecured || mechanism != null && mechanism.Attached;
            controlBand.Place(installed && !AppliedBand,centre - edge,centre + edge,BandNormal);
            if (AppliedBand && installed)
            {
                if (!AppliedBand.gameObject.activeSelf) AppliedBand.gameObject.SetActive(true);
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

            // An alert worker can help maintain pressure while the responder accesses
            // equipment. Neither dressing material nor arm length is scaled to fake reach.
            assistWeight = Mathf.MoveTowards(assistWeight,
                underPressure && !condition.bleedingControlled && condition.consciousness > .4f ? 1f : 0f,
                Time.deltaTime*2.6f);
            if (assistWeight > 0)
            {
                var arm = Bone("UpperArm_L");
                var elbowL = Bone("Forearm_L");
                Vector3 across = (rightUpperArm.position-arm.position).normalized;
                var tip = Bone("ColdHandTarget");
                float length = Vector3.Distance(tip.position, leftHand.position);
                float ease = Mathf.SmoothStep(0,1,assistWeight);
                Vector3 palm = pad + PadNormal*.031f;
                Vector3 reach = (palm-arm.position).normalized;
                Reach(arm,elbowL,leftHand,palm-reach*(length*.68f),Vector3.down+forward*.48f-across*.58f,ease);
                Aim(leftHand,tip,palm-leftHand.position,ease);
            }
        }
    }
}
