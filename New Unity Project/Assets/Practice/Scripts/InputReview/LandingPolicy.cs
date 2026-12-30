using System;
using System.Numerics;

namespace First180.Practice
{
    // First pass only. The caller still checks the hit normal, line of sight, support,
    // headroom and capsule clearance at the proposed destination, including on release.
    internal static class LandingPolicy
    {
        const float Radius = .25f; // CharacterController radius in the six playable scenes.
        const float Seam = -10f;
        const float Tolerance = .005f;

        internal static bool Allows(int id, string colliderName, Vector3 point)
        {
            if (id < -1 || id > 4 || string.IsNullOrEmpty(colliderName) ||
                float.IsNaN(point.Y) || float.IsInfinity(point.Y)) return false;

            float x = Math.Abs(point.X), z = point.Z;
            if (id == -1)
            {
                // Keep the backing square inside the gallery's 32 wall bases.
                // The planter is slightly off centre relative to the gallery.
                float outer = x*x + Square(z - 4f);
                if (!(outer <= Square(14.23f - Radius) &&
                      x*x + Square(z - 3.75f) >= Square(2.75f + Radius))) return false;

                switch (colliderName)
                {
                    case "Inset Floor": return outer <= Square(12.9f + Tolerance) && Near(point.Y, 0f);
                    case "Gallery Floor": return Near(point.Y, -.014f);
                    case "Invisible navigation floor": return z <= 16f && Near(point.Y, -.02f);
                    default: return Extension(colliderName);
                }
            }

            // North care bays and the wider public concourses meet flush. Inset the
            // outside edges and two exposed corners only, never the internal seam.
            float southHalfWidth = id == 2 ? 10.55f : id == 4 ? 10f : 10.19f;
            if (!(z >= -26.3f + Radius && z <= 10f - Radius && x <= southHalfWidth - Radius))
                return false;
            float toCorner = Math.Max(0f, 10f - x);
            float toSeam = Math.Max(0f, Seam - z);
            if (Square(toCorner) + Square(toSeam) < Square(Radius)) return false;

            switch (colliderName)
            {
                case "Floor": return z >= Seam - Tolerance && Near(point.Y, 0f);
                case "Concourse floor": return id != 4 && z <= Seam + Tolerance && Near(point.Y, 0f);
                case "Packed snow walking surface": return id == 4 && z <= Seam + Tolerance && Near(point.Y, 0f);
                case "Shelter deck":
                    return id == 4 && Near(point.Y, .20f) &&
                        Math.Abs(point.X + 5f) <= 2.55f - Radius &&
                        Math.Abs(z - 4.02f) <= 2.93f - Radius;
                default: return Extension(colliderName);
            }
        }

        static float Square(float value) => value * value;
        static bool Near(float value, float expected) => Math.Abs(value - expected) <= Tolerance;

        // Explicit author opt-in for additional varying-height walk surfaces.
        // Multiple colliders may have the same exact name under different parents.
        static bool Extension(string name) =>
            name == "Walkable ramp" || name == "Walkable deck" || name == "Walkable terrain";
    }
}
