using System;

namespace First180.Practice
{
    // Wall time includes scene transitions. Patient and gesture time always
    // comes from the real scene. Late care can extend, never accelerate, a take.
    internal sealed class RecordingTimeline
    {
        static readonly double[] Minimum={0,12,67,38.5,3.75,8.5};
        readonly RecordingClock clock=new RecordingClock();
        RecordingPart part;
        double bound,last;
        int index=-1;
        bool cut;
        internal bool Running=>clock.Started;
        internal double Elapsed=>clock.Elapsed;
        internal double Drift=>clock.Drift;
        internal double Head=>clock.Playhead;
        internal double Local=>last-bound;
        internal double Remaining=>Math.Max(0,part.end-Head);
        internal bool CountIn=>part.kind==RecordingKind.Gallery && !Running;
        internal int Count=>CountIn ? Math.Max(1,(int)Math.Ceiling(3-Local)) : 0;

        internal void Enter(RecordingRun run,double now)
        {
            if (run==null || !run.Started || run.Index!=index+1 || index>=0 && !cut ||
                !double.IsFinite(now) || now<last) throw new InvalidOperationException("Unexpected rehearsal cut.");
            index=run.Index;
            part=run.Part;
            last=bound=now;
            cut=false;
            clock.Sample(now);
            if (Running) clock.AllowView(part,Minimum[(int)part.kind]);
        }

        internal bool Tick(RecordingRun run,double now)
        {
            if (cut || run==null || run.Index!=index || !run.Started ||
                !double.IsFinite(now) || now<last) throw new InvalidOperationException("Invalid rehearsal clock.");
            last=now;
            if (part.kind==RecordingKind.Prepare) return cut=run.Recorded;
            if (!Running)
            {
                if (!CountIn) throw new InvalidOperationException("Gallery count-in was skipped.");
                if (Local<3) return false;
                clock.Start(now);
                bound=now;
            }
            clock.Sample(now);
            return cut=clock.End(part,!part.ExpectsRecord || run.Recorded);
        }
    }
}
