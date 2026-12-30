using System;
using System.Linq;
using First180.Practice;
using UnityEngine;

static partial class CareChecks
{
    static int visits,stops,penalties;
    static void Main()
    {
        foreach(bool exam in new[]{false,true})
        foreach(int hz in new[]{30,72,90})
        foreach(int mode in new[]{-1,0,1,2,3}) // desktop, two grips L/R, assisted L/R
        {
            for(int room=0;room<5;room++) Run(room,exam,mode,hz);
            Run(1,exam,mode,hz,repeat:true);
            if (!exam) continue;
            // Include the three shorter endings only drawn on assessed visits.
            for(int room=1;room<=3;room++)
            {
                int seed=Enumerable.Range(0,128).First(i=>
                {
                    var v=EmergencyDirector.Rehearse(room,true,i);
                    return room==3 ? !v.recoveryAvailable : v.earlyResolution;
                });
                Run(room,true,mode,hz,seed:seed);
            }
        }
        ReviewAndInspection();
        Console.WriteLine($"PASS {checks} checks, {visits} visits, {stops} clean training finishes, "+
            $"{penalties} deliberate repeat penalties.");
    }

    static void Run(int id,bool exam,int mode,int hz,bool repeat=false,int seed=180)
    {
        bool xr=mode>=0;
        int side=xr ? mode%2 : -1;
        var d=new Drill(exam,xr,hz,id,"call",safe:false,assist:mode>=2,seed:seed);
        var r=d.room;
        r.Attach();
        r.elapsed=1;
        var c=d.care;
        var run=d.attempt;
        var coach=r.instructor;
        var eye=d.eye.transform;
        var shoulders=d.Place(new(-.06f,1.29f,.67f),0,"shelter");
        var fingers=d.Place(new(.245f,1.10f,.71f),0,"protect");
        var face=c.ReferencePoint(0,CheckArea.Face);
        var chest=c.ReferencePoint(0,CheckArea.Chest);
        d.upper.transform.position=face;
        string release=xr ? "Release the grip button" : "Press Q";
        string check=xr ? "Hold a free trigger" : "Hold F with empty hands";
        string context=$"room {id}, exam {exam}, mode {mode}, {hz} Hz, seed {seed}";
        void Verify(bool value,string reason)=>Expect(value,$"{reason} ({context})");
        void Display()
        {
            coach.Tick();
            if(exam) Verify(coach.shown==0 && coach.caption.text=="" && r.ContactInstruction=="",
                "No ROOK cue in assessment");
        }
        void Look(Vector3 point,bool down=true)
        {
            var ray=new Ray(eye.position,(point-eye.position).normalized);
            for(int i=0;i<(down?hz/2:1);i++)
            {
                r.elapsed+=d.dt;
                if (!xr) c.Point(ray,null,down,d.dt);
                else c.Scan(ray,side,down,d.dt);
            }
        }
        void CheckPerson()
        {
            Look(face); Look(chest);
            if(run.Has("pressure"))
            {
                Verify(!run.Has("monitor"),"Needs a separate dressing check");
                Look(d.wound.transform.position);
            }
            Look(face,false);
            Display();
        }
        // Pick up a non-check item before the first sweep. A grip change revives
        // only the check message and does not record any clinical credit.
        if(!exam) r.CoachTechnique(r.CurrentTrainingInstruction);
        d.Grab();
        Display();
        Verify(exam || coach.caption.text.StartsWith(release),"Busy at first contact");
        c.Release();
        Display();
        Verify(run.Step==0 && !c.HasSurvey && (exam || coach.caption.text.StartsWith(check)),
            "Return restores the first survey");
        Look(eye.position+Vector3.left); Look(eye.position+Vector3.forward); Look(face,false);
        Verify(c.HasSurvey && (exam || coach.caption.text.Contains("permission")),"Consent prompt");
        r.Talk.permissions=1;
        r.ConsentGranted(0);
        CheckPerson();
        Verify(run.Has("safety") && r.TryAction("call"),"Safety and helper call");
        switch(id)
        {
            case 0:
                d.Switch("epinephrine");
                PracticeProcedureQa.Exercise(c,d.thigh);
                Verify(c.DeviceState=="Spent","Guard checked before returning the trainer");
                break;
            case 1:
                eye.position=new(.62f,1.55f,1.32f);
                r.CastStage.actor.DinerBend=1;
                Verify(c.TakeHandAction(0,xr?d.grip:eye),"Back pose");
                PracticeProcedureQa.Exercise(c,d.scapula);
                if(!r.Visit.earlyResolution)
                {
                    c.Release();
                    eye.position=new(.01f,1.23f,1.78f);
                    r.CastStage.actor.DinerBend=0;
                    Verify(c.TakeHandAction(3,xr?d.grip:eye),"Thrust pose");
                    PracticeProcedureQa.Exercise(c,d.belly);
                }
                break;
            case 2:
            case 3:
                d.Switch("pressure");
                PracticeProcedureQa.Exercise(c,d.wound);
                if (r.Visit.earlyResolution) break;
                d.Switch("tourniquet");
                PracticeProcedureQa.Exercise(c,d.strap);
                if (id!=3 || !r.Visit.recoveryAvailable) break;
                c.Release();
                c.BindRecovery(new RecoveryArt());
                d.tool=new TreatmentTool { actionId="preserve", StationGrip=true };
                d.tool.InitForTest();
                d.Grab();
                PracticeProcedureQa.Exercise(c,d.upper);
                break;
            case 4:
                d.Switch("shelter");
                PracticeProcedureQa.Exercise(c,shoulders);
                d.Switch("protect");
                PracticeProcedureQa.Exercise(c,fingers);
                break;
        }
        r.Primary.Course.Advance(3);
        r.elapsed+=3;
        r.Primary.stabilized=r.Primary.Course.Stable;
        Display();
        Verify(c.held && run.NextAction=="monitor" && r.Primary.stabilized && run.Mistakes==0,
            $"Intervention complete with grip retained, next={run.NextAction}, mistakes={run.Mistakes}");
        Verify(exam ? r.feedback=="Action recorded." : r.CurrentTrainingInstruction.StartsWith(release) &&
            r.feedback.EndsWith(r.CurrentTrainingInstruction) && r.feedback==coach.caption.text,
            "Live row and caption agree on return");
        if(id==1 && !exam) Verify(r.feedback.Contains("Stop now.") && r.feedback.Contains("hand pose"),
            "Preserve relief and explicit pose exit");
        if (xr)
        {
            var ray=new Ray(eye.position,(face-eye.position).normalized);
            for(int i=0;i<hz/2;i++) c.Scan(ray,1-side,true,d.dt);
            Verify(!c.Checking && c.AreasChecked==CheckArea.None,"Other trigger cannot scan through a held tool");
        }
        if(repeat)
        {
            // Preserve the existing safety consequence of deliberately continuing.
            if(!xr) d.Aim(d.upper,true,false,hz/2);
            else
            {
                d.grip.position=eye.position-.11f*Vector3.up;
                d.grip.rotation=Quaternion.LookRotation(face-d.grip.position,Vector3.up);
                if(mode<2) d.grip.position+=face-c.held.Contact.position;
                d.Xr(true,false,hz/2,side,mode<2);
            }
            Display();
            Verify(run.Mistakes==1 && run.events.Last().critical && !run.Has("monitor") &&
                (exam || coach.pending==RookGesture.Correct),"Critical continuation after relief");
            ++penalties;
        }
        bool replay=!repeat && hz==72;
        if(replay) r.RepeatInstruction();
        int before=coach.shown;
        Display();
        Verify(before==coach.shown,"Unchanged hand restarted ROOK");
        c.Release();
        Display(); Display();
        Verify(!run.Has("monitor") && !run.Finished && coach.shown==before+(exam?0:1),
            "Release has no scoring effect and refreshes once");
        Verify(exam ? r.feedback=="Action recorded." : r.CurrentTrainingInstruction.StartsWith(check) &&
            r.feedback.EndsWith(r.CurrentTrainingInstruction) && coach.caption.text.EndsWith(r.CurrentTrainingInstruction) &&
            !coach.caption.text.Contains(release) && coach.pending==(repeat ? RookGesture.Correct :
                replay ? RookGesture.Attend : RookGesture.Explain),"Restored check, including replay or correction");
        CheckPerson();
        Verify(run.Has("monitor") && run.Diagnose(id,r.elapsed),"Fresh monitoring and diagnosis");
        var result=run.Finish(r.elapsed);
        Verify(result.completed && result.criticalMistakes==(repeat?1:0) &&
            (exam || (result.score==100)==!repeat),"Only a clean Training visit earns mastery");
        if(!exam && !repeat) ++stops;
        ++visits;
    }

