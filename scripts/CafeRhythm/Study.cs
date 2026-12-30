using System;
using First180.Practice;
using UnityEngine;
using Point = System.Numerics.Vector3;

// Extend the portable visit adapter supplied by DiscoveryStudy. A real person
// can trigger the incident much sooner than the long dwell used to test idle life.
internal static partial class VisitStudy
{
    const int Count = 4096;
    static int assertions;
    static void Check(bool ok, string message)
    {
        assertions++;
        if (!ok) throw new Exception(message);
    }

    sealed class Table
    {
        public PracticeRoom room = new GameObject("Cafe").AddComponent<PracticeRoom>();
        public ScenarioRoutine routine;
        public PulseCastActor a,b,staff,bakery;
        public Camera eye = new GameObject("Observer").AddComponent<Camera>();
        public BoxCollider key, slip;
        public Transform stream;
        public int pours, orders, tears;
        public float firstShot, nextShot;
        public float Time => room.Layer.Age;
        public Table(VisitPlan plan, bool presenting=false)
        {
            Camera.main=eye;
            Physics.obstructed=false;
            PracticeSession.Get().Presenting=presenting;
            PracticeSession.Get().landingPreview=false;
            room.Visit=plan;
            routine=room.gameObject.AddComponent<ScenarioRoutine>();
            room.LocalCue+=(id,pos) =>
            {
                if (id=="cafe_ticket_press") orders++;
                if (id=="cafe_ticket_tear") tears++;
                if (id!="cafe_espresso_pull") return;
                pours++;
                if (pours==1) firstShot=Time;
                else nextShot=Time;
                Check(MathF.Abs(pos.x-(pours==1 ? -6.291f : -5.909f))<.002f,"wrong station");
            };
            Transform Mug(string label,int owner,Vector3 at)
            {
                var mug = new GameObject(label).transform;
                mug.SetParent(room.transform,false);
                mug.position = plan.marks[owner]==3 ? new(-7.80f,1.01f,-16.21f) : at;
                var renderer = mug.gameObject.AddComponent<MeshRenderer>();
                renderer.bounds=(mug.position,mug.position);
                return mug;
            }

            PulseCastActor Actor(int slot,Vector3 where)
            {
                var actor=new GameObject("Actor").AddComponent<PulseCastActor>();
                room.CastStage.actors[slot]=actor;
                actor.Member=plan.cast[slot];
                actor.elevation=actor.Member.height-.14f;
                actor.head=new GameObject("Head").transform;
                actor.Move(where);
                actor.Facing=new Vector3(0,0,-1);
                return actor;
            }

            int peer=CastRoster.OtherErrand(0);
            var bar=Mug("Coffee for pickup",plan.firstCounter?0:peer,new(-4.12f,1.204f,5.1f));
            var east=Mug("Window-table coffee",plan.firstCounter?peer:0,new(7.85f,.814f,3.99f));
            routine.ActiveProp=plan.firstCounter ? bar : east;
            a=Actor(plan.firstCounter?0:peer,new(-6.45f,0,4.28f));
            b=Actor(plan.firstCounter?peer:0,new(8.45f,0,2.12f));
            staff=Actor(3,new(-7.35f,0,6.71f));
            bakery=Actor(11,new(6.67f,0,-22.62f));
            Actor(4,new(5.88f,0,-1.75f));
            eye.transform.position=new(4.9f,1.65f,-23.95f);
            room.StartVisit();
            key=room.Layer.Contents.Find("Order key").GetComponent<BoxCollider>();
            slip=room.Layer.Contents.Find("Order ticket").GetComponent<BoxCollider>();
            stream=room.Layer.Contents.Find("Extraction");
        }

