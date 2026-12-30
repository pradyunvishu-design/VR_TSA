using System;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void RecordingShotsCheck()
    {
        int paths=0,samples=0;
        foreach(var (kind,scene,seed,length,count) in new[]{
            (RecordingKind.Gallery,-1,180,12.0,3),(RecordingKind.Coach,0,41,18.1,5),
            (RecordingKind.Assessment,1,655,12.45,1),(RecordingKind.Visit,2,180,5.0,1),
            (RecordingKind.Visit,3,180,5.0,1),(RecordingKind.Visit,4,180,5.0,1)})
        {
            var part=new RecordingPart(kind,scene,seed);
            var names=new System.Collections.Generic.HashSet<string>();
            foreach(double bad in new[]{-1,length,length+.01,double.NaN,double.PositiveInfinity})
                Check(!RecordingShots.Sample(part,bad,out _),"Out-of-range shots cannot move a camera");
            Check(!RecordingShots.Sample(new RecordingPart(RecordingKind.Prepare,scene,seed),0,out _) &&
                !RecordingShots.Sample(new RecordingPart(RecordingKind.Results,scene,seed),0,out _) &&
                !RecordingShots.Sample(new RecordingPart(kind,scene,seed+1),0,out _),"Wrong visit cannot reuse a camera path");
            foreach(int hz in new[]{15,24,30,60,90,144})
            {
                TakePose last=default;
                for(int f=0; f/(double)hz<length; ++f)
                {
                    Check(RecordingShots.Sample(part,f/(double)hz,out var frame),"No holes between cuts");
                    Check(frame.eye.Y>1.35f && frame.eye.Y<1.7f &&
                        (frame.look-frame.eye).Length()>2.7f && frame.fov>=48 && frame.fov<=58,
                        "Upright lens with an unambiguous look vector");
                    if (frame.id==last.id)
                        Check((frame.eye-last.eye).Length()*hz<.72f && frame.fov==last.fov,
                            "Slow, fixed lens within each move");
                    names.Add(frame.id);
                    last=frame;
                    ++samples;
                }
            }
            Check(names.Count==count,"Number of camera setups");
            paths+=names.Count;
        }
        var cafe=new RecordingPart(RecordingKind.Coach,0,41);
        foreach(var (time,key) in new[]{(0.0,"order"),(2.1,"pickup"),(5.25,"aisle"),(9.65,"cross"),(14.1,"arrival")})
            Check(RecordingShots.Sample(cafe,time,out var first) && first.id=="cafe_"+key,"Cut has an exact in-point");
        Console.WriteLine($"PASS {paths} surveyed shots at {samples:N0} rendered times across six rates");
    }

    static void RecordingRuns()
    {
        RecordingShotsCheck();
        FullTimeline();
        var clock=new RecordingClock();
        clock.Sample(900);
        Check(!clock.Started && clock.Elapsed==0,"Preparation is outside the recording clock");
        foreach(int rate in new[] {15,24,30,45,60,72,90,120,144})
        for (int variant=0;variant<4;variant++)
        {
            var run=new RecordingRun();
            var timer=new RecordingClock();
            bool delay=variant==3;
            double now=4200,previousEnd=0;
            Check(!run.Started && !run.Complete && !run.Receive(null),"Fresh isolated run");
            for(int part=0;part<11;part++)
            {
                Check(run.Advance() && run.Index==part,"In-order edit");
                var shot=run.Part;
                if (part>=4)
                {
                    if (part==4) timer.Start(now);
                    Check(previousEnd==shot.start && shot.start<shot.end,"Contiguous cuts");
                    previousEnd=shot.end;
                }
                if (shot.place>=0)
                {
                    var plan=run.Plan;
                    var scene=plan.CreateDefinition(180);
                    var actual=new Encounter(shot.place,shot.Assessment,scene);
                    var foreign=EmergencyDirector.Rehearse(shot.place,shot.Assessment,shot.seed);
                    Check(!run.Connect(foreign,actual),"Wrong scene load");
                    Check(!run.Connect(plan,new Encounter(shot.place,!shot.Assessment)),"Wrong mode");
                    Check(!run.Connect(plan,new Encounter((shot.place+1)%5,shot.Assessment)),"Wrong case");
                    Check(run.Connect(plan,actual) && !run.Connect(plan,actual),"Bind exactly once");
                    if(shot.kind==RecordingKind.Coach)
                        Check(!shot.Assessment && plan.seed==41,"Café remains guided");
                    if (shot.kind==RecordingKind.Assessment)
                        Check(shot.Assessment && plan.seed==655 && plan.backBlows==5 && plan.thrusts==2,
                            "Relay Hall rehearsal sequence");
                    if (shot.ExpectsRecord) Check(!run.Advance(),"Cannot skip an unfinished case");
                    Check(!run.Receive(new CaseResult{scenario=shot.place}),"Reject fabricated data");
                    var other=new Encounter(shot.place,shot.Assessment,scene);
                    other.Note("handoff",10,"Different visit",ActionKind.Milestone);
                    Check(!run.Receive(other.Finish(10)),"Reject even a real record from another visit");
                    bool timeout=variant==1 && part==2;
                    bool escalation=variant==2 && part==6;
                    if (!timeout && !escalation)
                    {
                        actual.ChoosePatient(0,2);
                        actual.Diagnose(shot.place,3);
                        foreach(string a in scene.actions) actual.Perform(a,6);
                    }
                    actual.Note(timeout?"timeout":escalation?"escalation":"handoff",20,"Ended",ActionKind.Milestone);
                    CaseResult r=actual.Finish(20,timeout,escalation);
                    Check(run.Receive(r)==shot.ExpectsRecord && !run.Receive(r),"No duplicate or montage receipt");
                    if (shot.Evaluated) Check(ReferenceEquals(run.Reports.Last(),r),"Unmodified result object");
                    if (shot.kind==RecordingKind.Coach)
                        Check(ReferenceEquals(run.Coaching,r) && run.Reports.Count==4,"Café training never counted");
                }
                else Check(run.Plan==null && !run.Receive(null),"A gallery cannot generate a case");
                if (part<4)
                {
                    now+=33;
                    timer.Sample(now);
                    Check(timer.Elapsed==0 && !timer.End(shot,true),"No prep footage in runtime");
                    continue;
                }
                int limit=rate*210;
                if (delay && part==10)
                {
                    now+=4.25;
                    timer.Sample(now);
                    timer.AllowView(shot,9);
                }
                while (!timer.End(shot,!delay || part!=6 || timer.Elapsed>=128))
                {
                    if (--limit==0) throw new Exception("Stalled recording");
                    now+=1d/rate;
                    timer.Sample(now);
                }
                Check(timer.Playhead>=shot.end && timer.Playhead<=shot.end+1.01/rate,"Frame accurate cuts");
            }
            Check(run.Last && !run.Advance() && run.Complete,"One cycle");
            Check(run.Reports.Select(c=>c.scenario).SequenceEqual(new[]{0,2,3,4,1}) &&
                !run.Reports.Contains(run.Coaching),"Five distinct assessment records only");
            var totals=ReviewTotals.Read(run.Reports,true);
            Check(totals.assessmentComplete && totals.practicePass==(variant==0 || variant==3),"Authentic verdict");
            Check((!delay && timer.Drift==0 && Math.Abs(timer.Elapsed-150)<1.01/rate) ||
                (delay && timer.Drift>5.9 && timer.Elapsed>155.9),"Report extra time honestly");
            var elapsed=timer.Elapsed;
            timer.Sample(double.NaN);timer.Sample(now-80);
            Check(timer.Elapsed==elapsed,"Clock does not reverse");
        }
        var empty=new RecordingRun();
        empty.Advance();
        var first=new Encounter(0,true);
        Check(empty.Connect(empty.Plan,first) && !empty.Receive(first.Finish(15)) &&
            !empty.Advance(),"No closing event, no handover");
    }
}
