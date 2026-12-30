using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Closed cloth sleeve, with a rounded end and wrapped edge. This avoids showing
    // open geometry or an uncovered injury from any viewing angle.
    internal sealed class PulseDressing
    {
        readonly Transform sleeve;
        readonly Material material;
        readonly Mesh mesh;
        readonly float width;

        internal PulseDressing(Transform owner, Shader shader, Color dye, float width, string label)
        {
            this.width = width;
            sleeve = new GameObject(label).transform;
            sleeve.SetParent(owner, false);
            sleeve.gameObject.SetActive(false);
            mesh = MakeSleeve();
            material = new Material(shader) { name = label + " | woven", hideFlags = HideFlags.DontSave };
            material.SetColor("_Tint", dye);
            material.SetFloat("_Woven", 1f);
            var filter = sleeve.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = sleeve.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public bool Visible => sleeve && sleeve.gameObject.activeSelf;

        public void Place(bool visible, Vector3 start, Vector3 end, Vector3 front, float stain = 0f)
        {
            if (sleeve.gameObject.activeSelf != visible) sleeve.gameObject.SetActive(visible);
            if (!visible) return;
            Vector3 up = end - start;
            float length = Mathf.Max(.001f, up.magnitude);
            up /= length;
            Vector3 toward = Vector3.ProjectOnPlane(front, up);
            if (toward.sqrMagnitude < .0001f) toward = Vector3.Cross(up, Vector3.right);
            if (toward.sqrMagnitude < .0001f) toward = Vector3.Cross(up, Vector3.forward);
            sleeve.SetPositionAndRotation((start + end) * .5f, Quaternion.LookRotation(toward.normalized, up));
            sleeve.localScale = new Vector3(width, length, width);
            material.SetFloat("_Stain", stain);
        }

        public void Dispose()
        {
            if (material) Object.Destroy(material);
            if (mesh) Object.Destroy(mesh);
        }

        static Mesh MakeSleeve()
        {
            const int along = 18;
            float[] radius = { 0f, .79f, .97f, 1f, .985f, 1.014f, .985f, 1f, .97f, .78f, 0f };
            float[] y = { -.5f, -.493f, -.46f, -.38f, -.23f, -.19f, .11f, .18f, .38f, .475f, .5f };
            int pitch = along + 1;
            var positions = new Vector3[radius.Length * pitch];
            var normals = new Vector3[positions.Length];
            var uv = new Vector2[positions.Length];
            var triangles = new int[(radius.Length - 1) * along * 6];
            int offset = 0;
            for (int j = 0; j < radius.Length; j++)
            {
                for (int i = 0; i <= along; i++)
                {
                    float angle = (i / (float)along - .5f) * 2f * Mathf.PI;
                    int k = j * pitch + i;
                    var outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    positions[k] = Vector3.up * y[j] + outward * radius[j];
                    int prev = Mathf.Max(j - 1, 0), next = Mathf.Min(j + 1, radius.Length - 1);
                    normals[k] = (outward * (y[next] - y[prev]) + Vector3.up * (radius[prev] - radius[next])).normalized;
                    uv[k] = new Vector2(i / (float)along, y[j] + .5f);
                    if (j == 0 || i == 0) continue;
                    triangles[offset++] = k - pitch - 1;
                    triangles[offset++] = k - pitch;
                    triangles[offset++] = k;
                    triangles[offset++] = k - pitch - 1;
                    triangles[offset++] = k;
                    triangles[offset++] = k - 1;
                }
            }
            var result = new Mesh { name = "PULSE | soft helical cover", hideFlags = HideFlags.DontSave };
            result.vertices = positions;
            result.normals = normals;
            result.uv = uv;
            result.triangles = triangles;
            result.RecalculateBounds();
            return result;
        }
    }
}
