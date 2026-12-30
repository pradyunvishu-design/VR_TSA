using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void AirwayChecks()
    {
        var variants = new HashSet<string>();
        foreach (bool exam in new[] { false, true })
        for (int seed=0;seed<100;seed++)
        {
            var d = new Drill(exam,scenario:1,action:"backblows",seed:seed);
            d.Grab();
            var plan = d.room.Visit;
            variants.Add($"{plan.backBlows}/{plan.thrusts}");
            d.eye.transform.position = new(.62f,1.55f,1.32f);
            d.room.CastStage.actor.DinerBend=1;
            PracticeProcedureQa.Exercise(d.care,d.scapula);
            Expect(d.care.SimulatedBackBlows == plan.backBlows && d.attempt.Has("backblows") &&
                !d.room.SupportDiner, "Back blow set count or release");
            if (!plan.earlyResolution)
            {
                Expect(!d.room.sounds.Contains("patient.relief"), "First set false relief");
                d.Switch("thrusts");
                d.eye.transform.position = new(.01f,1.23f,1.78f);
                d.room.CastStage.actor.DinerBend=0;
                PracticeProcedureQa.Exercise(d.care,d.belly);
                Expect(d.care.SimulatedThrusts == plan.thrusts && d.attempt.Has("thrusts"),"Thrust count");
            }
            Expect(d.room.sounds.Count(s=>s=="patient.relief")==1 && d.attempt.Mistakes==0,"Stop after relief");
            d.Aim(d.upper,true,false,d.rate/2);
            Expect(d.attempt.Mistakes==1 && d.attempt.events.Last().critical, "Continuation after relief");
            Expect(!exam || d.room.coaching==0,"Coaching an exam");
        }
        Expect(variants.Count==10,"All relief variants expected");

        foreach (bool exam in new[]{false,true})
        foreach (bool hand in new[]{false,true})
        foreach (bool abdominal in new[]{false,true})
        foreach (int rate in new[]{15,24,30,60,72,80,90,120,144})
        {
            var d = new Drill(exam,hand,rate,1,abdominal?"thrusts":"backblows",assist:hand);
            if (abdominal) Expect(d.attempt.Perform("backblows",0),"Prerequisite");
            d.Grab();
            var site=abdominal ? d.belly : d.scapula;
            void Sample(bool main,bool brace,int frames=1)
            {
                if (!hand) { d.Aim(site,main,brace,frames); return; }
                d.grip.position=d.eye.transform.position-.11f*Vector3.up;
                d.grip.rotation=Quaternion.LookRotation(site.transform.position-d.grip.position,Vector3.up);
                d.Xr(main,brace,frames,0,false);
            }
            void Motion()
            {
                Sample(false,true);
                Sample(false,false);
                Sample(true,false,rate/2);
                Sample(false,false,rate/3);
            }
            d.eye.transform.position = new(.55f,1.23f,.24f);
            Motion();
            Expect(d.care.SimulatedBackBlows==0 && d.care.SimulatedThrusts==0 &&
                !d.care.SupportEngaged && d.attempt.Mistakes==1,"Front stance cannot brace or score");
            // A valid standing direction by itself cannot operate a distant tool.
            d.eye.transform.position = new(1.20f,3.30f,3.21f);
            Sample(false,true);
            Sample(false,false);
            Expect(!d.care.SupportEngaged,"Cannot brace beyond pointer reach");
            d.eye.transform.position = new(.71f,1.20f,1.83f);
            d.room.CastStage.actor.DinerBend=abdominal?1:0;
            Sample(false,true);
            Sample(true,false,rate/2);
            d.room.CastStage.actor.DinerBend=abdominal?0:1;
            Sample(true,false,rate);
            Expect(d.care.SimulatedBackBlows+d.care.SimulatedThrusts==0 && d.attempt.Mistakes==1,
                "A held gesture across the posture transition cannot count or incur a penalty");
            Sample(false,false);
            Sample(true,false,rate/2);
            Sample(false,false,rate/3);
            Expect(d.care.SimulatedBackBlows+d.care.SimulatedThrusts==1 && d.attempt.Mistakes==1,
                "One supported action seated behind the patient");
            d.eye.transform.position = new(.55f,1.23f,.24f);
            Sample(false,false);
            Expect(!d.care.SupportEngaged,"Lost stance must release support");
            Expect(!exam || d.room.coaching==0,"No coached stance in assessment");
        }

        foreach (int hz in new[] { 15,30,72,90,144 })
        {
            var d = new Drill(false,true,hz,1,"backblows");
            d.Grab();
            var actor = d.room.CastStage.actor;
            d.eye.transform.position = new(.62f,1.55f,1.32f);
            d.other.position = actor.DinerBrace - .08f*d.other.forward;
            d.Touch(d.scapula.transform.position);
            d.Xr(true,true,hz/2,0,false);
            Expect(d.attempt.Mistakes==0 && !d.room.SupportDiner && d.care.SimulatedBackBlows==0,"Tracking loss scored");
            d.Xr(false,false,1);
            d.Xr(true,false,hz/2);
            Expect(d.attempt.Mistakes==1 && !d.room.SupportDiner,"Unsupported contact");
            d.Xr(false,true);
            Expect(d.room.SupportDiner,"No support engagement");
            actor.DinerBend = 1;
            d.other.position += Vector3.left;
            d.Xr(true,true,hz/2);
            Expect(!d.room.SupportDiner && d.attempt.Mistakes==2,"Lost brace not detected");
            d.other.position -= Vector3.left;
            d.Xr(false,false);
            d.eye.transform.position = new(.08f,1.5f,.25f);
            d.Xr(true,true,hz/2);
            Expect(d.attempt.Mistakes==3,"Wrong stance not detected");
            d.eye.transform.position = new(.62f,1.55f,1.32f);
            for (int i=0;i<5;i++)
            {
                d.Touch(d.scapula.transform.position + Vector3.forward*.105f);
                d.Xr(false,true,hz/3);
                d.Xr(true,true);
                d.grip.position += .072f * Vector3.back;
                d.Xr(true,true,hz/3);
                Expect(d.care.SimulatedBackBlows==i+1,"Tracked back motion");
            }
            Expect(d.attempt.Has("backblows") && !d.room.SupportDiner,"No upright transition");
            actor.DinerBend = 0;
            d.Switch("thrusts");
            d.eye.transform.position = new(.01f,1.61f,1.65f);
            d.other.position = d.belly.transform.position + .11f*Vector3.left - .08f*d.other.forward;
            for (int i=0;i<3;i++)
            {
                d.Touch(d.belly.transform.position + Vector3.back*.074f);
                d.Xr(false,true,hz/3);
                d.Xr(true,true);
                d.grip.position += .049f * Vector3.forward + .05f * Vector3.up;
                d.Xr(true,true,hz/3);
                Expect(d.care.SimulatedThrusts==i+1,"Tracked inward and up");
            }
            Expect(d.attempt.Has("thrusts") && d.attempt.Mistakes==3,"Wrong repetition or scoring");
        }
    }
}
