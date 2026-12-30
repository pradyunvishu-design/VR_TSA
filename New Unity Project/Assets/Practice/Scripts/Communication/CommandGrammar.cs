using System;
using System.Collections.Generic;
using System.Text;

namespace First180.Practice
{
    public enum VoiceCommand
    {
        None, CallForHelp, FetchKit, MeetResponders, MakeSpace, WitnessAccount, CheckResponse,
        AskAllergies, AskMedication, AskPain, AskBreathing, Reassure, RequestConsent, VoiceCancel, AskChoking
    }

    /// <summary>One US English utterance, one intent. No audio, transcript storage, targeting or scoring.</summary>
    public static class CommandGrammar
    {
        const int MaxCharacters = 160;
        static readonly Dictionary<string, VoiceCommand> Commands = new Dictionary<string, VoiceCommand>(StringComparer.Ordinal);
        static readonly string[] Vocabulary;

        public static string Text(VoiceCommand command) => command switch
        {
            VoiceCommand.CallForHelp => "Call 911",
            VoiceCommand.FetchKit => "Bring the first aid kit",
            VoiceCommand.MeetResponders => "Meet the paramedics",
            VoiceCommand.MakeSpace => "Give us some space",
            VoiceCommand.WitnessAccount => "What happened?",
            VoiceCommand.CheckResponse => "Can you hear me?",
            VoiceCommand.AskAllergies => "Do you have any allergies?",
            VoiceCommand.AskMedication => "Do you take any medication?",
            VoiceCommand.AskPain => "Where does it hurt?",
            VoiceCommand.AskBreathing => "Can you breathe?",
            VoiceCommand.AskChoking => "Are you choking?",
            VoiceCommand.Reassure => "I'm here with you",
            VoiceCommand.RequestConsent => "May I help you?",
            VoiceCommand.VoiceCancel => "Cancel",
            _ => string.Empty
        };

        public static string[] Phrases() => (string[])Vocabulary.Clone();

        public static VoiceCommand Parse(string transcript)
        {
            string key = Normalize(transcript);
            return key.Length != 0 && Commands.TryGetValue(key, out var intent) ? intent : VoiceCommand.None;
        }

