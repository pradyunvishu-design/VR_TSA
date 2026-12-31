using System;
using System.Numerics;

namespace First180.Practice
{
    /// <summary>Horizontal sight-line constraints, in metres. A failed search leaves the caption available.</summary>
    internal static class RookGuide
    {
        internal const int Options=8;
        internal const float Radius=.232f;

        // X is to the viewer's right, Y is up. Only use the left side. The patient and
        // their decision panel need a clear working space in front and to the right.
        internal static Vector3 Candidate(int slot,float horizontalHalfAngle,float eyeHeight)
        {
            if ((uint)slot>=Options || !float.IsFinite(horizontalHalfAngle) ||
                !float.IsFinite(eyeHeight) || horizontalHalfAngle<.42f) return default;
            float angle=Math.Min(.613f, horizontalHalfAngle*(slot%2==0?.64f:.52f));
            if (slot%2!=0 && angle>.52f) angle=.52f;
            float depth=(slot/2) switch {0=>1.78f, 1=>1.39f, 2=>2.19f, _=>1.63f};
            float rise=slot>=6 ? .163f : -.087f;
            rise=Math.Max(.67f-eyeHeight,rise);
            return new Vector3(-MathF.Sin(angle)*depth,rise,MathF.Cos(angle)*depth);
        }

        internal static bool Clear(Vector3 centre,Vector3 target,float halfView)
        {
            float r=centre.LengthSquared();
            if (!(r>=1.24f*1.24f && r<=2.46f*2.46f && centre.Z>.6f && centre.X<-.39f)) return false;
            float length=MathF.Sqrt(r);
            float offset=MathF.Atan2(-centre.X,centre.Z);
            float radius=MathF.Asin(Radius/length);
            if (offset-radius<.16f || offset+radius>halfView-.019f) return false;
            if (target.Z<=0) return true;
            // Leave extra room for a raised hand or tool around the patient's landmark.
            return Vector3.Dot(centre,target)<length*target.Length()*MathF.Cos(radius+.125f);
        }

        internal static bool AllowFocus(bool certification,bool emergency,bool priority,
            bool identity,int patient,string action,bool over)
        {
            if (certification || !emergency || priority || identity || patient!=0 || over) return false;
            return action is "epinephrine" or "pressure" or "tourniquet" or "shelter" or
                "protect" or "backblows" or "thrusts" or "preserve" or "monitor";
        }

        // Small station drift only. The Clear() volume already forbids a close,
        // centre-screen companion, so this never walks ROOK into the working lane.
        internal static Vector3 HoverDrift(float clock)
        {
            if (!float.IsFinite(clock)) return default;
            return new Vector3(
                .055f * MathF.Sin(clock * .62f),
                .038f * MathF.Sin(clock * 1.07f),
                .042f * MathF.Cos(clock * .62f));
        }

        // One ease-out turn on arrival. Pose math stays inside its envelope;
        // the carrier applies this yaw in the world.
        internal static float ArrivalSpin(float age, bool reduced)
        {
            if (reduced || !float.IsFinite(age) || age >= .9f) return 0f;
            if (age <= 0f) return 360f;
            float t = age / .9f;
            float remain = 1f - t;
            return 360f * remain * remain;
        }
    }
}