        public void Tick(float dt)
        {
            a.Elapse(dt); b.Elapse(dt); staff.Elapse(dt);
            room.Layer.Step(dt);
        }
        public void Wait(float duration,float dt=.05f)
        {
            for(float t=0;t<duration;t+=dt) Tick(Math.Min(duration-t,dt));
        }
        public void Incident()
        {
            room.EmergencyActive=true;
            room.Layer.Incident();
            int before=pours;
            Wait(3.75f);
            Check(!key.enabled && !slip.enabled && !stream.gameObject.activeSelf &&
                before==pours,"activity escaped into incident");
        }
        public void AtBar(float x,float h=1.65f) => eye.transform.position=new(x,h,4.18f);
        public void Staff(float x,float dx) { staff.Move(new(x,0,6.71f)); staff.Facing=new(dx,0,0); }
    }

    // Approximate settling time. A movement segment may be too short for a full turn.
    static float Arrive(Errand e)
    {
        float yaw=0;
        Point from=e.pickup;
        foreach(var to in e.path)
        {
            var delta=to-from;
            float direction=MathF.Atan2(delta.X,delta.Z)*180/MathF.PI;
            float difference=(direction-yaw+540)%360-180;
            float turn=220*delta.Length()/1.18f;
            yaw=(yaw+Math.Clamp(difference,-turn,turn)+540)%360-180;
            from=to;
        }
        return e.Duration+e.startDelay+(180-MathF.Abs(yaw))/220;
    }

    sealed class Stats
    {
        public int bar, expired, expiredLong, first, both, late, greetings, duplicate, beforeGate, entered, replies;
        public float latestPickup, latestWait, greetingWait;
    }

