using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void DebriefBook()
    {
        var clean = new List<CaseResult>();
        var imperfect = new List<CaseResult>();
        Check(!ReviewTotals.Read(null, true).practicePass, "no result before the run");
        foreach (var scenario in ScenarioCatalog.All)
        {
            var visit = new Encounter(scenario.id, true);
            visit.Note("condition:Struggling", 0, "First visible change", ActionKind.Condition);
            visit.Note("inspect:0", 1, "Observed patient A");
            visit.Note("inspect:1", 2, "Observed patient B");
            visit.Note("communication", 3, "Bystander replied", ActionKind.Communication);
            Check(visit.Perform("call", 3), "early phone call");
            Check(visit.ChoosePatient(0, 5) && visit.Diagnose(scenario.id, 7), "case discovery");
            float at = 8;
            foreach (var step in scenario.actions)
                if (step != "call") Check(visit.Perform(step, at++), "complete " + step);
            var r = visit.Finish(30 + scenario.id);
            clean.Add(r);
            var saved = r.events.ToArray();
            var view = new IncidentReview(r);
            Check(view.result == r && view.corrections.Count == 0, "perfect page");
            Check(view.all.Count == saved.Length + 1 && view.highlights.Count == saved.Length - 1,
                "timeline abbreviates repeated observations and dialogue only for highlights");
            Check(view.all.First().type == Moment.Patient && view.all.Last().type == Moment.Closing &&
                view.all.Count(e => e.type == Moment.Correct) == r.correctActions, "distinguish evidence and credit");
            Check(view.all.Last().seconds == r.seconds && view.all.Last().label == r.ending, "actual ending");
            Check(view.all.Any(e => e.label == "Identified " + scenario.title), "decoded diagnosis");
            Check(saved.SequenceEqual(r.events) && visit.Finish(100) == r, "reading never changes decisions");
            Check(!ReviewTotals.Read(clean, false).practicePass, "training is never a certificate");
            if (clean.Count < 5) Check(!ReviewTotals.Read(clean, true).assessmentComplete, "in progress");
            var miss = new Encounter(scenario.id, true);
            miss.ChoosePatient(2, 1);
            miss.Diagnose((scenario.id + 2) % 5, 2);
            miss.Perform("epinephrine", 3);
            miss.ChoosePatient(0, 5);
            miss.PlacementError("pressure", 6, "Contact was at the wrong site.");
            miss.Note("condition:Critical", 7, "Response is weaker", ActionKind.Condition);
            miss.Perform(scenario.actions[2], 8);
            var m = miss.Finish(12, true);
            var review = new IncidentReview(m);
            imperfect.Add(m);
            Check(review.corrections.All(x => x.NeedsWork), "corrections include wrong decisions and gaps");
            Check(review.all.Count(e => e.type == Moment.Missed) == m.missingSteps.Length + 1,
                "missing diagnosis counted separately from outstanding procedures");
            Check(review.all.Where(e => e.type == Moment.Missed).All(e => e.seconds == -1),
                "missing steps have no time");
            Check(review.corrections.Count(e => e.type == Moment.Critical) == m.criticalMistakes &&
                review.corrections.Any(e => e.explanation.Contains("lower-priority")), "wrong patient");
            Check(review.all.Any(e => e.label == "Response is weaker" && e.type == Moment.Patient), "worsening");
            Check(review.corrections.Any(e => e.explanation == "Contact was at the wrong site."), "specific placement");
            Check(review.all.Where(e => e.NeedsWork).All(e => e.explanation.Length > 0), "review has reasons");
            Check(review.Lines(0) == review.highlights && review.Lines(1) == review.corrections &&
                review.Lines(2) == review.all, "separate filters");
        }
        clean[0].patientWorsened = true;
        var total = ReviewTotals.Read(clean, true);
        Check(total.assessmentComplete && total.practicePass && total.overall == CaseMetrics.Average(clean, r=>r.score),
            "same pass gate and overall as simulation");
        Check(total.prioritization == 100 && total.quality == 100 && total.identification == 100 &&
            total.efficiency == CaseMetrics.Average(clean, r => r.efficiency), "scoreboard categories");
        Check(total.stabilized == 5 && total.worsened == 1 && total.handovers == 5 && total.calls == 5,
            "a patient can worsen before stabilizing");
        Check(total.meanResponse == 3 && total.responses == 5 && total.meanRecognition == 5 && total.elapsed == 160,
            "call, recognition and duration remain distinct");
        Check(total.meanIntervention == 9 && total.interventions == 5 &&
            total.correct == clean.Sum(r=>r.correctActions), "intervention and actions");
        var bad = ReviewTotals.Read(imperfect, true);
        Check(bad.assessmentComplete && !bad.practicePass && bad.timeouts == 5 && bad.critical == 5 &&
            bad.incorrect == imperfect.Sum(r => r.incorrectActions), "failure totals");
        Check(bad.interventions == 0 && bad.meanIntervention == -1, "no missing action counted as a fast response");
        Check(!ReviewTotals.Read(Enumerable.Repeat(clean[0], 5).ToList(), true).assessmentComplete, "five distinct cases");
        var mixed = new[] { clean[0], imperfect[4], new CaseResult { scenario=3, firstActionSeconds=float.NaN } };
        var means = ReviewTotals.Read(mixed, true);
        Check(means.responses == 2 && means.meanResponse == 2 && means.interventions == 1 &&
            means.meanIntervention == 9, "each mean uses its own valid observations");
        clean[0].firstInterventionSeconds = float.PositiveInfinity;
        Check(!AnalyticsManager.Passed(clean), "non-finite times cannot pass");
        foreach (var kind in Enum.GetValues(typeof(ActionKind)).Cast<ActionKind>())
        {
            var invalid = new ActionRecord("", 2, false, kind);
            Check(CaseMetrics.Describe(invalid, clean[0]) != null, "incomplete record read safely");
        }
        for (int count = 0; count <= 500; ++count)
        {
            int pages = IncidentReview.Pages(count);
            Check(pages >= 1 && pages * IncidentReview.Rows >= count &&
                (count == 0 || (pages - 1) * IncidentReview.Rows < count), "no inaccessible or blank last page");
        }
    }
}
