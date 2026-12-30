// PULSE practice visuals only. The owner supplies input and decides what to attach, use or score.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class ResponderHand : MonoBehaviour
    {
        const string Folder = "ResponderHands/";
        const float Reach = .052f;
        enum Form { Rest, Cup, Fist, Point, Pinch, Press, Barrel, Phone, Flat, Handle, Bottle }

        public Transform ToolAnchor { get; private set; }
        public Transform Pinch { get; private set; }
        public Transform Palm { get; private set; }
        public bool Valid => skin && skin.sharedMesh && frame && ToolAnchor && Pinch && Palm;

        struct Seat
        {
            internal Form form;
            internal Vector3 centre;
            internal Quaternion rotation;
        }

        sealed class Model
        {
            internal Material finish;
            internal Mesh mesh;
            internal Matrix4x4 transform;
            internal readonly Dictionary<string, Seat> grips = new Dictionary<string, Seat>();
            internal readonly int[] keys = new int[Names.Length];
            internal readonly float[] full = new float[Names.Length];
            internal readonly Vector3[] palms = new Vector3[Names.Length];
            internal readonly Vector3[] tips = new Vector3[Names.Length];
            internal Vector3 pointer;
        }

        static readonly string[] Names = Enum.GetNames(typeof(Form));
        static readonly string[] Items = { "epinephrine", "water", "call", "monitor", "pressure",
            "protect", "tourniquet", "preserve", "safety", "shelter" };

        Model model;
        Transform frame;
        SkinnedMeshRenderer skin;
        Form leaf = Form.Rest;
        float weight = 1f;
        string attached;

        /// <summary>Create only the visual child. A missing model leaves the existing rig untouched.</summary>
        public static ResponderHand Mount(Transform grip, bool left)
        {
            if (!grip) return null;
            string label = left ? "Responder L" : "Responder R";
            var previous = grip.Find(label);
            if (previous && previous.TryGetComponent(out ResponderHand hand)) return hand;
            if (!Read(left, out Model source, out string error))
            {
                Debug.LogWarning("PULSE glove unavailable. " + error, grip);
                return null;
            }
            var root = Child(grip, label);
            hand = root.gameObject.AddComponent<ResponderHand>();
            hand.Assemble(source);
            return hand;
        }

        public static bool ValidatePack(out string problem) =>
            Read(false, out _, out problem) && Read(true, out _, out problem);

        static Transform Child(Transform parent, string label)
        {
            var node = new GameObject(label).transform;
            node.gameObject.layer = parent.gameObject.layer;
            node.SetParent(parent, false);
            return node;
        }

        void Assemble(Model source)
        {
            model = source;
            ToolAnchor = Child(transform, "Tool anchor");
            ToolAnchor.localPosition = Vector3.forward * Reach;
            frame = Child(transform, "Hand frame");
            frame.localPosition = ToolAnchor.localPosition;
            Palm = Child(frame, "Palm heel");
            Palm.localRotation = Quaternion.AngleAxis(90, Vector3.right);
            Pinch = Child(frame, "Finger pinch");

            // Keep the original FBX mesh and material shared. The metre references handle FBX axis parity.
            var visual = Child(frame, "Glove");
            Matrix4x4 m = model.transform;
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            visual.localPosition = m.GetColumn(3);
            visual.localRotation = Quaternion.LookRotation(z, y);
            visual.localScale = new Vector3(m.determinant < 0 ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude);
            skin = visual.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = model.mesh;
            skin.sharedMaterial = model.finish;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            skin.skinnedMotionVectors = false;
            // Include the whole curl envelope even when its neutral wrist has left the camera frustum.
            skin.localBounds = new Bounds(m.inverse.MultiplyPoint3x4(Vector3.zero),
                new Vector3(.32f / x.magnitude, .32f / y.magnitude, .32f / z.magnitude));
            for (int i = 0; i < model.mesh.blendShapeCount; i++) skin.SetBlendShapeWeight(i, 0);
            UpdateContacts();
        }

        /// <summary>Pass the held equipment ID or a gesture, otherwise null. Supply normalized controls and seconds.</summary>
        public void Pose(float grip, float trigger, string actionId, bool pointing, float dt)
        {
            if (!Valid) return;
            dt = float.IsFinite(dt) ? Mathf.Clamp(dt, 0, .2f) : 0;
            grip = float.IsFinite(grip) ? Mathf.Clamp01(grip) : 0;
            trigger = float.IsFinite(trigger) ? Mathf.Clamp01(trigger) : 0;
            bool holding = model.grips.TryGetValue(actionId ?? string.Empty, out Seat seat);
            float target = 1f;
            if (!holding)
            {
                seat.rotation = Quaternion.identity;
                switch (actionId)
                {
                    case "backblows":
                        seat.rotation = Quaternion.AngleAxis(-90, Vector3.right);
                        seat.form = Form.Press;
                        break;
                    case "press": case "rub": seat.form = Form.Press; break;
                    case "thrusts": case "fist": seat.form = Form.Fist; break;
                    case "pinch": case "loosen": seat.form = Form.Pinch; break;
                    default:
                        if (pointing)
                        {
                            seat.form = Form.Point;
                            seat.centre = new Vector3(model.pointer.x, model.pointer.y, 0);
                        }
                        else
                        {
                            float curl = Mathf.Max(grip, trigger);
                            seat.form = curl < .5f ? Form.Rest : trigger > grip ? Form.Pinch : Form.Fist;
                            target = Mathf.Abs(2 * curl - 1);
                        }
                        break;
                }
            }

            // An acquired item is already visible. Seat the hand with it on that very frame so
            // fingertips never sweep through a tip. Free motion and release use an intermediate curl.
            bool acquired = holding && attached != actionId;
            attached = holding ? actionId : null;
            if (acquired && seat.form == Form.Barrel) target = .93f;
            Blend(seat.form, target, dt, acquired);
            Quaternion q = seat.rotation;
            Vector3 at = ToolAnchor.localPosition - q * seat.centre;
            frame.localRotation = holding ? q : Quaternion.RotateTowards(frame.localRotation, q, 1350 * dt);
            frame.localPosition = holding ? at : Vector3.MoveTowards(frame.localPosition, at, 1.1f * dt);
        }

        void Blend(Form requested, float goal, float dt, bool acquired)
        {
            // Direct Point-to-Fist interpolation folds the index through itself. Every free
            // transition instead passes through Cup. Only Cup and at most one other key are live.
            Form previous = leaf;
            float old = weight;
            float travel = dt * 15;
            if (acquired)
            {
                leaf = requested;
                weight = goal;
            }
            else
            {
                if (leaf != requested)
                {
                    float spent = Mathf.Min(weight, travel);
                    weight -= spent;
                    travel -= spent;
                    if (weight <= 0) leaf = requested;
                }
                if (leaf == requested) weight = Mathf.MoveTowards(weight, goal, travel);
            }
            if (leaf == previous && weight == old) return;
            if (previous != Form.Rest && previous != leaf) skin.SetBlendShapeWeight(model.keys[(int)previous], 0);
            skin.SetBlendShapeWeight(model.keys[(int)Form.Cup], model.full[(int)Form.Cup] * (1 - weight));
            if (leaf != Form.Rest) skin.SetBlendShapeWeight(model.keys[(int)leaf], model.full[(int)leaf] * weight);
            UpdateContacts();
        }

        void UpdateContacts()
        {
            Palm.localPosition = Vector3.Lerp(model.palms[(int)Form.Cup], model.palms[(int)leaf], weight);
            Pinch.localPosition = Vector3.Lerp(model.tips[(int)Form.Cup], model.tips[(int)leaf], weight);
        }

        static Form Grasp(string id) => id switch
        {
            "epinephrine" => Form.Barrel,
            "call" => Form.Phone,
            "water" => Form.Bottle,
            "preserve" => Form.Handle,
            "safety" or "shelter" => Form.Press,
            _ => Form.Flat
        };

        static bool Read(bool left, out Model data, out string problem)
        {
            data = null;
            string id = left ? "Left" : "Right";
            var source = Resources.Load<GameObject>(Folder + id);
            var finish = Resources.Load<Material>(Folder + "ResponderGlove");
            problem = "Missing " + id + " glove or surface.";
            if (!source || !finish || !finish.mainTexture || !finish.shader ||
                finish.shader.name != "PULSE/Field equipment" ||
                (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !finish.shader.isSupported)) return false;
            var skin = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var filter = source.GetComponentInChildren<MeshFilter>(true);
            Mesh mesh = skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
            problem = "Check " + id + " FBX geometry and blend shape import.";
            if (!mesh || mesh.vertexCount == 0 || mesh.subMeshCount != 1 ||
                mesh.blendShapeCount != Names.Length - 1) return false;
            var nodes = new Dictionary<string, Vector3>();
            foreach (var node in source.GetComponentsInChildren<Transform>(true)) nodes[node.name] = node.position;
            if (!nodes.TryGetValue("Origin", out Vector3 origin) || !nodes.ContainsKey("Pointer")) return false;
            Matrix4x4 basis = Matrix4x4.identity;
            string[] axes = { "Right", "Up", "Forward" };
            for (int i = 0; i < axes.Length; ++i)
            {
                if (!nodes.TryGetValue(axes[i], out Vector3 axis)) return false;
                basis.SetColumn(i, axis - origin);
            }
            basis.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1));
            if (Mathf.Abs(basis.determinant) < 1e-12f) return false;
            var inverse = basis.inverse;
            Vector3 Point(string key) => inverse.MultiplyPoint3x4(nodes[key]);
            var calibrated = inverse * (skin ? skin.transform : filter.transform).localToWorldMatrix;
            if (Mathf.Abs(calibrated.determinant) < 1e-12f) return false;
            var model = new Model { mesh = mesh, finish = finish, transform = calibrated, pointer = Point("Pointer") };
            for (int i = 0; i < Names.Length; ++i)
            {
                string name = Names[i];
                if (!nodes.ContainsKey("Palm_" + name) || !nodes.ContainsKey("Pinch_" + name)) return false;
                model.palms[i] = Point("Palm_" + name);
                model.tips[i] = Point("Pinch_" + name);
                if (i == 0) continue;
                int key = -1;
                for (int j = 0; j < mesh.blendShapeCount; ++j)
                {
                    string label = mesh.GetBlendShapeName(j);
                    if (label == name || label.EndsWith("." + name, StringComparison.Ordinal)) key = j;
                }
                if (key < 0 || mesh.GetBlendShapeFrameCount(key) != 1) return false;
                float full = mesh.GetBlendShapeFrameWeight(key, 0);
                if (!float.IsFinite(full) || full <= 0) return false;
                model.full[i] = full;
                model.keys[i] = key;
            }
            foreach (string item in Items)
            {
                problem = "Check " + id + " grip references for " + item + ".";
                if (!nodes.ContainsKey("Grip_" + item) || !nodes.ContainsKey("Sight_" + item) ||
                    !nodes.ContainsKey("Dorsal_" + item)) return false;
                Vector3 grip = Point("Grip_" + item);
                Vector3 z = Point("Sight_" + item) - grip;
                Vector3 y = Point("Dorsal_" + item) - grip;
                if (Vector3.Cross(y, z).sqrMagnitude < 1e-8f) return false;
                model.grips[item] = new Seat { form = Grasp(item), centre = grip,
                    rotation = Quaternion.Inverse(Quaternion.LookRotation(z, y)) };
            }
            data = model;
            problem = string.Empty;
            return true;
        }
    }
}
