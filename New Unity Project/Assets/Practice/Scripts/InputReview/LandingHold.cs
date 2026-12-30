using System;
using System.Numerics;

namespace First180.Practice
{
    // A release commits the last steady preview. A new hit on the release
    // frame, even if the new hit is also valid, must never choose a new site.
    internal struct LandingHold
    {
        const float Radius=.13f, Dwell=.09f;
        public Vector3 Target { get; private set; }
        public bool Ready => age>=Dwell;
        float age;

        internal bool Sample(bool allowed,Vector3 point,float dt,bool release)
        {
            if (!allowed || !float.IsFinite(point.LengthSquared()) || !(dt>0) || !float.IsFinite(dt))
            {
                age=0;
                return false;
            }
            if (age==0 || Vector3.DistanceSquared(Target,point)>Radius*Radius)
            {
                age=0;
                if (release) return false;
                Target=point;
            }
            if (release)
            {
                bool valid=Ready;
                age=0;
                return valid;
            }
            age=Math.Min(Dwell,age+Math.Min(.05f,dt));
            return false;
        }
    }
}
