using System;
using First180.Practice;
using Step = First180.Practice.BandPractice.Step;
using Signal = First180.Practice.BandPractice.Signal;

static partial class PulseTests
{
    static void Band()
    {
        foreach (int hz in new[] {15,24,30,60,72,80,90,120,144})
        foreach (int load in new[] {0,1,2})
        foreach (bool assist in new[] {false,true})
        {
            float now = 0;
            var trainer = new BandPractice();
            Signal Touch(bool pressed=false, bool second=false, float pull=0, float rotation=0, bool site=true) =>
                trainer.Input(assist,pressed,second,true,site,site,site,site,pull,rotation,1f/hz,now+=1f/hz,load);
            for (int i=0;i<hz/2;++i) Touch(true,false,site:false);
            Check(trainer.Phase==Step.SelectSite,"Attached at wrong site");
            Touch();
            for (int i=0;i<hz/2;++i) Touch(true);
            Check(trainer.Attached && !trainer.Tight && !trainer.Locked,"Initial site latch");
            for (int i=0;i<hz;++i) Touch(true,true,.12f,4);
            Check(trainer.Phase==Step.Pull,"Release gate between buckle and tension");
            Touch();
            Touch(false,true);
            Check(Touch()==Signal.Lost,"Short pull");
            for (int i=0;i<hz;++i) Touch(false,true,.081f);
            Check(trainer.Phase==Step.Turn,"No tension");
            Touch();
            Check(Touch(false,true)==Signal.EarlyClip && !trainer.Tight,"Early clip");
            Touch();
            if (!assist)
            {
                for (int i=0;i<hz;++i) Touch(true,false,rotation:179f);
                Check(trainer.Tension==0,"Sensor jump registered as a turn");
                Touch();
                Touch(true);
                Touch(true,rotation:-20);
                Check(trainer.Rotation==20,"Mirrored motion");
                Touch(true,rotation:7);
                Check(trainer.Rotation==13,"Return with grip undone incorrectly");
                Touch();
            }
            for (int i=0;i<hz*3;++i) Touch(true,false,rotation:-7);
            Check(trainer.Tight && trainer.Tension==1 && !trainer.Locked,"Distinguish tightening from securing");
            Touch();
            for (int i=0;i<hz;++i) Touch(false,true,site:false);
            Check(!trainer.Locked,"Remote lock");
            for (int i=0;i<hz/2;++i) Touch(false,true);
            float at=trainer.LockedAt;
            Check(trainer.Phase==Step.Time && trainer.Locked && at>0,"No application time");
            trainer.Stop(true);
            Touch();
            for (int i=0;i<hz/2;++i) Touch(true);
            Check(trainer.Phase==Step.Complete && trainer.LockedAt==at && at<now,"No independent marking step");
        }
        var visit = EmergencyDirector.Rehearse(3,true,81);
        var patient = new PatientCourse(visit);
        patient.Begin();
        patient.SetFlowStopped();
        patient.SecureWindlass();
        Check(!patient.BleedingControlled && !patient.Treated,"No phantom tourniquet");
        patient.Apply("pressure");
        patient.SetFlowStopped();
        float lost = patient.BloodLoss;
        patient.Advance(.75f);
        Check(patient.BleedingControlled && !patient.Treated && patient.BloodLoss==lost,"Tight but not locked");
        patient.SecureWindlass();
        Check(patient.Treated && !patient.Stable,"No instant restoration");
        patient.Advance(2);
        Check(patient.Stable && patient.BloodLoss==lost,"No reversal of prior loss");
        Console.WriteLine("PASS strap, directional roll, stop, clip, time and interruption at nine frame rates");
    }
}
