using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void BandChecks()
    {
        Drill Set(int id=2, bool exam=false, bool tracked=false, int hz=90, int seed=180, bool assist=false)
        {
            var d = new Drill(exam,tracked,hz,id,"pressure",seed:seed,assist:assist);
            d.Grab();
            PracticeProcedureQa.Exercise(d.care,d.wound);
            d.Switch("tourniquet");
            return d;
        }
        int resolved = 0;
        for (int id=2;id<=3;++id)
        foreach (bool exam in new[]{false,true})
        for (int seed=0;seed<108;++seed)
        {
            var d = Set(id,exam,seed:seed);
            var c = d.room.Primary.Course;
            if (d.room.Visit.earlyResolution)
            {
                ++resolved;
                d.Aim(d.strap,true,false,d.rate);
                Expect(!d.attempt.Has("tourniquet") && d.care.BandStage=="SelectSite" && d.attempt.Mistakes==1,
                    "Added device to a controlled wound");
            }
            else
            {
                PracticeProcedureQa.Exercise(d.care,d.strap);
                Expect(d.attempt.Has("tourniquet") && d.attempt.Mistakes==0 && c.Treated && c.BleedingControlled,
                    "Incomplete rehearsed device " + id + " / " + seed + " " + d.care.BandStage + " next=" + d.attempt.NextAction + " errors=" + d.attempt.Mistakes + " treated=" + c.Treated + " flow=" + c.BleedingControlled);
                Expect(d.attempt.events.Count(e=>e.action=="flow_stopped")==1 &&
                    d.attempt.events.Count(e=>e.action=="band_locked")==1 && d.care.BandStage=="Complete","No lock event");
            }
            Expect(!exam || d.room.coaching==0, "Training prompt in assessment");
        }
        Expect(resolved>0,"Missing control condition");
        foreach (int hz in new[]{15,24,60,72,90,144})
        {
            var d = Set(3,true,true,hz);
            var c = d.room.Primary.Course;
            var spot = d.strap.transform.position;
            var device = d.room.CastStage.actor.AppliedBand = new FieldInstrument();
            device.StrapTip = spot + Vector3.right * .056f;
            device.ClipPoint = spot - Vector3.right * .042f;
            device.Windlass.position = spot - Vector3.forward * .035f;
            d.Touch(spot,0);
            d.Xr(true,false,hz/2);
            Expect(d.care.UsingSupport() && d.care.BandStage=="Pull", "No buckle");
            d.Xr(false,false);
            d.Xr(false,true,hz/2,0,false);
            d.Xr(false,false);
            d.other.position = device.StrapTip - .08f*Vector3.forward;
            d.Xr(false,true);
            d.other.position += Vector3.forward*.094f;
            d.Xr(false,true,hz/3);
            Expect(d.care.BandStage=="Pull", "Pushed into arm");
            d.Xr(false,false);
            d.other.position = device.StrapTip - .08f*Vector3.forward;
            d.Xr(false,true);
            d.other.position += Vector3.right*.091f;
            d.Xr(false,true,hz/3);
            Expect(d.care.BandStage=="Turn", "No strap tension");
            d.Xr(false,false);
            d.other.position = device.ClipPoint - .08f*Vector3.forward;
            d.Xr(false,true,hz/3);
            Expect(d.care.BandStage=="Turn" && d.attempt.Mistakes==1,"Clipped early");
            d.Xr(false,false);
            for(int stroke=0;stroke<4 && !c.BleedingControlled;++stroke)
            {
                d.Touch(spot,0);
                d.Xr(true,false);
                for(int t=1;t<=9;++t)
                {
                    d.grip.rotation = Quaternion.Euler(0,0,t*6);
                    d.grip.position += spot - d.tool.Contact.position;
                    d.Xr(true,false);
                }
                d.Xr(false,false);
            }
            Expect(d.care.BandStage=="Clip" && c.BleedingControlled && !c.Treated, "No change at bleeding control");
            d.care.SuspendTouch();
            d.Xr(false,false);
            d.Xr(false,true,hz/3);
            float time=d.care.ApplicationTime;
            Expect(d.care.BandStage=="Time" && c.Treated && !d.attempt.Has("tourniquet") && time>0,"No time tab");
            d.Xr(false,false,hz);
            d.Xr(true,false,hz/3);
            Expect(d.care.BandStage=="Complete" && d.attempt.Has("tourniquet"), "No independent marking");
            var r=d.attempt.Finish(d.room.elapsed);
            Expect(r.securedSeconds==time && r.securedSeconds < d.room.elapsed-.9f && d.room.coaching==0,
                "Time of marking substituted as time of application");
            foreach(bool one in new[]{false,true})
            {
                d=Set(3,false,one,hz,assist:one);
                void Press(bool main=false, bool aux=false, int frames=1)
                {
                    if (one) d.Xr(main,aux,frames,1,false);
                    else d.Aim(d.strap,main,aux,frames);
                }
                d.grip.position = d.strap.transform.position - Vector3.forward*.55f;
                Press(true,false,hz/2); Press();
                Press(false,true,hz); Press();
                Press(true,false,2*hz); Press();
                Press(false,true,hz/3); Press();
                Press(true,false,hz/3);
                Expect(d.care.BandStage=="Complete" && d.attempt.Mistakes==0 && d.attempt.Has("tourniquet"),
                    "Assist incomplete at " + hz + " Hz, headset " + one + ", " + d.care.BandStage);
            }
        }
        var p = Set();
        p.Aim(p.wound,true,false,p.rate);
        Expect(p.attempt.Mistakes==1 && p.care.BandStage=="SelectSite","Placement on wound");
        p.Aim(p.wound,false);
        p.Aim(p.strap,true,false,p.rate/2); p.Aim(p.strap,false);
        p.Aim(p.strap,false,true,2);
        p.Aim(p.upper,false,true,p.rate);
        Expect(p.care.BandStage=="Pull","Pulled from another target");
    }
}