    static void ReviewAndInspection()
    {
        foreach(string tool in new[]{"safety","monitor","call","rub"})
        {
            var d=new Drill(action:tool,safe:false);
            var r=d.room;
            r.Attach();
            var coach=r.instructor;
            r.CoachTechnique(r.ContactInstruction);
            d.Grab();
            coach.Tick();
            bool card=tool=="safety" || tool=="monitor";
            Expect(coach.caption.text.StartsWith(card?"Hold F":"Press Q"),"Check item compatibility");
            VRInteractionManager.Active=true;
            coach.Tick();
            Expect(coach.caption.text.StartsWith(card?"Hold the trigger":"Release the grip button"),
                "Update the controls on a switch to XR");
            VRInteractionManager.Active=false;
            coach.Tick();
            Expect(coach.caption.text.StartsWith(card?"Hold F":"Press Q"),"Restore desktop controls");
            r.CoachTechnique("Another correction.");
            d.care.Release(); coach.Tick();
            Expect(coach.caption.text=="Another correction.","Keep unrelated warnings");
            r.RepeatInstruction();
            r.RevisingPriority=true;
            d.Grab(); coach.Tick();
            Expect(coach.caption.text.StartsWith("Hold F"),"Review owns guidance");
        }
        var t=new Drill();
        t.room.Attach();
        t.room.TryAction("call");
        t.Grab(); t.Uncap(); t.DesktopHold();
        t.room.instructor.Tick();
        Expect(t.room.CurrentTrainingInstruction==t.care.InspectionHint &&
            t.room.instructor.caption.text.Contains("Lift straight"),"Lift has priority");
        t.Aim(t.thigh,false);
        t.room.RepeatInstruction();
        t.room.instructor.Tick();
        Expect(t.room.CurrentTrainingInstruction==t.care.InspectionHint &&
            !t.room.instructor.caption.text.Contains("Press Q"),"Guard check comes before release");
        t.Aim(t.thigh,false,true);
        Expect(t.room.instructor.caption.text.Contains("Press Q"),"Return trainer after guard check");
    }
}
