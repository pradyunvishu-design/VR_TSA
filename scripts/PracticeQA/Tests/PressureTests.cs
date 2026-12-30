using System;
using First180.Practice;
using Pad = First180.Practice.PressurePractice;

static partial class PulseTests
{
    static void Pressure()
    {
        foreach (float wound in new[]{ float.NaN,float.PositiveInfinity,float.NegativeInfinity,0,-1f })
        {
            var f=new BandPosition(wound);
            Check(f.aboveElbow && float.IsFinite(f.fromElbow),"Conservative joint fallback");
        }
        for (int i=0;i<=500;i++)
        {
            float distance = i*.0005f;
            var fit = new BandPosition(distance);
            Check(fit.fromElbow-BandPosition.HalfWidth>=BandPosition.JointRadius-.00001f,
                "Strap footprint overlaps elbow exclusion");
            if (!fit.aboveElbow) Check(Math.Abs(distance - fit.fromElbow - BandPosition.FromWound)<.00001f,
                "Band must be relative to the wound");
        }
        foreach (int hz in new[] {15,24,30,60,72,80,90,120,144})
        {
            var drill = new Pad();
            int events=0;
            for (int i=0; i<hz; i++) if (drill.Sample(true,true,false,false,1f/hz)==Pad.Signal.Wrong) ++events;
            Check(events==1 && !drill.Maintained,"Single placement event");
            drill.Sample(false,false,false,false,1f/hz);
            foreach (var technical in new[]{true,false})
            {
                for (int i=0;i<hz;i++) drill.Sample(true,true,true,false,1f/hz);
                Check(drill.Maintained && drill.Phase==Pad.State.Pressing,"No automatic handoff from hold");
                Check(drill.Sample(false,false,false,false,.08f)==Pad.Signal.None && drill.Maintained,"Brief jitter");
                Check(drill.Cancel(technical)==(technical?Pad.Signal.Interrupted:Pad.Signal.Lost),"Correct release reason");
                Check(!drill.Maintained && drill.Progress==0,"Stopped contact");
                drill.Sample(false,false,false,false,1f/hz);
            }
            int ready=0, transfer=0;
            for (int i=0;i<3*hz;i++)
            {
                var signal = drill.Sample(true,true,true,i>=hz,1f/hz);
                if (signal==Pad.Signal.Ready) ++ready;
                if (signal==Pad.Signal.Relieved) ++transfer;
                Check(drill.Progress>=0 && drill.Progress<=1,"No unbounded progress");
            }
            Check(transfer==1 && ready==1 && drill.Maintained,"Continuation");
            Check(drill.Cancel(false)==Pad.Signal.None && drill.Maintained,"Hand off while changing supplies");
        }
        for (int i=0;i<5;i++)
        {
            PatientCourse Start()
            {
                var c=new PatientCourse(EmergencyDirector.Rehearse(i,true,824));
                c.Begin(); return c;
            }
            var control=Start();
            var aid=Start();
            aid.DirectContact(true);
            control.Advance(8f);
            aid.Advance(8f);
            if (i==2 || i==3)
            {
                Check(aid.BloodLoss < control.BloodLoss && aid.BloodLoss>.07f && !aid.Stable &&
                    !aid.BleedingControlled && !aid.Treated, "Pressure helps without a false cure");
                aid.DirectContact(false);
                float before=aid.BloodLoss;
                aid.Advance(8f);
                Check(Math.Abs((aid.BloodLoss-before) - (control.BloodLoss-.07f))<.0001f,"Loss resumes");
                aid.Apply("pressure");
                aid.DirectContact(false);
                Check(aid.PressureMaintained,"Transfer persists");
            }
            else Check(aid.BloodLoss==control.BloodLoss && aid.Stability==control.Stability &&
                !aid.PressureMaintained,"Unrelated condition");
        }
        Console.WriteLine("PASS maintained pressure, loss, transfer, joint exclusions and early control");
    }
}
