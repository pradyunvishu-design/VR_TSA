using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Retarget after the source clip (order 0) and errand locomotion (order 300).
    // Source rotations are expressed in each joint's bind frame. Copying all of
    // the old translations would stretch the new bodies to a common height.
    [DefaultExecutionOrder(420)]
    [DisallowMultipleComponent]
    public sealed partial class PulseCastActor : MonoBehaviour
    {
        static readonly string[] RequiredJoints =
        {
            "Root", "Hips", "Spine", "Chest", "Neck", "Head",
            "UpperArm_L", "Forearm_L", "Hand_L", "UpperArm_R", "Forearm_R", "Hand_R",
            "Thigh_L", "Shin_L", "Foot_L", "Thigh_R", "Shin_R", "Foot_R"
        };

        readonly struct JointLink
        {
            readonly Transform driver, bone;
            readonly Quaternion rotationOffset;
            readonly Vector3 restSource, restDestination;
            readonly float positionScale;

            public JointLink(Transform source, Transform destination, Pose reference, bool translate)
            {
                driver = source;
                bone = destination;
                rotationOffset = destination.localRotation * Quaternion.Inverse(reference.rotation);
                restSource = reference.position;
                restDestination = destination.localPosition;
                positionScale = translate && source
                    ? source.parent.lossyScale.magnitude / Mathf.Max(.001f, destination.parent.lossyScale.magnitude)
                    : 0f;
            }

            public void Apply()
            {
                if (!driver)
                {
                    bone.localPosition = restDestination;
                    bone.localRotation = rotationOffset;
                    return;
                }
                bone.localRotation = rotationOffset * driver.localRotation;
                if (positionScale > 0f)
                    bone.localPosition = restDestination + (driver.localPosition - restSource) * positionScale;
            }
        }

        [SerializeField] string character;
        [SerializeField] int roleIndex;
        [SerializeField] float standingHeight;
        [SerializeField] SkinnedMeshRenderer nearView, distanceView;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        PracticeRoom room;
        PracticePatient patient;
        PatientManager condition;
        ScenarioRoutine routine;
        Camera viewer;
        JointLink[] motion;
        Transform head, chest, leftHand, rightHand;
        Transform hips, rightForearm, rightUpperArm;
        Vector3 baseFacing;
        float poseWait, accumulated, localSeconds, phase, blinkRemaining, speakUntil, glanceUntil;
        float faceDetail = 1f, turnLead, balance, kneeDip;
        float headYawSpeed, headPitchSpeed;
        float glanceYaw, glancePitch, expression, talking, gestureStrength;
        int blinkIndex, talkIndex, concernIndex, gazeLeftIndex, gazeRightIndex;
        Transform lookAt;
        System.Random random;

        // Visitors without a scene Animator can use distance-driven locomotion on their own rig.
        internal RoutineWalker GalleryWalk { get; set; }
        public CastMember Member { get; private set; }
        public Transform Anchor { get; private set; }
        public Transform Head => head;
        public Transform Chest => chest;
        public Transform RightHand => rightHand;
        public Transform LeftHand => leftHand;
        public Vector3 Facing => Anchor.TransformDirection(baseFacing);
        public SkinnedMeshRenderer CloseView => nearView;
        public SkinnedMeshRenderer FarView => distanceView;
        public int Slot => roleIndex;
        public bool IsTalking => localSeconds < speakUntil;
        public bool InDistress => patient && patient.patientId == 0 && room.EmergencyActive &&
            condition && !condition.stabilized && (!condition.treated ||
                (room.scenarioId == 4 && condition.Course != null && !condition.Course.Protected));

        public Transform Bone(string key) => bones.TryGetValue(key, out var value) ? value : null;

        internal string Bind(PracticeRoom owner, ScenarioRoutine path, CastMember person, int slot,
            Animator driver, MotionReference reference, Material material, int seed)
        {
            Member = person;
            roleIndex = slot;
            character = person.name;
            standingHeight = person.height;
            room = owner;
            routine = path;
            Anchor = transform.parent;
            patient = Anchor.GetComponent<PracticePatient>();
            condition = Anchor.GetComponent<PatientManager>();
            viewer = Camera.main;
            random = new System.Random(unchecked(seed + 4099 * (slot + 1)));
            phase = Range(0f, 6.283f);
            blinkRemaining = Range(.3f, 4f);
            foreach (var item in GetComponentsInChildren<Transform>(true)) bones[item.name] = item;
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.name.EndsWith("_LOD0", StringComparison.Ordinal)) nearView = renderer;
                if (renderer.name.EndsWith("_LOD1", StringComparison.Ordinal)) distanceView = renderer;
            }
            if (!nearView || !distanceView || !nearView.sharedMesh || !distanceView.sharedMesh)
                return "Both skinned mesh levels are required.";
            if (nearView.sharedMesh.vertexCount <= distanceView.sharedMesh.vertexCount)
                return "Distance mesh is not lighter than the close mesh.";

            var source = new Dictionary<string, Transform>();
            if (driver)
                foreach (var item in driver.GetComponentsInChildren<Transform>(true)) source[item.name] = item;
            motion = new JointLink[RequiredJoints.Length];
            for (int i = 0; i < motion.Length; i++)
            {
                string key = RequiredJoints[i];
                source.TryGetValue(key, out var oldBone);
                if ((driver && !oldBone) || !bones.TryGetValue(key, out var newBone))
                    return "Missing joint " + key;
                var bind = oldBone ? reference.Rest(oldBone) : Pose.identity;
                motion[i] = new JointLink(oldBone, newBone, bind, i < 2);
            }
            if (!Bone("AssessmentTarget") || !Bone("ThighTarget") || !Bone("ColdHandTarget") ||
                !Bone("ClothingTarget") || !Bone("UpperArmTarget") || !Bone("WoundTarget"))
                return "Missing one or more fitted care sockets.";
            head = Bone("Head");
            chest = Bone("Chest");
            leftHand = Bone("Hand_L");
            rightHand = Bone("Hand_R");
            rightForearm = Bone("Forearm_R");
            rightUpperArm = Bone("UpperArm_R");
            hips = Bone("Hips");
            float proportion = (head.position.y - Anchor.position.y) / standingHeight;
            if (person.Infant)
            {
                if (driver || patient || head.position.y - Anchor.position.y > .22f ||
                    Vector3.Dot(Bone("AssessmentTarget").position - head.position, Vector3.up) < .035f)
                    return "The infant must be supine with the face up.";
            }
            else if (proportion < .69f || proportion > 1.05f) return "FBX height does not match the source in metres.";

            var axis = person.Infant ? head.position - hips.position : Bone("AssessmentTarget").position - head.position;
            var forward = Vector3.ProjectOnPlane(axis, Vector3.up);
            if (forward.sqrMagnitude < .00001f) return "Forward direction is ambiguous.";
            baseFacing = Anchor.InverseTransformDirection(forward.normalized);
            blinkIndex = Shape("Blink");
            talkIndex = Shape("Speech");
            concernIndex = Shape("Concern");
            gazeLeftIndex = Shape("GazeLeft");
            gazeRightIndex = Shape("GazeRight");
            if (blinkIndex < 0 || talkIndex < 0 || concernIndex < 0 || gazeLeftIndex < 0 || gazeRightIndex < 0)
                return "Close mesh is missing one of the five facial channels.";
            InstallLevels(material);
            if (patient) FitTreatmentSockets();
            CaptureVenueArms();
            CaptureFeet();
            foreach (var joint in motion) joint.Apply();
            return null;
        }

        void InstallLevels(Material material)
        {
            foreach (var extra in GetComponentsInChildren<LODGroup>(true))
                if (extra.gameObject != gameObject) extra.enabled = false;

            foreach (var skin in new[] { nearView, distanceView })
            {
                skin.enabled = true;
                skin.sharedMaterial = material;
                skin.updateWhenOffscreen = false;
                skin.quality = skin == nearView ? SkinQuality.Bone4 : SkinQuality.Bone2;
                skin.shadowCastingMode = skin == nearView ? ShadowCastingMode.On : ShadowCastingMode.Off;
                skin.receiveShadows = true;
                skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                // Include reaching, bent-over and seated poses in culling even on FBXs
                // whose imported rest bounds barely contain their fingertips.
                Bounds bounds = skin.localBounds;
                bounds.Expand(Vector3.one * Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * .44f);
                skin.localBounds = bounds;
            }

            var group = GetComponent<LODGroup>();
            if (!group) group = gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(.155f, new Renderer[] { nearView }),
                new LOD(.005f, new Renderer[] { distanceView })
            });
            group.fadeMode = LODFadeMode.None;
            float center = Member.Infant ? .12f : standingHeight * .51f;
            group.localReferencePoint = transform.InverseTransformPoint(Anchor.position + Vector3.up * center);
            group.size = standingHeight / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y));
        }

        int Shape(string channel)
        {
            var mesh = nearView.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string key = mesh.GetBlendShapeName(i);
                if (key == channel || key.EndsWith("." + channel, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public void SpeakFor(float duration)
        {
            speakUntil = localSeconds + Mathf.Clamp(duration, 0f, 14f);
        }

        public void LookAt(Transform subject, float duration)
        {
            lookAt = subject;
            glanceUntil = localSeconds + duration;
        }

        void LateUpdate()
        {
            CheckWitnessPhone();
            if (motion == null || !room || room.Paused) return;
            float dt = Time.deltaTime;
            localSeconds += dt;
            if (!viewer) viewer = Camera.main;
            float distanceSquared = viewer ? (viewer.transform.position - Anchor.position).sqrMagnitude : 0f;
            accumulated += dt;
            // A visible actor's root moves every frame, so the skeleton must too.
            // Keep the reduced budget for distant, unseen background activity.
            bool hidden = !patient && distanceSquared > 144f && !CallerVisible;
            poseWait = hidden ? poseWait - dt : 0f;
            if (!patient && distanceSquared > 144f && poseWait > 0f) return;
            dt = accumulated;
            accumulated = 0f;
            poseWait = hidden ? Mathf.Max(0f, poseWait + 1f / 24f) : 0f;
            BeginPoseChange(dt);
            GalleryWalk?.Restore();
            foreach (var link in motion) link.Apply();
            GalleryWalk?.Pose(false);
            if (Member.Infant)
            {
                // The supplied sleeping pose is already supine. No walking rig, adult gestures,
                // gaze tracking or clinical targets are allowed to drive this body.
                float breath = Mathf.Sin(localSeconds * 2.7f + phase);
                chest.position += Vector3.up * (.0016f * breath);
                nearView.SetBlendShapeWeight(blinkIndex, 100f);
                return;
            }
            faceDetail = patient ? 1f : Ease((196f - distanceSquared) / 52f);
            if (patient && patient.patientId == 0 && room.EmergencyActive && condition)
            {
                // Match the existing response stages. Do not snap to a neutral
                // face as soon as the player finishes an intervention.
                bool worker = room.scenarioId == 2 || room.scenarioId == 3;
                gestureStrength = condition.Stage == PatientStage.Responding ? .68f :
                    worker ? .38f : room.scenarioId == 4 ? .31f : .14f;
            }
            if (distanceSquared < 196f || patient) Express(dt);
            FollowStride(dt);
            RetargetVenueArms(dt);
            AnimateActivity(dt);
            FinishPoseChange(dt);
            FitFeet(dt);
            ClearTorso();
            if (patient)
            {
                SettleCafeHand();
                UpdateClinicalPresentation();
            }
            Acknowledge();
            if (routine) routine.AlignCastProp(this);
            AlignVenueProp(dt);
            AlignWitnessPhone();
        }

        // Preserve the last rendered pose only at a hand-off. Normal motion
        // and sustained contacts have no filter delay or transform history.
        struct ArmStart
        {
            Quaternion shoulder, elbow, wrist;

            public void Read(VenueArm arm)
            {
                shoulder = arm.upper.localRotation;
                elbow = arm.elbow.localRotation;
                wrist = arm.wrist.localRotation;
            }

            public void Blend(VenueArm arm, float w, Vector3 clearance)
            {
                arm.upper.localRotation = Quaternion.Slerp(shoulder, arm.upper.localRotation, w);
                arm.elbow.localRotation = Quaternion.Slerp(elbow, arm.elbow.localRotation, w);
                arm.wrist.localRotation = Quaternion.Slerp(wrist, arm.wrist.localRotation, w);
                if (clearance.sqrMagnitude > .000001f)
                    Aim(arm.upper, arm.wrist, arm.wrist.position - arm.upper.position + clearance, 1f);
            }
        }

        ArmStart fromLeft, fromRight;
        Quaternion fromHead, fromChest;
        float transition, transitionDuration;
        bool hasPose, clinicalPose, hadLoad;

        void BeginPoseChange(float dt)
        {
            if (Member.Infant || !venueLeft.marker || !venueRight.marker) return;
            bool clinical = patient && room.EmergencyActive;
            bool onset = clinical && !clinicalPose;
            bool released = hadLoad && !clinical && !seated && routine &&
                !routine.ReadVenueArms(this, out _, out _).Carry;
            if (hasPose && dt < .18f && (onset || !clinical && (changingTask || released)))
            {
                fromLeft.Read(venueLeft);
                fromRight.Read(venueRight);
                fromHead = head.localRotation;
                fromChest = chest.localRotation;
                transition = 0f;
                transitionDuration = onset ? room.scenarioId switch
                {
                    0 => .43f, 1 => .18f, 4 => .52f, _ => .32f
                } : .19f;
            }
            changingTask = false;
            hasPose = true;
            clinicalPose = clinical;
        }

        void FinishPoseChange(float dt)
        {
            hadLoad = armPose.Carry;
            if (transition >= transitionDuration) return;
            transition += dt;
            if (transition >= transitionDuration) return;
            float w = Ease(transition / transitionDuration);
            head.localRotation = Quaternion.Slerp(fromHead, head.localRotation, w);
            chest.localRotation = Quaternion.Slerp(fromChest, chest.localRotation, w);
            // Seated prop contacts are solved later by SeatedVisitor.
            if (seated || armPose.Carry || armPose.Reach.HasValue) return;
            bool lead = clinicalPose && patient.patientId == 0;
            // Wrap around the jacket before closing the hands toward the ribs.
            float arc = lead && (room.scenarioId == 0 || room.scenarioId == 4)
                ? standingHeight * .05f * (4f * w * (1f - w)) : 0f;
            Vector3 side = (rightUpperArm.position - venueLeft.upper.position).normalized;
            // The fitted pressure pose owns the free hand from the first frame.
            if (!lead || (room.scenarioId != 2 && room.scenarioId != 3))
                fromLeft.Blend(venueLeft, w, (Facing * .75f - side) * arc);
            fromRight.Blend(venueRight, w, (Facing * .75f + side) * arc);
        }

        // Work in the previous foot-contact frame. Filter the transfer of mass,
        // never the planted ankle, held object, or the route's root transform.
        void FollowStride(float dt)
        {
            if (leftFoot == null || seated || (patient && room.EmergencyActive)) return;
            var forward = Facing;
            var lateral = Vector3.Cross(Vector3.up, forward);
            float turn = Vector3.SignedAngle(previousYaw * Vector3.forward, forward, Vector3.up);
            bool following = walking && !settling && dt > 0f && dt < .18f;
            float phaseArc = following ? Mathf.Sin(stepPhase * Mathf.PI) * walkWeight : 0f;
            float shift = stance == leftFoot ? Mathf.Sign(leftFoot.rest.x) : Mathf.Sign(rightFoot.rest.x);
            float lead = dt > 0f && dt < .18f && Mathf.Abs(turn) < 56f ? Mathf.Clamp(turn / dt * .043f, -9f, 9f) : 0f;
            float ease = 1f - Mathf.Exp(-15f * dt);
            turnLead = Mathf.Lerp(turnLead, lead, ease);
            balance = Mathf.Lerp(balance, phaseArc * shift, ease);
            kneeDip = Mathf.Lerp(kneeDip, following ? walkWeight - phaseArc : 0f, ease);
            if (Mathf.Abs(turnLead) + Mathf.Abs(balance) + kneeDip < .001f) return;
            float amplitude = SpeechReduced ? .28f : 1f;
            float twist = -turnLead * .44f - balance * (armPose.Carry ? .65f : 2f);
            hips.position += (lateral * (.006f * balance) - Vector3.up * (.0065f * kneeDip))
                * (standingHeight * amplitude);
            chest.rotation = Quaternion.AngleAxis(twist * amplitude, Vector3.up)
                * Quaternion.AngleAxis(-balance * .85f * amplitude, forward) * chest.rotation;
            head.rotation = Quaternion.AngleAxis((turnLead - twist) * amplitude, Vector3.up)
                * Quaternion.AngleAxis(balance * .64f * amplitude, forward) * head.rotation;
        }

        void Express(float dt)
        {
            bool distressed = InDistress;
            Vector3 target = head.position + Facing;
            if (!distressed && lookAt && localSeconds < glanceUntil) target = lookAt.position;
            else if (!distressed && viewer && (head.position - viewer.transform.position).sqrMagnitude < 3.2f)
                target = viewer.transform.position;

            Vector3 delta = target - head.position;
            float angle = Vector3.SignedAngle(Facing, Vector3.ProjectOnPlane(delta, Vector3.up), Vector3.up);
            float up = Mathf.Atan2(delta.y, Mathf.Max(.05f, Vector3.ProjectOnPlane(delta, Vector3.up).magnitude)) * Mathf.Rad2Deg;
            // Release attention at the edge of the field of view without a
            // left/right jump when the viewer crosses behind the actor.
            float attention = distressed ? 0f : 1f - Ease((Mathf.Abs(angle) - 76f) / 18f);
            angle *= attention;
            up *= attention;
            float sway = SpeechReduced && !distressed ? 0f : Mathf.Sin(localSeconds * 1.39f + phase);
            float speed = 1f - Mathf.Exp(-5.5f * dt);
            // Carry head velocity across targets. A nearby passerby can draw
            // the eyes first without snapping the neck when attention changes.
            if (dt > 0f)
            {
                glanceYaw = Mathf.SmoothDamp(glanceYaw, Mathf.Clamp(angle * .68f, -38f, 38f) + 2f * sway,
                    ref headYawSpeed, .19f, 148f, dt);
                glancePitch = Mathf.SmoothDamp(glancePitch, Mathf.Clamp(up * .6f, -14f, 16f),
                    ref headPitchSpeed, .23f, 95f, dt);
            }
            var right = Vector3.Cross(Vector3.up, Facing);
            var gaze = Quaternion.AngleAxis(glanceYaw * faceDetail, Vector3.up)
                * Quaternion.AngleAxis(-glancePitch * faceDetail, right);
            head.rotation = gaze * head.rotation;
            AimCompanion(up, right, speed);
            if (!patient || !room.EmergencyActive)
            {
                float cycle = localSeconds * (1.62f + .16f * Mathf.Cos(phase)) + phase;
                float breath = Mathf.Sin(cycle) + .14f * Mathf.Sin(2f * cycle);
                float rest = faceDetail * (SpeechReduced ? .30f : 1f) * (1f - walkWeight);
                chest.rotation = Quaternion.AngleAxis(breath * .73f * rest, right) * chest.rotation;
                hips.position += right * (.004f * rest * Mathf.Sin(localSeconds * .81f + phase));
            }
            blinkRemaining -= dt;
            if (blinkRemaining < 0f) blinkRemaining = Range(2.2f, 6.8f);
            // A quick closure and slower release, with no discontinuity at either end.
            float blink = blinkRemaining > .20f ? 0f : blinkRemaining > .13f
                ? Mathf.SmoothStep(1f, 0f, (blinkRemaining - .13f) / .07f)
                : Mathf.SmoothStep(0f, 1f, blinkRemaining / .13f);
            ApplySpeechFace(dt, distressed, angle, sway, blink);
            expression = Mathf.Lerp(expression, distressed ? 1f : gestureStrength, speed);
            nearView.SetBlendShapeWeight(concernIndex, Mathf.Clamp01(expression) * 94f);
        }

        partial void AimCompanion(float elevation, Vector3 right, float speed);
        partial void SettleCafeHand();
        partial void CaptureFeet();
        partial void FitFeet(float dt);
    }
}
