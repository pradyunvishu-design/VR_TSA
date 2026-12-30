using System;

namespace First180.Practice
{
    // The gallery uses only a list of surveyed positions. A visit drives the existing
    // gait solver, which turns the visitor and advances the foot phase by actual distance.
    internal readonly struct GalleryPoint
    {
        internal readonly float x, z;
        internal GalleryPoint(float x, float z) { this.x = x; this.z = z; }
    }

    internal static class GalleryVisits
    {
        internal static readonly GalleryPoint[][] Lanes =
        {
            new[] { new GalleryPoint(-8.070f,-1.692f), new GalleryPoint(-8.510f,1.841f),
                    new GalleryPoint(-8.123f,4.801f), new GalleryPoint(-8.640f,6.400f) },
            new[] { new GalleryPoint(8.753f,-2.157f), new GalleryPoint(8.551f,1.012f),
                    new GalleryPoint(7.791f,4.827f) },
            new[] { new GalleryPoint(4.461f,6.660f) },
            new[] { new GalleryPoint(4.784f,5.612f) },
            new[] { new GalleryPoint(0f,7.400f) }
        };

        // No route can claim a path through the approaching player. Use horizontal
        // distance so seated and standing visitors receive the same clearance.
        internal static bool Crossing(float x, float z, GalleryPoint next, float playerX, float playerZ)
        {
            float dx = next.x - x, dz = next.z - z;
            float length = (float)Math.Sqrt(dx*dx + dz*dz);
            if (length < .001f) return false;
            float px = playerX - x, pz = playerZ - z;
            if ((px*dx + pz*dz) < 0f) return false;
            float t = Math.Clamp((px*dx + pz*dz) / (length*length), 0, Math.Min(1, .41f / length));
            px -= t*dx;
            pz -= t*dz;
            return px * px + pz * pz < .68f * .68f;
        }
    }

    internal sealed class GalleryWalkPlan
    {
        readonly Random random;
        readonly GalleryPoint[] stops;
        int to, direction;
        float hold, delayed;
        internal int Next => to;
        internal GalleryPoint Destination => stops[to];
        internal bool Browsing => hold > 0;
        internal float Speed { get; private set; }
        internal bool Reversed { get; private set; }
        internal GalleryWalkPlan(int path, int seed)
        {
            if (path < 0 || path > 1) throw new ArgumentOutOfRangeException(nameof(path));
            random = new Random(unchecked(seed * 199 + path));
            stops = GalleryVisits.Lanes[path];
            direction = path == 0 ? 1 : -1;
            to = path == 0 ? 1 : stops.Length - 2;
            hold = path == 0 ? .05f : Range(1.5f, 4.8f);
        }
        float Range(float low, float high) => low + (float)random.NextDouble() * (high - low);

        internal void Arrive()
        {
            if (to == 0 || to == stops.Length - 1)
            {
                direction *= -1;
                hold = Range(2.8f, 7.2f);
                delayed = Speed = 0;
            }
            to += direction;
        }

        internal float Step(float dt, bool crossing, bool aligned)
        {
            Reversed = false;
            if (!float.IsFinite(dt) || dt <= 0) return 0;
            dt = Math.Min(dt, .1f);
            hold = Math.Max(0, hold - dt);
            if (crossing || hold > 0 || !aligned)
            {
                Speed = 0;
                delayed = crossing && hold <= 0 ? delayed + dt : 0;
                if (delayed >= 1.9f)
                {
                    // Return over the same surveyed segment. No sideways step into a booth.
                    to -= direction;
                    direction *= -1;
                    hold = Range(.25f, .6f);
                    delayed = 0;
                    Reversed = true;
                }
                return 0;
            }
            delayed = 0;
            Speed = Math.Min(direction > 0 ? 1.02f : .93f, Speed + 1.45f * dt);
            return Speed;
        }
    }
}
