using System;
using System.Linq;
using UnityEngine;
using First180.Practice;
using static First180.Practice.TakeAction;

static partial class CareChecks
{
    sealed class SyntheticView : ITakeView
    {
        readonly Drill d;
        readonly PersonalPouch bag;
        readonly RecoveryArt tray;
        int wait;
        public Ray Aim {get; private set;}
        public SyntheticView(Drill d)
        {
            this.d=d;
            d.room.Talk.receiver=d.room;
            switch(d.room.Visit.scenario)
            {
                case 0:
                    bag=new PersonalPouch();
                    d.tool.PersonalDevice=true;
                    d.tool.transform.SetParent(bag.DeviceSocket,false);
                    d.tool.Prepare();
                    d.care.BindPouch(bag,d.tool);
                    break;
                case 3:
                    tray=new RecoveryArt();
                    d.care.BindRecovery(tray);
                    break;
                case 4:
                    d.Place(new(-.06f,1.29f,.67f),0,"shelter");
                    d.Place(new(.245f,1.10f,.71f),0,"protect");
                    break;
            }
        }
        public bool Frame(TakeCue cue,TreatmentTarget site,bool first,float dt)
        {
            if (cue.action==Inspect && wait++<2) return false;
            var at=d.eye.transform;
            at.position=new Vector3(0,1.42f,0);
            Vector3 target=new(0,1.26f,1);
            if (cue.action==Sweep) target.x=cue.key*.5f;
            if (cue.action==Observe) target=d.care.ReferencePoint(0,(CheckArea)cue.key);
            if (cue.action==Unzip) target=bag.ZipStart.position;
            if (cue.item=="epinephrine" && cue.action==Take) target=bag.DeviceSocket.position;
            if (cue.item=="backblows") at.position=new(1.13f,1.48f,1.75f);
            if (cue.item=="thrusts") at.position=new(.65f,1.28f,2.30f);
            if (cue.item=="preserve") at.position=tray.transform.TransformPoint(new Vector3(-.187f,.645f,-.68f));
            Aim=new Ray(at.position,(target-at.position).normalized);
            return true;
        }
        public bool PickUp(string item)
        {
            if(item=="epinephrine") return d.care.PointPocket(Aim,true,d.eye.transform,out _);
            if(item=="backblows" || item=="thrusts")
                return d.care.TakeHandAction(item=="backblows"?0:3,d.eye.transform);
            d.tool=new TreatmentTool{actionId=item,StationGrip=item=="preserve"};
            d.tool.InitForTest();
            d.care.Grab(d.tool,d.eye.transform);
            return d.care.held==d.tool;
        }
    }

    sealed class SlowInput : ITakeInput
    {
        public int attempts;
        public bool reject;
        public bool Apply(TakeCue cue,bool first,float dt)
        {
            ++attempts;
            return !reject && attempts>=4;
        }
    }

    static TreatmentTool Stock(string id,Vector3 position)
    {
        var target=new TreatmentTool { name=id,actionId=id, StationGrip=id=="preserve" };
        target.transform.position=position;
        var trigger=new Collider {transform=target.transform};
        target.transform.parts.Add(target);
        target.transform.parts.Add(trigger);
        target.InitForTest();
        UnityEngine.Object.scene.Add(target);
        UnityEngine.Object.scene.Add(trigger);
        return target;
    }

    static ITakeView Stage(Drill d,bool useCamera)
    {
        var proxy=new SyntheticView(d);
        if (!useCamera) return proxy;
        var actual=new RecordingView(d.eye,d.room,d.care);
        var at=new Vector3(-2.2f,.98f,.78f);
        switch (d.room.Visit.scenario)
        {
            case 2: case 3:
                Stock("pressure",at);
                Stock("tourniquet",at+Vector3.right*.42f);
                if (d.care.RecoveryStation)
                    d.care.RecoveryHandle=Stock("preserve",d.care.RecoveryStation.transform.position+Vector3.up*.084f);
                break;
            case 4:
                Stock("shelter",at);
                Stock("protect",at+Vector3.right*.42f);
                break;
        }
        return actual;
    }