        static CommandGrammar()
        {
            // Enumerate courtesy forms up front so the Windows keyword list and text parser agree.
            var vocabulary = new List<string>();
            void Add(VoiceCommand intent, params string[] lines)
            {
                foreach (var line in lines)
                {
                    string key = Normalize(line);
                    if (key.Length == 0) throw new InvalidOperationException("Invalid built-in voice phrase.");
                    if (Commands.TryGetValue(key, out var existing))
                    {
                        if (intent != existing) throw new InvalidOperationException("Ambiguous built-in voice phrase.");
                        continue;
                    }
                    Commands.Add(key, intent);
                    vocabulary.Add(key);
                }
            }

            void Request(VoiceCommand intent, params string[] lines)
            {
                foreach (var line in lines)
                    Add(intent, line, "please " + line, line + " please", "can you " + line,
                        "could you " + line, "can you please " + line, "could you please " + line,
                        "would you " + line);
            }

            foreach (VoiceCommand command in Enum.GetValues(typeof(VoiceCommand)))
                if (command != VoiceCommand.None) Add(command, Text(command));

            foreach (var number in new[] { "911", "nine one one", "nine eleven" })
            {
                string call = "call " + number;
                Request(VoiceCommand.CallForHelp, call, "dial " + number);
                foreach (var who in new[] { "you", "you there", "someone", "somebody" })
                    Add(VoiceCommand.CallForHelp, who + " " + call, who + " please " + call);
                Add(VoiceCommand.CallForHelp, call + " now", call + " right now", call + " immediately",
                    "please " + call + " now", "can you " + call + " for me", "please can you " + call,
                    "go " + call, "hey " + call, "hey you " + call, "you " + call + " now",
                    "can you " + call + " now", "can someone " + call, "can somebody " + call,
                    "someone " + call + " now", "somebody " + call + " now", "please " + call + " right now");
            }
            Request(VoiceCommand.CallForHelp, "call an ambulance", "call emergency services",
                "call for help", "call EMS", "get an ambulance", "call for an ambulance");
            Add(VoiceCommand.CallForHelp, "call an ambulance now", "somebody call an ambulance",
                "someone please call an ambulance", "someone call an ambulance", "send for an ambulance",
                "get medical help", "please get medical help", "call the paramedics");

            Request(VoiceCommand.FetchKit, "get the first aid kit", "bring the first aid kit",
                "bring me the first aid kit", "bring me a first aid kit", "get me the first aid kit",
                "get a first aid kit", "bring a first aid kit",
                "get the kit", "bring the kit", "fetch the kit", "grab the first aid kit",
                "get the medical kit", "bring the medical kit", "fetch the first aid kit");
            Add(VoiceCommand.FetchKit, "go get the first aid kit", "go get the kit", "bring me the kit",
                "get me a first aid kit", "please get me a first aid kit", "get the emergency kit",
                "bring the emergency kit", "get the bleeding control kit", "bring the trauma kit",
                "someone get the first aid kit", "someone please get the first aid kit");

            Request(VoiceCommand.MeetResponders, "meet the paramedics", "meet the ambulance",
                "meet the responders", "meet the first responders", "meet EMS",
                "guide the paramedics here", "meet the paramedics at the entrance");
            Add(VoiceCommand.MeetResponders, "go meet the ambulance", "go meet the paramedics",
                "go meet EMS", "meet the ambulance outside", "meet EMS outside",
                "meet the ambulance at the entrance", "meet the responders at the entrance",
                "meet the paramedics at the door", "meet the ambulance at the door", "meet EMS at the door",
                "meet the paramedics outside", "go meet the paramedics at the entrance",
                "meet EMS at the entrance", "show the paramedics where we are",
                "direct the responders here", "guide the ambulance here", "guide EMS here");

            Request(VoiceCommand.MakeSpace, "give us some space", "give them some space", "make space",
                "make room", "step back", "stand back", "give us some room", "clear the way",
                "give us space", "give them space", "move back", "make some space");
            Add(VoiceCommand.MakeSpace, "everyone step back", "everyone please step back", "everyone stand back",
                "everyone please stand back", "everyone give us some space", "clear some space",
                "clear a path", "make a path", "give them some room", "give them room", "give us room");

            Add(VoiceCommand.WitnessAccount, "what happened here", "what happened to them", "what did you see",
                "what did you hear", "what did you notice", "tell me what happened", "please tell me what happened",
                "can you tell me what happened", "could you tell me what happened", "did you see what happened",
                "do you know what happened", "can you describe what happened", "tell me what you saw",
                "can you tell me what you saw", "did you see anything", "when did this happen",
                "what did you witness", "what did you see happen", "did you see what happened here");
            Add(VoiceCommand.CheckResponse, "are you okay", "are you ok", "are you all right", "are you alright",
                "hey are you okay", "hey can you hear me", "are you with me", "are you awake", "can you respond",
                "can you speak", "can you talk", "can you nod", "can you tell me your name", "what is your name",
                "what's your name", "can you say something");
            Add(VoiceCommand.AskAllergies, "any allergies", "do you have allergies", "do you have any known allergies",
                "are you allergic to anything", "what are you allergic to", "do you have any food allergies",
                "is there anything you're allergic to", "is there anything you are allergic to");
            Add(VoiceCommand.AskMedication, "any medications", "any medication", "do you take any medications",
                "do you take any medicine", "are you on any medication", "are you on any medications",
                "do you have any medication", "do you have any medicine", "do you have any medications",
                "do you have medication with you", "do you have any medication with you",
                "do you have your medication", "do you carry any medication", "what medications do you take",
                "what medicine do you take", "do you have any meds", "are you taking any medications",
                "what medications are you taking", "do you have your medicine", "do you take any meds",
                "do you take medication", "do you have medication", "do you have any medication on you");
            Add(VoiceCommand.AskPain, "are you in pain", "are you hurt", "does anything hurt",
                "where are you hurt", "where do you hurt", "does it hurt", "what hurts",
                "what's hurting", "where is the pain", "can you show me where it hurts",
                "can you point to where it hurts", "how much pain are you in", "how bad is the pain");
            Add(VoiceCommand.AskBreathing, "are you breathing", "are you breathing okay",
                "can you breathe normally", "are you having trouble breathing", "is it hard to breathe",
                "are you short of breath", "can you breathe okay", "are you able to breathe",
                "how is your breathing", "how's your breathing", "are you having difficulty breathing",
                "are you having any trouble breathing", "are you having a hard time breathing");
            Add(VoiceCommand.AskChoking, "are you choking on something", "did something get stuck",
                "is there something stuck in your throat");
            Add(VoiceCommand.Reassure, "i am here with you", "i'm right here", "i am right here",
                "i'm here to help", "i am here to help", "i'm here to help you", "i am here to help you",
                "i'll stay with you", "i will stay with you", "i'm going to stay with you",
                "i am going to stay with you", "i'm staying with you", "i am staying with you",
                "i'm right here with you", "i am right here with you", "i'm here for you", "i am here for you");
            Add(VoiceCommand.RequestConsent, "may i help", "can i help", "can i help you", "may i assist you",
                "can i assist you", "can i give you first aid", "may i give you first aid",
                "do you want me to help", "would you like me to help", "is it okay if i help",
                "is it ok if i help", "is it okay if i help you", "do i have your permission to help",
                "do i have your consent to help", "may i check on you", "can i check on you");
            Add(VoiceCommand.VoiceCancel, "cancel that", "cancel command", "cancel voice command",
                "never mind", "nevermind", "stop listening", "scratch that");
            Vocabulary = vocabulary.ToArray();
        }

