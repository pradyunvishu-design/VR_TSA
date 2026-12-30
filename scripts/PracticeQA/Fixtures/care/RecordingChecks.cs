using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void RecordingGestures()
    {
        int frames=0,cases=0;
        void Play(Drill d,TreatmentTarget site,IEnumerable<RecordingStroke> moves,bool noisy=false)
        {
            // The person holding the laptop keyboard must not change the input stream.
            PracticeInput.auxiliary=noisy;
            foreach(var move in moves)
            {
                float t=0;
                while (t+1e-5f < move.seconds)
                {
                    var dt=d.dt;
                    ++frames;
                    if (!move.Sample(d.care,site,d.eye.transform.position,dt))
                        throw new Exception("Missed input frame for " + d.tool.actionId);
                    var actor=d.room.CastStage.actor;
                    actor.DinerBend=Math.Clamp(actor.DinerBend + (d.room.SupportDiner?1:-1)*1.65f*dt,0,1);
                    d.room.elapsed+=dt;
                    t+=Math.Min(dt,.1f);
                }
            }
            PracticeInput.auxiliary=false;
        }

        foreach(int hz in new[]{10,12,15,24,30,48,60,72,80,90,120,144})
        {
            foreach(bool coached in new[]{true,false})
            {
                var d=new Drill(!coached,hz:hz,seed:coached?41:180);
                d.Grab();
                if (coached)
                {
                    Play(d,d.thigh,RecordingStroke.TrainerMistake(),true);
                    Expect(!d.attempt.Has("epinephrine") && d.attempt.Mistakes==1 &&
                        d.care.DeviceState=="Covered" && d.room.coaching>0,"Need one recorded correction");
                }
                Play(d,d.thigh,RecordingStroke.For("epinephrine"),true);
                d.care.Release();
                Expect(d.attempt.Has("epinephrine") && d.attempt.Mistakes==(coached?1:0) &&
                    d.attempt.events.Any(e=>e.action=="guard_check"),"Trainer lift at "+hz);
            }

            foreach(int seed in new[]{655,180,9,12,13,14,55,244,507})
            {
                var d=new Drill(true,hz:hz,scenario:1,action:"backblows",seed:seed);
                d.Grab();
                var plan=d.room.Visit;
                d.eye.transform.position=new(1.13f,1.48f,1.75f);
                Play(d,d.scapula,RecordingStroke.For("backblows",plan.backBlows));
                Expect(d.attempt.Has("backblows") && !d.room.SupportDiner && d.attempt.Mistakes==0,
                    "Arm motion "+hz+" / "+seed);
                if (plan.thrusts>0)
                {
                    d.Switch("thrusts");
                    d.eye.transform.position=new(.65f,1.28f,2.30f);
                    Play(d,d.belly,RecordingStroke.For("thrusts",plan.thrusts));
                    Expect(d.attempt.Has("thrusts") && !d.room.SupportDiner && d.attempt.Mistakes==0,
                        "Brace motion "+hz+" / "+seed);
                }
                Expect(d.room.sounds.Count(s=>s=="patient.relief")==1 && d.room.coaching==0,
                    "One relief, no steps shown in scored rooms");
            }

            foreach(var (id,code) in new[]{(2,1847),(3,180),(3,1),(3,2),(3,3)})
            {
                var d=new Drill(true,hz:hz,scenario:id,action:"pressure",seed:code);
                d.Grab();
                Play(d,d.wound,RecordingStroke.For("pressure"));
                Expect(d.attempt.Has("pressure") && d.attempt.Mistakes==0,"Pressure at "+hz);
                if (!d.room.Visit.earlyResolution)
                {
                    d.Switch("tourniquet");
                    Play(d,d.strap,RecordingStroke.For("tourniquet"));
                    Expect(d.attempt.Has("tourniquet") && d.attempt.Mistakes==0,"Band at "+hz);
                }
                if (d.room.Visit.recoveryAvailable)
                {
                    ++cases;
                    d.care.Release();
                    var art=new RecoveryArt();
                    art.transform.rotation=Quaternion.Euler(0,hz,0);
                    d.eye.transform.position=art.transform.TransformPoint(new Vector3(-.18f,.86f,-.60f));
                    d.care.BindRecovery(art);
                    d.tool=new TreatmentTool {actionId="preserve",StationGrip=true};
                    d.tool.InitForTest();
                    d.Grab();
                    Play(d,null,RecordingStroke.For("preserve"));
                    Expect(d.attempt.Has("preserve") && d.attempt.Mistakes==0 && d.care.RecoveryReady &&
                        art.wrapped && art.bagged && art.packed && art.cooled && art.lid==0,"Recovery at "+hz);
                }
            }
            {
                var d=new Drill(true,hz:hz,scenario:4,action:"shelter");
                var chest=d.Place(new(-.06f,1.29f,.67f),0,"shelter");
                var hand=d.Place(new(.245f,1.10f,.71f),0,"protect");
                d.Grab();
                Play(d,chest,RecordingStroke.For("shelter"));
                d.Switch("protect");
                Play(d,hand,RecordingStroke.For("protect"));
                Expect(d.attempt.Has("shelter") && d.attempt.Has("protect") && d.attempt.Mistakes==0,"Trail "+hz);
            }
            foreach(bool wall in new[]{false,true})
            {
                var d=new Drill(true,hz:hz);
                d.Grab();
                if (wall) Physics.barrier=new Collider();
                else d.eye.transform.position=Vector3.up*9;
                Play(d,d.thigh,RecordingStroke.For("epinephrine"));
                Expect(!d.attempt.Has("epinephrine"),"No remote activation");
                var sample=new RecordingStroke(.3f,true);
                Expect(!sample.Sample(d.care,null,d.eye.transform.position,d.dt) &&
                    !sample.Sample(d.care,d.thigh,d.eye.transform.position,float.NaN),"Reject invalid samples");
            }
        }
        Physics.barrier=null;
        Expect(cases>=12,"Include rotating worktops at every rate");
        Console.WriteLine("PASS " + cases + " recovery case movements");
        Console.WriteLine("PASS " + frames.ToString("N0") + " recording gesture frames at twelve rates");
    }
}
