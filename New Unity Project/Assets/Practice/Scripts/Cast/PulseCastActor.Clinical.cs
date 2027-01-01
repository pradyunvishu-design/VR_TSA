using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        static readonly int ArmLimit = Shader.PropertyToID("_ArmLimit");
        static readonly int Cold = Shader.PropertyToID("_Cold");
        static readonly int Pallor = Shader.PropertyToID("_Pallor");
        static readonly int Reaction = Shader.PropertyToID("_Reaction");

        Transform assessment, upperArm, wound, thigh, back, abdomen, coldHand, clothing;
        Transform faceSocket, sleeveSocket, armSocket, wristSocket, torsoSocket, thighSocket;
        MaterialPropertyBlock symptoms;
        PulseDressing armCover, handCover, controlBand;
        int swellingIndex = -1, observed;
        bool protectedHand, underPressure, bandSecured;
        float lastArm = 2f, lastCold, lastFlush, lastPallor;
        public bool ForearmConcealed => lastArm < 1f && armCover != null && armCover.Visible;
        TrailCareArt layers;
        bool insulated;
        int layerMask;
        (float radius, float front) trainerOffset;
        public bool ProtectedHand => layers && layers.Valid ? protectedHand : handCover != null && handCover.Visible;
        public bool FingerPads => layers && layers.Valid && (layerMask & 2) != 0;
        public bool WindLayer => layers && layers.Valid && (layerMask & 1) != 0;

        internal void FitTrailLayers()
        {
            if (!patient || patient.patientId != 0 || room.scenarioId != 4) return;
            equipment = room.GetComponent<TreatmentManager>();
            layers = TrailCareArt.Create(this);
            if (layers) layers.Set(false,false,false);
        }
        public bool PaleFingers => lastCold > .1f;
        public float VisibleReaction => lastFlush;

        // Offsets in metres from the hip/knee midpoint. The fitted tip rests
        // on the fabric on both mesh levels. Daniel's contact sits slightly
        // farther forward to preserve the measured controller reach.
        // Re-measure changed garments with scripts/ClinicalFit/check.py.
        static (float radius, float front) TrainerOffset(string member, float standingHeight, int scenario, int participant)
        {
            var fallback = (.062f * standingHeight, .019f);
            if (scenario != 0 || participant != 0) return fallback;
            return member switch
            {
                "Amara" => (.0843f, .019f),
                "Daniel" => (.0845f, .036f),
                "Ethan" => (.0842f, .019f),
                "Evelyn" => (.0807f, .019f),
                "Marcus" => (.0886f, .019f),
                "Olivia" => (.0716f, .019f),
                "Sofia" => (.0779f, .019f),
                _ => fallback
            };
        }

        void FitTreatmentSockets()
        {
            trainerOffset = TrainerOffset(character, standingHeight, room.scenarioId, patient.patientId);
            faceSocket = Bone("AssessmentTarget");
            sleeveSocket = Bone("WoundTarget");
            armSocket = Bone("UpperArmTarget");
            wristSocket = Bone("ColdHandTarget");
            torsoSocket = Bone("ClothingTarget");
            thighSocket = Bone("ThighTarget");
            foreach (var target in Anchor.GetComponentsInChildren<TreatmentTarget>(true))
            {
                if (target.Accepts("safety")) assessment = target.transform;
                else if (target.Accepts("epinephrine")) thigh = target.transform;
                else if (target.Accepts("pressure")) wound = target.transform;
                else if (target.Accepts("tourniquet")) upperArm = target.transform;
                else if (target.Accepts("backblows")) back = target.transform;
                else if (target.Accepts("thrusts")) abdomen = target.transform;
                else if (target.Accepts("protect")) coldHand = target.transform;
                else if (target.Accepts("shelter")) clothing = target.transform;
            }
            if (patient.patientId != 0) return;
            symptoms = new MaterialPropertyBlock();
            swellingIndex = Shape("LipSwelling");
            var shader = nearView.sharedMaterial.shader;
            var fabric = new Color(.91f, .90f, .83f);
            if (room.scenarioId == 2 || room.scenarioId == 3)
            {
                armCover = new PulseDressing(Anchor, shader, fabric, SleeveRadius, "Covered injury");
                PrepareInstruments();
                if (room.Visit.earlyResolution)
                {
                    securedPad = FieldInstrument.Create("pressure_applied",Anchor);
                    if (securedPad)
                    {
                        securedPad.FitArm(SleeveRadius + .002f);
                        securedPad.gameObject.SetActive(false);
                    }
                }
                controlBand = new PulseDressing(Anchor, shader, new Color(.16f, .19f, .21f), upperFit.Radius + .004f,
                    "Secured trainer strap");
            }
            if (room.scenarioId == 4)
                handCover = new PulseDressing(Anchor, shader, new Color(.89f, .84f, .70f), .068f, "Loose hand wrap");
        }

        void UpdateClinicalPresentation()
        {
            Vector3 forward = Facing;
            Vector3 outer = Bone("Thigh_R").position - Bone("Thigh_L").position;
            outer = Vector3.ProjectOnPlane(outer, Vector3.up).normalized;
            if (assessment) assessment.position = faceSocket.position;
            if (thigh)
            {
                Vector3 midpoint = (Bone("Thigh_R").position + Bone("Shin_R").position) * .5f;
                thigh.position = midpoint + outer * trainerOffset.radius + forward * trainerOffset.front;
                // Keep an anatomically fitted fallback for a collapsed/nonstandard hip rig.
                if (outer.sqrMagnitude < .01f) thigh.position = thighSocket.position;
            }
            if (upperArm) upperArm.position = armSocket.position;
            if (wound) wound.position = sleeveSocket.position;
            if (back) back.position = chest.position + DinerUp * (.052f * standingHeight) - DinerFront * (.085f * standingHeight);
            if (abdomen) abdomen.position = Vector3.Lerp(Bone("Spine").position, chest.position, .15f) + DinerFront * (.089f * standingHeight);
            if (coldHand) coldHand.position = wristSocket.position;
            if (clothing) clothing.position = torsoSocket.position;
            if (patient.patientId != 0 || !condition || !room.EmergencyActive) return;

            var events = room.encounter.events;
            for (; observed < events.Count; ++observed)
            {
                var item = events[observed];
                if (!item.correct) continue;
                if (item.action == "pressure") underPressure = true;
                if (item.action == "tourniquet") bandSecured = true;
                if (item.action == "shelter") insulated = true;
                if (item.action == "protect") protectedHand = true;
            }

            bool workshop = room.scenarioId == 3;
            if (armCover != null)
            {
                Vector3 elbow = rightForearm.position;
                Vector3 line = rightHand.position - elbow;
                Vector3 root = elbow + line * (workshop ? -.01f : .15f);
                Vector3 end = elbow + line * (workshop ? .51f : .62f);
                float mark = armCover.WetCloth(condition.Course, ActiveBand?.Tension ?? 0f,
                    room.Suspended ? 0f : Time.deltaTime, SpeechReduced);
                PositionBleedingSites(root,end,forward);
                armCover.Place(true, root, end, PadNormal, mark);
            }
            if (layers && layers.Valid)
            {
                bool pads = protectedHand || equipment && equipment.trail.HasPads;
                int mask = (insulated ? 1 : 0) | (pads ? 2 : 0) | (protectedHand ? 4 : 0);
                if (mask != layerMask)
                {
                    layers.Set(insulated,pads,protectedHand);
                    layerMask = mask;
                }
            }
            else if (handCover != null)
            {
                Vector3 direction = (wristSocket.position - leftHand.position).normalized;
                handCover.Place(protectedHand, leftHand.position - direction * .016f,
                    leftHand.position + direction * .185f, forward);
            }
            float flush = 0f;
            if (room.scenarioId == 0)
            {
                float desired = condition.treated ? .30f : 1f;
                flush = Mathf.MoveTowards(lastFlush, desired, Time.deltaTime * (condition.treated ? .08f : .8f));
            }
            SetSymptoms(workshop ? .24f : 2f, room.scenarioId == 4 && !protectedHand ? 1f : 0f, flush);
        }

        void SetSymptoms(float arm, float cold, float flush)
        {
            // Keep the worker visibly affected during handoff, even after control.
            float pallor = lastPallor;
            if (armCover != null && condition && condition.Course != null && !room.Suspended)
            {
                float target = .30f + .7f * Mathf.Clamp01((condition.Course.Strain - .15f) * 1.6f);
                if (condition.treated) target = Mathf.Min(.38f, lastPallor);
                pallor = Mathf.MoveTowards(pallor, target, Time.deltaTime * (target > pallor ? .35f : .045f));
            }
            if (lastArm == arm && lastCold == cold && Mathf.Approximately(lastFlush, flush)
                && Mathf.Approximately(lastPallor, pallor)) return;
            lastPallor = pallor;
            symptoms.SetFloat(Pallor, pallor);
            lastArm = arm;
            lastCold = cold;
            lastFlush = flush;
            symptoms.SetFloat(ArmLimit, arm);
            symptoms.SetFloat(Cold, cold);
            symptoms.SetFloat(Reaction, flush);
            nearView.SetPropertyBlock(symptoms);
            distanceView.SetPropertyBlock(symptoms);
            if (swellingIndex >= 0) nearView.SetBlendShapeWeight(swellingIndex, 100f * flush);
        }

        void OnDestroy()
        {
            armCover?.Dispose();
            handCover?.Dispose();
            controlBand?.Dispose();
        }
    }
}
