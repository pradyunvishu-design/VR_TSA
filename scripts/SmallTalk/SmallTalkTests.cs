using System;
using System.Linq;
using System.Collections.Generic;
using First180.Practice;
using UnityEngine;
using UnityEngine.XR;
using World=UnityEngine.Object;

partial class SmallTalkTests
{
    static int assertions;
    static void Require(bool value,string why)
    {
        ++assertions;
        if (!value) throw new Exception(why);
    }

    readonly struct Job
    {
        public readonly int slot;
        public readonly Vector3 position,forward;
        public Job(int id,float x,float z,float dx,float dz)
        {
            slot=id;
            position=new(x,0,z);
            forward=new Vector3(dx,0,dz).normalized;
        }
    }

    // Generated from the production path endpoints, actual seats and selected sightlines.
    sealed class Sample
    {
        public readonly int venue,seats;
        public readonly Job a,b;
        public readonly float x,z;
        public Sample(int venue,int seats,Job a,Job b,float x,float z)
        {
            this.venue=venue;this.seats=seats;this.a=a;this.b=b;this.x=x;this.z=z;
        }
        public override string ToString()=>$"{venue} ({a.slot},{b.slot})";
    }

    sealed class Visit
    {
        public readonly PracticeRoom room=new();
        public readonly RoomTalk talk=new();
        public readonly CrowdBystander a,b;
        public readonly List<(Reply line,PulseCastActor actor,float at,bool direct)> lines=new();
        public readonly Transform eye;
        public Visit(Sample view,int seed=19,bool scored=true,float height=1.65f)
        {
            World.entities.Clear();
            Time.time=0;
            VRInteractionManager.Active=false;
            InputDevices.right=new();InputDevices.left=new(){isValid=false};
            PracticeInput.key=null;
            PracticeSession.instance=new();
            Physics.aim=Physics.block=null; Physics.divide=false;
            Camera.main=new();
            eye=Camera.main.transform;
            eye.position=new(view.x,height,view.z);
            room.scenarioId=view.venue;
            var plan=room.Visit=EmergencyDirector.Rehearse(view.venue,scored,seed);
            room.encounter=new Encounter(view.venue,scored,plan.CreateDefinition(180));
            room.Primary=new PatientCourse(plan);
            World.entities.Add(new TreatmentManager());
            for (int i=0;i<3;i++)
            {
                var anchor=room.patients[i].transform;
                anchor.position=new(-4+i,0,1);
                var actor=room.CastStage.roles[anchor]=new(){Slot=i,Member=plan.cast[i]};
                actor.Head.position=anchor.position+Vector3.up*1.6f;
            }
            var guests=CastRoster.Seated(view.venue,plan.castSeed,plan.cast,view.seats,plan.firstCounter);
            CrowdBystander Person(Job at)
            {
                bool seated=at.slot>CastRoster.Nursery;
                var person=seated?guests[at.slot-CastRoster.Nursery-1]:plan.cast[at.slot];
                var actor=new PulseCastActor{Slot=at.slot,Member=person,Facing=at.forward};
                var item=new CrowdBystander{Cast=actor,Response=seated?
                    new WitnessResponse(plan,at.slot,person):new WitnessResponse(plan,at.slot)};
                item.transform.position=at.position;
                actor.Head.position=at.position+Vector3.up*(person.height-(seated?.54f:.13f));
                World.entities.Add(item);
                return item;
            }
            a=Person(view.a); b=Person(view.b);
            eye.forward=((a.Cast.Head.position+b.Cast.Head.position)*.5f-eye.position).normalized;
            talk.Install(room);
            talk.Line+=(speaker,anchor,reply,direct)=>lines.Add((reply,speaker,Time.time,direct));
        }

        public void Step(float seconds=7f,int hz=30)
        {
            for (int i=0;i<seconds*hz;i++)
            {
                if (room.EmergencyActive && !room.Suspended) a.Response.Tick(1f/hz,true);
                talk.Frame(1f/hz);
            }
        }

        public void Opening()
        {
            for (int i=0;i<90 && lines.Count==0;i++) talk.Frame(1f/30);
            Require(lines.Count==1 && talk.ShowingCaption,"expected an opening");
        }

