using System;

namespace First180.Practice
{
    // The dialogue resource key identifies a recording, never raw speech from the player.
    internal enum ReplyGesture { Talk, Nod, Shake, Look, Still }
    internal readonly struct Reply
    {
        public readonly string key, text;
        public readonly ReplyGesture gesture;
        internal Reply(string key, string text, ReplyGesture gesture=ReplyGesture.Talk)
        {
            this.key=key;
            this.text=text;
            this.gesture=gesture;
        }
        public bool Valid => !string.IsNullOrWhiteSpace(text);
        public bool Voiced => Valid && gesture==ReplyGesture.Talk && !string.IsNullOrWhiteSpace(key);
        public float Seconds => Valid ? Math.Min(6f, Math.Max(1.8f,.85f+text.Length*.059f)) : 0;
        public static Reply Observe(string caption,ReplyGesture gesture=ReplyGesture.Look) =>
            new Reply("",caption,gesture);
    }

    internal enum DeviceReport { Unknown, InPouch, InHand, Used }

    internal static class Exchange
    {
        // Stable order on the wrist and in desktop controls, even when one command is unavailable.
        // The choice list is identical for every location and condition.
        public static readonly VoiceCommand[] Requests={
            VoiceCommand.CallForHelp,VoiceCommand.FetchKit,VoiceCommand.MeetResponders,VoiceCommand.MakeSpace,
            VoiceCommand.WitnessAccount,VoiceCommand.Reassure
        };
        public static readonly VoiceCommand[] Questions={
            VoiceCommand.CheckResponse,VoiceCommand.RequestConsent,VoiceCommand.AskBreathing,
            VoiceCommand.AskChoking,VoiceCommand.AskPain,VoiceCommand.AskAllergies,VoiceCommand.AskMedication
        };
        public static WitnessDuty Duty(VoiceCommand intent) => intent switch
        {
            VoiceCommand.CallForHelp=>WitnessDuty.Call,
            VoiceCommand.FetchKit=>WitnessDuty.CollectKit,
            VoiceCommand.MakeSpace=>WitnessDuty.ClearSpace,
            VoiceCommand.MeetResponders=>WitnessDuty.MeetResponders,
            _=>WitnessDuty.None
        };
        public static bool IsRequest(VoiceCommand intent) => Duty(intent)!=WitnessDuty.None;
        public static bool IsConversation(VoiceCommand intent) =>
            Array.IndexOf(Questions,intent)>=0 || intent is VoiceCommand.WitnessAccount or VoiceCommand.Reassure;
        public static Reply Accepted(WitnessDuty duty,bool alternate) => duty switch
        {
            WitnessDuty.Call=>alternate?new Reply("dialing_b","Got it. I'm calling now."):
                new Reply("dialing_a","I'll call nine one one."),
            WitnessDuty.CollectKit=>alternate?new Reply("fetch_b","I know where it is. Be right back."):
                new Reply("fetch_a","I'll bring it over."),
            WitnessDuty.MeetResponders=>new Reply("meet","I'll show them the way in."),
            WitnessDuty.ClearSpace=>new Reply("space","Okay. Let's give them room."),
            _=>default
        };
        public static Reply Finished(WitnessDuty duty,bool success) => duty switch
        {
            WitnessDuty.Call=>success?new Reply("called","I've got the dispatcher. They have our location."):
                new Reply("call_failed","I couldn't get through."),
            WitnessDuty.CollectKit=>success?new Reply("brought","Here's the kit."):
                new Reply("fetch_failed","I couldn't get the kit over here."),
            WitnessDuty.MeetResponders when !success=>new Reply("no_route","I can't get through that way."),
            WitnessDuty.ClearSpace when !success=>new Reply("space_failed","I can't move back any farther."),
            _=>default
        };
        public static Reply Decline(bool busy,bool route) => busy ?
            new Reply("busy","Hang on. I'm still working on that.") : route ?
            new Reply("no_route","I can't get through that way.") :
            new Reply("cant_help","Sorry. I can't do that right now.");

        public static Reply Account(int venue,bool saw,bool heard,bool alternate)
        {
            if ((uint)venue>=5) return default;
            if (!saw)
                return heard?new Reply("heard","I heard something, but I didn't see it happen."):
                    new Reply("missed","I just got here. I didn't see what happened.");
            return venue switch
            {
                0=>alternate?new Reply("coffee_saw_b","One minute they were fine. Then they started struggling for breath."):
                    new Reply("coffee_saw_a","I saw their face start to swell."),
                1=>alternate?new Reply("hall_saw_b","They were eating and then they went completely quiet."):
                    new Reply("hall_saw_a","They reached up to their neck. I couldn't hear them cough."),
                2=>alternate?new Reply("road_saw_b","I saw them grab their arm by the parcels."):
                    new Reply("road_saw_a","It was quick. There was blood on their sleeve."),
                3=>alternate?new Reply("shop_saw_b","I saw them pull away right as the equipment stopped."):
                    new Reply("shop_saw_a","They grabbed their arm. There was blood on the cloth."),
                _=>alternate?new Reply("ridge_saw_b","They were trying to move their fingers. They looked so pale."):
                    new Reply("ridge_saw_a","They took off a glove to look at their hand.")
            };
        }

