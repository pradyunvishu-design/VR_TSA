using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using First180.Practice;

static partial class PulseTests
{
    static void Conversations()
    {
        var keypad=new PracticeDial();
        Check(!keypad.Start(false,false) && !keypad.Start(true,true),"No unsolicited dial");
        for (int n=0;n<1000;n++)
        {
            Check(keypad.Start(true,false) && !keypad.Confirm(true,false),"Need a valid number");
            foreach(char c in n.ToString("000")) Check(keypad.Key(c-'0'),"Digit rejected");
            Check(!keypad.Key(4) && keypad.Dial()==(n==911),"Only the practice number works");
            Check(keypad.Confirm(true,false)==(n==911) && !keypad.Confirm(true,false),"Only confirm once");
            keypad.Close();
            Check(keypad.Display=="" && !keypad.Open,"Number retained");
        }
        var vocabulary=Exchange.Questions.Concat(Exchange.Requests).ToArray();
        Check(vocabulary.Distinct().Count()==13,"Every dialogue intent has one control");
        var takes=new Dictionary<string,string>();
        void Inspect(Reply r)
        {
            if (!r.Valid) return;
            Check(r.Seconds>=1.8f && r.Seconds<=6f,"Reading time");
            Check(!Regex.IsMatch(r.text,@"(?i)anaphylaxis|choking|airway|tourniquet|inject it|frostbite|shock|bleeding control|amputation|you must|diagnosis"),
                "A dialogue line revealed a diagnosis or next action");
            if (!r.Voiced) { Check(string.IsNullOrEmpty(r.key),"Unvoiced recording requested"); return; }
            Check(Regex.IsMatch(r.key,"^[a-z_]+$"),"Invalid audio cue name");
            if (takes.TryGetValue(r.key,out var prior)) Check(prior==r.text,"One ID resolves to two different recordings");
            takes[r.key]=r.text;
        }
        foreach(var command in vocabulary)
        {
            Check(Exchange.IsRequest(command)!=Exchange.IsConversation(command),"Intent must have exactly one dispatch");
            if (Exchange.IsRequest(command))
            {
                var task=Exchange.Duty(command);
                Inspect(Exchange.Accepted(task,true)); Inspect(Exchange.Accepted(task,false));
                Inspect(Exchange.Finished(task,true)); Inspect(Exchange.Finished(task,false));
                Check(!Exchange.Patient(command,0,PatientStage.Struggling,true).Valid,"A patient received an errand");
                continue;
            }
            foreach(var alternate in new[]{true,false})
            {
                Inspect(Exchange.Secondary(command,alternate));
                for(int venue=0;venue<5;venue++)
                {
                    foreach(var sight in new[]{true,false})
                    foreach(var sound in new[]{true,false})
                    {
                        var r=Exchange.Witness(command,venue,sight,sound,alternate);
                        Check(r.Valid,"No witness response");
                        Inspect(r);
                        if(command==VoiceCommand.WitnessAccount && !sight)
                            Check(r.key==(sound?"heard":"missed"),"Witness invented a view");
                    }
                    foreach(PatientStage stage in Enum.GetValues(typeof(PatientStage)))
                    {
                        bool maySpeak=venue!=1 || stage==PatientStage.Ordinary ||
                            stage==PatientStage.Responding || stage==PatientStage.Holding;
                        var r=Exchange.Patient(command,venue,stage,maySpeak);
                        Check(r.Valid,"Patient reply missing");
                        Inspect(r);
                        if (!maySpeak || stage==PatientStage.Critical || stage==PatientStage.Escalated)
                            Check(!r.Voiced,"Dialogue played through an obstruction, severe distress or no response");
                        if (venue==1 && !maySpeak && stage!=PatientStage.Escalated &&
                            (command==VoiceCommand.RequestConsent || command==VoiceCommand.AskChoking))
                            Check(r.gesture==ReplyGesture.Nod,"Missing affirmative gesture");
                    }
                }
            }
        }
        foreach(DeviceReport place in Enum.GetValues(typeof(DeviceReport)))
        {
            var history=Exchange.Patient(VoiceCommand.AskMedication,0,PatientStage.Struggling,true,place);
            Inspect(history);
            Check(history.text.Contains("pouch")==(place==DeviceReport.InPouch),"Stale medication location");
        }
        Inspect(Exchange.Decline(true,false)); Inspect(Exchange.Decline(false,true)); Inspect(Exchange.Decline(false,false));
        Check(!Exchange.Patient(VoiceCommand.VoiceCancel,1,PatientStage.Ordinary,true).Valid,"Cancelled");
        foreach(int hz in new[]{15,30,60,72,90,120,144})
        foreach(int seed in new[]{int.MinValue,0,1,4,10,int.MaxValue})
        {
            var call=new CallConfirmation();
            Check(!call.Start(true,seed) && call.Start(false,seed) && !call.Start(false,seed),"Double dispatch");
            float start=call.Remaining;
            Check(call.Pending && start>=1.4f && start<=2.41f,"Confirmation delay");
            Check(!call.Step(5,true,false,true) && !call.Step(float.NaN,true,false,false) &&
                call.Remaining==start,"Paused or invalid clock advanced");
            int connected=0;
            for(int tick=0;tick<hz*4;tick++)
                if (call.Step(1f/hz,true,false,false)) connected++;
            Check(connected==1 && call.Connected && !call.Pending && !call.Start(false,seed),"One callback");
            call=new CallConfirmation();
            Check(call.Start(false,seed) && !call.Step(3,false,false,false) && !call.Pending,"Interrupted call");
            Check(call.Start(false,seed) && !call.Step(3,true,true,false) && !call.Pending,"Own phone wins");
        }
        Console.WriteLine("PASS "+takes.Count+" unique dialogue stems, witnessed events, gesture replies and concurrent calls");
    }
}
