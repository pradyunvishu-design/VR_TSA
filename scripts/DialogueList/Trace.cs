using System;
using System.Linq;
using System.Collections.Generic;
using First180.Practice;
using UnityEngine;
using World=UnityEngine.Object;
using Cmd=First180.Practice.VoiceCommand;

// Managed-only visit fixture supplied by scripts/SmallTalk. It provides real
// cast assignments, room geometry samples and selectable doubles for actors,
// devices, visibility and duty handoffs. Only accepted voiced lines are counted.
partial class SmallTalkTests
{
    static readonly HashSet<string> heard=new();
    static Visit Enter(Sample pair,int seed,bool certification=true)
    {
        var v=new Visit(pair,seed,certification);
        v.talk.Line+=(actor,anchor,line,direct)=>
        {
            Require(actor && actor.Member.Adult && line.Voiced && anchor,"invalid recorded speaker");
            heard.Add($"{pair.venue}\t{actor.Member.name}\t{line.key}\t{line.text}");
        };
        return v;
    }

    static void Send(Visit v,RoomTalk.Listener who,Cmd intent)
    {
        // Approach an actor to isolate what the game actually chooses for a valid question.
        Time.time+=.55f;
        v.eye.position=who.Location+new Vector3(.65f,.05f,-1.35f);
        v.talk.Dispatch(intent,who);
    }

    static void Questions(Visit v,RoomTalk.Listener who)
    {
        foreach(var cmd in Exchange.Questions) Send(v,who,cmd);
        Send(v,who,Cmd.WitnessAccount);
        Send(v,who,Cmd.Reassure);
    }

    static void Patients(Sample pair,int seed)
    {
        var v=Enter(pair,seed,seed%2==0);
        var lead=v.talk.Patient(0);
        Send(v,lead,Cmd.CheckResponse);
        v.Begin();
        var course=v.room.Primary;
        int before=v.lines.Count;
        Questions(v,lead);
        if (pair.venue==1) Require(v.lines.Count==before,"spoken obstructed-airway reply");
        for(int i=1;i<3;i++) Questions(v,v.talk.Patient(i));

        switch(pair.venue)
        {
            case 0:
                var kit=World.entities.OfType<TreatmentManager>().Single();
                kit.HasPersonalDevice=false;
                Send(v,lead,Cmd.AskMedication);
                kit.HasPersonalDevice=true;
                kit.held=new TreatmentManager.Tool{actionId="epinephrine"};
                Send(v,lead,Cmd.AskMedication);
                kit.DeviceState="Activated";
                Send(v,lead,Cmd.AskMedication);
                course.Apply("epinephrine");
                break;
            case 1:
                course.Apply(v.room.Visit.earlyResolution?"backblows":"thrusts");
                break;
            case 2: case 3:
                course.Apply("pressure");course.Apply("tourniquet");
                break;
            default:
                course.Apply("shelter");course.Apply("protect");
                break;
        }
        Questions(v,lead);
        course.Advance(3);
        Require(course.Stage==PatientStage.Holding,"missing recovery stage");
        Questions(v,lead);
    }

    static void Accounts(Sample pair,int seed)
    {
        // Same responder command, three different relationships to onset.
        for(int i=0;i<3;i++)
        {
            var v=Enter(pair,seed);
            v.Begin(i==2?14f:2f,i==0);
            var who=v.talk.For(v.a.transform);
            Questions(v,who);
            Send(v,who,Cmd.WitnessAccount);
            Send(v,who,Cmd.WitnessAccount);
        }
    }

    static void Jobs(Sample pair,int seed)
    {
        // Slot 9 is always a mobile adult without a carried item. The real
        // WitnessResponse chooses whether this person is willing to respond.
        foreach(var cmd in new[]{Cmd.CallForHelp,Cmd.MakeSpace,Cmd.FetchKit,Cmd.MeetResponders})
        {
            var v=Enter(pair,seed);
            v.Begin();
            var who=v.talk.For(v.a.transform);
            if (cmd==Cmd.FetchKit)
            {
                var kit=World.entities.OfType<TreatmentManager>().Single();
                kit.route=false; Send(v,who,cmd); kit.route=true;
            }
            Send(v,who,cmd);
            if (v.a.Response.Duty==WitnessDuty.None) continue;
            if (cmd==Cmd.CallForHelp)
            {
                Send(v,who,Cmd.MakeSpace); // Already on the phone.
                v.talk.Frame(5); // Real confirmation, including any queued caption.
            }
            if (cmd==Cmd.FetchKit || cmd==Cmd.MeetResponders)
            {
                v.talk.Frame(5);
                v.room.Routine.Finish(v.a,seed%2==0);
            }
        }
    }

    static void Main()
    {
        // Match EmergencyDirector.Next's draw pattern. Consecutive small integers
        // sent straight into a nested seeded RNG can miss entire lead assignments.
        var draws=new Random(716830);
        for(int scene=0;scene<5;scene++)
        {
            var lane=Pairs.First(p=>p.venue==scene && p.a.slot==9 && p.b.slot==11);
            for(int n=0;n<320;n++)
            {
                int seed=draws.Next();
                Patients(lane,seed);
                Accounts(lane,seed);
                Jobs(lane,seed);
            }
            foreach(var pair in Pairs.Where(p=>p.venue==scene))
            for(int n=0;n<192;n++)
                Enter(pair,draws.Next(),n%2==0).Step();
            for(int n=0;n<768;n++)
            {
                var v=Enter(lane,draws.Next());
                v.Begin(n%2==0?1.22f:3.1f);
                v.Step();
            }
        }
        foreach(var row in heard.OrderBy(x=>x,StringComparer.Ordinal)) Console.WriteLine(row);
    }
}