        public void Begin(float range=1.22f,bool saw=true)
        {
            Time.time=0;
            room.EmergencyActive=true;
            room.Primary.Begin();
            talk.EndOrdinaryConversation();
            a.Cast.Facing=(eye.position-a.Cast.Head.position).normalized;
            var pos=a.Cast.Head.position+a.Cast.Facing*range;
            talk.Patient(0).actor.Head.position=pos;
            b.isActiveAndEnabled=false;
            a.Response.Notice(range,saw,true);
        }
    }

    static readonly HashSet<string> delivered=new();
    static void Catalogue()
    {
        int runs=0,same=0;
        foreach(var view in Pairs)
        for(int seed=0;seed<128;seed++)
        {
            var v=new Visit(view,seed,seed%2==0,seed%4<2?1.18f:1.65f);
            v.Step(7f,seed%3==0?90:30);
            runs++;
            if (v.a.Cast.Member==v.b.Cast.Member)
            {
                same++;
                Require(v.lines.Count==0,"same-face exchange "+view);
                continue;
            }
            Require(v.lines.Count==2,"frozen true pair "+view+" draw "+seed+" got "+v.lines.Count);
            var first=v.lines[0];var last=v.lines[1];
            Require(!first.direct && !last.direct && first.actor!=last.actor,"turns");
            Require(first.actor.Gaze==last.actor.Head && last.actor.Gaze==first.actor.Head,"partner gaze");
            Require(last.at-first.at>first.line.Seconds+.05f,"reply gap");
            Require(first.actor.Member.Adult && last.actor.Member.Adult,"adult roles");
            Require(v.room.encounter.events.Count==0 && !v.room.Acknowledged,"changed assessment");
            Require(v.a.Response.Duty==WitnessDuty.None && v.b.Response.Duty==WitnessDuty.None,"changed jobs");
            foreach(var line in v.lines) delivered.Add(line.line.key);
        }
        Console.WriteLine($"PASS {runs} room/role samples at 30/90 Hz • {same} matching faces kept silent");
    }

