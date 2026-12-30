using System;
using System.Collections.Generic;

namespace First180.Practice
{
    // A read-only projection of saved decisions. The debrief never rescores or simulates a patient.
    [Serializable]
    public sealed class ReviewTotals
    {
        public int caseCount, overall, prioritization, identification, quality, efficiency;
        public int stabilized, worsened, correct, incorrect, critical, timeouts;
        public int responses, recognitions, interventions, calls, handovers;
        public float meanResponse = -1, meanRecognition = -1, meanIntervention = -1, elapsed;
        public bool assessmentComplete, practicePass;

        internal string Title(bool assessment) =>
            !assessment ? "Training review" : !assessmentComplete ? "Incomplete" :
            practicePass ? "CERTIFIED" : "NOT CERTIFIED";

        // The learner can submit an incomplete record. A timeout or escalation can
        // also close a case without anyone initiating a handoff.
        internal static string Receipt(CaseResult r) =>
            r.escalated ? "Patient condition escalated" : r.timedOut ? "Time limit reached" :
            r.completed && r.patientStabilized ? "Handoff recorded" : "Case submitted";

        internal static string NextStep(int round) =>
            round >= ScenarioCatalog.All.Length-1
                ? "All five cases are recorded. Open your results to review each decision."
                : "Case recorded. You can review your decisions after the fifth case.";

        public static ReviewTotals Read(IReadOnlyList<CaseResult> cases, bool certification)
        {
            var t = new ReviewTotals();
            if (cases == null) return t;
            int seen = 0;
            double response = 0, recognition = 0, intervention = 0;
            int score = 0, triage = 0, diagnosis = 0, quality = 0, efficiency = 0;
            foreach (var r in cases)
            {
                if (r == null || (uint)r.scenario >= (uint)ScenarioCatalog.All.Length) continue;
                seen |= 1 << r.scenario;
                t.caseCount++;
                score += r.score;
                triage += r.priority;
                diagnosis += r.diagnosis;
                quality += r.quality;
                efficiency += r.efficiency;
                t.correct += r.correctActions;
                t.incorrect += r.incorrectActions;
                t.critical += r.criticalMistakes;
                if (r.completed) t.handovers++;
                if (r.timedOut) t.timeouts++;
                if (r.patientStabilized) t.stabilized++;
                if (r.patientWorsened) t.worsened++;
                if (Measured(r.callSeconds)) t.calls++;
                if (Measured(r.seconds)) t.elapsed += r.seconds;
                if (Measured(r.firstActionSeconds)) { t.responses++; response += r.firstActionSeconds; }
                if (Measured(r.recognitionSeconds)) { t.recognitions++; recognition += r.recognitionSeconds; }
                if (Measured(r.firstInterventionSeconds)) { t.interventions++; intervention += r.firstInterventionSeconds; }
            }
            if (t.caseCount == 0) return t;
            int Mean(int value) => (int)Math.Round(value / (double)t.caseCount);
            t.overall = Mean(score);
            t.prioritization = Mean(triage);
            t.identification = Mean(diagnosis);
            t.quality = Mean(quality);
            t.efficiency = Mean(efficiency);
            if (t.responses > 0) t.meanResponse = (float)(response / t.responses);
            if (t.recognitions > 0) t.meanRecognition = (float)(recognition / t.recognitions);
            if (t.interventions > 0) t.meanIntervention = (float)(intervention / t.interventions);
            t.assessmentComplete = certification && cases.Count == ScenarioCatalog.All.Length &&
                seen == (1 << ScenarioCatalog.All.Length) - 1;
            t.practicePass = t.assessmentComplete && AnalyticsManager.Passed(cases);
            return t;
        }

        static bool Measured(float seconds) => seconds >= 0 && !float.IsInfinity(seconds);
    }

    internal enum Moment { Observation, Communication, Patient, Milestone, Correct, Retry, Critical, Missed, Closing }

    internal readonly struct ReviewLine
    {
        internal readonly Moment type;
        internal readonly string label, explanation;
        internal readonly float seconds;
        internal bool NeedsWork => type is Moment.Retry or Moment.Critical or Moment.Missed;
        internal string Tag => type switch
        {
            Moment.Correct => "Correct",
            Moment.Retry => "Review",
            Moment.Critical => "Critical error",
            Moment.Missed => "Missed",
            Moment.Patient => "Patient",
            Moment.Milestone => "Event",
            Moment.Communication => "Conversation",
            Moment.Observation => "Observation",
            _ => "Outcome"
        };

        internal ReviewLine(Moment type, float seconds, string label, string explanation = "")
        {
            this.type = type;
            this.seconds = seconds;
            this.label = label;
            this.explanation = explanation ?? "";
        }
    }

