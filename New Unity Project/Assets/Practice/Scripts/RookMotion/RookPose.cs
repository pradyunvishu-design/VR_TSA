using System;
using System.Numerics;

namespace First180.Practice
{
    public enum RookGesture { Idle, Attend, Explain, Correct, Celebrate, Point }

    // Pure pose sampling also drives the offline checks and the Blender review.
    // Coordinates are in the carrier's local frame, with the face toward -Z.
    internal struct RookPose
    {
        internal Vector3 Body, Head, NegativeUpper, NegativeLower, PositiveUpper, PositiveLower;
        internal float Lift, Feet, Heart, Blink, Smile, Glow;

        static float Clamp(float value, float bound) => Math.Max(-bound, Math.Min(bound, value));
        static float Sin(float t) => (float)Math.Sin(t);
        static float Beat(float t, float peak, float span)
        {
            float x = (t - peak) / span;
            return (float)Math.Exp(-x * x);
        }

        static Vector3 Direction(float x, float y, float z) => Vector3.Normalize(new Vector3(x, y, z));

        internal static int ChooseArm(int previous, Vector3 target)
        {
            if (previous != 0 && target.X * previous > -.15f * target.Length()) return previous;
            return target.X < 0f ? -1 : 1;
        }

        internal static RookPose Sample(RookGesture gesture, float clock, float age, bool reduced,
            Vector3 target, int pointingSide)
        {
            float drift = reduced ? 0f : Sin(clock * 1.71f);
            float sway = reduced ? 0f : Sin(clock * 1.12f);
            float heartbeat = reduced ? 0f : Beat(clock % 2.4f, .46f, .17f);
            var pose = new RookPose
            {
                Body = new Vector3(.45f * sway, 1.35f * sway, .38f * drift),
                Head = new Vector3(-.8f * drift, 1.1f * drift, -.82f * sway),
                Lift = .008f * drift,
                Feet = 2.4f * sway,
                Heart = 1f + heartbeat * .027f,
                Glow = .27f + heartbeat * .27f,
                Blink = reduced ? 0f : Beat(clock % 4.65f, 3.51f, .063f),
                NegativeUpper = Direction(-.043f, -.038f, -.004f + drift * .0015f),
                PositiveUpper = Direction(.043f, -.038f, -.004f - drift * .0015f),
                NegativeLower = Direction(-.028f, -.062f, -.004f - sway * .003f),
                PositiveLower = Direction(.028f, -.062f, -.004f + sway * .003f),
            };

            // Each gesture settles into a readable pose. Reduced motion uses
            // that pose directly, with no bob, blink, nod, shake or heart pulse.
            float accent = reduced ? 0f : Beat(age, .38f, .21f);
            switch (gesture)
            {
                case RookGesture.Attend:
                    pose.Head += new Vector3(-2f - 5f * accent, -7f, -4.5f);
                    pose.PositiveLower = Direction(.43f, -.54f, -.65f);
                    pose.Glow += .16f;
                    break;
                case RookGesture.Explain:
                    pose.Body.Y += 5f;
                    pose.Head += new Vector3(-4f * accent, -5f, 3.4f);
                    pose.NegativeUpper = Direction(-.80f, -.52f, -.33f);
                    pose.NegativeLower = Direction(-.66f, .09f + .28f * accent, -.69f);
                    pose.PositiveLower = Direction(.38f, -.68f, -.72f);
                    pose.Smile = .25f;
                    break;
                case RookGesture.Correct:
                    float shake = reduced ? 0f : Sin(age * 8.4f) * Beat(age, .56f, .48f);
                    pose.Head += new Vector3(-4f, 8f * shake, -2.7f);
                    pose.PositiveUpper = Direction(.75f, -.55f, -.37f);
                    pose.PositiveLower = Direction(.2f, .33f, -.89f);
                    pose.NegativeLower = Direction(-.41f, -.84f, -.50f);
                    pose.Glow += .12f;
                    break;
                case RookGesture.Celebrate:
                    pose.Lift += .022f * accent;
                    pose.Head += new Vector3(3.8f, 0f, 3f * accent);
                    pose.Body.Z += 2.25f * accent;
                    pose.Feet += 10f * accent;
                    pose.Smile = .96f;
                    pose.Glow += .38f;
                    pose.Heart += .043f * accent;
                    pose.NegativeUpper = Direction(-.89f, -.44f, -.21f);
                    pose.PositiveUpper = Direction(.89f, -.44f, -.21f);
                    pose.NegativeLower = Direction(-.81f, .38f + .18f * accent, -.32f);
                    pose.PositiveLower = Direction(.81f, .38f + .18f * accent, -.32f);
                    break;
                case RookGesture.Point:
                    pose.Point(target, pointingSide);
                    break;
            }
            return pose;
        }

