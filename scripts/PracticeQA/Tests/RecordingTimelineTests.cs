using System;
using First180.Practice;

static partial class PulseTests
{
    static void FullTimeline()
    {
        int cycles=0;
        foreach(int hz in new[]{10,15,24,30,48,60,72,90,120,144})
        foreach(double load in new[]{0,.3,1,2,4.2})
        foreach(bool late in new[]{false,true})
        {
            var timeline=new RecordingTimeline();
            double now=4000;
            var run=new RecordingRun();
            while(run.Advance())
            {
                var part=run.Part;
                now+=load;
                timeline.Enter(run,now);
                try { timeline.Enter(run,now); throw new Exception("Reentered a running part"); }
                catch(InvalidOperationException){}
                if (part.kind==RecordingKind.Gallery)
                {
                    Check(!timeline.Running && timeline.Count==3,"Actual warmup cannot consume the edit");
                    for(int i=1;i<=3;i++)
                    {
                        now+=.999;
                        Check(!timeline.Tick(run,now) && !timeline.Running,"Count in ran short");
                    }
                    now+=.01;
                    Check(!timeline.Tick(run,now) && timeline.Running && timeline.Head==0 && timeline.Count==0,"Clock starts at gallery");
                }
                double duration=part.kind switch
                {
                    RecordingKind.Prepare=>42,
                    RecordingKind.Coach=>55,
                    RecordingKind.Assessment=>late?43:37.5,
                    _=>0
                };
                int frames=0;
                for(;;)
                {
                    if (part.ExpectsRecord && !run.Recorded && timeline.Local>=duration)
                    {
                        var scene=new Encounter(part.place,part.Assessment,run.Plan.CreateDefinition(180));
                        Check(run.Connect(run.Plan,scene),"New site");
                        scene.Note("timeout",(float)duration,"Simulated case",ActionKind.Milestone);
                        Check(run.Receive(scene.Finish((float)duration,true)),"An unsuccessful assessment counts");
                    }
                    if (++frames>hz*100) throw new Exception("Deadline never arrived");
                    now+=1.0/hz;
                    if (timeline.Tick(run,now)) break;
                    if (part.kind==RecordingKind.Prepare)
                        Check(!timeline.Running && timeline.Elapsed==0,"Warmup changed elapsed");
                }
                Check(!part.ExpectsRecord || run.Recorded,"No early exit during care");
                if (part.kind==RecordingKind.Results) Check(timeline.Local>=8.49,"Shortened debrief");
                if (part.OnlyView) Check(timeline.Local>=3.74,"Skipped a venue");
                if (part.kind!=RecordingKind.Prepare)
                    Check(timeline.Head>=part.end && timeline.Head<part.end+1.01/hz,"Missed frame boundary");
            }
            Check(run.Complete && run.Last && timeline.Head>=150 && timeline.Head<150+1.01/hz,"End frame");
            Check((late || load>=2) ? timeline.Drift>0 : timeline.Drift==0,"Hidden slow load or care");
            ++cycles;
        }
        Console.WriteLine($"PASS {cycles} wall-clock rehearsal timelines with count-in, slow loads and delayed care");
    }
}
