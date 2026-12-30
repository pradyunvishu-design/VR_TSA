using System;
using System.Collections.Generic;

namespace First180.Practice
{
    // These scores describe a simulation attempt. The clock is a game budget, not
    // a prediction of injury severity or an allowable delay for real treatment.
    public static class CaseMetrics
    {
        static bool IsIntervention(string action) => action == "epinephrine" || action == "backblows" ||
            action == "thrusts" || action == "pressure" || action == "tourniquet" ||
            action == "shelter" || action == "protect";

        static int Percent(double part) => Math.Max(0, Math.Min(100, (int)Math.Round(100 * part)));

        internal static void Calculate(CaseResult result, bool assessment)
        {
            int procedureErrors = 0;
            foreach (var e in result.events)
            {
                if (e.kind == ActionKind.Milestone && e.action == "intervention-start" &&
                    result.firstInterventionSeconds < 0f)
                    result.firstInterventionSeconds = e.seconds;
                if (e.kind == ActionKind.Milestone && e.action == "band_locked" && result.securedSeconds < 0f)
                    result.securedSeconds = e.seconds;
                if (!e.scored) continue;
                if (result.firstActionSeconds < 0) result.firstActionSeconds = e.seconds;
                if (!e.correct)
                {
                    if (e.kind == ActionKind.Treatment || e.kind == ActionKind.Technique) ++procedureErrors;
                    if (e.critical) ++result.criticalMistakes;
                    continue;
                }
                ++result.correctActions;
                if (e.kind == ActionKind.Priority && result.recognitionSeconds < 0f)
                    result.recognitionSeconds = e.seconds;
                if (e.kind == ActionKind.Diagnosis && result.diagnosisSeconds < 0f)
                    result.diagnosisSeconds = e.seconds;
                if (e.action == "call") result.callSeconds = e.seconds;
                if (e.action == "tourniquet" && result.securedSeconds < 0f) result.securedSeconds = e.seconds;
                if (IsIntervention(e.action) && result.firstInterventionSeconds < 0f)
                    result.firstInterventionSeconds = e.seconds;
            }
            if (result.firstInterventionSeconds >= 0)
                result.treatmentSeconds = Math.Max(0, result.seconds - result.firstInterventionSeconds);
            result.quality = Percent((double)result.stepsCompleted / Math.Max(1, result.stepsRequired + procedureErrors));
            if (result.firstInterventionSeconds < 0 || result.recognitionSeconds < 0) result.efficiency = 0;
            else
            {
                double budget = Math.Max(1, result.timeBudget);
                // Action slips are included only in quality. Do not penalize helpful questions.
                result.efficiency = Percent(1 - (.25 * result.recognitionSeconds +
                    .45 * result.firstInterventionSeconds + .30 * result.seconds) / budget);
            }
            bool clean = result.completed && result.mistakes == 0;
            if (!assessment)
            {
                double progress = result.stepsCompleted + (result.finalPriority == 0 ? 1 : 0) +
                    (result.finalDiagnosis == result.scenario && result.finalPriority == 0 ? 1 : 0);
                result.score = clean ? 100 : Math.Min(99, Percent(progress / (result.stepsRequired + 2 + result.mistakes)));
            }
            else
            {
                double scale = .20 * result.priority + .15 * result.diagnosis + .45 * result.quality +
                    .20 * result.efficiency;
                result.score = Math.Min(clean ? 100 : 99, Math.Max(0, (int)Math.Round(scale)));
            }
            result.ending = result.escalated ? "Patient became unresponsive" : result.timedOut ?
                "Clock expired" : result.completed ? "Handover complete" : "Incomplete handover";
            result.nextPractice = Advice(result);
        }

        public static string Advice(CaseResult result)
        {
            if (result.escalated && result.callSeconds<0)
                return "No call connected. Practice activating emergency help early and confirming the call.";
            if (result.priority != 100) return "Compare breathing and bleeding before choosing whom to help first.";
            if (result.diagnosis != 100) return "Review the observed signs for " + ScenarioCatalog.All[result.scenario].title + ".";
            foreach (var action in result.events)
                if (action.critical) return ScenarioCatalog.WhyWrong(action.action, result.scenario);
            if (result.escalated || result.timedOut)
                return "Practice finding the patient, delegating the call and beginning the first intervention sooner.";
            if (result.missingSteps.Length > 0)
                return "Rehearse the missed step. " + ScenarioCatalog.Label(result.missingSteps[0]) + ".";
            foreach (var action in result.events)
            {
                if (action.kind == ActionKind.Technique)
                    return "Rehearse placement. " + ScenarioCatalog.Label(action.action.Substring("placement:".Length)) + ".";
                if (action.scored && !action.correct)
                    return action.kind == ActionKind.Treatment ? ScenarioCatalog.WhyWrong(action.action, result.scenario) :
                        "Check the whole scene and confirm the signs before revising a decision.";
            }
            return result.efficiency < 70 ? "Repeat the case with an earlier first intervention and the same care quality." :
                "Keep the same checks when the setting, patient and witnesses change.";
        }

        public static string Time(float seconds) => seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds) ?
            "—" : seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";

        public static string Describe(ActionRecord e, CaseResult result)
        {
            if (e == null) return "Unrecorded event";
            var action = e.action ?? "";
            if (e.kind == ActionKind.Priority) return e.correct ? "Urgent patient prioritized" : "Lower-priority person selected";
            if (e.kind == ActionKind.Diagnosis)
            {
                if (action.StartsWith("diagnose:", StringComparison.Ordinal) &&
                    int.TryParse(action.Substring("diagnose:".Length), out int id) && id >= 0 && id < ScenarioCatalog.All.Length)
                    return "Identified " + ScenarioCatalog.All[id].title;
                return "Assessment recorded";
            }
            if (e.kind == ActionKind.Technique)
                return action.StartsWith("placement:", StringComparison.Ordinal)
                    ? "Placement error · " + ScenarioCatalog.Label(action.Substring("placement:".Length)) : "Placement error";
            if (e.kind == ActionKind.Treatment) return ScenarioCatalog.Label(action);
            if (!string.IsNullOrWhiteSpace(e.detail)) return e.detail;
            if (action.StartsWith("check:", StringComparison.Ordinal)) return "Reassessment";
            return "Event recorded";
        }

        public static int Average(IReadOnlyList<CaseResult> cases, Func<CaseResult, int> value)
        {
            if (cases == null || cases.Count == 0) return 0;
            int total = 0;
            foreach (var result in cases) if (result != null) total += value(result);
            return (int)Math.Round((double)total / cases.Count);
        }
    }
}
