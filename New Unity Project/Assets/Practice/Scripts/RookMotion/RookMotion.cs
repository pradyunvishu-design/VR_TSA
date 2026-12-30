using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Axis = System.Numerics.Vector3;

namespace First180.Practice
{
    // The instructor owns the carrier's visibility and world placement. This
    // component only moves the original model inside its local hover frame.
    [DisallowMultipleComponent, DefaultExecutionOrder(660)]
    public sealed class RookMotion : MonoBehaviour
    {
        static readonly int Glow = Shader.PropertyToID("_BadgeLight");
        Transform frame, head, badge, focus;
        SkinnedMeshRenderer shell;
        MeshRenderer original;
        Collider[] oldShapes;
        bool[] oldEnabled;
        bool originalHidden, reduced, tracking, dirty;
        Material finish;
        MaterialPropertyBlock lighting;
        Quaternion restHead;
        Vector3 restBadge, target;
        Limb negative, positive;
        RookPose pose;
        int blink, smile, side;
        float clock, age, seconds;

        public bool IsReady { get; private set; }
        public bool Paused { get; set; }
        public RookGesture CurrentGesture { get; private set; }
        public bool ReducedMotion
        {
            get => reduced;
            set
            {
                if (reduced == value) return;
                reduced = value;
                dirty = true;
                if (IsReady && !Paused) Evaluate(0f, true);
            }
        }

        public static RookMotion Mount(Transform carrier)
        {
            if (!carrier) return null;
            var existing = carrier.GetComponent<RookMotion>();
            if (existing) return existing.IsReady ? existing : null;
            var source = carrier.Find("Rook");
            var original = source ? source.GetComponent<MeshRenderer>() : null;
            if (!original)
                foreach (var child in carrier.GetComponentsInChildren<MeshRenderer>(true))
                    if (child.name == "Rook") { original = child; break; }
            if (!original || !original.sharedMaterial || !original.sharedMaterial.mainTexture) return null;
            var prefab = Resources.Load<GameObject>("RookMotion/RookRig");
            if (!prefab) return null;
            var motion = carrier.gameObject.AddComponent<RookMotion>();
            try
            {
                motion.Bind(original, prefab);
                return motion;
            }
            catch (Exception error)
            {
                Debug.LogWarning("ROOK kept its original model. " + error.Message, carrier);
                motion.Release();
                Destroy(motion);
                return null;
            }
        }