        public static Reply Witness(VoiceCommand intent,int venue,bool saw,bool heard,bool alternate)
        {
            if (!IsConversation(intent)) return default;
            return intent switch
            {
                VoiceCommand.WitnessAccount=>Account(venue,saw,heard,alternate),
                VoiceCommand.Reassure=>new Reply("thanks","Thanks for being here."),
                VoiceCommand.AskAllergies or VoiceCommand.AskMedication=>new Reply("unsure","I wouldn't know."),
                _=>new Reply("okay","I'm okay.")
            };
        }

        public static Reply Secondary(VoiceCommand intent,bool minor)
        {
            if (!IsConversation(intent)) return default;
            return intent switch
            {
                VoiceCommand.RequestConsent=>new Reply("yes_check","Sure, you can check."),
                VoiceCommand.AskChoking=>new Reply("no","No."),
                VoiceCommand.AskBreathing=>new Reply("breathing_fine","I'm breathing fine."),
                VoiceCommand.AskAllergies or VoiceCommand.AskMedication=>new Reply("no_history","Nothing I know of."),
                VoiceCommand.CheckResponse=>new Reply("hear","I can hear you."),
                VoiceCommand.Reassure=>new Reply("thanks","Thanks for being here."),
                _=>minor ? new Reply("scrape","I scraped my hand. It's just a little cut."):
                    new Reply("shaken","You startled me. I'm all right.")
            };
        }

        public static Reply Patient(VoiceCommand intent,int venue,PatientStage stage,bool speaks,
            DeviceReport medication=DeviceReport.Unknown)
        {
            if (!IsConversation(intent) || (uint)venue>=5) return default;
            if (stage==PatientStage.Escalated)
                return Reply.Observe("No response.",ReplyGesture.Still);
            if (stage==PatientStage.Ordinary) return new Reply("okay","I'm okay.");
            if (!speaks)
                return intent switch
                {
                    VoiceCommand.AskChoking or VoiceCommand.CheckResponse or VoiceCommand.RequestConsent=>
                        Reply.Observe("They nod. No words come out.",ReplyGesture.Nod),
                    _=>Reply.Observe("They look at you but cannot speak.")
                };
            if (stage==PatientStage.Critical)
                return intent==VoiceCommand.RequestConsent || intent==VoiceCommand.CheckResponse ?
                    Reply.Observe("They give a faint nod.",ReplyGesture.Nod):
                    Reply.Observe("They struggle to answer.");
            bool recovering=stage==PatientStage.Holding;
            switch(intent)
            {
                case VoiceCommand.RequestConsent:
                    return new Reply("yes_help","Yes. Please.");
                case VoiceCommand.CheckResponse:
                    return venue==0 && !recovering ? new Reply("short_yes","Yes.") :
                        new Reply("hear","I can hear you.");
                case VoiceCommand.AskAllergies:
                    return venue==0?new Reply("nuts","Tree nuts.") : new Reply("no_history","Nothing I know of.");
                case VoiceCommand.AskMedication:
                    if (venue!=0) return new Reply("no_history","Nothing I know of.");
                    return medication switch
                    {
                        DeviceReport.InPouch=>new Reply("medication","My injector. In my pouch."),
                        DeviceReport.InHand=>new Reply("in_hand","That's mine."),
                        DeviceReport.Used=>new Reply("used","That was my injector."),
                        _=>new Reply("injector","I carry an injector.")
                    };
                case VoiceCommand.AskChoking:
                    return venue==1?new Reply("clear","I can talk now."):
                        Reply.Observe("They shake their head.",ReplyGesture.Shake);
                case VoiceCommand.AskBreathing:
                    if (venue==0) return recovering ? new Reply("easier","It's getting easier.") :
                        new Reply("air","It's hard to breathe.");
                    if (venue==1) return new Reply("clear","I can talk now.");
                    if (venue==4) return new Reply("breathing_fine","I'm breathing fine.");
                    return recovering?new Reply("hear_breath","I can breathe.") :
                        new Reply("shallow","I'm breathing fast.");
                case VoiceCommand.Reassure:
                    return recovering ? new Reply("thanks","Thanks for being here."):
                        Reply.Observe("They acknowledge you.", ReplyGesture.Nod);
                case VoiceCommand.WitnessAccount:
                case VoiceCommand.AskPain:
                    return venue switch
                    {
                        0=>recovering?new Reply("lips","My lips are still sore."):new Reply("tight","My throat feels tight."),
                        1=>new Reply("sore","My throat hurts."),
                        2=>new Reply("arm_pain","My arm. It really hurts."),
                        3=>new Reply("forearm","My arm... I can't look."),
                        _=>new Reply("numb","I can't feel my fingers.")
                    };
                default:return default;
            }
        }
    }

    // An accepted request begins a simulated call. Credit only follows connection. If the
    // learner's own phone connects first, a witness can finish without adding a second call.
    internal sealed class CallConfirmation
    {
        public bool Pending {get; private set;}
        public bool Connected {get; private set;}
        public float Remaining {get; private set;}
        public bool Start(bool alreadyCalled,int seed)
        {
            if (alreadyCalled || Pending || Connected) return false;
            Remaining=1.4f+(uint)seed%11*.1f;
            Pending=true;
            return true;
        }
        public bool Step(float dt,bool helperIsCalling,bool alreadyCalled,bool suspended)
        {
            if (alreadyCalled || !helperIsCalling) { Pending=false; Remaining=0; return false; }
            if (!Pending || suspended || !(dt>0) || !float.IsFinite(dt)) return false;
            Remaining=Math.Max(0,Remaining-dt);
            if (Remaining>.00001f) return false;
            Connected=true;
            Pending=false;
            return true;
        }
    }
}