    internal sealed class IncidentReview
    {
        internal readonly CaseResult result;
        internal readonly List<ReviewLine> all = new List<ReviewLine>();
        internal readonly List<ReviewLine> corrections = new List<ReviewLine>();
        internal readonly List<ReviewLine> highlights = new List<ReviewLine>();
        internal const int Rows = 5;
        internal static int Pages(int count) => Math.Max(1, (count + Rows - 1) / Rows);
        internal IReadOnlyList<ReviewLine> Lines(int filter) => filter == 1 ? corrections : filter == 2 ? all : highlights;

        public IncidentReview(CaseResult r)
        {
            result = r ?? throw new ArgumentNullException(nameof(r));
            bool firstView = true;
            if (r.events != null)
                foreach (var action in r.events)
                {
                    if (action == null) continue;
                    // Keep the team's ordering for simultaneous actions, including a delegated call.
                    var line = Event(action);
                    all.Add(line);
                    if (line.NeedsWork) corrections.Add(line);
                    if (line.type == Moment.Observation)
                    {
                        if (!firstView) continue;
                        firstView = false;
                    }
                    else if (line.type == Moment.Communication) continue;
                    highlights.Add(line);
                }
            if (r.recognitionSeconds < 0) Miss("Urgent patient not prioritized",
                "Compare the findings for each person before committing to a patient.");
            if (r.diagnosisSeconds < 0) Miss("Condition not identified",
                "Compare your observations with the case signs before choosing a condition.");
            if (r.missingSteps != null)
                foreach (var step in r.missingSteps)
                {
                    var action = ScenarioCatalog.Label(step);
                    if (!string.IsNullOrEmpty(action)) Miss(action, Rehearsal(step));
                }
            // This is an outcome at the recorded closing time, not an extra action or handoff.
            var ending = new ReviewLine(Moment.Closing, r.seconds, string.IsNullOrEmpty(r.ending)
                ? "Case closed" : r.ending, r.nextPractice);
            if (!r.completed && corrections.Count == 0) corrections.Add(ending);
            all.Add(ending);
            highlights.Add(ending);
        }

        // These are cues for the responsive-adult exercises in this project.
        // Variants reach this branch only for a step required in that specific run.
        static string Rehearsal(string action) => action switch
        {
            "safety" => "Sweep the surroundings. Check permission, responsiveness and breathing.",
            "call" => "Use the practice phone or ask a bystander. Confirm the call connected.",
            "epinephrine" => "Rehearse opening the owner's pouch and using their prescribed device trainer.",
            "backblows" => "Rehearse the supported stance. Stop the practice motions if the blockage clears.",
            "thrusts" => "In this adult case the airway was still blocked. Practice the next supported movement.",
            "pressure" => "Locate the injury and hold the dressing steadily on the covered wound.",
            "tourniquet" => "Rehearse band placement, tightening and locking on the limb trainer. Note the time.",
            "preserve" => "After bleeding control, practice the wrap, seal and external cooling steps.",
            "shelter" => "Check the route into shelter. Use the dry layer at the refuge.",
            "protect" => "Rehearse separating and loosely covering the simulated fingers without rubbing.",
            "monitor" => "Reassess the patient and check for changes before handing care over.",
            _ => "Review the outstanding action in Training."
        };

        void Miss(string action, string detail)
        {
            // No timestamp can be inferred for an action the player did not take.
            var entry = new ReviewLine(Moment.Missed, -1, action, detail);
            all.Add(entry);
            corrections.Add(entry);
            highlights.Add(entry);
        }

        ReviewLine Event(ActionRecord e)
        {
            var kind = e.scored ? e.correct ? Moment.Correct : e.critical ? Moment.Critical : Moment.Retry
                : e.kind == ActionKind.Condition ? Moment.Patient
                : e.kind == ActionKind.Milestone ? Moment.Milestone
                : e.kind == ActionKind.Communication ? Moment.Communication : Moment.Observation;
            string caption = CaseMetrics.Describe(e, result);
            string why = "";
            if (e.scored && !e.correct)
            {
                switch (e.kind)
                {
                    case ActionKind.Priority:
                        caption = "Lower-priority person selected";
                        why = "Compare each person's breathing, responsiveness and visible injuries.";
                        break;
                    case ActionKind.Diagnosis:
                        caption = "Selected " + caption.Replace("Identified ", "");
                        why = "Check that the signs and diagnosis belong to the urgent patient.";
                        break;
                    case ActionKind.Technique:
                        why = !string.IsNullOrWhiteSpace(e.detail) ? e.detail :
                            "Rehearse contact at the correct site in Training.";
                        break;
                    case ActionKind.Treatment:
                        why = e.detail == nameof(CareDecision.WrongPatient)
                            ? "You tried this on a lower-priority person. Recheck the patient record first."
                            : e.detail == nameof(CareDecision.OutOfOrder)
                            ? "An earlier care step was still pending. Review the sequence in Training."
                            : ScenarioCatalog.WhyWrong(e.action, result.scenario);
                        break;
                }
            }
            return new ReviewLine(kind, e.seconds, caption, why);
        }
    }
}
