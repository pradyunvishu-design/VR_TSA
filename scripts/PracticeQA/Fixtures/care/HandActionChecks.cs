using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void HandActions()
    {
        int before=checks;
        Expect(TreatmentManager.HandActionCount==4,"Exactly four rehearsal actions");
        string[] ids = { "backblows", "loosen", "rub", "thrusts" };
        foreach (bool exam in new[] { false, true })
        foreach (int route in new[] { 0,1,2 })
        for (int venue=0; venue<5; ++venue)
        {
            var d=new Drill(exam,route!=0,90,venue,assist:route==1);
            var care=d.care;
            var hand=route==0 ? d.eye.transform : d.grip;
            var glove=new ResponderHand();
            if (route!=0) hand.parts.Add(glove);
            bool Take(int i=0)=>care.TakeHandAction(i,hand);
            Expect(!Take(-1) && !Take(4) && !care.TakeHandAction(0,null),"Bad gesture key");
            d.room.EmergencyActive=false;
            Expect(!Take(),"Premature pose");
            d.room.EmergencyActive=true;
            d.room.Suspended=true;
            Expect(!Take(),"Pose while paused");
            d.room.Suspended=false;
            d.room.SelectingCondition=true;
            Expect(!Take(),"Wrong menu");
            d.room.SelectingCondition=false;
            d.room.Talk.ControlsOpen=true;
            Expect(!Take(),"Pose during conversation");
            d.room.Talk.ControlsOpen=false;
            for (int index=0;index<2;index++)
            {
                care.kits[index].Hand=index;
                Expect(!Take(),"Other grip on moving lid");
                care.kits[index].Hand=-1;
            }
            d.Grab();
            Expect(!Take() && care.held==d.tool,"Displaced physical tool");
            care.Release();
            int actions=d.attempt.Step;
            int errors=d.attempt.Mistakes;
            for (int k=0; k<ids.Length; k++)
            {
                TreatmentTool first=null;
                for (int repeat=0;repeat<3;++repeat)
                {
                    Expect(Take(k),"Pose unavailable");
                    var picked=care.held;
                    first??=picked;
                    Expect(picked==first && picked.actionId==ids[k] && picked.Gesture &&
                        picked.WearableGesture && picked.Held && !picked.Accessible,"Wrong or duplicate pose");
                    Expect(!Take((k+1)%ids.Length) && care.held==picked,"Changing while held");
                    Expect(picked.Desktop==(route==0) &&
                        (route==0 ? picked.transform.parent==hand && picked.Art.gameObject.activeInHierarchy :
                            picked.Glove==glove && picked.Contact==glove.Palm &&
                            picked.transform.parent==glove.ToolAnchor && !picked.Art.gameObject.activeInHierarchy),
                        "Live glove or desktop fallback");
                    if (repeat==1) care.Interrupt(); else care.Release();
                    Expect(!picked.Accessible && !picked.gameObject.activeInHierarchy && !care.held &&
                        !picked.Held && picked.transform.parent==care.transform,"Leaked hand model");
                    Expect(actions==d.attempt.Step && errors==d.attempt.Mistakes,"Selection alone changed score");
                }
            }
            Expect(!exam || d.room.coaching==0,"Pose coached in exam");
        }
        foreach (bool exam in new[] { false,true })
        for (int seed=0;seed<100;seed++)
        {
            var d = new Drill(exam,scenario:1,seed:seed);
            Expect(d.care.TakeHandAction(0,d.eye.transform),"Missing back blow pose");
            var plan=d.room.Visit;
            d.eye.transform.position = new(.62f,1.55f,1.32f);
            d.room.CastStage.actor.DinerBend=1;
            PracticeProcedureQa.Exercise(d.care,d.scapula);
            Expect(d.care.SimulatedBackBlows==plan.backBlows && d.attempt.Has("backblows"),"Blow count");
            d.care.Release();
            if (!plan.earlyResolution)
            {
                Expect(!d.room.sounds.Contains("patient.relief"),"Relief before thrusts");
                Expect(d.care.TakeHandAction(3,d.eye.transform),"Thrust pose");
                d.eye.transform.position = new(.01f,1.23f,1.78f);
                d.room.CastStage.actor.DinerBend=0;
                PracticeProcedureQa.Exercise(d.care,d.belly);
                Expect(d.care.SimulatedThrusts==plan.thrusts && d.attempt.Has("thrusts"),"Abdominal count");
                d.care.Release();
            }
            Expect(d.room.sounds.Count(s=>s=="patient.relief")==1 && d.attempt.Mistakes==0,"Stop after relief");
        }
        var missing=new Drill(chosen:-1,safe:false);
        Expect(!missing.care.TakeHandAction(1,missing.eye.transform),"Missing patient");
        Console.WriteLine("PASS "+(checks-before)+" beside-patient hand checks including 200 airway sets");
    }
}
