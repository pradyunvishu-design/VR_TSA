using System;
using System.Numerics;

namespace First180.Practice
{
    internal readonly struct TakePose
    {
        internal readonly string id;
        internal readonly Vector3 eye,look;
        internal readonly float fov;
        internal TakePose(string id,Vector3 eye,Vector3 look,float fov)
        {
            this.id=id;
            this.eye=eye;
            this.look=look;
            this.fov=fov;
        }
    }

    internal static partial class RecordingShots
    {
        readonly struct Move
        {
            readonly string name;
            internal readonly int scene,seed;
            internal readonly double from,to;
            readonly float fov;
            readonly Vector3 eye0,eye1,look0,look1;

            internal Move(string name,int scene,int seed,double from,double to,float angle,
                Vector3 eye0,Vector3 eye1,Vector3 look0,Vector3 look1)
            {
                this.name=name;
                this.scene=scene;
                this.seed=seed;
                this.from=from;
                this.to=to;
                fov=angle;
                this.eye0=eye0;
                this.eye1=eye1;
                this.look0=look0;
                this.look1=look1;
            }

            internal TakePose At(double seconds)
            {
                float t=(float)((seconds-from)/(to-from));
                float eased=t*t*(3-2*t);
                return new TakePose(name,Vector3.Lerp(eye0,eye1,eased),Vector3.Lerp(look0,look1,eased),fov);
            }
        }

        // Never tween from the last position of one shot to the first of
        // another. Only those paths within a shot were checked for clearance.
        internal static bool Sample(RecordingPart part,double seconds,out TakePose pose)
        {
            pose=default;
            if (part.kind is RecordingKind.Prepare or RecordingKind.Results ||
                !(seconds>=0) || !double.IsFinite(seconds)) return false;
            foreach (var shot in Moves)
            {
                if (shot.scene!=part.place || shot.seed!=part.seed || seconds<shot.from || seconds>=shot.to) continue;
                pose=shot.At(seconds);
                return true;
            }
            return false;
        }
    }
}
