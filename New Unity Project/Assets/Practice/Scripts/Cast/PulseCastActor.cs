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
            condition && !condition.treated && !condition.stabilized;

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
            poseWait -= dt;
            if (!patient && distanceSquared > 144f && poseWait > 0f && !IsTalking) return;
            dt = accumulated;
            accumulated = 0f;
            poseWait = !patient && distanceSquared > 144f ? 1f / 24f : 0f;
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
            if (distanceSquared < 196f || patient || IsTalking) Express(dt);
            RetargetVenueArms(dt);
            AnimateActivity(dt);
            ClearTorso();
            if (patient) UpdateClinicalPresentation();
            Acknowledge();
            if (routine) routine.AlignCastProp(this);
            AlignVenueProp(dt);
            AlignWitnessPhone();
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
            if (Mathf.Abs(angle) > 94f || distressed) { angle = 0f; up = 0f; }
            float sway = Mathf.Sin(localSeconds * 1.39f + phase);
            float speed = 1f - Mathf.Exp(-5.5f * dt);
            glanceYaw = Mathf.Lerp(glanceYaw, Mathf.Clamp(angle * .68f, -38f, 38f) + 2f * sway, speed);
            glancePitch = Mathf.Lerp(glancePitch, Mathf.Clamp(up * .6f, -14f, 16f), speed);
            var right = Vector3.Cross(Vector3.up, Facing);
            var gaze = Quaternion.AngleAxis(glanceYaw, Vector3.up) * Quaternion.AngleAxis(-glancePitch, right);
            head.rotation = gaze * head.rotation;
            if (!patient || !room.EmergencyActive)
            {
                float breath = Mathf.Sin(localSeconds * 1.73f + phase);
                chest.rotation = Quaternion.AngleAxis(breath * .65f, right) * chest.rotation;
                hips.position += right * (.004f * Mathf.Sin(localSeconds * .81f + phase));
            }
            blinkRemaining -= dt;
            if (blinkRemaining < 0f) blinkRemaining = Range(2.2f, 6.8f);
            float blink = blinkRemaining > .19f ? 0f : Mathf.Sin(blinkRemaining / .19f * Mathf.PI);
            float talkingGoal = IsTalking && (!distressed || PatientAnswer)
                ? .18f + .55f * Mathf.Abs(Mathf.Sin(localSeconds * 12.7f + phase) * Mathf.Cos(localSeconds * 5.3f))
                : distressed && room.scenarioId == 0 ? .18f + .08f * sway : 0f;
            talking = Mathf.Lerp(talking, talkingGoal, 1f - Mathf.Exp(-21f * dt));
            expression = Mathf.Lerp(expression, distressed ? 1f : gestureStrength, speed);
            float eyes = Mathf.Clamp((angle - glanceYaw) / 48f + .055f * sway, -.68f, .68f);
            nearView.SetBlendShapeWeight(blinkIndex, 100f * blink);
            nearView.SetBlendShapeWeight(talkIndex, 100f * talking);
            nearView.SetBlendShapeWeight(concernIndex, Mathf.Clamp01(expression) * 94f);
            nearView.SetBlendShapeWeight(gazeLeftIndex, Mathf.Max(0f, -eyes * 100f));
            nearView.SetBlendShapeWeight(gazeRightIndex, Mathf.Max(0f, eyes * 100f));
        }
    }
}
