using System;
using System.Numerics;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void Companion()
    {
        // A physical target must never trigger a point in certification, while the player is
        // still selecting a person, or while they are recording an assessment.
        var poses=new[]{"epinephrine","pressure","tourniquet","shelter","protect",
            "backblows","thrusts","preserve","monitor"};
        foreach(ScenarioDefinition def in ScenarioCatalog.All)
        foreach(string action in def.actions)
        for(int mask=0;mask<32;mask++)
        foreach(int id in new[]{-1,0,1,2})
        {
            bool point=RookGuide.AllowFocus((mask&1)>0,(mask&2)>0,(mask&4)>0,(mask&8)>0,id,action,(mask&16)>0);
            Check(point==(mask==2 && id==0 && poses.Contains(action)),"ROOK gave away an answer");
        }

        // Different angular fields and seated / standing eye heights. Very narrow fields
        // may have no viable position. The existing card remains available in that case.
        foreach(float height in new[]{.66f,.845f,1.1f,1.55f,1.75f,2.01f})
        for(int angle=12;angle<85;angle++)
        {
            float half=angle*MathF.PI/180;
            int options=0;
            for(int k=0;k<RookGuide.Options;k++)
            {
                var anchor=RookGuide.Candidate(k,half,height);
                if (!RookGuide.Clear(anchor,Vector3.Zero,half)) continue;
                ++options;
                Check(anchor.X<-.39f && anchor.Z>0 && anchor.Length()>=1.24f && anchor.Length()<=2.46f,
                    "ROOK invaded the viewing volume");
                Check(!RookGuide.Clear(anchor,anchor*1.35f,half),"Patient occluded behind robot");
                Check(!RookGuide.Clear(anchor,anchor*.42f,half),"Hands in front of robot");
                Check(RookGuide.Clear(anchor,new Vector3(0,0,1),half),"ROOK blocks centre");
            }
            if (angle>=32) Check(options>=2,"No alternate position at a standard view");
            if (angle<20) Check(options==0,"No room for a 3D companion");
        }
        Check(RookGuide.Candidate(-1,.94f,1.5f)==Vector3.Zero,"Bad index");
        Check(RookGuide.Candidate(1,.94f,float.NaN)==Vector3.Zero,"Invalid eye position");
        Check(!RookGuide.Clear(new Vector3(float.NaN),Vector3.Zero,.94f),"Invalid anchor");
    }
}
