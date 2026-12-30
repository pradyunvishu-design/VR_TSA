// The encounter places the floor root. This fixture adds a visual stand and one case attachment.
using UnityEngine;

namespace First180.Practice
{
    public static class FieldStand
    {
        const string Label = "Folding recovery stand";
        const string Anchor = "Recovery case seat";

        /// <summary>
        /// Put a deployed stand at the floor center. Pass the returned frame to RecoveryArt.Create.
        /// Local +Y points up and +Z points away from the player, toward the hinge.
        /// </summary>
        public static Transform Mount(Transform root)
        {
            if (!root) return null;
            Transform existing = root.Find(Label);
            if (existing) return existing.Find(Anchor);
            Vector3 scale = root.lossyScale;
            if (!float.IsFinite(scale.sqrMagnitude) || Mathf.Abs(scale.x) < 1e-6f ||
                Mathf.Abs(scale.y) < 1e-6f || Mathf.Abs(scale.z) < 1e-6f) return null;
            if (!Read(out var mesh, out var finish, out var matrix, out var seat)) return null;

            Transform stand = Child(root, Label);
            stand.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            Transform part = Child(stand, "Worktop and folding legs");
            Vector3 x = matrix.GetColumn(0), y = matrix.GetColumn(1), z = matrix.GetColumn(2);
            part.localPosition = matrix.GetColumn(3);
            part.localRotation = Quaternion.LookRotation(z, y);
            part.localScale = new Vector3(matrix.determinant < 0 ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            Transform socket = Child(stand, Anchor);
            socket.localPosition = seat;
            return socket;
        }

        static Transform Child(Transform parent, string label)
        {
            var node = new GameObject(label).transform;
            node.gameObject.layer = parent.gameObject.layer;
            node.SetParent(parent, false);
            return node;
        }

        public static bool ValidatePack(out string problem)
        {
            bool ok = Read(out _, out _, out _, out _);
            problem = ok ? string.Empty : "Missing PULSE recovery stand, field finish or mounting references.";
            return ok;
        }

        static bool Read(out Mesh mesh, out Material finish, out Matrix4x4 matrix, out Vector3 seat)
        {
            mesh = null;
            seat = Vector3.zero;
            matrix = Matrix4x4.identity;
            finish = RecoveryArt.Surface();
            var source = Resources.Load<GameObject>("FieldStand/Stand");
            if (!source || !finish) return false;
            var parts = source.GetComponentsInChildren<MeshFilter>(true);
            if (parts.Length != 1 || !parts[0].sharedMesh || parts[0].sharedMesh.vertexCount == 0 ||
                parts[0].sharedMesh.subMeshCount != 1) return false;
            Transform origin = null, right = null, up = null, forward = null, socket = null;
            foreach (var node in source.GetComponentsInChildren<Transform>(true))
            {
                switch (node.name)
                {
                    case "Origin": origin = node; break;
                    case "Right": right = node; break;
                    case "Up": up = node; break;
                    case "Forward": forward = node; break;
                    case "Seat": socket = node; break;
                }
            }
            if (!origin || !right || !up || !forward || !socket) return false;
            // These four FBX locators span a metre in each direction irrespective of importer axes.
            Matrix4x4 basis = Matrix4x4.identity;
            basis.SetColumn(0, right.position - origin.position);
            basis.SetColumn(1, up.position - origin.position);
            basis.SetColumn(2, forward.position - origin.position);
            basis.SetColumn(3, new Vector4(origin.position.x, origin.position.y, origin.position.z, 1));
            if (!float.IsFinite(basis.determinant) || Mathf.Abs(basis.determinant) < 1e-12f) return false;
            Matrix4x4 inverse = basis.inverse;
            matrix = inverse * parts[0].transform.localToWorldMatrix;
            seat = inverse.MultiplyPoint3x4(socket.position);
            mesh = parts[0].sharedMesh;
            return float.IsFinite(matrix.determinant) && Mathf.Abs(matrix.determinant) > 1e-12f &&
                Vector3.Distance(seat, new Vector3(.187f, .895f, 0f)) < .0002f;
        }
    }
}