        static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > MaxCharacters) return string.Empty;
            // Remove only final speech punctuation. Never extract a command from a longer sentence.
            int end = text.Length;
            while (end > 0 && (char.IsWhiteSpace(text[end - 1]) || ".!?".IndexOf(text[end - 1]) >= 0)) end--;
            var message = new StringBuilder(end + 2);
            message.Append(' ');
            bool space = false;
            for (int i = 0; i < end; i++)
            {
                char c = text[i];
                if (c == ',')
                {
                    // A recognized pause after an address is fine. Never merge a comma-separated number.
                    int next = i + 1;
                    while (next < end && char.IsWhiteSpace(text[next])) next++;
                    if (message.Length == 1 || (next < end && char.IsDigit(text[next]))) return string.Empty;
                    c = ' ';
                }
                if (c == ' ' || c == '\t' || c == '\u00a0')
                {
                    space = message.Length > 1;
                    continue;
                }
                if (c == '\u2010' || c == '\u2011') c = '-';
                if (c >= 'A' && c <= 'Z') c = (char)(c + ('a' - 'A'));
                if (c == '\u2019') c = '\'';
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '\'' && c != '.' && c != '-')
                    return string.Empty;
                if (space) message.Append(' ');
                space = false;
                message.Append(c);
            }
            // Delimit replacements on both sides. A time, a date or a longer phone number is not 911.
            return message.Append(' ').ToString()
                .Replace(" 9-1-1 ", " 911 ").Replace(" nine-one-one ", " nine one one ")
                .Replace(" first-aid ", " first aid ").Replace(" e.m.s ", " ems ").Replace(" e.m.s. ", " ems ")
                .Replace(" o.k ", " ok ").Replace(" o.k. ", " ok ")
                .Replace(" 9 1 1 ", " 911 ").Replace(" 9 11 ", " 911 ")
                .Replace(" 9 one one ", " 911 ").Replace(" nine 1 1 ", " 911 ")
                .Replace(" nine 11 ", " 911 ").Replace(" e m s ", " ems ").Trim();
        }
    }
}
