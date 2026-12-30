using System;
using System.Numerics;
using First180.Practice;

static partial class PulseTests
{
    static void Survey()
    {
        float Aim(Vector3 dir, Vector3 target) => VisualCheck.Aim(Vector3.Zero,dir,target);
        Check(float.IsPositiveInfinity(Aim(Vector3.Zero,Vector3.UnitZ)) &&
            float.IsPositiveInfinity(Aim(new Vector3(float.NaN),Vector3.UnitZ)) &&
            float.IsPositiveInfinity(Aim(Vector3.UnitZ,new Vector3(0,0,.12f))) &&
            float.IsPositiveInfinity(Aim(Vector3.UnitZ,new Vector3(0,0,3.3f))) &&
            float.IsPositiveInfinity(Aim(Vector3.UnitZ,-Vector3.UnitZ)),"Bad gaze rays");
        int runs=0;
        foreach(float hz in new float[]{12,24,30,36,48,60,72,80,90,120,144})
        foreach(bool followUp in new[]{false,true})
        foreach(int patient in new[]{0,1,2})
        foreach(bool covered in new[]{false,true})
        foreach(bool reversed in new[]{false,true})
        {
            int steps=(int)MathF.Ceiling(.36f*hz);
            float dt=1/hz, time=73;
            var v=new VisualCheck();
            SurveyEvent AimAt(CheckArea area,int id,bool eligible,bool consent)
            {
                SurveyEvent received=SurveyEvent.None;
                for(int i=0;i<steps;i++)
                {
                    var reply=v.Observe(id,area,time,dt,followUp,eligible,covered,consent);
                    time+=dt;
                    if (reply==SurveyEvent.None) continue;
                    Check(received==SurveyEvent.None,"Duplicate observation");
                    received=reply;
                }
                return received;
            }
            var a=reversed?CheckArea.Chest:CheckArea.Face;
            var b=reversed?CheckArea.Face:CheckArea.Chest;
            SurveyEvent Final(bool accepting=true)
            {
                var response=AimAt(b,patient,true,accepting);
                return followUp && covered ? AimAt(CheckArea.Dressing,patient,true,accepting) : response;
            }
            if (!followUp)
            {
                AimAt(a,patient,true,true);
                Check(Final()==SurveyEvent.NeedsSurvey,"A single glance cannot count as checking the area");
                v.Release();
            }
            foreach(var x in new[]{Vector3.Zero,Vector3.UnitY,new Vector3(float.NaN)})
                Check(!v.Sweep(x,dt,true),"Invalid sweep first sample");
            Check(!v.Sweep(Vector3.UnitZ,dt,false),"Unsettled hazard");
            Check(!v.Sweep(Vector3.UnitX,float.NaN,true),"Invalid sweep time");
            for(int i=0;i<steps;i++) Check(!v.Sweep(Vector3.UnitZ,dt,true),"No field of view change");
            Check(v.Sweep(Vector3.UnitX,dt,true) && !v.Sweep(Vector3.UnitZ,dt,true),"Survey done once");
            if (!followUp)
            {
                AimAt(a,patient,true,false);
                Check(Final(false)==SurveyEvent.NeedsPermission,"Consent unanswered");
                v.Release();
            }
            AimAt(a,(patient+1)%3,true,true);
            Check(Final()!=SurveyEvent.Assessed,"Patient switched during observation");
            v.ChangeSubject();
            AimAt(a,patient,false,true);
            Check(Final()!=SurveyEvent.Assessed,"Status changed during observation");
            v.ChangeSubject();
            AimAt(a,patient,true,true);
            time+=11;
            Check(Final()!=SurveyEvent.Assessed,"Stale finding");
            v.ChangeSubject();
            Check(v.Surveyed && v.Seen==CheckArea.None,"Environment is independent of assigned person");
            AimAt(a,patient,true,true);
            v.Release();
            Check(Final()==SurveyEvent.Assessed,"Live check after release or changed state");
            Check(Final()==SurveyEvent.None,"No duplication until release");
            ++runs;
        }
        Console.WriteLine($"PASS {runs} scene, permission and reassessment traces from 12 to 144 Hz");
    }
}
