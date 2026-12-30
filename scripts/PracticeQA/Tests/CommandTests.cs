using System;
using System.Globalization;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void Commands()
    {
        void Expect(VoiceCommand expected, params string[] examples)
        {
            foreach (var example in examples)
                Check(CommandGrammar.Parse(example) == expected, $"Unexpected intent for the synthetic phrase [{example}]");
        }

        Expect(VoiceCommand.CallForHelp, "Call 911!", "Can you call nine one one?", "dial 9-1-1", "call 9 1 1",
            "Please, call nine-one-one!", "CALL 9‑1‑1", "call 9 11", "call nine 11", "call nine 1 1",
            "someone call 911", "somebody please call nine one one", "call 9 one one", "call nine eleven",
            "CALL AN AMBULANCE!", "You there, call 911.", "Call the paramedics", "Call E M S",
            "please call emergency services", "call EMS", "could you please dial 911", "call for help",
            "Can someone call 911?", "someone call nine one one now", "can you call 911 now", "call E.M.S.");
        Expect(VoiceCommand.FetchKit, "FETCH THE KIT.", "get a first-aid kit", "Could you bring the first aid kit?",
            "bring me the first-aid kit please", "Go get the kit!", "grab the first aid kit",
            "Can you bring me a first aid kit?", "Get me the first aid kit", "could you please get the medical kit",
            "Get the bleeding control kit", "Can you get the kit?");
        Expect(VoiceCommand.MeetResponders, "Meet the ambulance", "meet the first responders", "go meet the paramedics",
            "Guide EMS here", "meet E.M.S. at the entrance", "meet the paramedics at the door",
            "Can you please meet the paramedics at the entrance?", "Show the paramedics where we are");
        Expect(VoiceCommand.MakeSpace, "make space", "Give them room", "everyone, please stand back",
            "Can you step back?", "give us some room", "Give them space", "Please give us space.",
            "Move back please", "Could you make some space?", "clear a path");
        Expect(VoiceCommand.WitnessAccount, "What happened here?", "Did you see what happened?", "What did you see?",
            "Can you tell me what happened?", "What did you hear?", "Tell me what you saw", "what did you witness?");
        Expect(VoiceCommand.CheckResponse, "can you respond?", "Are you OK?", "Are you alright?", "Are you all right?",
            "Are you okay?", "Can you talk?", "can you nod", "what’s your name?", "Hey, can you hear me?",
            "Can you tell me your name?", "are you awake", "are you with me?");
        Expect(VoiceCommand.AskAllergies, "ANY ALLERGIES?", "Are you allergic to anything?", "Do you have allergies?",
            "Is there anything you’re allergic to?", "do you have any known allergies");
        Expect(VoiceCommand.AskMedication, "Do you have your medication?", "Do you take any medications?",
            "Do you have any medicine?", "What medications are you taking?", "Do you have your medicine?",
            "Are you on any medication?", "Do you take any meds?", "Do you have medication with you?");
        Expect(VoiceCommand.AskPain, "Does it hurt?", "what hurts", "Are you in pain?", "Are you hurt?",
            "What’s hurting?", "Can you show me where it hurts?", "Where do you hurt?");
        Expect(VoiceCommand.AskBreathing, "Can you breathe?", "Are you breathing okay?", "Can you breathe normally?",
            "Are you having trouble breathing?", "How’s your breathing?", "Are you short of breath?",
            "Is it hard to breathe?", "Are you having any trouble breathing?");
        Expect(VoiceCommand.AskChoking, "Are you choking?", "Are you choking on something?",
            "Is there something stuck in your throat?");
        Expect(VoiceCommand.Reassure, "I’m here with you.", "I'm here to help.", "I'll stay with you",
            "I am here to help", "I will stay with you", "I am staying with you", "I'm right here with you");
        Expect(VoiceCommand.RequestConsent, "May I help you?", "Can I help?", "Is it okay if I help?",
            "can i give you first aid", "Would you like me to help?", "Do I have your consent to help?",
            "Do I have your permission to help?");
        Expect(VoiceCommand.VoiceCancel, "CANCEL!", "Never mind", "nevermind", "cancel that", "stop listening");

        Expect(VoiceCommand.None, null, "", "  ", "....", "??!", "911", "9-1-1", "nine one one", "help",
            "first aid kit", "emergency", "allergies", "medication", "pain", "breathe", "space", "please",
            "no", "yes", "okay", "stop", "back", "don't", "call", "get", "cancel the call", "stop the ambulance",
            "I called 911", "I will call 911", "I can call for help", "should I call 911?", "call my mother",
            "How do I call 911?", "Don't call 911", "please don't call 911", "Do not call nine one one",
            "You shouldn’t call EMS", "can you not get the kit", "no, get the kit", "never call the paramedics",
            "he said call 911", "she asked me to bring the kit", "you said what happened", "my pain is severe",
            "I’m allergic to peanuts", "I have no allergies", "I cannot breathe", "I'm not okay", "I can hear you",
            "He can speak", "there is an ambulance", "call emergency services yesterday", "we need more space",
            "what's the diagnosis", "is this anaphylaxis", "are they choking", "is it frostbite", "what should I do",
            "which patient is critical", "which medicine should I give", "how do I treat this", "use the injector",
            "what are you allergic to and do you take medicine", "call 911 or fetch the kit", "call 911 then stop",
            "call 911. No!", "cancel, call 911", "call nine one one never mind", "please, do not make space",
            "call 9110", "call 0911", "call nine one", "call 9/11", "call 9:11", "call 911.5", "call 9,11",
            "call -911", "call nine one ten", "dial 911 ext 4", "call +1 911", "uncall 911", "recall 911",
            "call911", "call\0 911", "call\u200B 911", "call \u202E911", "call ９１１", "c\u0430ll 911",
            "\"call 911\"", "‘Call 911’", "'call 911'", "call 911\nnever mind", "call? 911", "call 911 #now",
            "call 911" + new string(' ', 200), new string('x', 10000));

        var phrases = CommandGrammar.Phrases();
        var commands = Enum.GetValues(typeof(VoiceCommand)).Cast<VoiceCommand>().Where(c => c != VoiceCommand.None).ToArray();
        Check(phrases.Length == phrases.Distinct(StringComparer.OrdinalIgnoreCase).Count(), "Duplicate keyword");
        Check(phrases.All(p => p.Length > 1 && p == p.Trim() && !p.Contains("  ")), "Malformed keyword");
        Check(string.IsNullOrEmpty(CommandGrammar.Text(VoiceCommand.None)), "None cannot suggest a command");
        Check(string.IsNullOrEmpty(CommandGrammar.Text((VoiceCommand)777)), "Unknown cannot suggest a command");
        foreach (var command in commands)
        {
            Expect(command, CommandGrammar.Text(command));
            Check(phrases.Count(p => CommandGrammar.Parse(p) == command) >= 3, "Missing speech alternatives for " + command);
        }

        // A Windows keyword list returned to a caller must not mutate another session or inject an alias.
        var snapshot = CommandGrammar.Phrases();
        Check(!ReferenceEquals(snapshot, phrases) && phrases.SequenceEqual(snapshot), "Unstable vocabulary");
        snapshot[0] = "a private phrase outside the grammar";
        Expect(VoiceCommand.None, snapshot[0]);
        Check(CommandGrammar.Phrases().SequenceEqual(phrases), "Vocabulary escaped by reference");

        // Language and local time settings on the user's device must not affect English command matching.
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            foreach (string phrase in phrases)
            {
                var intent = CommandGrammar.Parse(phrase);
                Check(intent != VoiceCommand.None, "Keyword has no intent");
                Expect(intent, " \t" + phrase.ToUpperInvariant().Replace(" ", "  \t") + "?!  ");
                Expect(VoiceCommand.None, "do not " + phrase, "don't " + phrase, "no " + phrase,
                    "I heard " + phrase, phrase + " no", phrase + " and call 911", phrase + " or cancel",
                    "repeat " + phrase, phrase + " tomorrow", phrase + " " + phrase);
            }
        }
        finally { CultureInfo.CurrentCulture = previousCulture; }

        foreach (var first in commands)
            foreach (var second in commands)
                foreach (string separator in new[] { " ", ", ", " and ", " then ", ". ", " or ", "\n" })
                    Expect(VoiceCommand.None, CommandGrammar.Text(first) + separator + CommandGrammar.Text(second));
        Console.WriteLine($"PASS {phrases.Length} local phrases, {commands.Length} intents, all intent pairs and rejection checks");
    }
}