    static Sample Bench(int venue=1)=>Pairs.First(p=>p.venue==venue && p.a.slot>12);
    static void Priorities()
    {
        foreach(var edge in new Action<Visit>[]{
            v=>v.room.Suspended=true,
            v=>v.room.Routine.ReadyForIncident=true, // also test the independent onset gate below
            v=>v.a.Cast.Member=CastRoster.Find("Maya"),
            v=>v.b.Cast.Member=CastRoster.Find("Lucas"),
            v=>v.a.Cast.Member=CastRoster.Find("Isla"),
            v=>v.b.Cast.Member=v.a.Cast.Member,
            v=>v.a.Cast.Activity=VenueActivity.Drinking,
            v=>v.b.Cast.IsTalking=true,
            v=>v.b.Response.Start(WitnessDuty.Answer),
            v=>v.a.Cast.Activity=VenueActivity.Phone,
            v=>v.a.gameObject.activeInHierarchy=false,
            v=>v.b.gameObject.scene=1,
            v=>v.b.Cast.gameObject.scene=1,
            v=>v.b.Cast.CloseView.forceRenderingOff=true,
            v=>v.a.Cast.CloseView.isVisible=false,
            v=>v.b.Cast.Facing=v.b.Cast.Facing*(-1),
            v=>v.eye.forward=v.eye.forward*(-1),
            v=>v.eye.position=new(0,1.65f,2),
            v=>Camera.main.cullingMask=0,
            v=>Physics.block=new(),
            v=>Physics.divide=true,
            v=>PracticeSession.instance.landingPreview=true,
            v=>v.talk.OpenControls(null),
            v=>PracticeInput.key=KeyCode.V,
            v=>v.room.observation="Checking a visitor."
        })
        {
            var v=new Visit(Bench());
            edge(v);
            if (v.room.Routine.ReadyForIncident)
            {
                v.room.calmTime=0;
                v.talk.Patient(0).actor.Head.position=v.eye.position+v.eye.forward;
            }
            v.Step(4);
            Require(v.lines.Count==0,"unexpected line in "+edge.Method.Name);
        }
        var far=new Visit(Bench());
        far.a.Cast.CloseView.enabled=false;
        far.a.Cast.FarView.enabled=true;
        far.Step();
        Require(far.lines.Count==2,"far view");
        var pause=new Visit(Bench());
        pause.Opening();
        var before=pause.talk.Caption;
        pause.room.Suspended=true;
        pause.Step();
        Require(pause.lines.Count==1 && pause.talk.Caption==before,"pause");
        pause.room.Suspended=false;
        pause.Step();
        Require(pause.lines.Count==2,"resume");
        var late=new Visit(Bench());
        late.Opening();
        late.talk.Playback(late.talk.Utterance,5.1f);
        late.Step(5);
        Require(late.lines.Count==1 && late.talk.ShowingCaption,"long clip");
        late.Step(1);
        Require(late.lines.Count==2,"after clip");
        late.Step(90);
        Require(late.lines.Count==2,"unrepeated table");
        var direct=new Visit(Bench());
        direct.Opening();
        Require(direct.talk.Dispatch(VoiceCommand.CheckResponse,direct.talk.For(direct.b.transform)),"direct dispatch");
        string answer=direct.talk.Caption;
        direct.Step(.3f);
        Require(direct.talk.Caption==answer && direct.lines.Count==2 && direct.lines.Last().direct,"direct preemption");
        direct.Step();
        Require(direct.lines.Count==2,"stale partner turn");
        foreach(bool xr in new[]{true,false})
        {
            var v=new Visit(Bench());
            v.Opening();
            int ticket=v.talk.Utterance;
            VRInteractionManager.Active=xr;
            if (xr) InputDevices.right.down=true; else PracticeInput.key=KeyCode.V;
            v.Step(.51f);
            v.talk.Playback(ticket,4);
            Require(v.talk.MicrophoneActive && !v.talk.ShowingCaption && ticket!=v.talk.Utterance &&
                v.lines[0].actor.stopCount==1,"hold-to-talk priority");
        }
        var rotated=new Visit(Bench());
        rotated.Opening();
        rotated.eye.forward=rotated.eye.forward*(-1);
        rotated.Step();
        Require(rotated.lines.Count==1,"answer after turning away");
        var changed=new Visit(Bench());
        changed.Opening();
        changed.b.Cast.Member=changed.a.Cast.Member;
        changed.Step();
        Require(changed.lines.Count==1,"same face on second turn");
        var switched=new Visit(Bench());
        switched.Opening();
        switched.talk.ToggleControls();
        switched.Step(.12f);
        Require(!switched.talk.ShowingCaption && switched.talk.ControlsOpen,"ambient did not yield to controls");
        switched.talk.CloseControls();
        switched.Step();
        Require(switched.lines.Count==1,"menu permits stale turn");
        var muted=new Visit(Bench());
        PracticeSession.instance.captions=false;
        PracticeSession.instance.CanHearDialogue=false;
        muted.Opening();
        muted.talk.Playback(muted.talk.Utterance,1);
        Require(muted.talk.CaptionsVisible && muted.talk.Caption==muted.lines[0].line.text,"muted dialogue fallback");
        var moved=new Visit(Bench());
        moved.Opening();
        moved.eye.position=new(0,1.7f,4);
        moved.Step(.35f);
        Require(!moved.talk.ShowingCaption && moved.lines[0].actor.stopCount==1,"departure");
        var onset=new Visit(Bench(),19,false);
        onset.Opening();
        onset.Begin();
        onset.Step();
        Require(onset.lines.Count==1 && !onset.talk.ShowingCaption,"Training stays quiet at onset");
        Console.WriteLine("PASS visibility, jobs, gaze, age, pause, direct speech, microphone, delayed playback and onset");
    }

