using System;
using System.Collections.Generic;

namespace First180.Practice
{
    internal enum RecordingKind { Prepare, Gallery, Coach, Assessment, Visit, Results }

    internal readonly struct RecordingPart
    {
        internal readonly RecordingKind kind;
        internal readonly int place,seed;
        internal readonly double start,end;
        internal RecordingPart(RecordingKind kind,int place,int seed,double start=0,double end=0)
        {
            this.kind=kind; this.place=place; this.seed=seed;
            this.start=start; this.end=end;
        }
        internal bool Evaluated => kind==RecordingKind.Prepare || kind==RecordingKind.Assessment;
        internal bool ExpectsRecord => Evaluated || kind==RecordingKind.Coach;
        internal bool Assessment => kind!=RecordingKind.Gallery && kind!=RecordingKind.Coach;
        internal bool OnlyView => kind==RecordingKind.Visit;
    }

    // Four ordinary-speed warm-up cases are run before the recording clock.
    // The viewer sees one more case, a separate guided attempt, and the same
    // review board as a regular session. None of these attempts award credit.
    internal sealed class RecordingRun
    {
        internal const double Seconds=150;
        static readonly RecordingPart[] Parts=
        {
            new(RecordingKind.Prepare,0,180),
            new(RecordingKind.Prepare,2,1847),
            new(RecordingKind.Prepare,3,180),
            new(RecordingKind.Prepare,4,180),
            new(RecordingKind.Gallery,-1,180,0,12),
            new(RecordingKind.Coach,0,41,12,85),
            new(RecordingKind.Assessment,1,655,85,125),
            new(RecordingKind.Visit,2,180,125,130),
            new(RecordingKind.Visit,3,180,130,135),
            new(RecordingKind.Visit,4,180,135,140),
            new(RecordingKind.Results,-1,180,140,Seconds)
        };

        readonly List<CaseResult> records=new List<CaseResult>(5);
        int index=-1, seen;
        Encounter active;
        CaseResult receipt;
        internal int Index=>index;
        internal RecordingPart Part => Started ? Parts[index] : default;
        internal bool Started => index>=0 && index<Parts.Length;
        internal bool Complete => records.Count==5 && seen==31;
        internal bool Last => index==Parts.Length-1;
        internal CaseResult Coaching { get; private set; }
        internal IReadOnlyList<CaseResult> Reports=>records;
        internal VisitPlan Plan { get; private set; }
        internal bool Recorded => receipt!=null;
        internal bool CanAdvance => !Last && (!Started || !Part.ExpectsRecord || Recorded);

        internal bool Advance()
        {
            if (!CanAdvance) return false;
            if (Parts[index+1].kind==RecordingKind.Results && !Complete) return false;
            ++index;
            active=null;
            receipt=null;
            Plan=Part.place>=0 ? EmergencyDirector.Rehearse(Part.place,Part.Assessment,Part.seed) : null;
            return true;
        }

        internal bool Connect(VisitPlan plan,Encounter encounter)
        {
            if (!Started || active!=null || Plan==null || !ReferenceEquals(plan,Plan) || encounter==null ||
                encounter.Finished || encounter.certification!=Part.Assessment ||
                encounter.definition.id!=Part.place) return false;
            active=encounter;
            return true;
        }

        internal bool Receive(CaseResult value)
        {
            if (!Started || Recorded || !Part.ExpectsRecord || active==null || !active.Produced(value) ||
                value.scenario!=Part.place || !(value.seconds>=0) || !float.IsFinite(value.seconds) ||
                value.events==null || value.events.Count==0) return false;
            bool closing=false;
            foreach(var entry in value.events)
            {
                if (entry!=null && entry.kind==ActionKind.Milestone &&
                    entry.action is "handoff" or "escalation" or "timeout")
                {
                    closing=true;
                    break;
                }
            }
            if (!closing) return false;
            if (Part.Evaluated)
            {
                int flag=1<<value.scenario;
                if ((seen&flag)!=0) return false;
                seen|=flag;
                records.Add(value);
            }
            else Coaching=value;
            receipt=value;
            return true;
        }
    }

    // Never scale clinical time to fit a recording. Use the real unscaled clock
    // and report an overrun instead of skipping an interaction or cropping a result.
    internal sealed class RecordingClock
    {
        double first;
        internal bool Started { get; private set; }
        internal double Elapsed { get; private set; }
        internal double Drift { get; private set; }
        internal double Playhead=>Elapsed-Drift;

        internal void Start(double now)
        {
            if (Started || !double.IsFinite(now)) throw new InvalidOperationException("Recording start time is invalid.");
            first=now;
            Started=true;
        }

        internal void Sample(double now)
        {
            if (Started && double.IsFinite(now)) Elapsed=Math.Max(Elapsed,now-first);
        }

        internal bool End(RecordingPart part,bool complete)
        {
            if (!Started || part.kind==RecordingKind.Prepare || Playhead<part.end) return false;
            if (complete) return true;
            // When a slow scene or input needs more time, let it finish.
            Drift=Elapsed-part.end;
            return false;
        }

        internal void AllowView(RecordingPart part,double minimum)
        {
            if (!Started || part.end<=part.start || !(minimum>=0 && minimum<=part.end-part.start)) return;
            Drift=Math.Max(Drift,Elapsed+minimum-part.end);
        }
    }
}
