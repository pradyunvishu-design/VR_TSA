using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void PressureChecks()
    {
        foreach(int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach(bool exam in new[]{true,false})
        {
            var d=new Drill(exam,false,hz,2,"pressure");
            d.Grab();
            Expect(d.care.Portable(),"Idle supplies must travel from the response cart");
            d.Aim(d.wound,true,false,hz);
            Expect(!d.care.Portable(),"No transfer while holding pressure");
            Expect(d.room.Primary.Course.FreshBleeding != d.room.Visit.earlyResolution,
                "The visible response must match the ready signal");
            d.care.EnterOverlay();
            PracticeInput.auxiliary=true;
            for (int i=0;i<hz;i++) d.care.OverlayTick(true,d.dt);
            Expect(d.care.DirectPressure && !d.care.PressureTransferred && d.attempt.Mistakes==0,
                "A phone call kept existing pressure with no hidden transfer");
            Expect(d.care.CarryingContact(),"A continuous hold must allow handoff after the menu closes");
            for (int i=0;i<hz;i++) d.care.OverlayTick(false,d.dt);
            Expect(!d.care.DirectPressure && d.attempt.Mistakes==1,"Releasing pressure in a menu must be observed");
            Expect(d.room.Primary.Course.FreshBleeding,"Losing pressure in an overlay restores fresh bleeding");
            for (int i=0;i<hz;i++) d.care.OverlayTick(true,d.dt);
            Expect(!d.care.DirectPressure,"A menu cannot begin a new care gesture");
            d=new Drill(exam,false,hz);
            d.Grab();
            Expect(d.care.Portable(),"Capped trainer can travel");
            d.Uncap();
            Expect(!d.care.Portable(),"No teleport with uncapped device");
            d.Aim(d.thigh,true,false,hz);
            d.care.EnterOverlay();
            for (int i=0;i<3*hz;i++) d.care.OverlayTick(true,d.dt);
            Expect(d.attempt.Has("epinephrine") && d.attempt.Mistakes==0,"Call cannot stop a continuous trainer hold");
            d.care.OverlayTick(false,d.dt);
            Expect(d.care.DeviceState=="Guard","Release during conversation");
            d=new Drill(exam,false,hz);
            d.Grab();
            d.care.EnterOverlay();
            for (int i=0;i<2*hz;++i) d.care.OverlayTick(true,d.dt);
            Expect(d.care.DeviceState=="Covered" && d.attempt.Mistakes==0,"Dialog cannot activate the trainer");
        }
        int early=0;
        for (int id=2;id<=3;++id)
        foreach (bool exam in new[]{false,true})
        for (int seed=0;seed<72;++seed)
        {
            var d=new Drill(exam,scenario:id,action:"pressure",seed:seed);
            var c=d.room.Primary.Course;
            d.Grab();
            PracticeProcedureQa.Exercise(d.care,d.wound);
            Expect(d.care.DirectPressure && d.care.PressureTransferred && d.attempt.Has("pressure") &&
                d.attempt.Mistakes==0 && c.PressureMaintained,"No transfer");
            Expect(c.BleedingControlled==d.room.Visit.earlyResolution,"Wrong outcome");
            Expect(c.FreshBleeding != c.BleedingControlled,"Visible flow contradicts the handover");
            if (d.room.Visit.earlyResolution)
            {
                ++early;
                Expect(id==2 && exam,"Inappropriate early control");
            }
            d.care.Release();
            Expect(c.PressureMaintained && !d.care.held,"Changed equipment");
            Expect(d.attempt.events.Count(e=>e.action=="intervention-start")==1,"Pressure start event");
            Expect(!exam || d.room.coaching==0,"Certification help");
        }
        Expect(early>0,"Missing early control");
        foreach (int hz in new[] {15,30,60,72,90,144})
        {
            var d=new Drill(false,true,hz,2,"pressure");
            d.Grab();
            d.Touch(d.wound.transform.position,0);
            d.Xr(true,false,hz);
            Expect(d.care.DirectPressure && !d.care.PressureTransferred && d.room.Primary.Course.PressureMaintained,
                "No XR pressure");
            d.Xr(true,false,hz/3,0,false);
            Expect(!d.care.DirectPressure && !d.room.Primary.Course.PressureMaintained && d.attempt.Mistakes==0,
                "Tracking loss penalized");
            Expect(d.room.Primary.Course.FreshBleeding,"Lost XR tracking left the pad visually active");
            d.Xr(false,false);
            d.Xr(true,false,hz);
            d.Xr(false,false,hz/2);
            Expect(!d.care.DirectPressure && !d.care.PressureTransferred && d.attempt.Mistakes==1,"Unrecorded interruption");
            d.other.position = d.wound.transform.position + Vector3.right*.10f - Vector3.forward*.08f;
            d.Xr(true,true,hz*2);
            Expect(d.attempt.Has("pressure") && d.care.PressureTransferred && d.attempt.Mistakes==1,"Tracked handoff");
            d=new Drill(true,true,hz,3,"pressure",assist:true);
            d.Grab();
            d.grip.position = d.wound.transform.position - Vector3.forward*.55f;
            d.Xr(true,false,hz,1,false);
            d.Xr(true,true,hz,1,false);
            Expect(d.attempt.Has("pressure") && d.attempt.Mistakes==0,"One-hand transfer while aiming");
            d=new Drill(false,false,hz,2,"pressure");
            d.Grab();
            d.Aim(d.wound,true,false,hz);
            d.Aim(d.wound,true,true,hz/2);
            Expect(d.attempt.Has("pressure") && d.attempt.Mistakes==0,"Desktop transfer");
        }
    }
}
