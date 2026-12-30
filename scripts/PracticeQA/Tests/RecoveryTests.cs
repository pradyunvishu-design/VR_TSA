using System;
using System.Linq;
using First180.Practice;
using Handle = First180.Practice.RecoveryPractice.Handle;
using Signal = First180.Practice.RecoveryPractice.Signal;

static partial class PulseTests
{
    static void Recovery()
    {
        int missing = 0;
        for (int seed=0; seed<500; ++seed)
        foreach(bool cert in new[]{false,true})
        {
            var v=EmergencyDirector.Rehearse(3,cert,seed);
            if (!v.recoveryAvailable) ++missing;
            var d=v.CreateDefinition(180);
            Check(d.actions.Contains("preserve")==v.recoveryAvailable && (cert||v.recoveryAvailable),"Safe recovered part");
            var run=new Encounter(3,cert,d);
            Check(!run.RecoveryBlocked(0),"No early waiver");
            run.ChoosePatient(0,1);
            run.Diagnose(3,2);
            float now=3;
            foreach(var step in new[]{"safety","call","pressure","tourniquet"})
                Check(run.Perform(step,now++),"Priority before packing");
            Check(run.RecoveryBlocked(now++)==v.recoveryAvailable && !run.RecoveryBlocked(now),"No duplicate waiver");
            Check(!run.Has("preserve") && run.NextAction=="monitor","Preservation credit for absent part");
            Check(run.Perform("monitor",now++),"Check without unavailable material");
            var result=run.Finish(now);
            Check(result.completed && result.stepsCompleted==5 && result.stepsRequired==5 &&
                result.missingSteps.Length==0 && result.mistakes==0,"Unreachable requirement");
            if (!cert) Check(result.score<100 && result.nextPractice.Contains("kit"),"Unpracticed mastery");
        }
        Check(missing>80 && missing<170,"Unavailable variation");
        foreach(int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach(bool assist in new[]{false,true})
        foreach(bool preCool in new[]{false,true})
        {
            var c = new RecoveryPractice();
            Signal In(Handle h=Handle.None,bool down=false,float angle=0,float rise=0,float slide=0,bool above=false) =>
                c.Sample(h,down,assist,angle,rise,slide,above,1f/hz);
            Signal Hit(Handle h)
            {
                In();
                for (int i=0;i<hz;++i)
                {
                    var val=In(h,true);
                    if (val!=Signal.None) return val;
                }
                return Signal.None;
            }
            void Toggle(bool open)
            {
                float start=open ? 0 : 96;
                In();
                for(int i=0;i<hz;++i)
                    if(In(Handle.Lid,true,start)==Signal.HeldLid) break;
                for(int i=0;i<hz;++i)
                    In(Handle.None,true,open?96:0);
                In();
                Check(c.Open==open && !c.HoldingLid,"Lid toggle");
            }
            Check(Hit(Handle.Seal)==Signal.NeedCloth && !c.Sealed,"No unwrapped bag");
            Check(Hit(Handle.Coolant)==Signal.NeedOpen && !c.Cooling,"Divider closed");
            if (preCool) { Toggle(true); Check(Hit(Handle.Coolant)==Signal.Cooling,"Cool before packing"); }
            Check(Hit(Handle.Cloth)==Signal.Wrapped && c.Wrapped && !c.Sealed,"Cloth latch");
            for(int i=0;i<hz;++i) In(Handle.Seal,true);
            Check(!c.Sealed,"Release first");
            Check(Hit(Handle.Parcel)==Signal.NeedSeal && !c.Carrying,"No loose transfer");
            Check(Hit(Handle.Seal)==Signal.Sealed && c.Sealed,"Seal");
            if (!preCool)
            {
                Check(Hit(Handle.Parcel)==Signal.NeedOpen && !c.Packed,"Closed case");
                Toggle(true);
            }
            Check(Hit(Handle.Parcel)==Signal.Lifted && c.Carrying,"Pickup");
            if (!assist)
            {
                for(int i=0;i<hz;++i) In(Handle.Bay,true,0,.01f,.38f,true);
                Check(In(Handle.Bay,false,0,.01f,.38f,true)==Signal.Return && !c.Packed,"Passed through side");
            }
            c.Stop(true);
            Check(!c.Packed && c.Travel==0 && c.Sealed,"Safe return after tracking loss");
            Check(Hit(Handle.Parcel)==Signal.Lifted,"Regrip");
            if (assist)
            {
                In();
                for(int i=0;i<hz;++i) In(Handle.Coolant,true);
                Check(!c.Packed,"Into wrong tray");
                In();
                for(int i=0;i<hz;++i) In(Handle.Bay,true);
            }
            else
            {
                In(Handle.None,true,0,.12f,.02f);
                In(Handle.None,true,0,.12f,.26f);
                In(Handle.Bay,false,0,.10f,.38f,true);
            }
            for(int i=0;i<hz;++i) In();
            Check(c.Packed && !c.Complete && c.Sealed && c.Travel==1,"Dry bay placement");
            if (!preCool)
            {
                Toggle(false);
                Check(!c.Complete,"Missing indirect cooling");
                Toggle(true);
                Check(Hit(Handle.Coolant)==Signal.Cooling,"Separate coolant");
            }
            Toggle(false);
            Check(c.Complete && !c.Open && c.Cooling,"Transport-ready");
        }
        Console.WriteLine("PASS Workshop recognition of unavailable recovery, wrapped transfer and safe cancellation");
    }
}
