using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using First180.Practice;

static partial class CareChecks
{
    static void InjectorChecks()
    {
        foreach (var hz in new[] { 15,24,30,60,72,80,90,120,144 })
        foreach (var exam in new[] { false,true })
        {
            var d = new Drill(exam,false,hz);
            d.Grab();
            d.Aim(d.stranger,true,false,hz/2);
            Expect(d.attempt.Mistakes == 0, "Wrong patient pointer leaked");
            d.Uncap();
            Physics.barrier = new Collider();
            d.Aim(d.thigh,true,false,hz);
            Expect(d.care.DeviceState == "Ready", "Tool used through a wall");
            Physics.barrier = null;
            d.Aim(d.upper,true,false,hz/2);
            Expect(d.attempt.Mistakes == 1, "Wrong site error debounce");
            d.Aim(d.upper,false);
            if (exam) Expect(d.care.status == "Interaction recorded.", "Exam technique hint");
            d.FinishHold();
            d.care.Release();
            d.Grab();
            d.Aim(d.thigh,true,false,hz);
            Expect(d.attempt.events.Count(e => e.action=="epinephrine")==1 && d.attempt.Mistakes==1,
                "Spent device can be used twice");
            Expect(d.room.sounds.Count(x=>x=="trainer.activate")==1, "No unique activation sound");
            Expect(d.room.sounds.Count(x=>x=="trainer.guard")==1, "No guard cue");

            d = new Drill(exam,false,hz);
            d.Grab();
            d.Uncap();
            d.Aim(d.thigh,true,false,hz);
            d.care.Interrupt();
            Expect(d.care.DeviceState=="Ready" && d.attempt.Mistakes == 0, "Disconnect counted");
            d.Grab();
            d.Aim(d.thigh,true,false,hz/2);
            Expect(d.care.DeviceState=="Ready", "Reacquisition needs neutral trigger");
            d.Aim(d.thigh,false);
            d.Aim(d.thigh,true,false,hz);
            d.care.Release();
            Expect(d.attempt.Mistakes == 1 && d.care.DeviceState=="Spent", "Early release went unrecorded");
            d.Grab();
            d.Aim(d.thigh,false,true);
            if (exam) Expect(d.care.DeviceState == "Spent" && !d.attempt.Has("epinephrine"), "Exam reset");
            else
            {
                Expect(d.care.DeviceState=="Covered" && !d.tool.Art.guard,"No retry");
                d.Aim(d.thigh,false);
                d.Uncap();
                d.FinishHold();
                Expect(d.attempt.Mistakes==1,"Retry erased mistake");
            }

            d = new Drill(exam,false,hz);
            d.Grab();
            PracticeProcedureQa.Exercise(d.care,d.thigh);
            Expect(d.attempt.Has("epinephrine") && d.attempt.Mistakes==0, "Editor exercise invalid");

            d = new Drill(exam,false,hz);
            d.Grab();
            d.Uncap();
            d.Aim(d.thigh,true,false,hz);
            d.care.SuspendTouch();
            d.room.Suspended = true;
            d.Aim(d.thigh,false);
            d.room.Suspended = false;
            d.Aim(d.thigh,true,false,hz);
            Expect(d.care.DeviceState=="Ready" && d.attempt.Mistakes==0, "Pause counts as user error");
            d.Aim(d.thigh,false);
            d.Aim(d.thigh,true,false,hz*3+1);
            d.care.Interrupt();
            d.Grab();
            Expect(d.care.DeviceState=="Guard" && d.tool.Art.guard && d.attempt.Has("epinephrine"), "Lost delivered dose");
            d.Aim(d.thigh,false,true);
            Expect(d.attempt.events.Count(e => e.action=="epinephrine") == 1 && d.attempt.Mistakes == 0, "Recovery scored twice");

            d = new Drill(exam,false,hz);
            d.Grab();
            d.Uncap();
            d.Aim(d.thigh,true,false,hz*3+1);
            d.care.EndContact();
            d.care.EndContact();
            Expect(d.attempt.Mistakes==1 && d.attempt.Has("epinephrine"), "Handoff before inspection");
            d.care.Release();
            Expect(d.attempt.Mistakes==1, "Double-counted abandoned inspection");

            d = new Drill(exam,false,hz,action:"call",chosen:-1,safe:false);
            d.Grab();
            for (int i=0; i<3*hz; ++i) d.care.Use(i%2==0? d.thigh:null,true,d.dt);
            Expect(!d.attempt.Has("call") && !d.tool.Art.phone && d.room.Talk.ControlsOpen &&
                d.room.Talk.attempts==1,"A phone hold must open the keypad only once");
            d.room.Talk.ControlsOpen=false;
            d.care.Use(null,true,d.dt);
            Expect(d.room.Talk.attempts==1 && !d.attempt.Has("call"),"No reopening until released");
            d.care.Use(null,false,d.dt);
            d.care.Use(null,true,d.dt);
            Expect(d.room.Talk.attempts==2 && !d.attempt.Has("call"),"Deliberate retry");
            d.room.TryAction("call");
            d.room.Talk.ControlsOpen=false;
            d.care.Use(null,false,d.dt);
            d.care.Use(null,true,d.dt);
            Expect(d.tool.Art.phone && d.room.Talk.attempts==2,"Already connected indicator");

            for (int side=0; side<2; ++side)
            {
                d = new Drill(exam,true,hz);
                d.Grab();
                d.Pinch(side);
                Expect(InputDevices.pair[1-side].pulses > 0, "No offhand haptic");
                d.Touch(d.thigh.transform.position,0);
                d.Xr(true,false,hz/2,side);
                Expect(d.attempt.Mistakes==1 && d.care.DeviceState=="Ready", "Off-axis not detected");
                d.Xr(false,false,1,side);
                d.Touch(d.thigh.transform.position);
                d.Xr(true,false,hz*3+1,side);
                Expect(d.care.DeviceState=="Lift" && InputDevices.pair[side].pulses > 0, "Tracked hold failed");
                d.grip.position += Vector3.right*.16f;
                d.Xr(false,false,1,side);
                Expect(d.care.DeviceState=="Guard", "Straight withdrawal not detected");
                // Pointing into the end never inspects a guard.
                d.Touch(d.eye.transform.position + Vector3.forward*.40f,0);
                d.Xr(false,false,hz,side);
                Expect(d.care.DeviceState=="Guard","End-on unsafe inspection");
                d.Touch(d.eye.transform.position + Vector3.forward*.40f);
                d.Xr(false,false,hz,side);
                Expect(d.care.DeviceState=="Spent" && d.attempt.Has("epinephrine") && d.attempt.Mistakes==1,
                    "No tracked inspection");
            }

            d = new Drill(exam,true,hz,assist:true);
            d.Grab();
            PracticeSession.Get().vibration = false;
            d.grip.position = d.thigh.transform.position - Vector3.forward*.75f;
            d.grip.rotation = Quaternion.Euler(0,90,0);
            d.Xr(true,false,hz,0,false);
            d.Xr(false,false,1,0,false);
            Expect(d.care.DeviceState=="Covered" && !d.tool.Art.detached, "A stray trigger removed the cap");
            d.Xr(false,true,1,0,false);
            d.Xr(false,false,hz,0,false);
            Expect(!d.care.UsingSupport() && d.care.DeviceState=="Ready", "One-hand cap");
            d.grip.rotation = Quaternion.identity;
            d.Xr(true,false,hz*3+1,0,false);
            d.Xr(false,false,1,0,false);
            d.grip.rotation = Quaternion.Euler(0,90,0);
            d.Xr(true,false,1,0,false);
            Expect(d.care.DeviceState=="Guard" && !d.attempt.events.Any(e=>e.action=="guard_check"),"A missed trigger awarded guard inspection");
            d.Xr(false,true,1,0,false);
            Expect(d.attempt.Has("epinephrine") && d.attempt.events.Count(e=>e.action=="guard_check")==1 &&
                InputDevices.pair.All(d=>d.pulses==0), "One-hand guard");
        }
    }
}
