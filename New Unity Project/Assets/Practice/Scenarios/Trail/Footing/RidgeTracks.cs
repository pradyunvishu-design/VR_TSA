using UnityEngine;

namespace First180.Practice
{
    // A single vertex buffer for the short-lived impressions in the trail snow.
    // Every walking role uses the same tread and wind exposure.
    internal sealed class RidgeTracks
    {
        internal const int Capacity = 96;
        internal const int Vertices = 46;
        internal const float Height = .004f;
        const int Indices = 28 * 3;
        const float Refresh = .05f;
        readonly int[] seen = new int[CastRoster.WalkingCount];
        readonly Vector2[] right = new Vector2[Vertices], left = new Vector2[Vertices];
        readonly byte[] ink = new byte[Vertices];
        readonly Track[] tracks = new Track[Capacity];
        int write, count;
        float untilTint;

        struct Track
        {
            internal Vector3 centre;
            internal float remaining;
            internal int shade;
        }

        internal readonly Vector3[] positions = new Vector3[Capacity * Vertices];
        internal readonly Color32[] colors = new Color32[Capacity * Vertices];
        internal readonly Vector2[] uv = new Vector2[Capacity * Vertices];
        internal readonly int[] indices = new int[Capacity * Indices];
        internal bool Changed { get; private set; }
        internal bool Visible { get; private set; }

        internal RidgeTracks()
        {
            // The existing Spindrift sprite has soft edges. Crop it into a rounded
            // forefoot and heel, with a lighter snow lip and four shallow lug marks.
            Vector2[] toe = { new(.16f,.018f), new(.78f,.01f), new(.963f,.117f), new(1,.645f),
                new(.873f,.897f), new(.625f,1), new(.279f,.984f), new(.051f,.812f),
                new(0,.496f), new(.058f,.142f) };
            Vector2[] heel = { new(.205f,0), new(.77f,0), new(.982f,.101f), new(.973f,.872f),
                new(.867f,1), new(.2f,.992f), new(.02f,.874f), new(0,.227f) };
            Vector2[] soft = { new(0,0), new(1,0), new(1,1), new(0,1) };
            Color32 rim = new(242,253,255,91), shadow = new(42,69,102,117), lug = new(42,69,102,43);
            int v = 0, t = 0;
            Shape(soft, -.01f, .192f, .582f, .78f, 0, 0, rim);
            Shape(soft, .018f, -.325f, .475f, .487f, 0, 0, rim);
            Shape(soft, .064f, -.093f, .326f, .35f, 0, 0, new Color32(42,69,102,30));
            Shape(toe, -.007f, .19f, .437f, .629f, -4, .127f, shadow);
            Shape(heel, .021f, -.334f, .371f, .314f, 2, .145f, shadow);
            Shape(soft, 0, .034f, .329f, .07f, -9, .02f, lug);
            Shape(soft, -.012f, .15f, .371f, .067f, -5, .02f, lug);
            Shape(soft, -.016f, .279f, .325f, .07f, 7, .02f, lug);
            Shape(soft, .02f, -.32f, .322f, .053f, 6, .02f, lug);

            for (int i = 1; i < Capacity; ++i)
            {
                System.Array.Copy(uv, 0, uv, i * Vertices, Vertices);
                System.Array.Copy(colors, 0, colors, i * Vertices, Vertices);
                for (int j = 0; j < Indices; ++j) indices[i * Indices + j] = i * Vertices + indices[j];
            }

            void Shape(Vector2[] edge, float x, float z, float w, float h, float angle, float inset, Color32 tint)
            {
                float s = Mathf.Sin(angle * Mathf.Deg2Rad), c = Mathf.Cos(angle * Mathf.Deg2Rad);
                for (int j = 2; j < edge.Length; ++j)
                {
                    indices[t++] = v;
                    indices[t++] = v + j;
                    indices[t++] = v + j - 1;
                }
                foreach (var p in edge)
                {
                    float a = (p.x - .5f) * w, b = (p.y - .5f) * h;
                    right[v] = new Vector2(x + a * c - b * s, z + a * s + b * c);
                    left[v] = new Vector2(-x + a * c + b * s, z - a * s + b * c);
                    uv[v] = new Vector2(inset + p.x * (1 - 2 * inset), inset + p.y * (1 - 2 * inset));
                    ink[v] = tint.a;
                    colors[v++] = new Color32(tint.r, tint.g, tint.b, 0);
                }
            }
        }

        internal void Advance(float dt, float speed)
        {
            Changed = false;
            if (count == 0) return;
            untilTint -= dt;
            float loss = dt * (.10f + .0025f * Mathf.Clamp(speed, 0, 60));
            for (int i = 0; i < tracks.Length; ++i)
            {
                ref var p = ref tracks[i];
                if (p.remaining <= 0f) continue;
                p.remaining -= loss;
                if (p.remaining > 0f) continue;
                --count;
                untilTint = 0f;
            }
        }

        // The snow panel sits at 1 mm, below the lookout boards and refuge step.
        // Keep the whole toe and heel off the timber and out of the surrounding slopes.
        static bool Snow(Vector3 p, float length)
        {
            float radius = .68f * length;
            return Mathf.Abs(p.x) < 9.48f && p.z - radius > -23.428f && p.z < 8.91f && Mathf.Abs(p.y) < .045f &&
                (Mathf.Abs(p.x + 5f) > 2.79f + radius || Mathf.Abs(p.z - 4.02f) > 3.01f + radius);
        }

        internal bool Plant(int slot, int serial, Vector3 point, Vector3 forward, bool isLeft, float length)
        {
            if ((uint)slot >= seen.Length || serial <= seen[slot]) return false;
            seen[slot] = serial;
            forward.y = 0;
            if (!Snow(point, length) || count == Capacity || !(length >= .16f && length <= .33f) ||
                !(forward.sqrMagnitude > .5f && forward.sqrMagnitude < 1.5f)) return false;
            point.y = Height;
            for (int i = 0; i < tracks.Length; ++i)
                if (tracks[i].remaining > 0f && (point - tracks[i].centre).sqrMagnitude < .0036f) return false;

            // Wind acts on all impressions at once, so slots expire in insertion order.
            ref var track = ref tracks[write];
            track.centre = point;
            track.remaining = 1f;
            track.shade = -1;
            forward = forward.normalized * length;
            var across = Vector3.Cross(Vector3.up, forward);
            var shape = isLeft ? left : right;
            for (int j = 0; j < Vertices; ++j)
                positions[write * Vertices + j] = point + across * shape[j].x + forward * shape[j].y;
            write = (write + 1) % Capacity;
            ++count;
            Changed = true;
            return true;
        }

        internal bool Tint(Vector3 eye)
        {
            if (count == 0 && !Visible) return false;
            if (!Changed && untilTint > 0f) return false;
            untilTint = Refresh;
            bool repainted = false;
            Visible = false;
            for (int i = 0; i < tracks.Length; ++i)
            {
                ref var p = ref tracks[i];
                if (p.remaining <= 0f && p.shade == 0) continue;
                float near = Mathf.Clamp01((144f - (p.centre - eye).sqrMagnitude) / 80f);
                int shade = Mathf.RoundToInt(255f * near * Mathf.SmoothStep(0f, 1f, p.remaining));
                if (shade > 0) Visible = true;
                if (shade == p.shade) continue;
                repainted = true;
                p.shade = shade;
                for (int j = 0; j < Vertices; ++j)
                    colors[i * Vertices + j].a = (byte)((ink[j] * shade + 127) / 255);
            }
            return repainted;
        }
    }
}
