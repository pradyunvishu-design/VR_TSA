// Extra doubles for the managed Trail fixture. These count submissions, not GPU work.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public enum MeshUpdateFlags { DontRecalculateBounds }
}

namespace UnityEngine
{
    public partial class MeshRenderer
    {
        public Bounds bounds;
        public bool receiveShadows = true;
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class ParticleSystemRenderer : MeshRenderer { }
    public struct Bounds
    {
        public Vector3 min, max;
        public Bounds(Vector3 centre, Vector3 size) { min = centre - size * .5f; max = centre + size * .5f; }
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r,byte g,byte b,byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }
    public static partial class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180;
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static float Cos(float x) => MathF.Cos(x);
    }
    public class Mesh : Object
    {
        public string name;
        public Vector3[] vertices;
        public Color32[] colors32;
        public Vector2[] uv;
        public int[] triangles;
        public int subMeshCount = 1;
        public uint GetIndexCount(int slot) => (uint)triangles.Length;
        public int moves, tints;
        public Bounds bounds;

        public void MarkDynamic() { }
        public void SetVertices(Vector3[] v, int offset, int count, Rendering.MeshUpdateFlags flags)
        {
            if (v != vertices || offset != 0 || count != vertices.Length) throw new Exception("Vertex buffer");
            ++moves;
        }
        public void SetColors(Color32[] c, int offset, int count, Rendering.MeshUpdateFlags flags)
        {
            if (c != colors32 || offset != 0 || count != colors32.Length) throw new Exception("Color buffer");
            ++tints;
        }
    }
}

namespace First180.Practice
{
    public partial class PulseCastStage
    {
        public IReadOnlyList<PulseCastActor> Actors => actors;
    }

    public partial class PulseCastActor
    {
        public bool Seated;
        public int Slot, contact;
        public Vector3 at;
        public bool TryFootfall(out int serial, out Vector3 point, out Vector3 direction, out bool left,
            out float length)
        {
            serial = contact;
            point = at;
            direction = Vector3.forward;
            left = contact % 2 == 1;
            length = .253f;
            return contact > 0;
        }
    }

    public partial class TrailActivity
    {
        internal void DrawTracks() => LateUpdate();
    }
}
