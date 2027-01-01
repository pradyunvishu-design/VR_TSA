using System;
using static First180.Practice.BoardInk;
using static First180.Practice.CaseMetrics;

namespace First180.Practice
{
    internal sealed partial class ReviewBoard
    {
        void Case()
        {
            var r = Active.result;
            var scenario = ScenarioCatalog.All[r.scenario];
            bool clean = r.completed && r.mistakes == 0;
            Write("Page title", scenario.title, 48, 122, 1119, 82, 60, Text, true);
            string subject = string.IsNullOrWhiteSpace(r.patientLetter) ? "" : "    /    Patient " + r.patientLetter;
            Write("Location", scenario.location + subject, 50, 211, 1080, 50, 33, Muted);
            Write("Completion", r.ending, 1172, 137, 600, 58, 39, clean ? Accent : Attention, true, BoardFace.Right);
            string skill = r.precision < 0 ? "" : "Skill   " + r.precision + "%     /     ";
            Write("Score", skill + "Case score   " + r.score + "%", 1172, 207, 600, 56, 33, Text, true, BoardFace.Right);

            Meter("Prioritization", r.priority, 48, 289, 394);
            Meter("Diagnosis", r.diagnosis, 494, 289, 378);
            Meter("Treatment quality", r.quality, 924, 289, 439);
            Meter("Efficiency", r.efficiency, 1414, 289, 358);

            Count("First response", Time(r.firstActionSeconds), 48, 403, 298);
            Count("Recognition", Time(r.recognitionSeconds), 392, 403, 274);
            Count("Call connected", Time(r.callSeconds), 729, 403, 286);
            Count("First intervention", Time(r.firstInterventionSeconds), 1064, 403, 323);
            Count("Care to close", Time(r.treatmentSeconds), 1433, 403, 323);
            Block("Measure rule", 48, 524, 1724, 2, Fine);
            Count("Correct actions", "" + r.correctActions, 48, 547, 298);
            Count("Incorrect actions", "" + r.incorrectActions, 392, 547, 289);
            Count("Critical errors", "" + r.criticalMistakes, 729, 547, 286, r.criticalMistakes > 0 ? Attention : Text);
            Count("Required steps", r.stepsCompleted + " / " + r.stepsRequired, 1064, 547, 323);
            Count("Total time", Time(r.seconds), 1433, 547, 323);

            Block("Review note", 48, 677, 1724, 220, Plane);
            string change = r.patientStabilized ? r.patientWorsened ? "Worsened, then stabilized" : "Stabilized" :
                r.patientWorsened ? "Worsened" : "Awaiting stabilization";
            Write("Patient outcome", change, 75, 693, 988, 58, 39, r.patientStabilized ? Accent : Attention, true);
            int gaps = r.missingSteps?.Length ?? 0;
            string detail = gaps > 0 ? gaps == 1 ? "1 outstanding step" : gaps + " outstanding steps" :
                r.securedSeconds >= 0 ? "Band secured at " + Time(r.securedSeconds) : "All required steps recorded";
            Write("Outstanding", detail, 1073, 691, 662, 60, 31, gaps == 0 ? Muted : Attention, true, BoardFace.Right);
            Write("Next practice", r.nextPractice, 75, 761, 1657, 115, 36);
        }

        void Timeline()
        {
            var r = Active.result;
            Write("Page title", ScenarioCatalog.All[r.scenario].title, 48, 128, 799, 76, 50, Text, true);
            for (int i = 0; i < Names.Length; ++i)
            {
                int x = 867 + 305 * i;
                string name = Names[i];
                if (i == filter || i == 1 && Active.corrections.Count == 0)
                {
                    Write(name, name, x, 131, 292, 71, 32, i == filter ? Accent : Muted, true, BoardFace.Center);
                    if (i == filter) Block("Active filter", x, 206, 292, 5, Accent);
                }
                else Key(name, name, x, 128, 292, 83, BoardTap.Filter, i);
            }
            var events = Active.Lines(filter);
            int start = sheet * IncidentReview.Rows;
            int stop = Math.Min(start + IncidentReview.Rows, events.Count);
            for (int i = start; i < stop; i++)
            {
                var e = events[i];
                int y = 238 + (i - start) * 111;
                string id = " " + i;
                bool explain = !string.IsNullOrWhiteSpace(e.explanation);
                var color = e.NeedsWork ? Attention : e.type == Moment.Correct ? Accent : Text;
                if ((i - start) % 2 == 0) Block("Row" + id, 48, y, 1724, 106, Plane);
                Write("At" + id, Time(e.seconds), 63, y + 1, 190, 101, 34, Text, true);
                Block("Tick" + id, 260, y + 7, 5, 92, color);
                Write("Event type" + id, e.Tag, 289, y + 1, 258, 101, 31, color, true);
                Write("Entry" + id, e.label, 564, y + 1, explain ? 528 : 1176, 103, 32, Text, true);
                if (explain) Write("Explanation" + id, e.explanation, 1110, y + 1, 640, 103, 29, Muted);
            }
            int pages = IncidentReview.Pages(events.Count);
            string heading = filter == 1 ? "Review decisions and missing steps" :
                filter == 0 ? "Key decisions and patient changes" : "Every recorded event";
            Write("Scope", heading, 48, 811, 766, 90, 31, Muted);
            if (sheet > 0) Key("Earlier events", "Earlier", 846, 813, 286, 82, BoardTap.Turn, sheet - 1);
            Write("Timeline page", (sheet + 1) + " / " + pages, 1146, 812, 321, 84, 36, Text, true, BoardFace.Center);
            if (sheet + 1 < pages) Key("Later events", "Later", 1486, 813, 286, 82, BoardTap.Turn, sheet + 1);
        }

        void Guide()
        {
            Write("Page title", "How scoring works", 48, 126, 1700, 89, 58, Text, true);
            Block("Scoring divider", 895, 251, 2, 621, Fine);
            void Explain(int x, int y, string name, string detail)
            {
                Write(name, name, x, y, 815, 55, 36, Accent, true);
                Write(name + " notes", detail, x, y + 57, 815, 138, 32);
            }
            Explain(48, 244, "Patient choice and diagnosis", "Your initial choices count even if you correct them. " +
                "A later correction still helps you complete care.");
            Explain(48, 461, "Care quality", "Completed steps are divided by the number of required steps plus treatment and placement errors. " +
                "Helpful questions are free.");
            Explain(48, 678, certification ? "Assessment result" : "Mastery", certification ?
                "Finish five different cases, stabilize every patient, confirm the calls and complete care without errors or timeouts." :
                "Complete the case without mistakes to earn 100%. Master all five cases to unlock the assessment.");
            Explain(951, 244, "Time measurements", "The clock starts at onset. First response means the first scored action. " +
                "Recognition means choosing the urgent patient.");
            Explain(951, 461, "First intervention and efficiency", "Efficiency weighs recognition, the first appropriate intervention and case duration " +
                "against the simulation clock. Missing times show a dash.");
            Explain(951, 678, certification ? "Overall score" : "Practice clock", certification ?
                "Each case combines prioritization (20%), diagnosis (15%), treatment quality (45%) and efficiency (20%). " +
                "The overall score averages the cases." :
                "Care to close measures time from the first appropriate intervention until the case ends. The clock is for practice only.");
        }
    }
}
