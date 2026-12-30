using System;
using System.Linq;
using First180.Practice;
using UnityEngine;
using UnityEngine.XR;
using World=UnityEngine.Object;
using V=First180.Practice.VoiceCommand;
using Duty=First180.Practice.WitnessDuty;

static partial class ExchangeTraces
{
    static int assertions;
    static void Check(bool condition,string label)
    {
        if (!condition) throw new Exception("Talk · "+label);
        assertions++;
    }
    sealed class Example
    {
        internal PracticeRoom scene=new();
        internal RoomTalk chat=new();
        internal TreatmentManager tools=new();
        internal CrowdBystander bystander;
        internal RoomTalk.Listener lead,helper;
        public Example(int venue,int seed,bool certification,bool scripted=false)
        {
            World.entities.Clear();
            Time.time=1;
            VRInteractionManager.Active=false;
            InputDevices.right=new();
            InputDevices.left=new(){isValid=false};
            PracticeSession.instance=new();
            Physics.aim=Physics.block=null;
            Camera.main.transform.position=new(0,1.55f,0);
            World.entities.Add(tools);
            scene.scenarioId=venue;
            var plan=scene.Visit=EmergencyDirector.Rehearse(venue,certification,seed);
            scene.encounter=new Encounter(venue,certification,plan.CreateDefinition(180));
            scene.Primary=new PatientCourse(plan);
            for(int i=0;i<3;i++)
            {
                var x=scene.patients[i];
                x.transform.position=new Vector3(i,0,1.1f);
                var actor=scene.CastStage.roles[x.transform]=new(){Member=plan.cast[i]};
                actor.Head.position=x.transform.position+Vector3.up*1.63f;
            }
            int slot=plan.helperSlot;
            bystander=new() {Cast=new(){Member=plan.cast[slot]},Response=new WitnessResponse(plan,slot)};
            bystander.transform.position=new Vector3(-1,0,1.3f);
            bystander.Cast.Head.position=bystander.transform.position+Vector3.up*1.55f;
            World.entities.Add(bystander);
            chat.Install(scene);
            if (scripted) chat.UseScriptedControls();
            lead=chat.Patient(0);
            helper=chat.For(bystander.transform);
            if (!scripted) chat.Frame(.016f);
        }
        internal void Incident()
        {
            chat.EndOrdinaryConversation();
            scene.EmergencyActive=true;
            scene.Primary.Begin();
            bystander.Response.Notice(3,true,true);
        }
        internal void Key(KeyCode key)
        {
            PracticeInput.key=key;
            chat.Frame(.016f);
            PracticeInput.key=null;
            chat.Frame(.016f);
        }
        internal void RequireOneCall()
        {
            Check(scene.encounter.events.Count(e=>e.action=="call")==1 &&
                scene.encounter.Has("call") && scene.encounter.Mistakes==0,"one connected call only");
        }
    }

    static void CallerTiming()
    {
        foreach(int fps in new[]{15,30,60,72,90})
        foreach(bool cert in new[]{false,true})
        foreach(bool recorded in new[]{false,true})
        foreach(int seed in Enumerable.Range(0,22))
        {
            var visit=new Example(seed%5,seed,cert);
            visit.Incident();
            PracticeSession.instance.captions=false;
            var t=visit.chat;
            int first=0, second=0, count=0;
            float elapsed=0, wait=0, heardAt=0;
            t.Line+=(actor,anchor,line,direct)=>
            {
                ++count;
                if (line.key=="called") { second=t.Utterance;heardAt=elapsed; }
                else { first=t.Utterance;wait=recorded?4.42f:line.Seconds; }
                if (recorded && line.key!="called") t.Playback(t.Utterance,4.2f);
            };
            Check(t.Dispatch(V.CallForHelp,visit.helper) && first!=0 && t.CaptionsVisible!=recorded,"fallback text follows actual audio");
            float connection=1.4f+seed%11*.1f;
            for(int j=0;j<5*fps;j++)
            {
                if (j==fps || j==2*fps)
                {
                    int before=count;
                    visit.scene.Suspended=true;
                    t.Frame(10);
                    Check(t.ShowingCaption && before==count,"pause preserves caller line");
                    visit.scene.Suspended=false;
                }
                elapsed+=1f/fps;
                t.Frame(1f/fps);
                if (elapsed>connection+.001f) Check(visit.scene.encounter.Has("call"),"call credit must not wait for audio");
                if (elapsed<connection-.001f) Check(!visit.scene.encounter.Has("call"),"premature call credit");
            }
            Check(second!=0 && count==2 && first!=second,"single queued confirmation");
            Check(heardAt>=Math.Max(wait,connection)-.001f && heardAt<Math.Max(wait,connection)+1.1f/fps,"reply interruption or delay");
            Check(t.CaptionsVisible,"confirmation lacks audio");
            t.Playback(first,7);
            Check(t.CaptionsVisible,"old audio callback hid the new text");
            t.Playback(second,3);
            Check(!t.CaptionsVisible,"recorded confirmation did not start");
            t.Playback(second,0);
            Check(t.CaptionsVisible,"interrupted audio did not restore text");
            visit.RequireOneCall();
            t.TearDown();
        }
    }

