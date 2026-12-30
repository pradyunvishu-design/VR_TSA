using System.Collections.Generic;
using System.Text;

namespace First180.Practice
{
    public static class AnalyticsManager
    {
        // A successful simulation assessment requires five different completed cases.
        // Speed alone cannot compensate for skipping safety or choosing the wrong person.
        public static bool Passed(IReadOnlyList<CaseResult> results)
        {
            if (results == null || results.Count != ScenarioCatalog.All.Length) return false;
            int seen = 0;
            foreach (var r in results)
            {
                if (r == null || r.scenario < 0 || r.scenario >= 5 || (seen & 1 << r.scenario) != 0 ||
                    !r.completed || !r.patientStabilized || r.priority != 100 || r.diagnosis != 100 ||
                    r.mistakes > 0 || r.criticalMistakes > 0 || r.timedOut || r.escalated ||
                    r.stepsCompleted != r.stepsRequired || r.stepsRequired <= 0 || r.quality != 100 ||
                    !(r.callSeconds >= 0 && r.firstInterventionSeconds >= 0) ||
                    !float.IsFinite(r.callSeconds) || !float.IsFinite(r.firstInterventionSeconds)) return false;
                seen |= 1 << r.scenario;
            }
            return seen == 31;
        }

        public static string Summary(IReadOnlyList<CaseResult> results)
        {
            if (results == null || results.Count == 0) return "No attempts recorded.";
            int mistakes = 0, stable = 0, worsened = 0;
            float duration = 0;
            var advice = "";
            foreach (var r in results)
            {
                if (r == null) continue;
                duration += r.seconds;
                mistakes += r.mistakes;
                if (r.patientStabilized) ++stable;
                if (r.patientWorsened) ++worsened;
                if (advice.Length == 0 && (r.mistakes > 0 || !r.completed || !r.patientStabilized))
                    advice = r.nextPractice ?? "";
            }
            bool passed = Passed(results);
            var text = new StringBuilder(passed ? "CERTIFIED" : "NOT CERTIFIED");
            text.Append("   /   PRACTICE ONLY\nOverall   ").Append(CaseMetrics.Average(results, r => r.score)).Append("%");
            text.Append("\nPrioritization   ").Append(CaseMetrics.Average(results, r => r.priority)).Append("%");
            text.Append("\nTreatment quality   ").Append(CaseMetrics.Average(results, r => r.quality)).Append("%");
            text.Append("\nEfficiency   ").Append(CaseMetrics.Average(results, r => r.efficiency)).Append("%");
            text.Append("\nStabilized   ").Append(stable).Append(" / 5     Worsened   ").Append(worsened);
            text.Append("\nErrors   ").Append(mistakes).Append("     Elapsed   ").Append(CaseMetrics.Time(duration));
            text.Append("\n").Append(passed ? "Five complete cases with no recorded errors." :
                advice.Length > 0 ? advice : "Review the individual cases and complete all five.");
            return text.ToString();
        }
    }
}