        void Bind(MeshRenderer source, GameObject prefab)
        {
            original = source;
            originalHidden = source.forceRenderingOff;
            frame = new GameObject("ROOK | hover").transform;
            frame.gameObject.SetActive(false);
            frame.SetParent(transform, false);
            frame.gameObject.layer = source.gameObject.layer;
            var body = Instantiate(prefab, frame, false);
            body.name = "ROOK | articulated shell";
            foreach (var animator in body.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            var joints = new Dictionary<string, Transform>();
            foreach (var part in body.GetComponentsInChildren<Transform>(true))
            {
                joints[part.name] = part;
                part.gameObject.layer = source.gameObject.layer;
            }

            // Calibrate in the carrier's own space. Parent rotations and the
            // importer's FBX axis correction cannot change the neutral facing.
            Vector3 Local(string key) => frame.InverseTransformPoint(joints[key].position);
            void Markers(out Vector3 upAxis, out Vector3 faceAxis)
            {
                if (joints.ContainsKey("Crown") && joints.ContainsKey("FaceCenter"))
                {
                    upAxis = Local("Crown") - Local("Body");
                    faceAxis = Local("Lamp") - Local("FaceCenter");
                    return;
                }
                // Some import settings strip non-deforming markers. Solve for
                // the same two axes from the weighted feet and lamp instead.
                Vector3 feet = .5f * (Local("FootA") + Local("FootB")) - Local("Body");
                Vector3 lamp = Local("Lamp") - Local("Body");
                const float determinant = .194f * .148f - .003f * .121f;
                upAxis = (-.148f * feet - .003f * lamp) * (.28f / determinant);
                faceAxis = .121f * feet + .194f * lamp;
            }
            Markers(out Vector3 up, out Vector3 front);
            if (up.sqrMagnitude < 1e-9f || Vector3.Cross(front.normalized, up.normalized).sqrMagnitude < .9f)
                throw new InvalidOperationException("Invalid ROOK calibration markers");
            var align = Quaternion.LookRotation(Vector3.back, Vector3.up) *
                Quaternion.Inverse(Quaternion.LookRotation(front, up));
            body.transform.localRotation = align * body.transform.localRotation;
            body.transform.localScale *= .28f / up.magnitude;
            body.transform.localPosition -= Local("Body");
            Markers(out up, out front);
            if (Vector3.Dot(front.normalized, Vector3.back) < .999f ||
                (up - Vector3.up * .28f).sqrMagnitude > .000001f)
                throw new InvalidOperationException("ROOK did not align to the carrier");
            head = joints["Head"];
            restHead = Quaternion.Inverse(frame.rotation) * head.rotation;
            badge = joints["Badge"];
            restBadge = badge.localScale;
            bool aPositive = Local("ShoulderA").x > 0f;
            negative = new Limb(frame, joints, aPositive ? "B" : "A", -1);
            positive = new Limb(frame, joints, aPositive ? "A" : "B", 1);
            shell = body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!shell || !shell.sharedMesh || shell.sharedMesh.subMeshCount != 1)
                throw new InvalidOperationException("Missing ROOK shell");
            blink = Shape("Blink");
            smile = Shape("Smile");
            shell.quality = SkinQuality.Bone1;
            shell.shadowCastingMode = ShadowCastingMode.Off;
            shell.receiveShadows = false;
            shell.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            var bounds = shell.localBounds;
            bounds.Expand(bounds.size.magnitude * .44f);
            shell.localBounds = bounds;
            var shader = Resources.Load<Shader>("RookMotion/RookCeramic");
            if (shader && shader.isSupported)
            {
                finish = new Material(shader)
                {
                    name = "ROOK | original palette", hideFlags = HideFlags.DontSave,
                    mainTexture = source.sharedMaterial.mainTexture
                };
                lighting = new MaterialPropertyBlock();
            }
            shell.sharedMaterial = finish ? finish : source.sharedMaterial;

            // The five legacy placeholder shapes have hidden renderers but live
            // colliders. Keep those specific shapes out of controller and mouse rays.
            var shapes = new List<Collider>(5);
            foreach (var shape in transform.GetComponentsInChildren<Collider>(true))
                if (shape.transform.parent == transform && (shape.name == "Ceramic body" ||
                    shape.name == "Face screen" || shape.name == "Optic" || shape.name == "Hover base"))
                    shapes.Add(shape);
            oldShapes = shapes.ToArray();
            oldEnabled = new bool[oldShapes.Length];
            for (int i = 0; i < oldShapes.Length; ++i) oldEnabled[i] = oldShapes[i].enabled;
            IsReady = true;
            ResetPose();
            Show(isActiveAndEnabled);
        }

        int Shape(string name)
        {
            var mesh = shell.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; ++i)
            {
                var label = mesh.GetBlendShapeName(i);
                if (label == name || label.EndsWith("." + name, StringComparison.Ordinal)) return i;
            }
            throw new InvalidOperationException("Missing ROOK expression " + name);
        }

        public void Cue(RookGesture gesture, float duration = 2.5f)
        {
            if (gesture == RookGesture.Point) gesture = RookGesture.Attend; // PointAt supplies the target.
            focus = null;
            tracking = false;
            side = 0;
            Begin(gesture, duration);
        }

        public void PointAt(Transform subject, float duration = 3f)
        {
            if (!subject) { Cue(RookGesture.Idle); return; }
            focus = subject;
            tracking = true;
            Begin(RookGesture.Point, duration);
        }

        public void PointAt(Vector3 worldPoint, float duration = 3f)
        {
            focus = null;
            tracking = false;
            target = worldPoint;
            Begin(RookGesture.Point, duration);
        }

        void Begin(RookGesture gesture, float duration)
        {
            CurrentGesture = gesture;
            age = 0f;
            seconds = Mathf.Clamp(float.IsNaN(duration) ? 2.5f : duration, .35f, 30f);
            dirty = true;
            if (reduced && IsReady && !Paused) Evaluate(0f, true);
        }

        public void ResetPose()
        {
            CurrentGesture = RookGesture.Idle;
            clock = age = seconds = 0f;
            side = 0;
            tracking = false;
            focus = null;
            if (IsReady) Evaluate(0f, true);
        }

        void LateUpdate()
        {
            if (!IsReady || Paused) return;
            float dt = Time.unscaledDeltaTime;
            clock += dt;
            age += dt;
            if (CurrentGesture != RookGesture.Idle && age >= seconds) Cue(RookGesture.Idle);
            if (!reduced || dirty || CurrentGesture == RookGesture.Point) Evaluate(dt, reduced);
        }