    static void Profile(VisitPlan v, int run, Stats data)
    {
        int peer=CastRoster.OtherErrand(0);
        var marks=new Point[3];
        for (int i=0;i<3;i++) marks[i]=Marks[0][2*v.marks[i]+v.variants[i]];
        int one=v.firstCounter ? 0 : peer, two=v.firstCounter ? peer : 0;
        var way=Journey(0,0,marks,one);
        var other=Journey(0,1,marks,two);
        SpaceCrossingPaths(way,other);
        float ta=Arrive(way), tb=Arrive(other);
        float earliest=.15f+Math.Max(v.openingSeconds,Math.Max(ta,tb)+ActivityCadence.MinimumActivity(0,v.reactionSeconds));
        float lapse=earliest-(v.firstCounter ? ta : tb)-ActivityCadence.TasteDuration(v.crowdSeed,v.cast[0].name);
        if (lapse>0) data.expired++;
        if (lapse>3) data.expiredLong++;
        if (way.pickup.Z>0)
        {
            data.bar++;
            data.latestPickup=Math.Max(data.latestPickup,Point.Distance(way.start,way.pickup)/1.16f+way.startDelay+1.10f);
        }
        var seats=CastRoster.Seated(0,v.castSeed,v.cast,4,v.firstCounter);
        if (seats[1]==v.cast[9] || seats[1]==v.cast[6]) data.duplicate++;
        var table=new Table(v);
        // Unobstructed 3.5 m service run with the actual speed and dwell
        // interval. Vary endpoint pauses independently of the visit RNG.
        int order=run%4;
        bool forced=order==0 || order==2;
        float h=(run/4%3) switch {0=>1.20f,1=>1.65f,_=>1.95f};
        float enter=(run/12%3) switch {0=>9.5f,1=>14f,_=>21.5f};
        float dt=1f/((run/36%3) switch {0=>15,1=>30,_=>72});
        float x=-7.35f, direction=1, dwell=0;
        var worker=new Random(v.seed^173);
        bool initialA=false, initialB=false;
        float greeted=float.PositiveInfinity;
        void Move(PulseCastActor p, Errand errand, float now, ref bool ready, float arrival)
        {
            var pos=errand.PositionAt(Math.Max(0,now-errand.startDelay));
            p.Move(new(pos.X,0,pos.Z));
            if (!ready && now>=arrival)
            {
                p.Activity=VenueActivity.Drinking;
                p.duration=ActivityCadence.TasteDuration(v.crowdSeed,p.Member.name)+.218f;
                ready=true;
            }
        }
        while(table.Time<60)
        {
            float t=table.Time;
            if (t>=enter) table.AtBar(forced || order==1 ? -7.68f : -4.12f,h);
            float request=order==0 ? enter+.4f : enter+12f;
            if (forced && t>=request && table.orders==0) Dispatch.Desktop(table.key,.97f,true,false);
            if (forced && t>=request+.84f && table.tears==0) Dispatch.Hand(table.slip,1.1f,true);
            if (dwell>0)
            {
                table.staff.Facing=new(0,0,-1);
                dwell-=dt;
            }
            else
            {
                x=Math.Clamp(x+direction*.91f*dt,-7.35f,-3.85f);
                table.Staff(x,direction);
                if (x>=-3.85f || x<=-7.35f)
                {
                    direction*=-1;
                    dwell=1.67f+.78f*(float)worker.NextDouble();
                    table.staff.Activity=VenueActivity.Working;
                    table.staff.duration=dwell+.218f;
                }
            }
            Move(table.a,way,t,ref initialA,ta);
            Move(table.b,other,t,ref initialB,tb);
            table.routine.ReadyForIncident=initialA && initialB;
            table.Tick(dt);
            if (table.staff.signals>0 || table.staff.eyeLooks>0) greeted=Math.Min(greeted,table.Time);
            if (t<enter && table.pours!=0) throw new Exception("first shot at distant spawn");
            if ((!initialA && table.a.drinks!=0) || (!initialB && table.b.drinks!=0))
                throw new Exception("extra drink before original gesture");
        }
        Check(table.bakery.drinks==0,"duplicate bakery scheduler");
        Check(table.staff.signals>0 || table.staff.eyeLooks>0,"missed service acknowledgement");
        Check(table.a.drinks>0 && table.b.drinks>0 && table.a.glances>0 && table.b.glances>0,"missing ordinary activity");
        Check(table.pours==(forced?2:1),"house or ticket extraction lost");
        Check(table.orders==(forced?1:0) && table.tears==table.orders,"wrong order count");
        if (table.firstShot>=enter) data.first++;
        if (enter<earliest) data.entered++;
        if (table.firstShot<earliest) data.beforeGate++;
        if (greeted<earliest) data.replies++;
        if (table.nextShot>table.firstShot) data.both++;
        if (table.staff.signals>0 || table.staff.eyeLooks>0) data.greetings++;
        if (table.a.drinks>1 && table.b.drinks>1) data.late++;
        data.latestWait=Math.Max(data.latestWait,table.firstShot-enter);
        data.greetingWait=Math.Max(data.greetingWait,greeted-enter);
        table.Incident();
    }

    static Table AtMachine(bool presenting=false)
    {
        var table=new Table(EmergencyDirector.Rehearse(0,false,41),presenting);
        table.Staff(-6.5f,1f);
        return table;
    }