    static void CameraGuards()
    {
        var d=new Drill(true,scenario:2,chosen:-1,safe:false);
        var view=(RecordingView)Stage(d,true);
        var cart=new RecordingPart(RecordingKind.Visit,2,180);
        var start=d.eye.transform.position;
        d.eye.stereoEnabled=true;
        Expect(!view.Establish(cart,0) && d.eye.transform.position==start,"Moved stereo eye");
        d.eye.stereoEnabled=false;
        VRInteractionManager.Active=true;
        Expect(!view.Establish(cart,1) && d.eye.transform.position==start,"Moved tracked player");
        VRInteractionManager.Active=false;
        Expect(view.Establish(cart,1) && view.Shot=="parcel_floor" && d.eye.fieldOfView==55,"Missed measured mark");
        var cue=new TakeCue(Take,.63f,item:"pressure");
        Physics.barrier=new Collider();
        Expect(!view.Frame(cue,d.wound,true,.03f) && !view.PickUp("pressure") && !d.care.held,"Picked through barrier");
        Physics.barrier=null;
        Expect(view.Frame(cue,d.wound,true,.03f),"Missed supply position");
        Physics.barrier=new Collider();
        Expect(!view.PickUp("pressure") && !d.care.held,"Kept a stale equipment hit");
        Physics.barrier=null;
        Expect(!view.PickUp("tourniquet") && !d.care.held,"Replaced the requested supply");
        d.eye.stereoEnabled=true;
        Expect(!view.PickUp("pressure") && !d.care.held,"Grip executed after switching to stereo");
    }

    static void BlockedSight()
    {
        var d=new Drill(true,hz:60,scenario:1,chosen:-1,safe:false,seed:655);
        var pilot=new RecordingResponder(d.room,d.care,Stage(d,true));
        using var sequence=new RecordingSequence(d.room.Visit,pilot);
        bool stopped=false;
        try
        {
            for(int i=0;i<1000 && !sequence.Done;i++)
            {
                d.room.elapsed+=d.dt;
                d.room.visible=sequence.Current.action!=Observe;
                d.room.Talk.Tick(d.dt);
                sequence.Step(d.dt);
            }
        }
        catch(InvalidOperationException error) when(error.Message.Contains("obscured")) { stopped=true; }
        Expect(stopped && !d.attempt.Has("safety") && !d.attempt.Has("call") && d.room.result==null,
            "A persistently obscured face cannot certify a check");
    }

    static void Readouts()
    {
        Expect(RecordingReadout.Stamp(0)=="00:00" && RecordingReadout.Stamp(150.2)=="02:30" &&
            RecordingReadout.Stamp(double.PositiveInfinity)=="00:00","Invalid display clock");
        foreach(var scene in ScenarioCatalog.All)
        {
            var part=new RecordingPart(RecordingKind.Assessment,scene.id,180);
            var visit=new Encounter(scene.id,true);
            Expect(RecordingReadout.Stage(part)==scene.location && !RecordingReadout.Stage(part).Contains(scene.title),
                "Location disclosed the condition");
            foreach(var choice in new[]{Prioritize,Identify,Ask,Connected,Handover})
                Expect(RecordingReadout.Decision(new TakeCue(choice,.7f),visit,"B",false)=="",
                    "Readout announced a future action");
            visit.ChoosePatient(1,1);
            int other=(scene.id+1)%5;
            visit.Diagnose(other,2);
            string label=RecordingReadout.Decision(new TakeCue(Identify,.5f),visit,"B",false);
            Expect(label.Contains(ScenarioCatalog.All[other].title) && !label.Contains(scene.title),
                "Show only the actual submitted choice, including a wrong one");
        }
    }