        void Evaluate(float dt, bool snap)
        {
            dirty = false;
            Axis point = default;
            if (CurrentGesture == RookGesture.Point)
            {
                if (tracking && focus) target = focus.position;
                Vector3 t = transform.InverseTransformPoint(target);
                if ((tracking && (!focus || !focus.gameObject.activeInHierarchy)) ||
                    !(t.sqrMagnitude > .0001f && t.sqrMagnitude < 1e10f))
                {
                    CurrentGesture = RookGesture.Attend;
                    focus = null;
                    tracking = false;
                }
                else
                {
                    point = new Axis(t.x, t.y, t.z);
                    side = RookPose.ChooseArm(side, point);
                }
            }
            var next = RookPose.Sample(CurrentGesture, clock, age, reduced, point, side);
            pose = snap ? next : RookPose.Blend(pose, next, 1f - Mathf.Exp(-13f * dt));
            frame.localPosition = Vector3.up * pose.Lift;
            frame.localRotation = Quaternion.Euler(UnityVector(pose.Body));
            head.rotation = frame.rotation * Quaternion.Euler(UnityVector(pose.Head)) * restHead;
            badge.localScale = restBadge * pose.Heart;
            negative.Apply(pose.NegativeUpper, pose.NegativeLower, pose.Feet);
            positive.Apply(pose.PositiveUpper, pose.PositiveLower, -pose.Feet);
            shell.SetBlendShapeWeight(blink, pose.Blink * 100f);
            shell.SetBlendShapeWeight(smile, pose.Smile * (1f - pose.Blink) * 100f);
            if (lighting != null)
            {
                lighting.SetFloat(Glow, pose.Glow);
                shell.SetPropertyBlock(lighting);
            }
        }

        static Vector3 UnityVector(Axis v) => new Vector3(v.X, v.Y, v.Z);

        readonly struct Limb
        {
            readonly Transform frame, upper, elbow, foot;
            readonly Quaternion restUpper, restElbow, restFoot;
            readonly Vector3 upperDirection, lowerDirection;

            internal Limb(Transform frame, Dictionary<string, Transform> joints, string key, int side)
            {
                this.frame = frame;
                upper = joints["Shoulder" + key];
                elbow = joints["Elbow" + key];
                foot = joints["Foot" + key];
                restUpper = upper.localRotation;
                restElbow = elbow.localRotation;
                restFoot = Quaternion.Inverse(frame.rotation) * foot.rotation;
                upperDirection = upper.InverseTransformDirection((elbow.position - upper.position).normalized);
                Vector3 tip = joints.TryGetValue("Tip" + key, out var marker)
                    ? marker.position - elbow.position
                    : frame.TransformDirection(new Vector3(side * .028f, -.062f, -.004f));
                lowerDirection = elbow.InverseTransformDirection(tip.normalized);
            }

            internal void Apply(Axis shoulder, Axis lower, float kick)
            {
                upper.localRotation = restUpper;
                elbow.localRotation = restElbow;
                Aim(upper, upperDirection, shoulder);
                Aim(elbow, lowerDirection, lower);
                foot.rotation = frame.rotation * Quaternion.AngleAxis(kick, Vector3.right) * restFoot;
            }

            void Aim(Transform pivot, Vector3 restAxis, Axis direction)
            {
                if (direction.LengthSquared() < 1e-6f) return;
                var target = frame.TransformDirection(UnityVector(direction));
                var rotation = pivot.rotation;
                pivot.rotation = Quaternion.FromToRotation(rotation * restAxis, target) * rotation;
            }
        }

        void Show(bool visible)
        {
            if (original) original.forceRenderingOff = visible || originalHidden;
            if (oldShapes != null)
                for (int i = 0; i < oldShapes.Length; ++i)
                    if (oldShapes[i]) oldShapes[i].enabled = !visible && oldEnabled[i];
            if (frame) frame.gameObject.SetActive(visible);
        }

        void OnEnable() { if (IsReady) Show(true); }
        void OnDisable() { if (IsReady) Show(false); }

        void Release()
        {
            Show(false);
            IsReady = false;
            if (finish) Destroy(finish);
            if (frame) Destroy(frame.gameObject);
        }

        void OnDestroy() { if (IsReady) Release(); }
    }
}
