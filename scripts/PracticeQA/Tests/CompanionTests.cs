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

        Check(RookGuide.ArrivalSpin(0,true)==0 && RookGuide.ArrivalSpin(.9f,false)==0 &&
            RookGuide.ArrivalSpin(0,false)==360f && RookGuide.ArrivalSpin(.45f,false)>0 &&
            RookGuide.ArrivalSpin(.45f,false)<360f,"Arrival spin eases out and respects reduced motion");
        // The same carrier persists through captions, talk, teleport and the
        // result screen. Each visible frame advances it exactly once.
        foreach(int hz in new[]{12,24,30,60,72,90,120,144})
        foreach(bool mastered in new[]{false,true})
        foreach(bool reduced in new[]{false,true})
        {
            var motion=new RookTurns();
            for (int phase=0;phase<2;phase++)
            {
                float previous=360f;
                for (int frame=0;frame<hz*4;frame++)
                {
                    motion.Advance(1f/hz,reduced,phase==1,mastered);
                    if (!reduced && (phase==0 || mastered))
                    {
                        Check(motion.Remaining<=previous && previous-motion.Remaining<60f,
                              "Carrier skipped or reversed a spin frame");
                        if(frame==0) Check(motion.Remaining==360f,"Start of full turn");
                        previous=motion.Remaining;
                    }
                    else Check(motion.Remaining==0f,"Unexpected spin");
                }
                Check(motion.Remaining==0f,"The companion settles");
            }
            Check(motion.Arrivals==(reduced?0:1) && motion.Victories==(!reduced && mastered?1:0),
                  "One arrival and one optional victory per visit");
        }
        var interrupted=new RookTurns();
        interrupted.Advance(.01f,false,false,false);
        interrupted.Advance(.01f,true,false,false);
        interrupted.Advance(.01f,false,false,false);
        Check(interrupted.Remaining==0f && interrupted.Arrivals==1,"Reduced motion cancels a turn permanently");
        foreach (float aspect in new[]{4f/3,1.6f,16f/9,21f/9,32f/9})
        foreach (bool result in new[]{false,true})
        {
            float tan=MathF.Tan(35f*MathF.PI/180f)*aspect, half=MathF.Atan(tan);
            int visible=0;
            for(int slot=0;slot<RookGuide.Options;slot++)
            {
                var a=RookGuide.PanelCandidate(slot,half,1.6f,result,false);
                if (!RookGuide.Clear(a,Vector3.Zero,half)) continue;
                float screenX=.5f+.5f*a.X/(a.Z*tan);
                Check(result ? screenX>.09f && screenX<.18f : screenX>.34f && screenX<.37f,
                      "Robot obscured by panel");
                visible++;
            }
            Check(visible>=2,"No alternate desktop station beside a menu");
        }
        var drift=RookGuide.HoverDrift(1.4f);
        Check(drift.Length()<.09f && RookGuide.HoverDrift(float.NaN)==Vector3.Zero,"Hover stays on station");
        for (int scene=0; scene<5; scene++)
        {
            string open=RookBrief.Opening(scene);
            Check(open.Length is >=40 and <=180 && open.IndexOf("assistant",StringComparison.OrdinalIgnoreCase)<0 &&
                open.IndexOf("how can I",StringComparison.OrdinalIgnoreCase)<0,"Field brief, not a chatbot");
            for (int beat=0; beat<12; beat++)
            {
                string line=RookBrief.Topic(scene,beat,beat%2==0,ScenarioCatalog.All[scene].normal);
                Check(line.Length is >=24 and <=180 && !line.Contains("epinephrine") &&
                    !line.Contains("anaphylaxis",StringComparison.OrdinalIgnoreCase),"Instructor never names the treatment");
            }
        }
        Check(RookBrief.Allowed(false,false) && !RookBrief.Allowed(true,false) && !RookBrief.Allowed(false,true),
            "No instructor questions in certification or rehearsal");
    }
}