    static void ChangeOfState()
    {
        foreach(int id in Enumerable.Range(0,5))
        foreach(int seed in Enumerable.Range(0,40))
        foreach(bool assessed in new[]{true,false})
        {
            var visit=new Example(id,seed,assessed);
            var chat=visit.chat;
            var actor=visit.lead.actor;
            Check(chat.Dispatch(V.RequestConsent,visit.lead) && chat.ShowingCaption && !visit.scene.Acknowledged,
                "ordinary answer comes without a patient record");
            int stale=chat.Utterance;
            chat.Playback(stale,7);
            chat.Notify("Prior status");
            Check(!chat.HasConsent(0),"ordinary exchange grants no consent");
            visit.Incident();
            chat.Playback(stale,12);
            Check(chat.Utterance!=stale && actor.stopCount==1 && !chat.ShowingCaption && !chat.ReservedForReply &&
                chat.Caption=="" && chat.Speaker=="" && chat.Status=="" && !visit.scene.Acknowledged,
                "prior notice, speech, callbacks and captions cancelled at transition");
            Check(chat.Dispatch(V.RequestConsent,visit.lead) && chat.HasConsent(0) && visit.scene.Acknowledged,
                "same question can immediately be asked again under new conditions");
            if (id==1) Check(!actor.last.Voiced && actor.last.gesture==ReplyGesture.Nod,
                "responsive person cannot speak during blockage");
            for (int slot=1;slot<3;slot++)
            {
                var listener=chat.Patient(slot);
                Check(chat.Dispatch(V.RequestConsent,listener),"other person answers request");
                Check(chat.HasConsent(slot)==!listener.Young,"only an adult answer can confirm permission");
                if(listener.Young) Check(!listener.actor.last.Voiced && listener.actor.last.gesture!=ReplyGesture.Nod,
                    "no confusing assent on a non-eligible young bystander");
            }
            Check(visit.scene.encounter.Step==0 && visit.scene.encounter.SelectedPatient<0 &&
                visit.scene.encounter.Mistakes==0,"permission does not award treatment or select patient");
            chat.TearDown();
        }
    }

    static void NeutralOptions()
    {
        foreach(int venue in Enumerable.Range(0,5))
        foreach(bool exam in new[]{false,true})
        foreach(int seed in Enumerable.Range(0,10))
        {
            var x=new Example(venue,seed,exam);
            var t=x.chat;
            foreach(bool started in new[]{false,true})
            {
                if(started) x.Incident();
                foreach(var actor in new[]{x.lead,t.Patient(1),t.Patient(2),x.helper,null})
                {
                    t.OpenControls(actor);
                    bool unaddressed=actor==null;
                    Check(t.ControlsOpen && t.RequestPage==unaddressed,"Opening page reveals room role");
                    Check(t.Choices.SequenceEqual(unaddressed?Exchange.Requests:Exchange.Questions),
                        "All addressed listeners need the same initial choices");
                    t.SwitchPage();
                    Check(t.RequestPage!=unaddressed,"Both command pages available");
                    t.CloseControls();
                    t.Frame(.016f);
                }
            }
            t.TearDown();
        }
    }

