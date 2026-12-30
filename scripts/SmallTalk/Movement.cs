using System;
using System.Linq;
using First180.Practice;
using UnityEngine;

// The measured south lanes, crowd-seeded entry location, pace and endpoint dwell.
// No obstacle detours, other people, animator, equipment or real-time device input.
partial class SmallTalkTests
{
    sealed class Walking
    {
        readonly Random random;
        readonly float speed,dwell;
        readonly Vector3 from,to;
        readonly CrowdBystander guest;
        readonly ScenarioRoutine.Witness mark;
        bool turn;
        float pause;
        float Between(float a,float b)=>a+(b-a)*(float)random.NextDouble();

        public Walking(PracticeRoom room,CrowdBystander actor,bool forecast)
        {
            var plan=room.Visit;
            int id=actor.Cast.Slot;
            if (id>11) return;
            random=new Random(plan.crowdSeed);
            for (int i=5;i<=id;i++)
            {
                var lane=Lanes[i-5];
                float pace=Between(.73f,1.05f)*plan.activity;
                float rest=Between(1.5f,3.2f);
                Between(0,6.28f);
                if ((lane.x-lane.y).sqrMagnitude==0) continue;
                bool reverse=random.Next(2)==0;
                float fraction=Between(.05f,.68f);
                if (id!=i) continue;
                guest=actor;
                from=lane.x; to=lane.y;
                speed=pace; dwell=rest; turn=reverse;
                mark=room.Routine.Person(actor);
                mark.first=from;mark.second=to;mark.dwell=rest;mark.speed=pace;
                // In the control the actor still moves, but the scheduler sees only the current pose.
                mark.stationed=!forecast;
                actor.Cast.Head.position=from+(to-from)*fraction+Vector3.up*actor.Cast.Head.position.y;
            }
        }

        public void Move(float dt)
        {
            if (!guest) return;
            UpdatePose(dt);
            mark.remaining=pause;
            mark.turn=turn;
            guest.transform.position=guest.Cast.Head.position-Vector3.up*guest.Cast.Head.position.y;
        }

        void UpdatePose(float dt)
        {
            if ((pause-=dt)>0) return;
            var actor=guest.Cast;
            var v=(turn?from:to)-actor.Head.position;
            v.y=0;
            float d=MathF.Sqrt(v.sqrMagnitude);
            if (d>.001f)
            {
                actor.Facing=v.normalized;
                actor.Head.position+=actor.Facing*Math.Min(speed*dt,d);
            }
            if (d-speed*dt<.012f)
            {
                pause=dwell+Between(.02f,.8f);
                turn=!turn;
            }
        }
    }

    static void WalkPast()
    {
        int opened=0,completed=0,control=0,baseline=0,samples=0;
        foreach (var p in Pairs.Where(p=>p.a.slot==6 || p.a.slot==9 || p.a.slot==10))
        {
            int full=0;
            foreach(bool forecast in new[]{false,true})
            for(int seed=0;seed<96;seed++)
            {
                var v=new Visit(p,seed);
                var a=new Walking(v.room,v.a,forecast);
                var b=new Walking(v.room,v.b,forecast);
                const int hz=30;
                // Twenty seconds to start, with enough time to finish the last line.
                for (int tick=0;tick<24*hz;tick++)
                {
                    if (tick>=20*hz && v.lines.Count==0) break;
                    a.Move(1f/hz);
                    b.Move(1f/hz);
                    v.talk.Frame(1f/hz);
                    if (v.lines.Count==2) break;
                }
                Require(v.lines.Count<3,"unbounded greeting");
                if (forecast)
                {
                    samples++;
                    if (v.lines.Count>0) opened++;
                    if (v.lines.Count>1) { completed++; full++; }
                }
                else
                {
                    if (v.lines.Count>0) control++;
                    if (v.lines.Count>1) baseline++;
                }
            }
            Require(full>0,"unreachable moving exchange "+p);
        }
        Console.WriteLine($"Measured {samples} moving samples • {baseline}/{control} turns answered with current poses • "+
            $"{completed}/{opened} after checking remaining travel and dwell");
        Require(100*completed>95*opened && completed>=baseline*.94 && opened<control,"movement regression");
    }
}
