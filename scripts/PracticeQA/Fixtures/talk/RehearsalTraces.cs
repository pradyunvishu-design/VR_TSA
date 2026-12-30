using System;
using System.Linq;
using First180.Practice;
using UnityEngine;
using UnityEngine.XR;

static partial class ExchangeTraces
{
    // RecordingRun.Parts in playback order, excluding gallery, room previews and review.
    // The care fixture tests the actual director cues but substitutes its own RoomTalk.
    // This fixture does the converse. It uses the real RoomTalk, keypad and call timer,
    // with synthetic actors, input and line of sight. No device or microphone is opened.
    static void RehearsalTraces()
    {
        int before=assertions, visits=0;
        var cases=new (int venue,int seed,bool assessed)[]
        {
            (0,180,true), (2,1847,true), (3,180,true), (4,180,true), (0,41,false), (1,655,true)
        };
        foreach(var (venue,seed,assessed) in cases)
        foreach(int hz in new[]{15,24,30,60,72,90,120})
        {
            try { RehearsalAt(venue,seed,assessed,hz); }
            catch(Exception failure)
            {
                throw new Exception($"Rehearsal venue {venue}, seed {seed}, {hz} Hz",failure);
            }
            ++visits;
        }
        Check(visits==42,"all six recorded cases at seven update rates");
        Console.WriteLine($"PASS {visits} scripted conversations · {assertions-before} checks on consent, captions, keypad, pending calls and live input isolation");
    }

    static void RehearsalAt(int venue,int seed,bool assessed,int hz)
    {
        PracticeInput.key=null;
        var visit=new Example(venue,seed,assessed,scripted:true);
        var chat=visit.chat;
        var run=visit.scene.encounter;
        float dt=1f/hz;
        float keyTime=assessed?.22f:.45f;
        int utterances=0;
        chat.Line+=(actor,anchor,line,direct)=>++utterances;

        // A key is both held and reasserted as a down edge on every synthetic frame.
        // The input block must not block the normal caption and call update path.
        void Hold(float seconds,KeyCode? key)
        {
            PracticeInput.key=key;
            bool open=chat.ControlsOpen;
            var page=chat.dial.Page;
            string digits=chat.dial.Display;
            for(float elapsed=0;elapsed+.00001f<seconds;elapsed+=dt)
            {
                chat.Frame(dt);
                if (visit.scene.EmergencyActive) visit.scene.Primary.Advance(dt);
                Check(!chat.MicrophoneActive && chat.Speech.count==0,"scripted input started voice");
                Check(chat.ControlsOpen==open && chat.dial.Page==page &&
                    chat.dial.Display==digits && !chat.dial.Wrong,"live key altered scripted controls");
            }
            PracticeInput.key=null;
        }

        try
        {
            Check(!PracticeSession.instance.testMode && PracticeSession.instance.voiceInput &&
                !chat.Speech.denied,"scripted controls must work with live input available");
            Hold(.40f,KeyCode.V);
            Check(!chat.BusyAtArrival,"held voice key blocked onset");
            visit.Incident();

            // RecordingSequence.Flow through Ask. Simulate only the surrounding care
            // decisions here. Consent and the call must come through RoomTalk itself.
            Hold(assessed?.72f:1.9f,KeyCode.C);
            Hold(.37f,KeyCode.T);
            Hold(.37f,KeyCode.V);
            Hold(.12f,null);
            Hold(assessed?.83f:1.82f,KeyCode.T);
            Check(!chat.ControlsOpen && !chat.HasConsent(0) && !chat.WaitingForCall,"live input before consent");
            Check(run.ChoosePatient(0,visit.scene.elapsed),"choose the simulated patient");
            Hold(assessed?.57f:1.28f,KeyCode.C);
            Check(run.Diagnose(venue,visit.scene.elapsed),"identify the simulated case");
            Hold(assessed?.52f:1.08f,KeyCode.T);

            var lead=chat.Patient(0);
            Check(lead!=null && chat.Within(lead,3.2f),"addressed adult within range");
            chat.OpenControls(lead);
            Check(chat.Pick(Array.IndexOf(chat.Choices,VoiceCommand.RequestConsent)) &&
                !chat.ControlsOpen && chat.HasConsent(0) && !chat.HasConsent(1) && !chat.HasConsent(2),
                "same-frame scripted request and consent belong to the selected person");
            Check(chat.CaptionsVisible && chat.Speaker==lead.name && !string.IsNullOrWhiteSpace(chat.Caption) &&
                chat.Caption==lead.actor.last.text,"caption text and speaker available before playback");
            Check(venue==1 ? utterances==0 && lead.actor.last.gesture==ReplyGesture.Nod :
                utterances==1 && lead.actor.last.Voiced,"blocked airway gives a silent nod");
            Hold(assessed?.85f:1.96f,KeyCode.V);
            Hold(1.34f,KeyCode.C);
            Check(!run.Has("safety") && run.Perform("safety",visit.scene.elapsed),"separate assessment step");

            chat.OpenPhone();
            Check(chat.ControlsOpen && chat.dial.Page==PracticeDial.Mode.Keypad &&
                chat.dial.Display=="" && !string.IsNullOrWhiteSpace(chat.DialLabel),"empty practice keypad");
            Hold(assessed?.25f:.62f,KeyCode.Alpha1);
            string number="";
            foreach(int digit in new[]{9,1,1})
            {
                chat.Keypad(digit);
                number+=digit;
                Check(chat.DialLabel==number && !chat.WaitingForCall,"scripted digits available to display");
                Hold(keyTime,KeyCode.Backspace);
            }
            chat.Keypad(11);
            Check(chat.dial.Page==PracticeDial.Mode.ShareLocation && !chat.WaitingForCall &&
                !run.Has("call"),"location confirmation required");
            Hold(keyTime,KeyCode.Return);
            chat.Keypad(11);
            string pending=chat.Status;
            Check(!chat.ControlsOpen && !chat.dial.Open && chat.WaitingForCall &&
                !run.Has("call") && !string.IsNullOrWhiteSpace(pending),"connecting notice, no early credit");
            Hold(keyTime,KeyCode.T);
            Check(chat.WaitingForCall && !run.Has("call"),"a live phone key cannot complete the pending call");
            for(int frame=0;frame<3*hz && !run.Has("call");++frame) Hold(dt,KeyCode.V);
            Check(!chat.WaitingForCall && !chat.OwnsInput && !string.IsNullOrWhiteSpace(chat.Status) &&
                chat.Status!=pending,"connection notice replaces pending notice and hands are free");
            Check(run.events.Count(e=>e.action=="personal_call" && e.detail.Contains(visit.scene.Definition.location))==1,
                "one simulated location report");
            Hold(assessed?.13f:.68f,KeyCode.T);
            visit.RequireOneCall();

            // Stress the component alone during input handoff. In the real player
            // the director cancels a desktop take if a headset takes control.
            VRInteractionManager.Active=true;
            InputDevices.left.isValid=true;
            InputDevices.left.down=InputDevices.right.down=true;
            Hold(.50f,null);
            InputDevices.left.down=InputDevices.right.down=false;
            Hold(.10f,null);
            Check(!chat.BusyAtArrival && !chat.ControlsOpen,"controller handoff leaked into scripted input");
            Hold(3.3f,null);
            Check(chat.Status=="" && !chat.ShowingCaption,"no stale consent caption or phone status");
            visit.RequireOneCall();
        }
        finally
        {
            PracticeInput.key=null;
            VRInteractionManager.Active=false;
            InputDevices.left.down=InputDevices.right.down=InputDevices.left.isValid=false;
            chat.TearDown();
        }
    }
}