    static void SequenceChecks()
    {
        Readouts();
        CameraGuards();
        BlockedSight();
        int runs=0;
        float slow=0,coach=0;
        foreach(bool useCamera in new[]{false,true})
        foreach(int hz in new[]{10,12,15,20,24,30,48,60,72,90,120,144})
        foreach(bool uneven in new[]{false,true})
        foreach(var (id,seed,guided) in new[]{
            (0,41,true),(1,655,false),(0,180,false),(2,1847,false),(3,180,false),(4,180,false)})
        {
            var d=new Drill(!guided,hz:hz,scenario:id,chosen:-1,safe:false,seed:seed);
            var r=d.room;
            var c=d.care;
            var run=d.attempt;
            var actor=r.CastStage.actor;
            var pilot=new RecordingResponder(r,c,Stage(d,useCamera));
            var review=new RecordingReview();
            int moments=0;
            using var sequence=new RecordingSequence(r.Visit,pilot);
            int frame=0, first=0;
            float obscuring=0;
            int blockedViews=0;
            TakeAction last=default;
            try
            {
                while(!sequence.Done && !run.Finished && r.elapsed<65)
                {
                    float dt=uneven ? d.dt*(frame%3==0 ? 1.31f:.845f) : d.dt;
                    if (uneven && frame==21) dt=.19f;
                    ++frame;
                    r.elapsed+=dt;
                    r.Primary.Course.Advance(dt);
                    r.Primary.stabilized=r.Primary.Course.Stable;
                    actor.DinerBend=Math.Clamp(actor.DinerBend+(r.SupportDiner?1:-1)*1.65f*dt,0,1);
                    c.AdvancePouch(dt);
                    if (useCamera && c.PocketOpen && c.ZipTarget)
                        c.ZipTarget.localRotation=Quaternion.Euler(-74,0,0);
                    var eyeBefore=d.eye.transform.position;
                    r.Talk.Tick(dt);
                    var action=sequence.Current.action;
                    if (action!=last) obscuring=0;
                    last=action;
                    r.visible=true;
                    if (useCamera && uneven && action is Observe or Inspect)
                    {
                        r.visible=obscuring+dt<=.14f || obscuring>=.235f;
                        if (!r.visible) ++blockedViews;
                        obscuring+=dt;
                    }
                    bool device=sequence.Current.action==Take && sequence.Current.item=="epinephrine";
                    sequence.Step(dt);
                    if (device && useCamera)
                        Expect(d.eye.transform.position==eyeBefore,"Opening the flap moved the lens");
                    if (pilot.Latest.action==Connected && first==0) first=frame;
                    if (guided && run.ReadyForHandoff) r.AutoClose();
                    if (guided)
                    {
                        int still=review.Sample(run.events,r.elapsed);
                        if (still>=0)
                        {
                            Expect(still==moments && moments<4 && c.held && c.held.actionId=="epinephrine",
                                "Review sampled out of order or after release");
                            ++moments;
                        }
                    }
                    if (r.Primary.Course.Escalated) throw new Exception("Escalation");
                }
            }
            catch(Exception e)
            {
                throw new Exception($"Camera {useCamera}, visit {id}, seed {seed}, {hz} Hz, elapsed {r.elapsed:F2}, cue {sequence.Current.action}, "+
                    $"item {sequence.Current.item}, held {c.held?.actionId}, expected {run.NextAction}, mistakes {run.Mistakes}",e);
            }
            Expect(r.result!=null && r.result.completed && r.Primary.stabilized && first>0,"Missing result");
            Expect(run.Mistakes==(guided?1:0) && r.result.missingSteps.Length==0 &&
                run.InitialDiagnosis==id && run.SelectedPatient==0 && run.Has("safety") && run.Has("monitor"),"Rehearsal outcome");
            Expect(guided?r.result.score<100 && r.coaching>0:r.coaching==0,"Attribution and guidance");
            Expect(r.Talk.attempts==1 && run.events.Count(e=>e.action=="call")==1,"One real simulated connection");
            if (useCamera && uneven) Expect(blockedViews>=5,$"Sight interruptions {blockedViews} hz {hz}, id {id}, guided {guided}");
            if (id==1) slow=Math.Max(slow,r.elapsed);
            if (guided)
            {
                coach=Math.Max(coach,r.elapsed);
                Expect(moments==4,"Missing rehearsal evidence");
                review.Begin(r.result,65,85);
                Expect(review.Count==4 && review.Current==0 && !review.Display.correct,"Missing error detail");
                foreach(int i in Enumerable.Range(0,4))
                {
                    review.Advance(65.2+5*i);
                    Expect(review.Current==i && r.result.events.Contains(review.Display),"Unrelated evidence");
                }
                review.Advance(57);
                Expect(review.Current==3 && review.Sample(run.events,999)==-1,"Review repeated or moved backwards");
                var unlinked=new RecordingReview();
                unlinked.Begin(r.result,68,85);
                Expect(unlinked.Count==0 && unlinked.Display==null,"Used evidence from a different run");
            }
            ++runs;
        }

        var plan=EmergencyDirector.Rehearse(1,true,655);
        var delayed=new SlowInput();
        var stop=new RecordingSequence(plan,delayed);
        stop.Step(0); stop.Step(-1); stop.Step(float.NaN);
        Expect(delayed.attempts==0,"Invalid delta accepted");
        for(int i=0;i<4;i++) stop.Step(.9f);
        Expect(stop.Current.action==See,"Late frame skipped ahead");
        stop.Dispose();
        stop.Step(1);
        Expect(delayed.attempts==4 && stop.Done,"A cancelled driver sent more inputs");
        var blocked=new SlowInput { reject=true };
        using var stall=new RecordingSequence(plan,blocked);
        try { for(int i=0;i<200;i++) stall.Step(.05f); throw new Exception("Unbounded stalled input"); }
        catch(InvalidOperationException) { Expect(stall.Current.action==See,"Skipped blocked shot"); }
        Console.WriteLine($"PASS {runs} scripted runs ({runs/2} with desktop camera) including uneven frames, slowest active hall {slow:F2}s and cafe {coach:F2}s");
    }
}
