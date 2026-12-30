using System;
using System.Numerics;

namespace First180.Practice
{
    // Visitor orientation never takes a patient, a treatment mark or a random seed.
    // Stops suggest two useful places to turn. They do not gate play or award credit.
    internal sealed class OrientationWalk
    {
        static readonly Vector2[] Route =
        {
            new Vector2(1.4f,-22.6f), new Vector2(1.4f,-15.5f),
            new Vector2(.45f,-13.7f), new Vector2(0,-4.55f)
        };
        static readonly string[] Near =
        {
            "reading island", "water point", "sorting bay", "assembly cart", "trail junction"
        };
        static readonly string[] Far =
        {
            "coffee counter", "lunch counters", "dispatch lane", "workbenches", "lookout"
        };
        int leg;
        float moving, attended, dwell;
        bool atStop;
        int previous = -1;
        string text = "";
        internal int Leg => leg;
        internal bool AtStop => atStop;

        internal string Step(int venue, Vector2 position, Vector2 gaze, float seconds)
        {
            if ((uint)venue >= Near.Length) return "";
            float dt = Math.Clamp(float.IsFinite(seconds) ? seconds : 0, 0, .25f);
            moving += dt;
            if (moving < 5) return "";
            if (leg < 2 && position.Y > -16) leg = 2;
            if (leg == 0 && (Vector2.DistanceSquared(Route[0],position)<2.25f || position.Y>-21.6f))
                leg = 1;
            if (leg == 1 && (Vector2.DistanceSquared(Route[1],position)<2.25f || position.Y>-16.5f))
                leg = 2;
            float length = gaze.LengthSquared();
            if (length > .001f) gaze /= (float)Math.Sqrt(length);
            else gaze = Vector2.UnitY;
            Vector2 delta = Route[leg] - position;
            float range = delta.Length();
            bool stop = leg >= 2 && range <= (atStop ? 2.75f : 1.85f);
            if (stop)
            {
                var look = leg == 2 ? new Vector2(-.6f,-.8f) : Vector2.UnitY;
                dwell += dt;
                if (Vector2.Dot(gaze,look) > .48f) attended += dt;
                if (attended >= 3.8f || dwell >= 12)
                {
                    leg = leg == 2 ? 3 : 2;
                    stop = false;
                    delta = Route[leg] - position;
                    range = delta.Length();
                }
            }
            if (!stop) attended = dwell = 0;
            atStop = stop;

            var toward = range > .01f ? delta/range : gaze;
            float front = Vector2.Dot(gaze,toward);
            float right = toward.X*gaze.Y - toward.Y*gaze.X;
            int bearing = front < -.6f ? 3 : front > .84f ? 0 : right < 0 ? 1 : 2;
            int meters = (int)Math.Min(99, Math.Round(range));
            int key = stop ? 5000+leg : leg*500+bearing*100+meters;
            if (previous == key) return text;
            previous = key;
            if (stop) text = leg == 2
                ? "Look back across the " + Near[venue] + " toward the entrance."
                : "Take a look around the " + Far[venue] + " and both sides of the path.";
            else
            {
                string label = leg < 2 ? venue==4 ? "Main trail" : "Open aisle" :
                    leg == 2 ? "By the " + Near[venue] : "Overlook near the " + Far[venue];
                string direction = bearing == 0 ? "ahead" : bearing == 1 ? "to your left" :
                    bearing == 2 ? "to your right" : "behind you";
                text = label + "\n" + meters + " m " + direction;
            }
            return text;
        }
    }

    // Only a sustained, in-range opportunity to notice the event starts the clock.
    // Audio is an alternative in Certification. A connected device alone proves no perception.
    internal struct IncidentWindow
    {
        internal const float Radius = 9f;
        float clearTime;
        internal bool Advance(float dt, float rangeSquared, bool blocked, bool sightRequired, bool seen)
        {
            if (blocked || !(rangeSquared >= 0 && rangeSquared <= Radius*Radius) ||
                (sightRequired && !seen) || !(dt > 0 && float.IsFinite(dt)))
            {
                clearTime = 0;
                return false;
            }
            // A single slow render or application-resume frame must not count as a clear look.
            clearTime += Math.Min(dt, .06f);
            return clearTime >= .15f;
        }

        // Two printed fixtures have opaque upper panels above their walk colliders.
        // Local ray boxes retain the open space below the sign and above the cooler.
        internal static bool Screened(int venue, Vector3 from, Vector3 to)
        {
            Vector3 lo, hi;
            if (venue==1) { lo=new Vector3(-.36f,1.46f,-18.85f); hi=new Vector3(.36f,1.77f,-18.15f); }
            else if (venue==4) { lo=new Vector3(-.754f,1.27f,-18.25f); hi=new Vector3(.754f,1.89f,-17.75f); }
            else return false;
            Vector3 v=to-from;
            float begin=0,end=1;
            return Slab(from.X,v.X,lo.X,hi.X,ref begin,ref end) &&
                   Slab(from.Y,v.Y,lo.Y,hi.Y,ref begin,ref end) &&
                   Slab(from.Z,v.Z,lo.Z,hi.Z,ref begin,ref end);
        }

        static bool Slab(float pos,float speed,float min,float max,ref float a,ref float b)
        {
            if (Math.Abs(speed)<.000001f) return pos>=min && pos<=max;
            float t0=(min-pos)/speed, t1=(max-pos)/speed;
            a=Math.Max(a,Math.Min(t0,t1));
            b=Math.Min(b,Math.Max(t0,t1));
            return a<=b;
        }
    }
}
