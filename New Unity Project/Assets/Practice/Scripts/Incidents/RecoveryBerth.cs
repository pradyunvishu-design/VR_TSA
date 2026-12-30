using System;

namespace First180.Practice
{
    // Table width along local x. The case hinge is away from the responder.
    internal readonly struct RecoveryBerth
    {
        public const float HalfWidth=.410f, HalfDepth=.215f, Deck=.895f;
        public readonly GroundPoint centre, front;
        public readonly float sideX, sideZ;

        internal RecoveryBerth(GroundPoint patient, double angle, float reach)
        {
            float x=(float)Math.Cos(angle), z=(float)Math.Sin(angle);
            sideX=z;
            sideZ=-x;
            centre=new GroundPoint(patient.x+reach*x,patient.z+reach*z);
            front=new GroundPoint(centre.x-.68f*x,centre.z-.68f*z);
        }

        public GroundPoint Along(GroundPoint point,float xOffset) =>
            new GroundPoint(point.x+sideX*xOffset, point.z+sideZ*xOffset);

        bool Fits(WalkSurface surface, GroundPoint mark)
        {
            if (surface==null) return false;
            // Surface already reserves personal space. Test the worktop width, both
            // extremes of the standing position and the path there from the worker.
            return surface.Line(Along(centre,-HalfWidth),Along(centre,HalfWidth)) &&
                surface.Line(Along(front,-.32f),Along(front,.32f)) &&
                surface.Line(mark,front) && surface.Line(front,centre);
        }

        public static bool TryFit(WalkSurface surface, GroundPoint mark, float preferX, float preferZ,
            Func<RecoveryBerth,bool> available, out RecoveryBerth result)
        {
            result=default;
            if (!float.IsFinite(preferX) || !float.IsFinite(preferZ)) return false;
            double first=Math.Atan2(preferZ,preferX);
            for(int range=0;range<3;++range)
                for(int a=0;a<16;++a)
                {
                    double angle=first+((a+1)/2)*(a%2==0 ? -1 : 1)*Math.PI/8;
                    var candidate=new RecoveryBerth(mark,angle,1.58f+range*.25f);
                    if (!candidate.Fits(surface,mark) || available!=null && !available(candidate)) continue;
                    result=candidate;
                    return true;
                }
            return false;
        }

        public void Reserve(WalkSurface floor) =>
            floor.AddObstacle(centre.x,centre.z,HalfWidth,HalfDepth,sideX,sideZ);
    }
}
