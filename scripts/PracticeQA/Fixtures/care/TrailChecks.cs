using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void TrailChecks()
    {
        foreach (bool exam in new[]{false,true})
        foreach (int hz in new[]{15,30,60,72,90,144})
        foreach (int mode in new[]{0,1,2,3})
        {
            bool tracked=mode!=0, full=mode==1||mode==2;
            int side=mode==2 ? 1 : 0;
            var d = new Drill(exam,tracked,hz,4,"shelter",assist:mode==3);
            var body=d.Place(new(-.06f,1.29f,.67f),0,"shelter");
            var hand=d.Place(new(.245f,1.10f,.71f),0,"protect");
            var c=d.room.Primary.Course;
            d.Grab();

            void Use(TreatmentTarget site, bool trigger=false, bool second=false, int count=1, bool connected=true)
            {
                if (full)
                {
                    d.Touch(site.transform.position,0);
                    d.Xr(trigger,second,count,side,connected);
                }
                else if (tracked)
                {
                    d.grip.position = site.transform.position - Vector3.forward*.42f;
                    d.Xr(trigger,second,count,side,false);
                }
                else d.Aim(site,trigger,second,count);
            }
            void Support(TreatmentTarget site,Vector3 offset) =>
                d.other.position = site.transform.position + offset - Vector3.forward*.08f;
            Expect(d.care.UsingSupport()==full,"Trail helper hand");
            Use(body,true,false,hz);
            Expect(d.care.TrailStage=="Folded" && d.attempt.Mistakes==0,"Drape not opened");
            Use(body);
            Support(body,Vector3.right*.072f);
            Use(body,false,true);
            if (full)
            {
                Support(body,Vector3.right*.095f);
                Use(body,false,true,hz);
                Expect(d.care.TrailStage=="Folded","Grip alone spread");
            }
            Support(body,Vector3.right*.246f);
            Use(body,false,true,hz);
            Expect(d.care.TrailStage=="Open" && !c.Sheltered,"Unfolding");
            Use(body);
            if (full)
            {
                Use(body,true,true,hz/2,false);
                Use(body,true,true,hz/2);
                Expect(!c.Sheltered && d.attempt.Mistakes==0,"Tracking lost");
                Use(body);
            }
            Use(body,true,full,hz);
            Expect(c.Sheltered && !c.Protected && d.attempt.Has("shelter") && d.attempt.Mistakes==0,
                "Body layer on jacket, mode " + mode);
            d.Switch("protect");
            Support(hand,Vector3.down*.077f);
            Use(hand,true,full,hz);
            Expect(d.care.TrailStage=="Separated" && !c.Protected && !d.attempt.Has("protect"),
                "Cover requires separate contact");
            d.care.Interrupt();
            d.Grab();
            Use(hand);
            Use(hand,true,full,hz);
            Expect(c.Protected && !c.Stable && d.attempt.Has("protect") && d.attempt.Mistakes==0,"Final loose cover");
            Expect(d.attempt.events.Count(e=>e.action=="finger_pads")==1 && d.room.sounds.Contains("care.gauze"),
                "Pad evidence");
            c.Advance(2f);
            Expect(c.Stable && c.Change.Contains("numb"),"Promised immediate recovery");
            Expect(!exam || d.room.coaching==0,"Exam guidance");
        }
        var a = new Drill(true,false,90,4,"shelter");
        var jacket = a.Place(new(-.06f,1.29f,.67f),0,"shelter");
        var fingers = a.Place(new(.245f,1.10f,.71f),0,"protect");
        a.Grab();
        a.Aim(jacket,false,true,55); a.Aim(jacket,false);
        a.Aim(fingers,true,false,50);
        Expect(a.attempt.Mistakes==1 && !a.attempt.Has("shelter"),"Drape on hand");
        a.Aim(fingers,false);
        a.Aim(jacket,true,false,50);
        a.Switch("protect");
        PracticeProcedureQa.Exercise(a.care,fingers);
        Expect(a.attempt.Has("protect") && a.attempt.Mistakes==1,"Resume after error");
        var b = new Drill(true,false,90,4,"protect");
        var site = b.Place(new(.245f,1.10f,.71f),0,"protect");
        b.Grab();
        b.Aim(site,true,false,90);
        Expect(!b.attempt.Has("protect") && b.attempt.Mistakes==1,"Unprotected patient");
        b.Switch("shelter");
        PracticeProcedureQa.Exercise(b.care,b.upper);
        Expect(!b.attempt.Has("shelter"),"Drape on face");
    }
}