    static void Main()
    {
        NeutralOptions();
        ChangeOfState();
        CallerTiming();
        foreach(int scene in Enumerable.Range(0,5))
        foreach(bool cert in new[]{false,true})
        foreach(int seed in new[]{0,1,44,93,574,1207,-99})
        {
            var test=new Example(scene,seed,cert);
            var t=test.chat;
            int heard=0;
            t.Line+=(actor,anchor,line,direct)=>heard++;
            Check(!t.MicrophoneActive && t.Speech.count==0,"no automatic microphone");
            Check(!t.Dispatch(V.CallForHelp,test.helper),"request before onset");
            test.Incident();
            Physics.aim=test.lead.anchor;
            Check(t.Look()==test.lead && t.Dispatch(V.RequestConsent,test.lead),"prompt");
            Check(t.HasConsent(0) && !t.HasConsent(1) && test.scene.inspected==0,"consent bound");
            Check(test.scene.encounter.SelectedPatient<0 && test.scene.encounter.Step==0,"unscored conversation");
            Check(scene==1?heard==0 && test.lead.actor.last.gesture==ReplyGesture.Nod:heard==1,
                "voice response allowed");
            Physics.block=new();
            Check(t.Look()==null && !t.Dispatch(V.AskPain,test.lead),"solid occlusion");
            Physics.block=null;
            Check(t.Dispatch(V.CallForHelp,test.lead) && t.WaitingForCall &&
                test.bystander.Response.Duty==Duty.Call,"nearest available adult");
            Check(!t.Dispatch(V.CallForHelp,test.helper) && !test.scene.encounter.Has("call"),"wait for confirmation");
            test.scene.Suspended=true;
            t.Frame(3);
            Check(!test.scene.encounter.Has("call"),"suspend pending call");
            test.scene.Suspended=false;
            t.Frame(3);
            Check(!t.Dispatch(V.CallForHelp,null),"completed call cannot repeat");
            test.RequireOneCall();
            test.scene.Routine.Finish(test.bystander,true);
            test.tools.route=false;
            Check(!t.Dispatch(V.FetchKit,test.helper) && test.bystander.Response.Duty==Duty.None,"route failed");
            t.Frame(.6f);
            test.tools.route=true;
            Check(t.Dispatch(V.FetchKit,test.helper) && test.bystander.Response.Duty==Duty.CollectKit,"kit delivery");
            Check(!t.Dispatch(V.MeetResponders,test.helper),"helper busy");
            test.scene.Routine.Finish(test.bystander,false);
            t.Frame(.6f);
            Check(t.Dispatch(V.MeetResponders,test.helper),"meet responders");
            test.scene.Routine.Finish(test.bystander,true);
            Check(t.Dispatch(V.MakeSpace,test.helper),"clear space");
            t.TearDown();

            var second=new Example(scene,seed,cert);
            second.Incident();
            t=second.chat;
            second.helper.actor.Head.position=new(0,1.5f,24);
            Check(!t.Dispatch(V.CallForHelp,null),"far witness does not hear");
            second.Key(KeyCode.T);
            Check(t.ControlsOpen && t.dial.Open,"phone accessible without helper");
            second.Key(KeyCode.Alpha1);
            second.Key(KeyCode.Return);
            Check(t.dial.Wrong && !second.scene.encounter.Has("call"),"wrong number");
            second.Key(KeyCode.Alpha1+8);
            second.Key(KeyCode.Alpha1);
            second.Key(KeyCode.Alpha1);
            second.Key(KeyCode.Return);
            Check(t.dial.Page==PracticeDial.Mode.ShareLocation,"simulated dispatcher");
            second.Key(KeyCode.Return);
            Check(!t.ControlsOpen && t.WaitingForCall && !second.scene.encounter.Has("call"),"dispatch requests verified");
            t.Frame(3f);
            second.RequireOneCall();
            t.TearDown();

            var xr=new Example(scene,seed,cert);
            xr.Incident();
            t=xr.chat;
            VRInteractionManager.Active=true;
            var right=InputDevices.right;
            var left=InputDevices.left;
            Physics.aim=xr.helper.anchor;
            right.isValid=false;
            left.isValid=true;
            left.down=true;t.Frame(.01f);left.down=false;t.Frame(.11f);
            Check(t.ControlsOpen && !t.RequestPage && t.Speech.count==0,"Left-only tap opens options");
            left.down=true;t.Frame(.01f);left.down=false;t.Frame(.1f);
            Check(!t.ControlsOpen,"Left-only tap can close");
            foreach (int side in new[]{1,2})
            {
                var active=side==1?left:right;
                right.isValid=side==2;
                left.isValid=side==1;
                PracticeSession.instance.wristHand=side;
                t.Frame(.08f);
                Check(!t.ControlsOpen && t.Speech.count==0,"Glance used a control");
                active.down=true;t.Frame(.01f);
                active.down=false;t.Frame(.16f);
                Check(t.ControlsOpen && t.dial.Open && !t.WaitingForCall && t.dial.Display=="" &&
                    !xr.scene.encounter.Has("call"),"Wrist tap must only open the simulation keypad");
                t.CloseControls();
                active.down=true;t.Frame(.01f);t.Frame(.82f);
                active.down=false;t.Frame(.02f);
                Check(t.Speech.count==0 && !t.ControlsOpen,"Phone hold recorded voice or dialed");
                active.down=true;t.Frame(.03f);
                PracticeSession.instance.wristHand=0;
                t.Frame(.01f);
                active.down=false;t.Frame(.01f);
                Check(!t.ControlsOpen && t.Speech.count==0,"Lowered wrist opened a menu");
            }
            right.isValid=left.isValid=true;
            left.down=true;t.Frame(.01f);
            right.down=true;t.Frame(.03f);
            left.down=false;t.Frame(.10f);t.Frame(.60f);
            Check(t.ControlsOpen && t.Speech.count==0,"Other hand cannot turn a tap into speech");
            left.isValid=false;
            right.down=false;t.Frame(.03f);
            t.CloseControls();
            right.down=true;t.Frame(.01f);right.down=false;t.Frame(.11f);
            Check(t.ControlsOpen && !t.RequestPage && t.Speech.count==0,"short XR tap opens options");
            t.SwitchPage();
            int option=Array.IndexOf(t.Choices,V.WitnessAccount);
            Check(option>=0 && t.Pick(option) && !t.ControlsOpen,"manual witness account");
            xr.scene.Routine.Finish(xr.bystander,true);
            Physics.aim=xr.lead.anchor;
            right.down=true;t.Frame(.01f);t.Frame(.36f);
            Check(t.MicrophoneActive && !t.ControlsOpen,"held button starts voice");
            t.OpenControls(xr.lead);
            t.Speech.Inject("may I help");
            Check(!t.HasConsent(0) && !t.MicrophoneActive,"manual cancels pending result");
            right.down=false;t.Frame(.1f);
            t.CloseControls();
            right.down=true;t.Frame(.01f);t.Frame(.4f);
            Physics.aim=xr.helper.anchor;
            t.Speech.Inject("may I help");
            Check(!t.HasConsent(0),"changed target");
            right.down=false;t.Frame(.15f);right.down=true;t.Frame(.02f);t.Frame(.31f);
            right.isValid=false;t.Frame(.1f);
            Check(!t.MicrophoneActive,"tracking loss");
            xr.Key(KeyCode.C);
            Check(t.ControlsOpen,"Keyboard should remain available during tracking loss");
            t.CloseControls();
            right.isValid=true;
            t.Frame(.51f);
            Check(!t.MicrophoneActive && !t.ControlsOpen,"A held control across reconnection cannot start speech");
            right.down=false;t.Frame(.01f);
            foreach(bool unavailable in new[]{true,false})
            {
                PracticeSession.instance.voiceInput=!unavailable;
                t.Speech.denied=!unavailable;
                right.down=true; t.Frame(.01f); t.Frame(.42f);
                right.down=false;t.Frame(.05f);
                Check(t.ControlsOpen && !t.MicrophoneActive,"Unavailable speech leaves alternative controls open");
                t.CloseControls();
            }
            t.Speech.denied=false;
            right.down=true;t.Frame(.01f);t.Frame(.32f);
            t.CancelInput();
            t.Frame(.5f);t.Frame(.5f);
            Check(!t.MicrophoneActive && !t.ControlsOpen,"Holding through a focus change cannot restart input");
            right.down=false;t.Frame(.10f);
            VRInteractionManager.Active=false;
            Physics.aim=xr.lead.anchor;
            xr.Key(KeyCode.V);
            t.Speech.Inject("no please do not call nine one one");
            Check(!t.WaitingForCall,"negated request");
            xr.Key(KeyCode.V);
            t.Speech.Inject("May I help you?");
            Check(t.HasConsent(0),"spoken consent request");
            xr.Key(KeyCode.V);
            t.Speech.Inject("Someone please call nine one one");
            Check(t.WaitingForCall,"spoken errand");
            t.Frame(3f);
            xr.RequireOneCall();
            Check(!xr.scene.encounter.events.Any(e=>e.detail.Contains("Someone please") ||
                e.detail.Contains("no please")),"transcript was saved");
            t.TearDown();
        }
        Console.WriteLine("PASS "+assertions+" checks · 210 simulated visits, 100 conversation comparisons, 440 timed caller exchanges, keyboard, XR controls, text callbacks and caller interruption");
        RehearsalTraces();
    }
}
