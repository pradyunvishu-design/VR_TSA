using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void Clinical()
    {
        Check(!AnalyticsManager.Passed(null), "Missing results reject certification");
        var passed = new List<CaseResult>();
        for (int id = 0; id < 5; id++)
        {
            var complete = new Encounter(id, true);
            complete.Note("onset", 0, "Observed change", ActionKind.Milestone);
            Check(complete.Perform("call", 1f) && complete.Mistakes == 0, "Early emergency activation");
            Check(!complete.Perform("call", 1.03f) && complete.Mistakes == 0 && complete.Step == 1,
                "The same call from a second input cannot score twice");
            Check(complete.NextIndex == 0 && complete.NextAction == "safety", "Correct guide after early call");
            Check(complete.ChoosePatient(0, 2f), "Prioritize urgent patient");
            Check(!complete.Perform("monitor", 2.1f) && complete.Mistakes == 0, "Can recheck at any time");
            Check(complete.Perform("safety", 3f), "Assess before touching");
            Check(complete.Step == 2 && complete.NextIndex == 2, "Skip previously delegated step");
            complete.Note("intervention-start", 4.2f, "First successful contact", ActionKind.Milestone);
            for(int i = 2; i < complete.definition.actions.Length; ++i)
                Check(complete.Perform(complete.definition.actions[i], 5f + i), "Care before menu selection");
            Check(complete.CareComplete && !complete.ReadyForHandoff, "Recognition is still required for full credit");
            Check(complete.Diagnose(id, 13f) && complete.ReadyForHandoff, "Independent condition identification");
            var outcome = complete.Finish(17f);
            Check(outcome.recognitionSeconds == 2 && outcome.firstInterventionSeconds == 4.2f &&
                outcome.diagnosisSeconds == 13 && outcome.firstActionSeconds == 1f &&
                outcome.treatmentSeconds > 12.7f && outcome.treatmentSeconds < 12.9f,
                "Distinct recognition, contact, action and duration metrics");
            Check(outcome.quality == 100 && outcome.efficiency < 100 && outcome.efficiency > 75,
                "Time measured separately from technique");
            Check(outcome.correctActions == complete.definition.actions.Length + 2, "Observations are not extra credit");
            Check(ReferenceEquals(complete.Finish(50, true),outcome) && outcome.seconds == 17, "Results freeze once");
            Check(!complete.Diagnose(3, 55) && !complete.Perform("monitor", 55), "No post-handoff actions");
            passed.Add(outcome);

            var parallel = new Encounter(id, false);
            parallel.ChoosePatient(0, 0);
            Check(!parallel.Perform(parallel.definition.actions[2], 1) && parallel.Mistakes == 1, "Scene assessment matters");
            Check(parallel.Perform("safety", 2f), "Can recover after safety error");
            Check(parallel.Perform(parallel.definition.actions[2], 3f), "Never wait for call to finish before care");
            Check(parallel.NextAction == "call" && parallel.Perform("call", 3.1f), "Parallel call accepted");
            var waiting = new Encounter(id, true);
            waiting.ChoosePatient(0,0);
            waiting.Diagnose(id,1f);
            foreach(string action in waiting.definition.actions)
                if (action!="call") Check(waiting.Perform(action,3),"Care during call · "+action);
            Check(waiting.Has("monitor") && !waiting.ReadyForHandoff && waiting.NextAction=="call",
                "Reassessment may finish while the call is pending");
            Check(waiting.Perform("call",4) && waiting.ReadyForHandoff,"Call confirmation still required");
            var fail = new Encounter(id, true);
            Check(!fail.ChoosePatient(1, 1) && !fail.Diagnose((id + 1) % 5, 2), "Incorrect priority and condition");
            Check(!fail.Perform("pressure", 3) && fail.LastDecision == CareDecision.WrongPatient,
                "Wrong person is recorded separately");
            Check(fail.ChoosePatient(0, 4) && fail.DiagnosedAs == -1 && fail.Diagnose(id, 5),
                "Correction remains possible in certification");
            foreach (string step in fail.definition.actions) Check(fail.Perform(step, 20), "Case stays playable");
            var correction = fail.Finish(25);
            Check(correction.priority == 0 && correction.diagnosis == 0 && correction.completed &&
                correction.criticalMistakes == 1 && correction.firstPriority == 1 && correction.finalPriority == 0,
                "No erasing the original decision");
            var late = new Encounter(id, true);
            late.ChoosePatient(0, 1);
            late.Diagnose(id, 2);
            foreach (var step in late.definition.actions) late.Perform(step, 3);
            Check(!late.Finish(late.definition.timeLimit).completed && late.Finish(0).timedOut,
                "Clock at boundary cannot pass");
            var incomplete = new Encounter(id, false);
            incomplete.ChoosePatient(0, 1);
            incomplete.Diagnose(id, 2);
            incomplete.PlacementError("pressure", 3);
            incomplete.Perform("water", 4);
            int expected = id == 4 ? 0 : 1;
            var issue = incomplete.Finish(8);
            Check(issue.criticalMistakes == expected && !issue.completed && issue.firstInterventionSeconds < 0 &&
                issue.quality == 0 && issue.missingSteps.Length == incomplete.definition.actions.Length,
                "Specific risk differs from a placement error or an irrelevant drink");
        }
        Check(AnalyticsManager.Passed(passed), "Complete set accepted");
        var repeated = Enumerable.Repeat(passed[0], 5).ToList();
        Check(!AnalyticsManager.Passed(repeated), "A repeated scene cannot replace a missing case");
        var missing = new List<CaseResult>(passed) { [2] = null };
        Check(!AnalyticsManager.Passed(missing), "Missing entry is not a pass");
        foreach (var result in passed)
        {
            result.patientStabilized = false;
            Check(!AnalyticsManager.Passed(passed), "No credit if the patient never stabilized");
            result.patientStabilized = true;
        }

        int count = 0;
        for (int id = 0; id < 5; id++)
        for (int seed = 0; seed < 160; seed++)
        {
            var visit = EmergencyDirector.Rehearse(id, true, seed);
            var definition = visit.CreateDefinition(180);
            var patient = new PatientCourse(visit);
            Check(patient.Stage == PatientStage.Ordinary && patient.Stability == 100, "No pre-onset symptoms");
            patient.Begin();
            float start = patient.Stability;
            patient.Advance(float.NaN);
            patient.Advance(float.PositiveInfinity);
            patient.Advance(0);
            Check(patient.Stability == start, "Bad delta and pause do not advance time");
            patient.Advance(24f);
            Check(patient.Stability < start && patient.HeartRate > 85f, "Untreated patient deteriorates");
            var parallel = new PatientCourse(visit);
            parallel.Begin();
            for (int frame = 0; frame < 24 * 90; ++frame) parallel.Advance(1f / 90);
            Check(Math.Abs(patient.Stability - parallel.Stability) < .012f, "Comparable simulation across large and small steps");
            patient.Apply("monitor");
            Check(!patient.Stable && patient.Stage != PatientStage.Holding, "Observation cannot heal an injury");
            if (id == 1) Check(!patient.CanSpeak && patient.Breathing < .1f, "No speech during severe obstruction");
            if (id == 2 || id == 3) Check(patient.BloodLoss > .07f && !patient.BleedingControlled, "Bleeding active");
            if (id == 4) Check(patient.Exposure > .4f && !patient.Protected, "Exposure increases outside");
            foreach (string step in definition.actions)
            {
                patient.Apply(step);
                if (step == "pressure" && !visit.earlyResolution)
                    Check(patient.PressureMaintained && !patient.BleedingControlled, "Persistent bleeding needs control");
                if (step == "backblows") Check(patient.CanSpeak == visit.earlyResolution, "Stop exactly on relief");
                if (step == "shelter") Check(!patient.Protected, "Shelter and hand protection are separate");
            }
            Check(patient.Stage == PatientStage.Responding, "No instant normalization");
            float priorLoss = patient.BloodLoss, priorCold = patient.Exposure;
            patient.Advance(10);
            Check(patient.Stable && patient.CanSpeak && patient.BloodLoss == priorLoss && patient.Exposure == priorCold,
                "Observed improvement preserves injury history");
            var critical = new PatientCourse(visit);
            critical.Begin(); critical.Advance(750);
            Check(critical.Escalated && critical.Worsened && critical.Responsiveness == 0f, "Stop responsive drills at loss of responsiveness");
            critical.Apply("monitor");
            Check(!critical.Stable && !critical.CanSpeak, "Escalation cannot reset");
            var learner = new PatientCourse(EmergencyDirector.Rehearse(id, false, seed));
            learner.Begin(); learner.Advance(900); learner.Advance(900);
            Check(!learner.Escalated && learner.Stability >= 25, "Training pauses at a recoverable warning");
            ++count;
        }
        Console.WriteLine($"PASS {count} adult case courses • concurrent response, correction, escalation, partial improvement and unique results");
    }
}
