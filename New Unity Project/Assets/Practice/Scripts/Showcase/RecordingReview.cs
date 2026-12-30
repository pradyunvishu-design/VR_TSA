using System;
using System.Collections.Generic;

namespace First180.Practice
{
    // Only details logged by this particular guided visit can appear in
    // its review. Missing steps stay absent, including on a failed attempt.
    internal sealed class RecordingReview
    {
        internal const int Capacity=4;
        readonly ActionRecord[] steps=new ActionRecord[Capacity];
        readonly int[] play=new int[Capacity];
        int read,ready,shot;
        double start=-1,end;
        internal int Count { get; private set; }
        internal bool Started=>start>=0;
        internal int Index { get; private set; }=-1;
        internal int Current=>Index<0 ? -1 : play[Index];
        internal ActionRecord Display=>Index<0 ? null : steps[Current];

        internal static int Slot(ActionRecord record)
        {
            if (record==null || !float.IsFinite(record.seconds) || record.seconds<0 ||
                string.IsNullOrWhiteSpace(record.detail)) return -1;
            if (record.action=="placement:epinephrine" && record.kind==ActionKind.Technique &&
                record.scored && !record.correct) return 0;
            if (record.scored || !record.correct || record.kind!=ActionKind.Observation) return -1;
            return record.action switch { "cap_off"=>1,"trainer_click"=>2,"guard_check"=>3,_=>-1 };
        }

        // Poll only new events. The instructor and tool need one frame to
        // settle before a still, except immediately before the final release.
        internal int Sample(IReadOnlyList<ActionRecord> events,float seconds)
        {
            if (Started || events==null || !float.IsFinite(seconds)) return -1;
            while (read<events.Count)
            {
                var item=events[read++];
                int i=Slot(item);
                if (i<0 || steps[i]!=null) continue;
                steps[i]=item;
                ready|=1<<i;
            }
            for(int i=0;i<Capacity;i++)
            {
                if ((ready&~shot&(1<<i))==0) continue;
                float after=i switch { 0=>.16f,1=>.14f,2=>.50f,_=>0 };
                if (seconds<steps[i].seconds+after) continue;
                shot|=1<<i;
                return i;
            }
            return -1;
        }

        internal void Begin(CaseResult result,double head,double finish)
        {
            if (Started || result==null || result.scenario!=0 || result.events==null ||
                !double.IsFinite(head) || !double.IsFinite(finish) || head<0 || head>=finish) return;
            // Use the final report as the source, with no placeholder actions.
            foreach(var item in result.events)
            {
                int i=Slot(item);
                if (i<0 || steps[i]!=item) continue;
                bool shown=false;
                for(int j=0;j<Count;++j) if (play[j]==i) shown=true;
                if (!shown) play[Count++]=i;
            }
            start=head;
            end=finish;
            Advance(head);
        }

        internal void Advance(double head)
        {
            if (!Started || Count==0 || !double.IsFinite(head)) return;
            double fraction=Math.Clamp((head-start)/(end-start),0,1);
            Index=Math.Max(Index,Math.Min(Count-1,(int)(fraction*Count)));
        }
    }
}
