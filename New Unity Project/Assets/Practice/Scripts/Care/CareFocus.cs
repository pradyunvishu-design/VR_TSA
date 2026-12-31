using System;

namespace First180.Practice
{
    // Training-only playable beats for existing first-aid actions.
    // Overlays guide. They never complete an Encounter action or invent CPR.
    internal static class CareFocus
    {
        internal static bool Isolate(bool emergency, bool caseOpen, bool suspended,
            bool selectingPatient, bool selectingCondition, int selectedPatient)
        {
            return emergency && caseOpen && !suspended && !selectingPatient &&
                !selectingCondition && selectedPatient == 0;
        }

        internal static bool ShowMinigame(bool certification, bool isolate) => isolate && !certification;

        internal static string Kind(string action) => action switch
        {
            "safety" or "monitor" => "survey",
            "epinephrine" => "inject",
            "backblows" or "thrusts" => "beat",
            "pressure" => "hold",
            "tourniquet" => "lock",
            "preserve" => "wrap",
            "shelter" => "lead",
            "protect" => "layer",
            "call" => "relay",
            _ => ""
        };

        internal static string Title(string kind) => kind switch
        {
            "survey" => "Look and check",
            "inject" => "Line up and hold",
            "beat" => "Match the set",
            "hold" => "Keep the band",
            "lock" => "Tighten and lock",
            "wrap" => "Bag and cool",
            "lead" => "Get out of the wind",
            "layer" => "Loose wrap",
            "relay" => "Send the call",
            _ => "Care focus"
        };

        internal static string Prompt(string kind, string action) => kind switch
        {
            "survey" => "Look around, then check face and breathing. Ask before you touch.",
            "inject" => "Line the trainer on the outer thigh. Press in the green window and hold.",
            "beat" when action == "thrusts" => "From behind, time each inward rehearsal on the beat. Stop when breathing returns.",
            "beat" => "Support them. Land each rehearsal between the shoulder blades on the beat.",
            "hold" => "Keep the marker inside the green band. Steady pressure, not a sprint.",
            "lock" => "Tighten until the marker sits in the lock zone, then secure. Do not loosen.",
            "wrap" => "Wrap the recovered part, seal it, then cool the bag from the outside.",
            "lead" => "Move them to shelter before you work on the hand.",
            "layer" => "Separate and wrap loosely. Never rub the cold tissue.",
            "relay" => "Send someone to call. Stay with the person who needs help.",
            _ => "Stay with the patient. Follow the current step."
        };

        internal static float Window(string kind) => kind switch
        {
            "inject" => .16f,
            "hold" => .20f,
            "lock" => .14f,
            "layer" => .22f,
            "beat" => .18f,
            _ => .18f
        };

        // Oscillating marker in 0..1. The physical action still has to succeed.
        internal static float Marker(float clock, string kind)
        {
            if (!float.IsFinite(clock)) return .5f;
            float speed = kind is "beat" ? 1.55f : kind is "inject" ? 1.15f : .82f;
            float wave = (float)Math.Sin(clock * speed * Math.PI);
            return .5f + .42f * wave;
        }

        internal static bool InWindow(float marker, string kind)
        {
            float half = Window(kind);
            return marker >= .5f - half && marker <= .5f + half;
        }

        internal static float HoldGoal(string kind) => kind switch
        {
            "inject" => 3f,
            "hold" => 4f,
            "survey" => 2.4f,
            _ => 2f
        };

        internal static string Lesson(string kind, string action) => kind switch
        {
            "survey" => "Look, ask permission, then check breathing and response.",
            "inject" => "Prescribed trainer only. Outer thigh, three seconds, then lift.",
            "beat" when action == "thrusts" => "Support from behind. Stop the set when breathing returns.",
            "beat" => "Lean them forward. Rehearse between the shoulder blades, then reassess.",
            "hold" => "Direct pressure on the wound. Keep it steady until bleeding is controlled.",
            "lock" => "Place above the wound, clear of joints. Tighten, secure, note the time.",
            "wrap" => "Bleeding first. Then bag the part and cool the bag from the outside.",
            "lead" => "Get out of the wind before you work on the cold hand.",
            "layer" => "Separate, wrap loosely, keep it dry. Never rub cold tissue.",
            "relay" => "Send the call. Stay with the person who needs help.",
            _ => "Stay with the patient and follow the current step."
        };

        internal static string Cue(float progress, bool inWindow, bool acting)
        {
            if (progress >= .999f) return "Hold complete. Finish the step the way the prompt asks.";
            if (acting && inWindow) return "Good. Stay in the green until the bar fills.";
            if (acting) return "Ease back into the green. Keep the hold steady.";
            if (inWindow) return "In the window. Start the step and keep it there.";
            return "Line up first. Then start the step.";
        }

        internal static string Takeaway(int scenario) => scenario switch
        {
            0 => "Help them use their prescribed injector, then stay until EMS arrives.",
            1 => "If they cannot speak or cough, start the choking set and stop when breathing returns.",
            2 => "Safe pressure first. A tourniquet is for bleeding that pressure cannot control.",
            3 => "Control bleeding before packing the part. Cool the bag, never the tissue directly.",
            4 => "Shelter, dry layers, no rubbing, and no field thawing on a freezing route.",
            _ => "Check the scene, call for help, then treat what you can see."
        };
    }
}