        void Point(Vector3 target, int side)
        {
            const float deg = 57.29578f;
            float yaw = Clamp(-(float)Math.Atan2(target.X, Math.Max(.01f, -target.Z)) * deg, 64f);
            float pitch = Clamp((float)Math.Atan2(target.Y, Math.Max(.01f, target.Length())) * deg, 23f);
            Body += new Vector3(0f, yaw * .31f, -side * 1.8f);
            Head += new Vector3(pitch * .27f, yaw * .36f, side * 1.8f);
            var turn = Quaternion.CreateFromYawPitchRoll(Body.Y / deg, Body.X / deg, Body.Z / deg);
            var local = Vector3.Transform(target - Vector3.UnitY * Lift, Quaternion.Conjugate(turn));
            var upper = Direction(.89f * side, -.46f, Clamp(local.Z * .86f, .36f));
            var elbow = new Vector3(.096f * side, -.043f, .006f) + upper * .05752391f;
            var aim = local - elbow;
            if (aim.LengthSquared() < .0001f) aim = new Vector3(side, -.25f, -.5f);
            aim = Vector3.Normalize(aim);
            // Keep the tip outside the torso and below the large head shell.
            float horizontal = (float)Math.Sqrt(aim.X * aim.X + aim.Z * aim.Z);
            float outward = horizontal > .001f ? Math.Max(-.23f, side * aim.X / horizontal) : .1f;
            float height = Math.Max(-.995f, Math.Min(.46f, aim.Y));
            float width = (float)Math.Sqrt(1f - height * height);
            float depth = (float)Math.Sqrt(Math.Max(0f, 1f - outward * outward)) * width;
            aim = Clearance(side, upper, new Vector3(side * outward * width, height, aim.Z > 0f ? depth : -depth), .46f);
            if (side < 0) { NegativeUpper = upper; NegativeLower = aim; }
            else { PositiveUpper = upper; PositiveLower = aim; }
            Glow += .17f;
        }

        // The short ceramic forearm fits around the curved shell. Near the
        // body's widest part, steer the tip outward rather than through it.
        // Reapply the constraint in transit, e.g. from a shelf to the floor.
        static Vector3 Clearance(int side, Vector3 upper, Vector3 lower, float ceiling = .56f)
        {
            if (lower.LengthSquared() < .0001f) return new Vector3(side, 0, 0);
            lower = Vector3.Normalize(lower);
            float elbowZ = .006f + .05752391f * upper.Z;
            float edge = .41f - .47f * Math.Abs(lower.Z + elbowZ / .06815f);
            if (side * lower.X >= edge && lower.Y <= ceiling) return lower;
            float x = Math.Max(edge, lower.X * side);
            float radial = lower.Y * lower.Y + lower.Z * lower.Z;
            if (radial < .0001f) return new Vector3(side, 0, 0);
            float scale = (float)Math.Sqrt(Math.Max(0f, 1f - x*x) / radial);
            float y = lower.Y * scale;
            if (y > ceiling)
            {
                y = ceiling;
                x = (float)Math.Sqrt(Math.Max(0f, 1f - y*y - lower.Z * lower.Z * scale * scale));
            }
            return new Vector3(side * x, y, lower.Z * scale);
        }

        internal static RookPose Blend(RookPose a, RookPose b, float t)
        {
            var negative = Vector3.Normalize(Vector3.Lerp(a.NegativeUpper, b.NegativeUpper, t));
            var positive = Vector3.Normalize(Vector3.Lerp(a.PositiveUpper, b.PositiveUpper, t));
            return new RookPose
            {
                Body = Vector3.Lerp(a.Body, b.Body, t), Head = Vector3.Lerp(a.Head, b.Head, t),
                NegativeUpper = negative, PositiveUpper = positive,
                NegativeLower = Clearance(-1, negative, Vector3.Lerp(a.NegativeLower, b.NegativeLower, t)),
                PositiveLower = Clearance(1, positive, Vector3.Lerp(a.PositiveLower, b.PositiveLower, t)),
                Lift = a.Lift + t * (b.Lift - a.Lift), Feet = a.Feet + t * (b.Feet - a.Feet),
                Heart = a.Heart + t * (b.Heart - a.Heart), Glow = a.Glow + t * (b.Glow - a.Glow),
                Blink = b.Blink, Smile = a.Smile + t * (b.Smile - a.Smile)
            };
        }
    }
}
