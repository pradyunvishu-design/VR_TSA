using System;

namespace First180.Practice
{
    internal enum SmallTalkTurn { Quiet, Opening, Answer, Concern }

    // Visit-local timing. A conversation never changes the incident RNG, clock or witness duties.
    internal sealed class SmallTalkPace
    {
        readonly SmallTalkPair[] choices;
        readonly float restSeconds, turnSeconds, witnessAfter;
        readonly int rotation, limit;
        readonly bool allowWitness;
        internal readonly bool alternate;
        float now, pollAt, nextAt, replyAt;
        int started;
        bool interrupted, replyDue, witnessDone;
        internal SmallTalkPair Pair { get; private set; }
        internal int Count => choices.Length;
        internal float Gap => turnSeconds;
        internal bool AfterOnset => interrupted;
        internal bool Done(bool incident,float elapsed) => incident
            ? interrupted && (!allowWitness || witnessDone || elapsed>5.4f)
            : started>=limit && !replyDue;

        internal SmallTalkPace(VisitPlan plan)
        {
            choices=SmallTalkLines.For(plan.scenario);
            var random=new Random(unchecked(plan.crowdSeed^0x7251d3));
            rotation=random.Next(Math.Max(1,choices.Length));
            nextAt=1.05f+(float)random.NextDouble()*.95f;
            turnSeconds=.18f+(float)random.NextDouble()*.18f;
            restSeconds=26f+(float)random.NextDouble()*11f;
            limit=plan.scenario==4 ? 1 : 2;
            // Leave the 1.35 s onset sound clear. Never supply a substitute witness
            // if nobody in the room actually saw the change.
            allowWitness=plan.certification &&
                (plan.sound==OnsetCue.CallFromNearby || random.Next(plan.scenario==4?10:6)==0);
            witnessAfter=1.68f+(float)random.NextDouble()*.72f;
            alternate=random.Next(2)==0;
        }

        internal SmallTalkPair Option(int i) => choices[(rotation+i)%choices.Length];

        internal bool Fresh(SmallTalkPair pair) => started==0 ||
            (pair.first!=Pair.first && pair.first!=Pair.second && pair.second!=Pair.first && pair.second!=Pair.second);

        // Call only after the shared channel accepts a line. The reading/recording
        // duration comes from that channel, including late extension by playback.
        internal void Open(SmallTalkPair pair)
        {
            Pair=pair;
            replyDue=true;
            ++started;
            replyAt=now+turnSeconds;
            nextAt=now+restSeconds;
        }

        internal void FinishWitness() => witnessDone=true;

        internal SmallTalkTurn Advance(float dt, bool incident, float elapsed, bool busy, bool speaking, bool ready)
        {
            if (!(dt>0f) || !float.IsFinite(dt)) return SmallTalkTurn.Quiet;
            now+=Math.Min(.25f,dt);
            if (incident && !interrupted)
            {
                interrupted=true;
                replyDue=false;
                pollAt=0;
            }
            if (busy)
            {
                replyDue=false;
                nextAt=Math.Max(nextAt,now+4.5f);
                if (incident) witnessDone=true;
                return SmallTalkTurn.Quiet;
            }
            if (speaking)
            {
                if (replyDue) replyAt=now+turnSeconds;
                return SmallTalkTurn.Quiet;
            }
            if (interrupted)
            {
                if (!incident || !allowWitness || witnessDone || !(elapsed>=witnessAfter && elapsed<=5.4f) ||
                    now<pollAt) return SmallTalkTurn.Quiet;
                pollAt=now+.18f;
                return SmallTalkTurn.Concern;
            }
            if (!ready)
            {
                replyDue=false;
                return SmallTalkTurn.Quiet;
            }
            if (replyDue)
            {
                if (now<replyAt) return SmallTalkTurn.Quiet;
                replyDue=false; // A missed reply is never delivered to a different person.
                return SmallTalkTurn.Answer;
            }
            if (started>=limit || now<nextAt || now<pollAt) return SmallTalkTurn.Quiet;
            pollAt=now+.22f;
            return SmallTalkTurn.Opening;
        }
    }
}