    static void Interruptions()
    {
        var t=AtMachine();
        t.Wait(3);
        Check(t.pours==0 && t.staff.presses==0,"pump started at entrance");
        t.AtBar(-7.68f);
        t.eye.turned=true;
        t.Wait(2);
        t.eye.turned=false;
        Physics.obstructed=true;
        t.Wait(2);
        Physics.obstructed=false;
        t.room.Talk.BusyAtArrival=true;
        t.Wait(2);
        t.room.Talk.BusyAtArrival=false;
        t.room.Talk.ReservedForReply=true;
        t.Wait(2);
        t.room.Talk.ReservedForReply=false;
        PracticeSession.Get().landingPreview=true;
        t.Wait(2);
        PracticeSession.Get().landingPreview=false;
        t.room.observation="Checking a guest";
        t.Wait(2);
        t.room.observation="";
        t.staff.IsTalking=true;
        t.Wait(2);
        t.staff.IsTalking=false;
        Check(t.pours==0 && t.staff.presses==0,"attention guard failed");
        t.Wait(.24f);
        Check(t.staff.presses==1 && !t.stream.gameObject.activeSelf,"no anticipation");
        t.room.Talk.BusyAtArrival=true;
        t.Wait(1);
        Check(t.pours==0,"pump started over live input");
        t.room.Talk.BusyAtArrival=false;
        t.Wait(1);
        Check(t.pours==1 && t.stream.gameObject.activeSelf,"missed first available shot");
        float time=t.Time;
        t.room.Paused=true;
        t.Wait(2);
        t.room.Paused=false;
        PracticeSession.Get().loading=true;
        t.Wait(2);
        PracticeSession.Get().loading=false;
        Check(t.Time==time,"advanced while suspended");
        t.Incident();

        var film=AtMachine(true);
        film.routine.ReadyForIncident=true;
        film.Wait(24);
        Check(film.pours==1 && film.firstShot<.5f && film.a.drinks+film.b.drinks==0,"film pacing changed");
        film.Incident();

        // An accepted order may run while the visitor looks away.
        var ticket=AtMachine();
        ticket.AtBar(-7.68f);
        Dispatch.Desktop(ticket.key,.9f,true,false);
        ticket.eye.turned=true;
        ticket.Wait(1.4f);
        Check(ticket.pours==1 && ticket.orders==1 && ticket.slip.enabled,"player ticket lost its priority");
        ticket.Incident();

        for(int cause=0;cause<4;++cause)
        {
            var s=AtMachine();
            s.routine.ReadyForIncident=true;
            while(s.Time<12 && s.a.drinks+s.b.drinks+s.a.glances+s.b.glances==0)
                s.Tick(.05f);
            // A bar customer can also nod before pickup. Wait for a leased
            // post-arrival gesture with enough duration left to interrupt.
            do s.Tick(.05f); while(s.Time<13 && (s.Time<5 || s.a.Released && s.b.Released));
            var owner=s.a.Released ? s.b : s.a;
            Check(!owner.Released,"missing held gesture");
            if (cause==0) s.room.Talk.BusyAtArrival=true;
            if (cause==1) Dispatch.Hand(s.key,.9f,true);
            if (cause==2) s.room.observation="Checking a guest";
            if (cause==3) s.Incident();
            s.Tick(.05f);
            Check(owner.ends==1,"did not yield an ordinary gesture");
        }
    }

    static void ManagedCost()
    {
        var t=AtMachine();
        t.Staff(-4.13f,0);
        t.AtBar(-4.13f);
        t.routine.ReadyForIncident=true;
        for(int i=0;i<2000;i++) t.Tick(1f/60f);
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<12000;i++) t.Tick(1f/60f);
        long delta=GC.GetAllocatedBytesForCurrentThread()-start;
        Console.WriteLine($"Managed fixture / 12,000 warmed ticks: {delta} B");
        Check(delta==0,"unexpected managed allocation during warmed ticks");
    }

    static void Main()
    {
        Interruptions();
        ManagedCost();
        foreach(bool scored in new[]{false,true})
        {
            var director=new EmergencyDirector(scored?181:180);
            var data=new Stats();
            for (int i=0;i<Count;++i)
                Profile(director.Next(0,scored,Bounds[0]),i,data);
            Check(data.duplicate==0,"window guest matches a conversation partner");
            Check(data.first==Count && data.both==Count/2,"lost or premature service");
            Console.WriteLine($"{(scored?"Assessment":"Training")} {Count} casts, north {data.bar} by {data.latestPickup:F2}s,"+
                $" first sip over at earliest {data.expired} (>3s {data.expiredLong}), duplicate seating {data.duplicate}.");
            Console.WriteLine($"In extended dwell first {data.first}, second {data.both}, staff looks {data.greetings},"+
                $" both drank twice {data.late}. Longest waits {data.latestWait:F2}s pump, {data.greetingWait:F2}s staff.");
            Console.WriteLine($"Before earliest eligibility: visitors {data.entered}, pump {data.beforeGate}, staff {data.replies}.");
        }
        Console.WriteLine($"PASS {assertions} assertions");
    }
}
