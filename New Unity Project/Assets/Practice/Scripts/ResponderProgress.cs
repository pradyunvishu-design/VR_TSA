using System;
using System.Collections.Generic;

namespace First180.Practice
{
    // XP is derived from the milestones. Opening a report twice or repeating a
    // perfect rescue cannot increment it. Mastery is still the session's best[].
    [Serializable]
    internal sealed class ResponderProgress
    {
        public int rescued, mastered, learned, observed;
        public bool passed;
        public int finish = -1;
        public string nickname;
        public List<Attempt> history = new List<Attempt>();

        [Serializable]
        internal sealed class Attempt
        {
            public int room, score;
            public string input, run;
            public bool exam, clean;
            public float seconds;
        }

        internal static int Count(int mask)
        {
            int n=0;
            for(int i=0;i<5;i++) n+=(mask>>i)&1;
            return n;
        }
        internal int XP => (Count(rescued)+Count(mastered))*100;
        internal string Rank => XP>=800?"Lead":XP>=400?"Specialist":XP>=100?"Responder":"Recruit";
        internal bool Unlocked(int room) => (uint)room<5 && (rescued & (1<<room))!=0;
        internal bool Owns(int item) => item==-1 || (uint)item<5 && (mastered & (1<<item))!=0;

        internal bool Accept(CaseResult result,string run,bool exam,bool found,string input)
        {
            if ((uint)result.scenario>=5 || string.IsNullOrEmpty(run)) return false;
            int count=0;
            for(int i=0;i<history.Count;i++)
            {
                Attempt a=history[i];
                if (a.room!=result.scenario) continue;
                if (a.run==run) return false;
                if (a.input==input && a.exam==exam && ++count>=5) history.RemoveAt(i--);
            }
            bool success=result.completed && result.patientStabilized && !result.timedOut && !result.escalated;
            bool clean=success && result.mistakes==0 && result.score==100;
            history.Insert(0,new Attempt{room=result.scenario,score=result.score,input=input,exam=exam,
                run=run,clean=clean,seconds=result.seconds});
            if (!success || exam) return true;
            int bit=1<<result.scenario;
            rescued|=bit;
            if (clean) mastered|=bit;
            if (found) observed|=bit;
            return true;
        }

        internal string Recent(int room,bool exam)
        {
            string input=null, line="";
            float bestTime=float.MaxValue;
            foreach(var a in history)
            {
                if(a.room!=room || a.exam!=exam) continue;
                input??=a.input;
                if(a.input!=input) continue;
                line+=(line==""?"":"   /   ")+a.score+"%";
                if(a.clean)bestTime=Math.Min(bestTime,a.seconds);
            }
            if(input==null) return "No visits recorded";
            return input+"   ·   "+line+(bestTime<float.MaxValue?"   ·   Best  "+bestTime.ToString("0.0")+" s":"");
        }
    }
}
