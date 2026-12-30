// PULSE practice equipment. These are visuals only. Input, gameplay and scoring remain with TreatmentManager.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public sealed class FieldInstrument : MonoBehaviour
    {
        const string Folder = "FieldKit/";
        const float Tray = -.083f;
        const float GuardTravel = .016f;
        const float ReferenceArm = .046f;
        static readonly string[] Models =
        {
            "safety", "call", "epinephrine", "backblows", "thrusts", "pressure", "tourniquet",
            "preserve", "shelter", "protect", "monitor", "water", "rub", "loosen",
            "kit", "tourniquet_applied", "pressure_applied"
        };

        public Transform GripPoint { get; private set; }
        public Transform ContactPoint { get; private set; }
        public Transform CapGrip { get; private set; }
        public Transform Windlass { get; private set; }
        // On the applied device these sit on the buckle return and time tab in local metres.
        public Vector3 StrapTip => buckle ? buckle.TransformPoint(returnDirection * .061f) : transform.position;
        public Vector3 ClipPoint => mount ? mount.TransformPoint(new Vector3(.042f,0f,-.078f)) : transform.position;
        public Transform LidGrip { get; private set; }
        public Transform LidPivot { get; private set; }
        public string Id { get; private set; }

        readonly List<Renderer> originals = new List<Renderer>(2);
        Transform pose, guard, clasp, display, riser;
        Transform band, mount, buckle;
        Vector3 spindleSeat, returnDirection;
        Transform[] slots;
        Vector3 capSeat;
        float rest;

        /// <summary>Mount once on an existing tool. Never changes gameplay colliders, labels or grab pivots.</summary>
        public static FieldInstrument Mount(TreatmentTool tool)
        {
            if (!tool) return null;
            var existing = tool.GetComponentInChildren<FieldInstrument>(true);
            if (existing) return existing;
            var art = Create(tool.actionId, tool.transform);
            if (!art) return null;
            art.rest = Tray;
            art.SetHeld(tool.Held);
            foreach (Transform child in tool.transform)
            {
                if (child.name != "Equipment model" && child.name != "Tool body") continue;
                foreach (var renderer in child.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!renderer.enabled) continue;
                    art.originals.Add(renderer);
                    renderer.enabled = false;
                }
            }
            return art;
        }

        // A case rests on its local XZ plane. Both applied devices wrap local +Y with the front at -Z.
        public static FieldInstrument Create(string id, Transform parent)
        {
            if (Array.IndexOf(Models, id) < 0) return null;
            if (!Read(id, out var asset, out var issue))
            {
                Debug.LogWarning("PULSE equipment retained. " + issue, parent);
                return null;
            }
            var root = Node("Field instrument " + id, parent, Vector3.zero);
            var instance = root.gameObject.AddComponent<FieldInstrument>();
            instance.Id = id;
            instance.Assemble(asset);
            return instance;
        }

        // Diagnostic path for the Editor and build smoke tests. No scene, camera, audio or input required.
        public static bool ValidatePack(out string problem)
        {
            foreach (var model in Models)
                if (!Read(model, out _, out problem)) return false;
            problem = string.Empty;
            return true;
        }

        /// <summary>Slot 0–2 is the front row. Slot 3–5 is the back. Parent a tool at local identity.</summary>
        public Transform Slot(int i) => slots != null && i >= 0 && i < slots.Length ? slots[i] : null;

        public void SetHeld(bool held)
        {
            float tilt = Id switch
            {
                "call" or "monitor" => -62,
                "pressure" or "tourniquet" or "protect" => -90,
                "backblows" or "thrusts" or "rub" or "loosen" => 90,
                _ => 0
            };
            pose.localRotation = held ? Quaternion.AngleAxis(tilt, Vector3.right) : Quaternion.identity;
            pose.localPosition = held ? -(pose.localRotation * GripPoint.localPosition) : Vector3.up * rest;
        }

        // Move the cap along the barrel. A partial grab can be cancelled by returning to zero.
        public void SetCapPull(float metres)
        {
            if (CapGrip) CapGrip.localPosition = capSeat + Vector3.back * Mathf.Clamp(metres, 0, .09f);
        }

        public void SetCapRemoved(bool removed)
        {
            if (!CapGrip) return;
            if (!removed) SetCapPull(0);
            CapGrip.gameObject.SetActive(!removed);
        }

        public void SetGuardExtended(bool extended)
        {
            if (guard) guard.localPosition = extended ? Vector3.forward * GuardTravel : Vector3.zero;
        }

        public void SetWindlass(float turns, bool locked)
        {
            if (!Windlass) return;
            var axis = Id == "tourniquet_applied" ? Vector3.back : Vector3.up;
            bool raised = !locked && (Id == "tourniquet_applied" || Mathf.Abs(turns) > .001f);
            Windlass.localPosition = spindleSeat + axis * (raised ? .012f : 0f);
            riser.gameObject.SetActive(raised);
            Windlass.localRotation = Quaternion.AngleAxis(locked ? 0f : turns * 360f, axis);
            clasp.gameObject.SetActive(locked);
        }

        public void SetOpen(float fraction)
        {
            if (LidPivot) LidPivot.localRotation = Quaternion.AngleAxis(104f * Mathf.Clamp01(fraction), Vector3.right);
        }

        public void SetCallActive(bool active)
        {
            if (display) display.gameObject.SetActive(active);
        }

        public void FitArm(float radiusMetres)
        {
            if (Id != "tourniquet_applied" && Id != "pressure_applied") return;
            // Only the textile follows the arm radius. The rigid bar and clip retain their dimensions.
            float radius = Mathf.Clamp(radiusMetres, .025f, .120f);
            float radialScale = radius / ReferenceArm;
            band.localScale = new Vector3(radialScale, 1f, radialScale);
            float outside = Id == "tourniquet_applied" ? .0497f : .0528f;
            mount.localPosition = Vector3.back * (outside * (radialScale - 1f));
            if (buckle) buckle.localPosition = returnDirection * (outside * (radialScale - 1f));
        }

        public void ResetVisual()
        {
            SetHeld(false);
            SetCapRemoved(false);
            SetGuardExtended(false);
            SetWindlass(0, false);
            SetOpen(0);
            SetCallActive(false);
            FitArm(ReferenceArm);
        }

        void OnDestroy()
        {
            foreach (var renderer in originals) if (renderer) renderer.enabled = true;
        }

        static Transform Node(string name, Transform parent, Vector3 at)
        {
            var child = new GameObject(name).transform;
            if (parent) child.gameObject.layer = parent.gameObject.layer;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        void Assemble(Model model)
        {
            pose = Node("Equipment pose", transform, Vector3.zero);
            GripPoint = Node("Grip", pose, model.Point("Grip"));
            if (Id == "epinephrine")
            {
                capSeat = model.Point("CapGrip");
                CapGrip = Node("Cap grip", pose, capSeat);
                guard = Node("Guard slide", pose, Vector3.zero);
            }
            if (Id == "tourniquet_applied" || Id == "pressure_applied")
            {
                band = Node("Wrap", pose, Vector3.zero);
                mount = Node("Fitted hardware", pose, Vector3.zero);
                if (Id == "tourniquet_applied")
                {
                    buckle = Node("Return buckle", pose, Vector3.zero);
                    returnDirection = model.Point("ReturnPivot").normalized;
                }
            }
            ContactPoint = Node("Contact", guard ? guard : band ? band : pose, model.Point("Contact"));
            if (Id == "kit" || Id == "preserve")
            {
                Vector3 pivot = model.Point("Hinge");
                LidPivot = Node("Hinge", pose, pivot);
                LidGrip = Node("Lid grip", LidPivot, model.Point("Handle") - pivot);
            }
            if (Id == "kit")
            {
                slots = new Transform[6];
                for (int i = 0; i < slots.Length; ++i)
                    slots[i] = Node("Slot " + i, pose, model.Point("Slot" + i));
            }
            if (Id == "tourniquet" || Id == "tourniquet_applied")
            {
                spindleSeat = model.Point("Spindle");
                Windlass = Node("Windlass pivot", mount ? mount : pose, spindleSeat);
            }

            foreach (var filter in model.meshes)
            {
                var name = filter.name;
                var pivot = name == "Lid" ? LidPivot : name == "Cap" ? CapGrip :
                    name == "Guard" ? guard : name == "Rod" ? Windlass :
                    name == "Return" ? buckle : name == "Body" && band ? band : mount ? mount : pose;
                // All mesh data is shared by instances. Empty pivots stay in metres, with +Z forward.
                Matrix4x4 local = model.basis * filter.transform.localToWorldMatrix;
                var visual = Node(name, pivot, (Vector3)local.GetColumn(3) - pivot.localPosition);
                Vector3 x = local.GetColumn(0), y = local.GetColumn(1), z = local.GetColumn(2);
                visual.localRotation = Quaternion.LookRotation(z, y);
                visual.localScale = new Vector3(local.determinant < 0 ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude);
                visual.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                visual.gameObject.AddComponent<MeshRenderer>().sharedMaterial = model.finish;
                if (name == "Lock") clasp = visual;
                if (name == "Riser") riser = visual;
                if (name == "Connected") display = visual;
            }
            ResetVisual();
        }

        sealed class Model
        {
            internal Material finish;
            internal Matrix4x4 basis;
            internal MeshFilter[] meshes;
            internal readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
            internal Vector3 Point(string key) => basis.MultiplyPoint3x4(nodes[key].position);
        }

        // The four metre references handle both Unity FBX import conventions, including mirrored axes.
        static bool Read(string id, out Model model, out string problem)
        {
            model = null;
            problem = "Missing model, finish or survey points on " + id;
            var source = Resources.Load<GameObject>(Folder + id);
            var finish = Resources.Load<Material>(Folder + "FieldSurface");
            if (!source || !finish || !finish.mainTexture || !finish.shader ||
                finish.shader.name != "PULSE/Field equipment" ||
                (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null && !finish.shader.isSupported))
                return false;
            var data = new Model { finish = finish, meshes = source.GetComponentsInChildren<MeshFilter>(true) };
            foreach (var part in source.GetComponentsInChildren<Transform>(true)) data.nodes[part.name] = part;
            bool Has(params string[] names) => Array.TrueForAll(names, key => data.nodes.ContainsKey(key));
            if (!Has("Origin", "Right", "Up", "Forward", "Grip", "Contact", "Body")) return false;
            if (id == "epinephrine" && !Has("CapGrip")) return false;
            if ((id == "tourniquet" || id == "tourniquet_applied") && !Has("Spindle")) return false;
            if (id == "tourniquet_applied" && !Has("ReturnPivot")) return false;
            if ((id == "preserve" || id == "kit") && !Has("Hinge", "Handle")) return false;
            if (id == "kit" && !Has("Slot0", "Slot1", "Slot2", "Slot3", "Slot4", "Slot5")) return false;
            Vector3 origin = data.nodes["Origin"].position;
            var basis = Matrix4x4.identity;
            string[] axes = { "Right", "Up", "Forward" };
            for (int i = 0; i < axes.Length; ++i) basis.SetColumn(i, data.nodes[axes[i]].position - origin);
            basis.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1f));
            if (Mathf.Abs(basis.determinant) < 1e-12f) return false;
            data.basis = basis.inverse;
            problem = "Missing or invalid mesh in " + id;
            string[] required = id switch
            {
                "kit" or "preserve" => new[] { "Body", "Lid" },
                "epinephrine" => new[] { "Body", "Cap", "Guard" },
                "call" => new[] { "Body", "Connected" },
                "tourniquet" => new[] { "Body", "Rod", "Riser", "Lock" },
                "tourniquet_applied" => new[] { "Body", "Rod", "Riser", "Lock", "Mount", "Return" },
                "pressure_applied" => new[] { "Body", "Mount" },
                _ => new[] { "Body" }
            };
            if (data.meshes.Length != required.Length ||
                !Array.TrueForAll(required, key => Array.Exists(data.meshes, mesh => mesh.name == key)))
                return false;
            foreach (var filter in data.meshes)
            {
                var mesh = filter.sharedMesh;
                if (!mesh || mesh.vertexCount == 0 || mesh.subMeshCount != 1) return false;
            }
            model = data;
            problem = string.Empty;
            return true;
        }
    }
}
