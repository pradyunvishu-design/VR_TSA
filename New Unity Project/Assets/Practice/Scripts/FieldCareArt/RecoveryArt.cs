// Visual milestones for the workshop. The owning encounter supplies every state and interaction.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class RecoveryArt : MonoBehaviour
    {
        public const float OpenDegrees = 100f;
        public Transform Parcel { get; private set; }
        public Transform Bay { get; private set; }
        public Transform WrapGrip { get; private set; }
        public Transform SealGrip { get; private set; }
        public Transform CoolantGrip { get; private set; }
        public Transform LidGrip { get; private set; }
        public Transform LidPivot { get; private set; }
        public bool Valid => Parcel && Bay && WrapGrip && SealGrip && CoolantGrip && LidGrip &&
            LidPivot && covered && wrapped && sealedBag && cloth && pouch && coolant;

        const string Label = "Recovery station";
        static readonly string[] Parts = { "Body", "Lid", "Board", "Covered", "Wrapped", "Sealed",
            "Folded", "EmptyBag", "Coolant" };

        GameObject covered, wrapped, sealedBag, cloth, pouch;
        Transform coolant;
        Vector3 home, coolHome, coolBay;
        bool offset, inCase;

        /// <summary>Place the case bottom at the parent origin. Local +Y is up and +Z faces the hinge.</summary>
        public static RecoveryArt Create(Transform parent)
        {
            if (!parent) return null;
            Transform old = parent.Find(Label);
            if (old && old.TryGetComponent(out RecoveryArt existing)) return existing;
            if (!Read(out var source, out string error))
            {
                Debug.LogWarning(error, parent);
                return null;
            }
            // A scaled table or worktop must not resize the equipment. This is a
            // one-time mount. The supplied attachment frame should stay rigid.
            var scale = parent.lossyScale;
            if (!float.IsFinite(scale.sqrMagnitude) || Mathf.Abs(scale.x) < 1e-6f ||
                Mathf.Abs(scale.y) < 1e-6f || Mathf.Abs(scale.z) < 1e-6f) return null;
            var root = Add(parent, Label, Vector3.zero);
            root.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            var art = root.gameObject.AddComponent<RecoveryArt>();
            art.Assemble(source);
            return art;
        }

        public static bool ValidatePack(out string problem) => Read(out _, out problem);

        /// <summary>Apply independent milestones. Moving the lid does not change the parcel or coolant.</summary>
        public void Set(bool wrapped, bool sealedBag, bool packed, bool coolant, float open01)
        {
            if (!Valid) return;
            covered.SetActive(!wrapped && !sealedBag);
            this.wrapped.SetActive(wrapped && !sealedBag);
            this.sealedBag.SetActive(sealedBag);
            cloth.SetActive(!wrapped && !sealedBag);
            pouch.SetActive(!sealedBag);
            this.coolant.localPosition = coolant ? coolBay : coolHome;
            inCase = packed;
            if (!offset || packed) ResetParcelOffset();
            float fraction = float.IsFinite(open01) ? Mathf.Clamp01(open01) : 0;
            LidPivot.localRotation = Quaternion.AngleAxis(OpenDegrees * fraction, Vector3.right);
        }

        /// <summary>Absolute case-local pose in metres. No reparenting or input sampling.</summary>
        public void SetParcelOffset(Vector3 localPosition, Quaternion localRotation)
        {
            if (!Valid || !float.IsFinite(localPosition.sqrMagnitude) ||
                !float.IsFinite(Quaternion.Dot(localRotation, localRotation))) return;
            offset = true;
            Parcel.SetLocalPositionAndRotation(localPosition, localRotation.normalized);
        }

        public void ResetParcelOffset()
        {
            offset = false;
            if (Parcel && Bay) Parcel.SetLocalPositionAndRotation(inCase ? Bay.localPosition : home, Quaternion.identity);
        }

        static Transform Add(Transform parent, string label, Vector3 point)
        {
            var node = new GameObject(label).transform;
            node.gameObject.layer = parent.gameObject.layer;
            node.SetParent(parent, false);
            node.localPosition = point;
            return node;
        }

        void Assemble(Source model)
        {
            home = model.Point("Home");
            coolHome = model.Point("CoolantHome");
            coolBay = model.Point("CoolantGrip");
            Parcel = Add(transform, "Covered parcel", home);
            Bay = Add(transform, "Dry compartment", model.Point("Bay"));
            WrapGrip = Add(transform, "Wrap grip", model.Point("WrapGrip"));
            SealGrip = Add(transform, "Seal grip", model.Point("SealGrip"));
            coolant = Add(transform, "Outer coolant pouch", coolBay);
            CoolantGrip = Add(coolant, "Cooling grip", Vector3.zero);
            LidPivot = Add(transform, "Hinge", model.Point("Hinge"));
            LidGrip = Add(LidPivot, "Lid grip", model.Point("Handle") - LidPivot.localPosition);
            foreach (var filter in model.meshes)
            {
                Transform pivot = filter.name switch
                {
                    "Lid" => LidPivot,
                    "Covered" or "Wrapped" or "Sealed" => Parcel,
                    "Coolant" => coolant,
                    _ => transform
                };
                Matrix4x4 local = model.inverse * filter.transform.localToWorldMatrix;
                Vector3 origin = pivot == transform ? Vector3.zero : pivot.localPosition;
                var node = Add(pivot, filter.name, (Vector3)local.GetColumn(3) - origin);
                Vector3 x = local.GetColumn(0), y = local.GetColumn(1), z = local.GetColumn(2);
                node.localRotation = Quaternion.LookRotation(z, y);
                node.localScale = new Vector3(local.determinant < 0 ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude);
                var part = node.gameObject;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = model.finish;
                switch (filter.name)
                {
                    case "Covered": covered = part; break;
                    case "Wrapped": wrapped = part; break;
                    case "Sealed": sealedBag = part; break;
                    case "Folded": cloth = part; break;
                    case "EmptyBag": pouch = part; break;
                }
            }
            Set(false, false, false, false, 0);
        }

        internal static Material Surface()
        {
            var mat = Resources.Load<Material>("FieldKit/FieldSurface");
            if (!mat || !mat.mainTexture || !mat.shader || mat.shader.name != "PULSE/Field equipment") return null;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !mat.shader.isSupported) return null;
            return mat;
        }

        sealed class Source
        {
            internal Material finish;
            internal MeshFilter[] meshes;
            internal Matrix4x4 inverse;
            internal readonly Dictionary<string, Vector3> markers = new Dictionary<string, Vector3>();
            internal Vector3 Point(string key) => inverse.MultiplyPoint3x4(markers[key]);
        }

        static bool Read(out Source result, out string problem)
        {
            result = null;
            var asset = Resources.Load<GameObject>("FieldCareArt/Recovery");
            var mat = Surface();
            problem = "PULSE recovery case or field equipment material missing.";
            if (!asset || !mat) return false;
            var model = new Source { finish = mat, meshes = asset.GetComponentsInChildren<MeshFilter>(true) };
            problem = "PULSE recovery case needs each movable panel and original reference frame.";
            if (model.meshes.Length != Parts.Length || !Array.TrueForAll(Parts,
                name => Array.Exists(model.meshes, part => part.name == name && part.sharedMesh &&
                    part.sharedMesh.vertexCount > 0 && part.sharedMesh.subMeshCount == 1))) return false;
            foreach (var node in asset.GetComponentsInChildren<Transform>(true)) model.markers[node.name] = node.position;
            foreach (var key in new[] { "Origin", "Right", "Up", "Forward", "Hinge", "Handle", "Home", "Bay",
                "WrapGrip", "SealGrip", "CoolantGrip", "CoolantHome" })
                if (!model.markers.ContainsKey(key)) return false;
            Matrix4x4 basis = Matrix4x4.identity;
            Vector3 origin = model.markers["Origin"];
            basis.SetColumn(0, model.markers["Right"] - origin);
            basis.SetColumn(1, model.markers["Up"] - origin);
            basis.SetColumn(2, model.markers["Forward"] - origin);
            basis.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1));
            if (!float.IsFinite(basis.determinant) || Mathf.Abs(basis.determinant) < 1e-12f) return false;
            model.inverse = basis.inverse;
            result = model;
            problem = string.Empty;
            return true;
        }
    }
}
