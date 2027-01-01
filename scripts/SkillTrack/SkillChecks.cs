using System;
using First180.Practice;
using UnityEngine;

static partial class CareChecks
{
    static void Main()
    {
        Rules();
        foreach (bool exam in new[] { false, true })
        {
            foreach (int hz in new[] { 15, 24, 30, 60, 72, 90, 120, 144 })
            {
                foreach (bool wobble in new[] { false, true })
                {
                    Cafe(exam, hz, wobble);
                    Tracked(exam, hz, wobble);
                }
                Interruption(exam,hz);
                Trail(exam,hz);
            }
            for (int seed=0; seed<60; seed++)
            {
                Airway(exam,seed);
                Worker(exam,2,seed);
                Worker(exam,3,seed);
            }
        }
        Console.WriteLine($"PASS {checks} skill checks across 5 scenarios, both modes and 8 input rates");
    }

    static void Rules()
    {
        var skill = new TreatmentSkill();
        Expect(!skill.HasScore && skill.Percent==0 && skill.ScoreFor("pressure")==-1,"Blank score");
        skill.Motion("unknown", true);
        skill.Hold("pressure",float.NaN,true);
        skill.FinishHold("pressure",true);
        Expect(!skill.HasScore,"Invalid input counted");
        skill.ObserveInput("Desktop");
        skill.Hold("pressure",.02f,true);
        skill.CancelHold();
        skill.ObserveInput("VR");
        skill.Hold("pressure",.06f,true);
        skill.Hold("pressure",.02f,false);
        skill.FinishHold("pressure",true);
        skill.FinishHold("pressure",true);
        Expect(skill.Percent==75 && skill.AttemptsFor("pressure")==1,"Continuous weight");
        Expect(skill.ControlMethod=="VR","Interrupted input counted");
        skill.ObserveInput("VR assisted");
        Expect(skill.ControlMethod=="VR","Changing controller at handoff");
        for (int i=0; i<6; ++i) skill.Motion("preserve",i!=0);
        Expect(skill.ScoreFor("preserve")==83 && skill.Percent==79 && skill.Stars==1 &&
            skill.TaskCount==2 && skill.BestStreak==5 && skill.Streak==5,"Unequal action weighting");
        Expect(skill.ControlMethod=="Mixed","Mixed method best misattributed");
        foreach (int limit in new[] {60,80,95})
            Expect(TreatmentSkill.StarsFor(limit)-TreatmentSkill.StarsFor(limit-1)==1,"Star boundary");
        skill.Display("pressure","Pad contact",.65f,.5f,.5f);
        skill.SamplePad(true,float.NaN);
        skill.SamplePad(true,.04f);
        Expect(skill.ContactTrace[23]==.65f, "Trace records contact");
        skill.SamplePad(false,.04f);
        Expect(skill.ContactTrace[23]==0 && skill.ContactTrace[22]==.65f, "Release breaks trace");
        skill.Display("pressure","Pad contact",1,0,.5f,false);
        skill.SamplePad(true,.04f);
        Expect(skill.ContactTrace[23]==0 && skill.ContactTrace[21]==.65f && skill.Percent==79,
            "Off-site aim cannot draw contact or change score");
        long before=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<10000;++i)
        {
            skill.Display("pressure","Pad contact",.65f,.5f,.5f);
            skill.SamplePad(true,.01f);
            skill.Hold("pressure",.01f,skill.InZone);
            int score=skill.Percent;
            if (score<0) throw new Exception("Invalid score");
        }
        Expect(before==GC.GetAllocatedBytesForCurrentThread(),"Managed allocation in skill sampler");
    }

    static void Cafe(bool exam,int hz,bool wobble)
    {
        var d = new Drill(exam,hz:hz);
        d.attempt.Diagnose(0,0);
        d.room.TryAction("call");
        d.Grab();
        d.Uncap();
        d.Aim(d.upper,false);
        Expect(!d.care.Skill.InZone,"Centered wrong target");
        float wrongReading=d.care.Skill.Value;
        d.Aim(d.thigh,false);
        Expect(d.care.Skill.InZone && Math.Abs(d.care.Skill.Value-wrongReading)<.00001f,
            "Neutral gauge disclosed target correctness");
        d.Aim(d.thigh,true,false,hz/3);
        var s=d.care.Skill;
        Expect(s.Action=="epinephrine" && s.InZone && !s.HasScore,"Initial hold");
        // Accurate treatment remains possible outside the stricter game band.
        var ray = new Ray(d.eye.transform.position,
            (d.thigh.transform.position + Vector3.right * (wobble ? .085f : 0) - d.eye.transform.position).normalized);
        for (int i=0; i<hz; ++i) d.care.Point(ray,null,true,d.dt);
        Expect(s.InZone!=wobble && s.Progress>0 && s.Progress<1,"Narrower skill zone");
        d.Aim(d.thigh,true,false,hz*3);
        d.Aim(d.thigh,false);
        d.Aim(d.thigh,false,true);
        d.care.Release();
        d.room.TryAction("monitor");
        var result=d.attempt.Finish(10);
        Expect(result.completed && result.mistakes==0 && (exam || result.score==100),
            "Bonus affected medical credit");
        Expect(s.ControlMethod=="Desktop", "Desktop best bucket");
        Expect(s.TaskCount==1 && s.AttemptsFor("epinephrine")==1 &&
            s.Percent==(wobble?67:100) && s.Stars==(wobble?1:3),"Time-weighted aim "+s.Percent);
        Expect(!d.care.Skill.Active && !s.InZone && (!exam || d.room.coaching==0),"Released gauge");
    }

    static void Tracked(bool exam,int hz,bool wobble)
    {
        var d = new Drill(exam,true,hz);
        d.Grab();
        d.Pinch(0);
        d.Touch(d.thigh.transform.position,wobble?-64:-90);
        d.Xr(true,false,hz*4);
        Expect(d.attempt.Has("epinephrine") && d.attempt.Mistakes==0,"Legal angle rejected");
        Expect(d.care.Skill.ControlMethod=="VR","Tracked best bucket");
        Expect(d.care.Skill.Percent==(wobble?0:100),"Controller axis reading");
    }

    static void Interruption(bool exam, int hz)
    {
        var d = new Drill(exam,hz:hz);
        d.Grab();
        d.Uncap();
        d.Aim(d.thigh,true,false,hz);
        d.care.SuspendTouch();
        Expect(!d.care.Skill.HasScore && d.attempt.Mistakes==0,"Interrupted hold scored");
        d.Aim(d.thigh,false);
        d.FinishHold();
        Expect(d.care.Skill.Percent==100 && d.care.Skill.AttemptsFor("epinephrine")==1,"Resume");
        d = new Drill(exam,hz:hz);
        d.Grab();
        d.Uncap();
        d.Aim(d.thigh,true,false,hz);
        d.care.Release();
        Expect(d.attempt.Mistakes==1 && d.care.Skill.HasScore && d.care.Skill.Percent==0,"User release");
        if (!exam)
        {
            d.Grab();
            d.Aim(d.thigh,false,true);
            d.Aim(d.thigh,false);
            d.Uncap();
            d.FinishHold();
            Expect(d.care.Skill.AttemptsFor("epinephrine")==2 && d.attempt.Mistakes==1 &&
                d.care.Skill.Percent<100,"Retry discarded errors");
        }
    }

    static void Airway(bool exam,int seed)
    {
        var d = new Drill(exam,scenario:1,action:"backblows",seed:seed);
        d.Grab();
        d.eye.transform.position = new(.62f,1.55f,1.32f);
        d.room.CastStage.actor.DinerBend=1;
        PracticeProcedureQa.Exercise(d.care,d.scapula);
        if (!d.room.Visit.earlyResolution)
        {
            d.Switch("thrusts");
            d.eye.transform.position = new(.01f,1.23f,1.78f);
            d.room.CastStage.actor.DinerBend=0;
            PracticeProcedureQa.Exercise(d.care,d.belly);
        }
        var s = d.care.Skill;
        Expect(s.AttemptsFor("backblows")==d.room.Visit.backBlows &&
               s.AttemptsFor("thrusts")==d.room.Visit.thrusts &&
               s.BestStreak==d.room.Visit.thrusts+d.room.Visit.backBlows && s.Percent==100,
               "Airway counts included an unneeded motion");
        d.Aim(d.upper,true,false,d.rate);
        Expect(d.attempt.Mistakes==1 && s.Streak==s.AttemptsFor("backblows")+s.AttemptsFor("thrusts"),
               "Extra gesture gained credit");
    }

    static void Worker(bool exam,int scenario,int seed)
    {
        var d = new Drill(exam,scenario:scenario,action:"pressure",seed:seed);
        d.Grab();
        d.Aim(d.wound,true,false,d.rate);
        d.care.Interrupt();
        Expect(!d.care.Skill.HasScore && d.attempt.Mistakes==0,"Disconnect penalized transfer");
        d.Grab();
        d.Aim(d.wound,false);
        PracticeProcedureQa.Exercise(d.care,d.wound);
        var s = d.care.Skill;
        Expect(s.AttemptsFor("pressure")==1 && s.Percent==100,"Pressure transfer");
        if (!d.room.Visit.earlyResolution)
        {
            d.Switch("tourniquet");
            PracticeProcedureQa.Exercise(d.care,d.strap);
            Expect(s.AttemptsFor("tourniquet")==5 && s.Percent==100,"Strap transitions");
        }
        if (scenario==3 && d.room.Visit.recoveryAvailable)
        {
            d.care.Release();
            var art = new RecoveryArt();
            d.eye.transform.position = art.transform.TransformPoint(new Vector3(-.18f,.62f,-.70f));
            d.care.BindRecovery(art);
            d.tool = new TreatmentTool {actionId="preserve",StationGrip=true};
            d.tool.InitForTest();
            d.Grab();
            PracticeProcedureQa.Exercise(d.care,d.upper);
            Expect(s.AttemptsFor("preserve")==6 && s.Percent==100,"Packaging attempts");
        }
        else Expect(s.ScoreFor("preserve")==-1,"Unavailable recovery counted");
    }

    static void Trail(bool exam,int hz)
    {
        var d = new Drill(exam,hz:hz,scenario:4,action:"shelter");
        var jacket = d.Place(new(-.06f,1.29f,.67f),0,"shelter");
        var fingers = d.Place(new(.245f,1.10f,.71f),0,"protect");
        d.Grab();
        d.Aim(jacket,false,true,hz);
        d.Aim(jacket,false);
        d.Aim(fingers,true,false,hz);
        d.Aim(fingers,false);
        d.Aim(jacket,true,false,hz);
        d.Switch("protect");
        d.Aim(fingers,true,false,hz);
        d.Aim(fingers,false);
        d.Aim(fingers,true,false,hz);
        var s = d.care.Skill;
        Expect(s.AttemptsFor("shelter")==3 && s.AttemptsFor("protect")==2 && s.Percent==83 &&
               d.attempt.Mistakes==1 && s.Streak==3,"Layer contact counted incorrectly");
    }
}
