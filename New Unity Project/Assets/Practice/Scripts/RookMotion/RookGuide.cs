using System;
using System.Numerics;

namespace First180.Practice
{
    // Lifetime is one instructor in one room. A caption, camera cut, menu or
    // change of station cannot request another entrance or another victory.
    internal struct RookTurns
    {
        bool entered, finished;
        float age;
        internal int Arrivals { get; private set; }
        internal int Victories { get; private set; }
        internal float Remaining { get; private set; }

        internal void Advance(float dt, bool reduced, bool result, bool mastered)
        {
            bool turn = false;
            if (result && !finished)
            {
                finished = true;
                Remaining = 0f;
                if (mastered && !reduced) { Victories++; turn = true; }
            }
            else if (!entered && !finished)
            {
                entered = true;
                if (!reduced) { Arrivals++; turn = true; }
            }
            if (reduced) Remaining = 0f;
            else if (turn) { age = 0f; Remaining = 360f; }
            else if (Remaining > 0f)
            {
                // Skip neither half of the turn when the first scene frame stalls.
                if (float.IsFinite(dt)) age += Math.Clamp(dt, 0f, .09f);
                Remaining = RookGuide.ArrivalSpin(age, false);
            }
        }
    }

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

        // The desktop Talk panel ends at 29% of the display. Debriefs are
        // centred and leave about a quarter of the screen free on each side.
        internal static Vector3 PanelCandidate(int slot,float halfView,float eyeHeight,bool debrief,bool spatial)
        {
            float distance=Candidate(slot,halfView,eyeHeight).Length();
            if (distance==0f) return default;
            float ratio=debrief ? .72f : .31f;
            float angle=spatial ? .64f : MathF.Atan(ratio*MathF.Tan(halfView));
            // Try higher and lower positions as well as the middle. Keep
            // the full shell clear of tables when a seated player looks down.
            float rise=(slot%2==0 ? .02f : slot==7 ? -.16f : .21f);
            return new Vector3(-MathF.Sin(angle)*distance,rise,MathF.Cos(angle)*distance);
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

        // One turn with a soft start and stop. Pose math stays inside its envelope;
        // the carrier applies this yaw in the world.
        internal static float ArrivalSpin(float age, bool reduced)
        {
            if (reduced || !float.IsFinite(age) || age >= .9f) return 0f;
            if (age <= 0f) return 360f;
            float t = age / .9f;
            return 360f * (1f - t*t*(3f - 2f*t));
        }
    }
}
