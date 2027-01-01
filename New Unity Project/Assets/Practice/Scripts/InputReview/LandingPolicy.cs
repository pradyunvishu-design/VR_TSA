using System;
using System.Numerics;

namespace First180.Practice
{
    // First pass only. The caller still checks the hit normal, line of sight, support,
    // headroom and capsule clearance at the proposed destination, including on release.
    internal static class LandingPolicy
    {
        const float Radius = .25f; // CharacterController radius in the six playable scenes.
        // Door centres and clear widths are shared by the visible arch, collision and landing.
        internal static float Entrance(int id) => id switch { 0 => -.75f, 1 => .45f, 2 => 3.53f, 3 => -3.45f, _ => 3.65f };
        internal static float Opening(int id) => id switch { 0 => 3.12f, 1 => 2.94f, 2 => 1.03f, 3 => 1.01f, _ => 1.15f };
        internal const float Threshold = -26.3f;
        internal const float CourtDepth = 7.6f;
        internal const string CourtFloor = "Arrival court floor";
        const float Seam = -10f;
        const float Tolerance = .005f;

        internal static bool Allows(int id, string colliderName, Vector3 point, bool hasCourt=false)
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

            float offset = Math.Abs(point.X-Entrance(id));
            if (colliderName == CourtFloor)
                return hasCourt && Near(point.Y,0) && z >= Threshold-CourtDepth+Radius && z <= Threshold+Tolerance &&
                    offset <= 5.9f-Radius && (z <= Threshold-.58f || offset < Opening(id)-Radius);
            // Support samples at the threshold can straddle both slabs.
            if (hasCourt && z < Threshold+Radius && z >= Threshold-Tolerance && offset < Opening(id)-Radius)
                return Near(point.Y,0) && colliderName==(id==4 ? "Packed snow walking surface" : "Concourse floor");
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

        // These walkable-floor decorations have a visible footprint but no
        // separate collider. Test the capsule centre once, never each support ray.
        internal static bool ExhibitsClear(int id,Vector3 point,float radius)
        {
            if (id==2)
                return Clear(.7f,3.15f) && Clear(2.4f,3.43f) && Clear(4.05f,3.75f) &&
                    Clear(-6.7f,3.10f) && Clear(4.74f,-16.05f);
            if (id==4)
                return Clear(-6.89f,-.24f,.41f,.23f) && Clear(4,3.32f,.78f,.25f);
            return true;

            bool Clear(float x,float z,float rx=.193f,float rz=.193f)
            {
                float dx=Math.Max(0,Math.Abs(point.X-x)-rx);
                float dz=Math.Max(0,Math.Abs(point.Z-z)-rz);
                return dx*dx+dz*dz>Square(radius+.01f);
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
