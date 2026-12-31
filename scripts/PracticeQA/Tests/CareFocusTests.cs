using System;
using First180.Practice;

static partial class PulseTests
{
    static void CareFocusBeats()
    {
        Check(CareFocus.Isolate(true, true, false, false, false, 0), "Care isolate on selected patient");
        Check(!CareFocus.Isolate(false, true, false, false, false, 0), "No isolate before the emergency");
        Check(!CareFocus.Isolate(true, true, false, true, false, 0), "Selecting stays in the room");
        Check(!CareFocus.Isolate(true, true, false, false, false, 1), "Wrong patient does not isolate");
        Check(CareFocus.ShowMinigame(false, true) && !CareFocus.ShowMinigame(true, true),
            "Certification isolates without a minigame");
        string[] actions = { "safety", "call", "epinephrine", "backblows", "thrusts", "pressure",
            "tourniquet", "preserve", "shelter", "protect", "monitor" };
        foreach (string action in actions)
        {
            string kind = CareFocus.Kind(action);
            Check(kind.Length > 0, "Mapped care beat " + action);
            string prompt = CareFocus.Prompt(kind, action);
            Check(prompt.Length is >= 24 and <= 120, "Short care prompt");
            Check(!prompt.Contains("anaphylaxis", StringComparison.OrdinalIgnoreCase) &&
                !prompt.Contains("CPR", StringComparison.OrdinalIgnoreCase), "No diagnosis or CPR minigame");
            Check(CareFocus.Window(kind) is >= .12f and <= .24f, "Playable green window");
            Check(CareFocus.Title(kind).Length > 0, "Beat title");
            string lesson = CareFocus.Lesson(kind, action);
            Check(lesson.Length is >= 24 and <= 120, "Short care lesson");
            Check(!lesson.Contains("CPR", StringComparison.OrdinalIgnoreCase), "Lesson stays on this trainer");
        }
        Check(CareFocus.Cue(0f, false, false).Length > 12 && CareFocus.Cue(.4f, true, true).Contains("green"),
            "Live care cue coaches the window");
        for (int scenario = 0; scenario < 5; scenario++)
            Check(CareFocus.Takeaway(scenario).Length is >= 24 and <= 120, "Debrief takeaway");
        Check(CareFocus.Kind("water") == "" && CareFocus.Kind("rub") == "", "Distractors stay unmapped");
        float mid = CareFocus.Marker(0, "inject");
        Check(mid is >= 0f and <= 1f && CareFocus.InWindow(.5f, "hold"), "Marker stays on the track");
        Check(!CareFocus.InWindow(0f, "inject") && CareFocus.HoldGoal("inject") == 3f, "Injector window and 3s hold");
    }
}
