using System;
using System.Collections.Generic;
using static First180.Practice.TakeAction;

namespace First180.Practice
{
    internal enum TakeAction
    {
        See, Sweep, ReleaseScan, Inspect, Prioritize, Identify, Ask, Observe, Observed, OpenPhone, Key, Connected,
        Unzip, Take, AtSite, ContactFrame, Correction, PutBack, Reassess, Handover
    }

    internal readonly struct TakeCue
    {
        internal readonly TakeAction action;
        internal readonly float duration;
        internal readonly int key;
        internal readonly string item;
        internal readonly RecordingStroke gesture;
        internal TakeCue(TakeAction action,float duration,int key=0,string item=null,RecordingStroke gesture=default)
        {
            this.action=action;
            this.duration=duration;
            this.key=key;
            this.item=item;
            this.gesture=gesture;
        }
    }

    // A request describes inputs, never their clinical outcome. A pickup may
    // wait for an actual handoff, a reply for the listener, or a check for a
    // clear sightline. No action can be caught up in one long rendered frame.
    internal interface ITakeInput
    {
        bool Apply(TakeCue request,bool first,float delta);
    }

    internal interface ITakeObservation
    {
        bool ViewRecorded(TakeCue cue);
    }

    internal sealed class RecordingSequence : IDisposable
    {
        readonly IEnumerator<TakeCue> script;
        readonly ITakeInput player;
        bool completed;
        float elapsed,waiting;
        internal TakeCue Current { get; private set; }
        internal bool Done=>completed;

        internal RecordingSequence(VisitPlan plan,ITakeInput input)
        {
            player=input ?? throw new ArgumentNullException(nameof(input));
            if(plan==null || (uint)plan.scenario>=5 || !plan.certification && plan.scenario!=0)
                throw new ArgumentException("No recording for this visit.",nameof(plan));
            script=Flow(plan).GetEnumerator();
            Next();
        }

        void Next()
        {
            if (!script.MoveNext()) { Dispose(); return; }
            Current=script.Current;
            elapsed=waiting=0;
        }

        internal void Step(float seconds)
        {
            if (completed || !(seconds>0) || !float.IsFinite(seconds)) return;
            float dt=Math.Min(.1f,seconds);
            if (!player.Apply(Current,elapsed==0,dt))
            {
                waiting+=seconds;
                if (waiting>8 || elapsed>0)
                    throw new InvalidOperationException("Interrupted rehearsal input: "+Current.action+" "+Current.item);
                return;
            }
            elapsed+=dt;
            if (elapsed+.00001f<Current.duration) return;
            // A sleeve, a passing guest or the moving patient can briefly
            // interrupt a real observation. Keep looking until that same view
            // earns its normal dwell, without marking it complete ourselves.
            if (Current.action==Observe && player is ITakeObservation watcher && !watcher.ViewRecorded(Current))
            {
                if (elapsed>Current.duration+1.5f)
                    throw new InvalidOperationException("The view stayed obscured during "+(CheckArea)Current.key+".");
                return;
            }
            Next();
        }

        public void Dispose()
        {
            if (!completed) script.Dispose();
            completed=true;
        }

        static IEnumerable<TakeCue> Look(bool dressing,bool review)
        {
            foreach (var at in new[]{CheckArea.Face,CheckArea.Chest,CheckArea.Dressing})
            {
                if (!dressing && at==CheckArea.Dressing) continue;
                yield return new(Observe,.42f,(int)at,review?"monitor":"safety");
                yield return new(ReleaseScan,.15f);
            }
            yield return new(Observed,.20f,item:review?"monitor":"safety");
        }

        static IEnumerable<TakeCue> Intervention(string item,int count=0,bool guided=false)
        {
            if (item=="epinephrine") yield return new(Unzip,guided?1.14f:.79f);
            yield return new(Take,guided?1.06f:.66f,item:item);
            yield return new(AtSite,guided?.75f:.60f,item:item);
            if (guided)
            {
                foreach(var move in RecordingStroke.TrainerMistake())
                    yield return new(ContactFrame,move.seconds,item:item,gesture:move);
                yield return new(Correction,2.48f,item:item);
            }
            foreach(var move in RecordingStroke.For(item,count))
                yield return new(ContactFrame,move.seconds,item:item,gesture:move);
            yield return new(PutBack,guided?.82f:.25f,item:item);
        }

        static IEnumerable<TakeCue> Flow(VisitPlan visit)
        {
            bool coach=!visit.certification;
            yield return new(See,coach?1.9f:.72f);
            yield return new(Sweep,.37f,-1);
            yield return new(Sweep,.37f,1);
            yield return new(ReleaseScan,.12f);
            yield return new(Inspect,coach?1.82f:.83f);
            yield return new(Prioritize,coach?1.28f:.57f);
            yield return new(Identify,coach?1.08f:.52f,visit.scenario);
            yield return new(Ask,coach?1.96f:.85f);
            foreach(var cue in Look(false,false)) yield return cue;

            yield return new(OpenPhone,coach?.62f:.25f);
            foreach(int key in new[]{9,1,1,11,11})
                yield return new(Key,coach?.45f:.22f,key);
            yield return new(Connected,coach?.68f:.13f);
            switch(visit.scenario)
            {
                case 0:
                    foreach(var cue in Intervention("epinephrine",guided:coach)) yield return cue;
                    break;
                case 1:
                    foreach(var cue in Intervention("backblows",visit.backBlows)) yield return cue;
                    if (visit.thrusts>0)
                        foreach(var cue in Intervention("thrusts",visit.thrusts)) yield return cue;
                    break;
                case 2: case 3:
                    foreach(var cue in Intervention("pressure")) yield return cue;
                    if (!visit.earlyResolution)
                        foreach(var cue in Intervention("tourniquet")) yield return cue;
                    if (visit.recoveryAvailable)
                        foreach(var cue in Intervention("preserve")) yield return cue;
                    break;
                case 4:
                    foreach(var cue in Intervention("shelter")) yield return cue;
                    foreach(var cue in Intervention("protect")) yield return cue;
                    break;
            }

            yield return new(Reassess,coach?1.48f:.56f);
            foreach(var cue in Look(visit.scenario is 2 or 3,true)) yield return cue;
            if (!coach)
            {
                yield return new(Handover,.53f);
                yield return new(Handover,.16f);
            }
        }
    }
}
