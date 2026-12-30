using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        bool diagnosisDeferred;
        public bool CanRevise => encounter != null && EmergencyActive && !Suspended;
        public bool Assessment => session && session.certification;
        public event System.Action<string, bool> ActionCommitted;

        public string Findings(int id)
        {
            if (!EmergencyActive || id < 0 || id >= patients.Length) return "";
            if (id != 0) return id == Visit.minorInjury ?
                "A small scrape on one hand. They answer in full sentences and the bleeding is slight." :
                "They are shaken but respond clearly and report no injury.";
            if (Primary && Primary.Course != null)
            {
                if (Primary.Course.BleedingControlled && !Primary.Course.Treated)
                    return "No fresh blood is appearing. The worker is still pale.";
                if (scenarioId == 3 && encounter.Has("tourniquet") && !encounter.Has("preserve"))
                    return encounter.RecoveryRequired ?
                        "No fresh bleeding. A coworker has set down a case and a covered package nearby." :
                        "No fresh bleeding. Staff report there is no safely recovered package.";
                if (!string.IsNullOrEmpty(Primary.Course.Change)) return Primary.Course.Change;
            }
            return updatedObservation ?? Definition.symptoms;
        }

        public void ReviewPatient()
        {
            if (!CanRevise || encounter.SelectedPatient < 0) return;
            RevisingPriority = true;
            RevisingDiagnosis = false;
            inspected = -1;
            observation = "";
        }

        public void ReviewDiagnosis()
        {
            if (!CanRevise || encounter.SelectedPatient < 0) return;
            RevisingDiagnosis = true;
            RevisingPriority = false;
            inspected = encounter.SelectedPatient;
            observation = Findings(inspected);
        }

        public void ReturnToCare()
        {
            if (!CanRevise || encounter.SelectedPatient < 0) return;
            RevisingDiagnosis = RevisingPriority = false;
            diagnosisDeferred = true;
            inspected = encounter.SelectedPatient;
            observation = Findings(inspected);
            if (!Assessment)
            {
                feedback = encounter.NextInstruction;
                PresentInstruction();
            }
        }

        public void ChoosePatient(int id)
        {
            if (!CanRevise || !SelectingPatient || inspected != id || id < 0 || id >= patients.Length ||
                !CanObserve(patients[id].transform)) return;
            if (id == encounter.SelectedPatient) { ReturnToCare(); return; }
            if (encounter.SelectedPatient >= 0 && (Assessment || id == 0) &&
                TryGetComponent<TreatmentManager>(out var care)) care.EndContact();
            bool correct = encounter.ChoosePatient(id, elapsed);
            diagnosisDeferred = false;
            RevisingPriority = false;
            RevisingDiagnosis = false;
            if (encounter.SelectedPatient >= 0) Inspect(encounter.SelectedPatient);
            feedback = Assessment ? "Patient selection recorded." :
                correct ? "You found the most urgent patient. Start safe care now. You can record the condition as you work." :
                "Compare breathing, responsiveness and serious bleeding. A small scrape can wait. Check again.";
            PresentInstruction(correct?RookGesture.Explain:RookGesture.Correct);
        }

        public void Diagnose(int id)
        {
            if (!CanRevise || encounter.SelectedPatient < 0 || id < 0 || id >= ScenarioCatalog.All.Length) return;
            if (encounter.DiagnosedAs == id) { ReturnToCare(); return; }
            bool correct = encounter.Diagnose(id, elapsed);
            if (correct || Assessment)
            {
                diagnosisDeferred = false;
                RevisingDiagnosis = false;
                RevisingPriority = false;
            }
            feedback = Assessment ? "Assessment recorded." : correct ?
                "That's right. " + encounter.NextInstruction : "That doesn't fit the observations. Check the signs again.";
            PresentInstruction(correct?RookGesture.Explain:RookGesture.Correct);
            if (!Assessment && encounter.ReadyForHandoff) Complete();
        }

        internal void CoachTechnique(string note)
        {
            if (Assessment || Suspended || !EmergencyActive || string.IsNullOrWhiteSpace(note)) return;
            feedback = note;
            PresentInstruction();
        }

        public void Perform(string action) => TryAction(action);

        public bool TryAction(string action)
        {
            if (!CanRevise || string.IsNullOrEmpty(action) ||
                (lastActionId == action && elapsed - lastActionAt < .23f)) return false;
            var decision = encounter.Evaluate(action);
            if (decision == CareDecision.NotReady || decision == CareDecision.AlreadyDone) return false;
            lastActionId = action;
            lastActionAt = elapsed;
            // Rechecking too early is observation, not a false cure or critical mistake.
            if (decision == CareDecision.Recheck || (action == "monitor" && Primary && !Primary.stabilized))
            {
                encounter.Note("check:" + action, elapsed, action == "water" ?
                    "A drink was considered. It is not a hand treatment." : "Checked the patient again");
                if (encounter.SelectedPatient >= 0) observation = Findings(encounter.SelectedPatient);
                if (!Assessment)
                {
                    feedback = action == "water" ? "A drink won't protect this hand. " + encounter.NextInstruction :
                        "Keep watching for changes. " + encounter.NextInstruction;
                    PresentInstruction();
                }
                return false;
            }
            bool correct = encounter.Perform(action, elapsed);
            if (Layer) Layer.Care(action, correct);
            if (!Assessment && audioSystem) audioSystem.Feedback(correct);
            if (Primary) Primary.Apply(action, correct);
            ActionCommitted?.Invoke(action, correct);
            if (result != null) return correct;
            if (correct && action == "shelter") LeaveExposure();
            if (correct && action == "tourniquet" && scenarioId == 3)
            {
                if (encounter.RecoveryRequired && TryGetComponent<TreatmentManager>(out var kit))
                    kit.DeliverRecovery();
                if (!encounter.RecoveryRequired)
                    encounter.Note("visitor_report",elapsed,"Staff cannot safely retrieve a part from the guarded area.");
            }
            if (correct && action != "call" && encounter.SelectedPatient == 0)
                observation = updatedObservation = scenarioId == 3 && action == "tourniquet" ?
                    Findings(0) : ActionObservation(action);
            if (Assessment)
            {
                // Neutral acknowledgement only. A manual handoff ends a certification
                // case so the learner can revise a decision without a "finished" hint.
                feedback = "Action recorded.";
            }
            else
            {
                if (correct)
                    feedback = encounter.CareComplete && encounter.DiagnosedAs < 0 ?
                        "You've completed the physical care. Now record the condition for handoff." :
                        Confirmation(action) + " " + encounter.NextInstruction;
                else feedback = (decision == CareDecision.OutOfOrder ?
                    "Check the last step before continuing." : ScenarioCatalog.WhyWrong(action, scenarioId)) +
                    " " + encounter.NextInstruction;
                PresentInstruction(correct?RookGesture.Explain:RookGesture.Correct);
                if (encounter.ReadyForHandoff) Complete();
                else if (encounter.CareComplete) ReviewDiagnosis();
            }
            return correct;
        }

        string ActionObservation(string action)
        {
            if (Primary && Primary.Course != null && !string.IsNullOrEmpty(Primary.Course.Change))
                return Primary.Course.Change;
            return action switch
            {
                "pressure" => "Fresh blood is still appearing through the dressing.",
                "backblows" => "The diner still cannot speak or breathe normally.",
                "shelter" => "Out of the wind. The hiker is alert. Their fingers remain numb.",
                _ => updatedObservation ?? Definition.symptoms
            };
        }

        string Confirmation(string action) => action switch
        {
            "call" => "The emergency call is confirmed.",
            "safety" when scenarioId==0 && TryGetComponent<TreatmentManager>(out var kit) && kit.HasPersonalDevice =>
                kit.Assisted ? "Permission given. Select the customer’s waist pouch with E or grip." :
                "Permission given. Grasp the orange pull on the waist pouch, then slide it along the track.",
            "safety" => "Scene and patient checked.",
            "pressure" => earlyResponse ? "Bleeding stopped. Maintain control." : "Pressure is being maintained.",
            "tourniquet" when scenarioId==3 && encounter.RecoveryRequired =>
                "Secured. Time recorded. A coworker brought a case. Take its handle with E or grip.",
            "tourniquet" => "Secured. Time recorded.",
            "epinephrine" => "The trainer activated.",
            "backblows" when !earlyResponse => "The diner is still choking.",
            "backblows" or "thrusts" => "The obstruction cleared. Stop now.",
            "protect" => "The hand is protected.",
            _ => "Good work."
        };

        void LeaveExposure()
        {
            // The portable dry layer represents shelter from wind. Keep the person,
            // hand targets and player together instead of teleporting just the patient.
            encounter.Note("windbreak", elapsed, "Protected from wind and cold", ActionKind.Milestone);
        }

        public void RecordPlacementError(string action, string explanation = "")
        {
            if (!CanRevise || encounter.SelectedPatient < 0 || string.IsNullOrEmpty(action)) return;
            encounter.PlacementError(action, elapsed, explanation);
            feedback = Assessment ? "Action recorded." : "Incorrect placement. " +
                (string.IsNullOrEmpty(explanation) ? "Check the target and reposition the tool." : explanation);
            if (!Assessment && audioSystem) audioSystem.Feedback(false);
            PresentInstruction(RookGesture.Correct);
        }

        public void Complete(bool timeout = false)
        {
            if (result != null || encounter == null || !EmergencyActive) return;
            bool escalated = Primary && Primary.Course != null && Primary.Course.Escalated;
            if (!timeout && !escalated && TryGetComponent<TreatmentManager>(out var care)) care.EndContact();
            encounter.Note(escalated ? "escalation" : timeout ? "timeout" : "handoff", elapsed,
                escalated ? "Simulated emergency team took over" : timeout ? "Case clock expired" : "Submitted for handoff",
                ActionKind.Milestone);
            result = encounter.Finish(elapsed, timeout, escalated);
            if (Primary)
            {
                result.patientStabilized = Primary.stabilized;
                result.patientWorsened = Primary.Worsened;
                result.initialStability = Visit.stability;
                result.finalStability = Primary.stability;
                result.patientLetter = patientLabels[0];
                if (!result.patientStabilized && result.completed)
                {
                    result.completed = false;
                    result.ending = "Handover before stabilization";
                    result.nextPractice = "Watch for a change in breathing, bleeding or responsiveness before handoff.";
                    result.score = Mathf.Min(99, result.score);
                }
            }
            if (routine) routine.CancelDelivery();
            if (!Assessment && audioSystem) audioSystem.Feedback(result.completed);
            if (instructor)
                instructor.Present(result.score == 100 ? "You mastered this scenario." : result.nextPractice,
                    result.score==100 ? RookGesture.Celebrate : RookGesture.Explain);
            session.Record(result);
        }
    }
}
