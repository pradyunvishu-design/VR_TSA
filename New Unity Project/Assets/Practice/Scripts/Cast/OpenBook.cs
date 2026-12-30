using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    // A stitched spine, page block and a few rows of ink. No imported fonts or printed content.
    internal static class OpenBook
    {
        internal static Mesh Create()
        {
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };

            Vector3 Page(float x, float z, float offset)
            {
                float u = Mathf.Clamp01(Mathf.Abs(x) / .134f);
                return new Vector3(x, offset + .018f * Mathf.Sin(2.48f * u) + .007f * u, z);
            }
            void Quad(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                triangles[material].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            void Strip(int material, float x0, float x1, float z0, float z1, float y, bool reverse = false)
            {
                if (reverse) (x0, x1) = (x1, x0);
                Quad(material, Page(x0, z0, y), Page(x0, z1, y), Page(x1, z1, y), Page(x1, z0, y));
            }

            const float width = .134f, edge = .094f, thickness = .009f;
            for (int i = -6; i < 6; ++i)
            {
                float a = i * (width / 6f);
                float b = (i + 1) * (width / 6f);
                Strip(0, a, b, -edge, edge, 0f);
                Strip(1, a, b, -edge, edge, -thickness, true);
                Quad(0, Page(a, -edge, -thickness), Page(a, -edge, 0f),
                    Page(b, -edge, 0f), Page(b, -edge, -thickness));
                Quad(0, Page(b, edge, -thickness), Page(b, edge, 0f),
                    Page(a, edge, 0f), Page(a, edge, -thickness));
                if (i == -6 || i == 5) continue;
                for (int line = 0; line < 12; ++line)
                {
                    if (line == 3 || line == 8 || i == 4 && line % 3 == 2) continue;
                    float y = .066f - line * .011f;
                    Strip(line == 0 ? 1 : 2, a + (i == 0 ? .012f : 0f), b - (i == -1 ? .012f : 0f),
                        y, y + (line == 0 ? .0045f : .0012f), .0007f);
                }
            }
            foreach (float sign in new[] { -1f, 1f })
            {
                float x = width * sign, z = edge * sign;
                Quad(0, Page(x, -z, 0f), Page(x, z, 0f), Page(x, z, -thickness), Page(x, -z, -thickness));
            }
            var mesh = new Mesh { name = "Bound paper • open spread", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; ++i) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