    static void Pace()
    {
        for(int room=0;room<5;room++)
        for(int seed=0;seed<40;seed++)
        {
            var plan=EmergencyDirector.Rehearse(room,true,seed);
            var p=new SmallTalkPace(plan);
            var a=p.Option(0);
            var b=SmallTalkLines.For(room).FirstOrDefault(x=>x.first!=a.first && x.first!=a.second &&
                x.second!=a.first && x.second!=a.second);
            Require(!p.Done(false,0) && p.Fresh(a),"available visit");
            foreach(float dt in new[]{0,-1,float.NaN,float.PositiveInfinity})
                Require(p.Advance(dt,false,0,false,false,true)==SmallTalkTurn.Quiet,"invalid step");
            int opened=0,answered=0;
            float last=-100;
            for (int i=0;i<1000;i++)
            {
                float t=i*.1f;
                var beat=p.Advance(.1f,false,0,false,t-last<2f,true);
                if (beat==SmallTalkTurn.Opening)
                {
                    if (opened>0)
                    {
                        Require(room!=4 && t-last>25.9f && !p.Fresh(a),"quiet interval or trail limit");
                        if (!b.opening.Valid) continue;
                        Require(p.Fresh(b),"independent pair");
                    }
                    p.Open(opened==0?a:b);
                    opened++;
                    last=t;
                }
                else if (beat==SmallTalkTurn.Answer)
                {
                    Require(t-last>=2f,"turn before caption");
                    answered++;
                }
            }
            Require(opened==answered && opened==(room==4 || !b.opening.Valid?1:2),"ordinary limit");
            Require(p.Advance(.03f,true,.1f,false,false,true)==SmallTalkTurn.Quiet,"onset priority");
            Require(p.Advance(.03f,true,6,false,false,true)==SmallTalkTurn.Quiet && p.Done(true,6),"late call");
        }
        Console.WriteLine("PASS pacing over 200 visits • opening and response limits, silence after onset window");
    }

    static void Witnesses()
    {
        int planned=0,other=0;
        foreach(var room in Enumerable.Range(0,5))
        {
            var pair=Pairs.First(p=>p.venue==room && p.a.slot==9 && p.b.slot==11);
            int call=-1;
            for (int seed=0;seed<256;seed++)
            {
                var v=new Visit(pair,seed);
                v.Begin(seed%2==0?1.22f:3.1f);
                v.Step(8);
                bool expects=v.room.Visit.sound==OnsetCue.CallFromNearby;
                if (expects) {call=seed;planned++;}
                if (v.lines.Count==0) { Require(!expects,"missing witnessed call "+room+" "+seed); continue; }
                if (!expects) other++;
                var turn=v.lines.Single();
                Require(turn.at>=1.68f && turn.at<=5.44f && !turn.direct && turn.actor==v.a.Cast,"reaction window");
                bool here=turn.line.key=="ambient_witness_here";
                Require(!here || (expects && seed%2==0),"misplaced call");
                Require(turn.actor.Gaze==(here?v.eye:v.talk.Patient(0).actor.Head),"reaction direction");
                Require(!v.room.CaseOpen && v.room.encounter.events.Count==0,"free case opening");
                delivered.Add(turn.line.key);
            }
            Require(call>=0,"visit coverage");
            int exclusion=0;
            foreach(var action in new Action<Visit>[]{
                v=>v.Begin(2,false),v=>v.Begin(5),v=>{v.Begin();v.room.Acknowledged=true;},
                v=>{v.Begin();v.a.Response.Start(WitnessDuty.Answer);},
                v=>{v.Begin();v.talk.OpenControls(null);},v=>{v.Begin();Physics.divide=true;}
            })
            {
                var v=new Visit(pair,call);
                action(v);v.Step();
                Require(v.lines.Count==0,"unavailable witness "+(++exclusion));
            }
        }
        Require(other>0 && other<(1280-planned)/4,"rare witness frequency");
        Console.WriteLine($"PASS 1,280 staged encounters • {planned} planned calls • {other} occasional concerns");
    }

    static void Main(string[] args)
    {
        ExchangeTraces.Direct();
        Catalogue();
        WalkPast();
        Priorities();
        Pace();
        Witnesses();
        Require(delivered.Count==int.Parse(args[0]),"unreached dialogue keys: "+delivered.Count);
        Console.WriteLine($"PASS {assertions:N0} checks • {delivered.Count} lines reached • managed checks only");
    }
}
