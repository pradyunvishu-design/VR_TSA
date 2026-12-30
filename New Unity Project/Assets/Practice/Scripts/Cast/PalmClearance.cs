using System;

namespace First180.Practice
{
    // A padded torso in units of standing height. The axes are measured from
    // the hips, with X across the shoulders, Y forward and Z toward the neck.
    internal static class PalmClearance
    {
        internal const float Standard = .127f, Insulated = .132f;

        // The FBX child markers sit 65–72% of the way to the fingertips.
        // Check the wrist, near palm and fingertips, then move the hand as a unit.
        internal static float Offset(float x, float y, float z, float dx, float dy, float dz, float depth)
        {
            const float tip = 1.48f, palm = .78f;
            float lift = z + Math.Max(0f, dz * tip);
            if (lift <= .004f || Math.Min(z, z + dz * tip) >= .32f) return 0f;
            float wrist = Probe(x, y, z, depth);
            float middle = Probe(x + palm * dx, y + palm * dy, z + palm * dz, depth);
            float end = Probe(x + tip * dx, y + tip * dy, z + tip * dz, depth);
            return Math.Max(wrist, Math.Max(middle, end)) * Ease((lift - .004f) / .018f);
        }

        static float Probe(float x, float y, float z, float depth)
        {
            const float halfWidth = .136f;
            if (Math.Abs(x) >= halfWidth || y < -.015f || z <= -.056f || z >= .32f) return 0f;
            // A rounded front with a wider waist and a taper at the collar.
            float u = x / halfWidth;
            float front = (depth + .009f * Ease((.145f - z) / .08f)) * (float)Math.Sqrt(1f - u * u * u * u);
            front -= .029f * Ease((z - .235f) / .065f);
            if (front <= y) return 0f;
            return (front - y) * Ease((z + .056f) / .053f) * Ease((.32f - z) / .04f) * Ease((y + .015f) / .045f);
        }

        static float Ease(float value) => value <= 0f ? 0f : value >= 1f ? 1f : value * value * (3f - 2f * value);
    }
}
