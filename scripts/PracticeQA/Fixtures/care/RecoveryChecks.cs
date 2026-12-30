using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void RecoveryChecks()
    {
        int skipped=0;
        for(int seed=0;seed<120;++seed)
        foreach(bool exam in new[]{false,true})
        {
            var d=new Drill(exam,scenario:3,action:"preserve",seed:seed);
            d.room.TryAction("pressure");
            d.room.TryAction("tourniquet");
            d.care.Grab(d.tool,d.eye.transform);
            Expect(!d.care.held && d.care.Portable(),"Old cart kit blocked movement");
            if(!d.room.Visit.recoveryAvailable)
            {
                ++skipped;
                Expect(exam && !d.attempt.RecoveryRequired && !d.attempt.Has("preserve"),"Unavailable variation");
                continue;
            }
            var art=new RecoveryArt();
            art.transform.rotation=Quaternion.Euler(0,seed*3,0);
            d.eye.transform.position=art.transform.TransformPoint(new Vector3(-.18f,.62f,-.70f));
            d.care.BindRecovery(art);
            d.care.Grab(d.tool,d.eye.transform);
            Expect(!d.care.held,"Stock case took control of station");
            d.tool.StationGrip=true;
            d.Grab();
            PracticeProcedureQa.Exercise(d.care,d.upper);
            Expect(d.attempt.Has("preserve") && d.care.RecoveryReady && d.attempt.Mistakes==0,
                "Recovery rehearsal " + seed + " lid=" + art.lid + " packed=" + art.packed + " seal=" + art.bagged);
            Expect(art.packed && art.cooled && art.bagged && art.wrapped && art.lid==0,"Wrong presentation");
            Expect(!exam || d.room.coaching==0,"Coaching in assessment");
        }
        Expect(skipped>0,"No unavailable recovery cases");
        foreach(int hz in new[]{15,24,60,72,90,144})
        foreach(int mode in new[]{0,1,2,3})
        {
            bool tracked=mode!=0,full=mode==1 || mode==2;
            var d=new Drill(false,tracked,hz,3,"preserve",assist:mode==3);
            d.room.TryAction("pressure");
            d.room.TryAction("tourniquet");
            var kit=new RecoveryArt();
            d.care.BindRecovery(kit);
            d.tool.StationGrip=true;
            d.Grab();
            void Sample(Vector3 spot,bool down,int count=1)
            {
                if (full)
                {
                    d.Touch(spot,0);
                    d.Xr(down,false,count,mode-1,false);
                }
                else if(tracked)
                {
                    d.grip.position=spot-Vector3.forward*.55f;
                    d.Xr(down,false,count,1,false);
                }
                else
                {
                    var view=d.eye.transform.position;
                    var ray=new Ray(view,(spot-view).normalized);
                    for(int i=0;i<count;++i)
                    {
                        d.room.elapsed+=d.dt;
                        d.care.Point(ray,null,down,d.dt);
                    }
                }
            }
            void Tap(Transform point)
            {
                Sample(point.position,true,hz/2);
                Sample(point.position,false);
            }
            void Hinge(bool open)
            {
                var at=kit.LidGrip.position;
                Sample(at,true,Math.Max(1,hz/8));
                if(full)
                {
                    for(int i=1;i<=20;++i)
                        Sample(kit.LidPivot.position+Quaternion.Euler((open?5:-5)*i,0,0)*(at-kit.LidPivot.position),true);
                }
                else for(int i=0;i<hz;++i) Sample(kit.LidGrip.position,true);
                Sample(kit.LidGrip.position,false);
                Expect(kit.lid==(open?1:0),"No hinge turn");
            }
            var front=d.eye.transform.position;
            d.eye.transform.position=kit.transform.TransformPoint(new Vector3(-.18f,.61f,.51f));
            Tap(kit.WrapGrip);
            Expect(!kit.wrapped,"Reached behind lid");
            d.eye.transform.position=front;
            Physics.barrier=new Collider();
            Tap(kit.WrapGrip);
            Expect(!kit.wrapped,"Through wall");
            Physics.barrier=null;
            Tap(kit.SealGrip);
            Expect(!kit.bagged && d.attempt.Mistakes==1,"Skipped cloth");
            Tap(kit.WrapGrip);
            Tap(kit.SealGrip);
            Expect(kit.wrapped && kit.bagged,"Wrap and seal");
            Hinge(true);
            var rest=kit.Parcel.position;
            Sample(rest,true,hz/3);
            d.care.SuspendTouch();
            Sample(rest,false);
            Expect((kit.Parcel.position-rest).sqrMagnitude<.00001f && !kit.packed,"Lost tracking moved package");
            Sample(rest,true,hz/3);
            if(full)
            {
                Sample(rest+Vector3.up*.13f,true,hz/4);
                Sample(kit.Bay.position+Vector3.up*.11f,true,hz/4);
                Expect(kit.Parcel.localPosition.y>=.163f,"Below rim in transit");
                Sample(kit.Bay.position+Vector3.up*.11f,false);
            }
            else
            {
                Sample(rest,false);
                Tap(kit.Bay);
            }
            Sample(kit.Bay.position,false,hz);
            Expect(kit.packed && !kit.cooled && !d.attempt.Has("preserve"),"Packed compartment");
            Tap(kit.CoolantGrip);
            Expect(kit.cooled && !d.attempt.Has("preserve"),"Separate coolant");
            Hinge(false);
            Expect(d.attempt.Has("preserve") && d.attempt.Mistakes==1,"No end event");
        }
    }
}
