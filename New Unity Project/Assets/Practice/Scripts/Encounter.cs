using System;
using System.Collections.Generic;

namespace First180.Practice
{
    public enum ActionKind { Treatment, Priority, Diagnosis, Technique, Observation, Condition, Communication, Milestone }
    public enum CareDecision { NotReady, Recorded, AlreadyDone, Recheck, WrongPatient, Unsafe, OutOfOrder }

    [Serializable]
    public sealed class ActionRecord
    {
        public string action, detail;
        public float seconds;
        public bool correct, scored, critical;
        public ActionKind kind;
        public ActionRecord(string a, float s, bool c, ActionKind type = ActionKind.Treatment,
            bool counts = true, bool risk = false, string note = "")
        {
            action = a;
            seconds = s;
            correct = c;
            kind = type;
            scored = counts;
            critical = counts && !c && risk;
            detail = note ?? "";
        }
    }

    [Serializable]
    public sealed class CaseResult
    {
        public int scenario, mistakes, stepsCompleted, stepsRequired, diagnosis, priority, quality, efficiency, score;
        public int correctActions, incorrectActions, criticalMistakes;
        // Optional practice feedback. Neither medical scoring nor the pass decision reads these.
        public int precision = -1, skillStars, cleanStreak, skillBest = -1;
        public string controlMethod = "";
        public int firstPriority = -1, firstDiagnosis = -1, finalPriority = -1, finalDiagnosis = -1;
        public float seconds, firstActionSeconds = -1f, recognitionSeconds = -1f, diagnosisSeconds = -1f;
        public float firstInterventionSeconds = -1f, treatmentSeconds = -1f, callSeconds = -1f;
        public float securedSeconds = -1f, timeBudget, initialStability, finalStability;
        public bool completed, timedOut, patientStabilized, patientWorsened, escalated;
        public string nextPractice = "", ending = "", patientLetter = "";
        public List<ActionRecord> events = new List<ActionRecord>();
        public string[] missingSteps = Array.Empty<string>();
    }

    /// <summary>Owns one run. Scored decisions are separate from observations,
    /// physical events and feedback. When a choice changes, retain the original attempt.</summary>
    public sealed class Encounter
    {
        public readonly ScenarioDefinition definition;
        public readonly bool certification;
        public int Step { get; private set; }
        public int Mistakes { get; private set; }
        public int SelectedPatient { get; private set; } = -1;
        public int DiagnosedAs { get; private set; } = -1;
        public int InitialPriority { get; private set; } = -1;
        public int InitialDiagnosis { get; private set; } = -1;
        public bool FirstRecognitionCorrect { get; private set; }
        public bool Finished => frozen != null;
        internal bool Produced(CaseResult result) => result!=null && ReferenceEquals(frozen,result);
        bool inaccessible;
        bool Skip(int i) => inaccessible && definition.actions[i] == "preserve";
        int Required => done.Length - (inaccessible ? 1 : 0);
        public int RequiredSteps => Required;
        public bool CareComplete => Step == Required;
        public bool RecoveryRequired => definition.id == 3 && !inaccessible &&
            Array.IndexOf(definition.actions,"preserve") >= 0 && !Has("preserve");

        // A blocked delivery must never send the player through an unsafe part of the
        // workplace, or grant credit for packaging that the player did not perform.
        internal bool RecoveryBlocked(float time)
        {
            if (Finished || !RecoveryRequired || !Has("tourniquet")) return false;
            inaccessible = true;
            Note("recovery_unavailable",time,"No safe delivery point. Report to responders.",ActionKind.Condition);
            return true;
        }
        public bool ReadyForHandoff => CareComplete && SelectedPatient == 0 && DiagnosedAs >= 0;
        public readonly List<ActionRecord> events = new List<ActionRecord>();
        readonly bool[] done;
        CaseResult frozen;
        int informational;
        float lastTime;
        public CareDecision LastDecision { get; private set; }
        public int NextIndex
        {
            get
            {
                for (int i = 0; i < done.Length; i++) if (!done[i] && !Skip(i)) return i;
                return -1;
            }
        }
        public string NextAction => CareComplete ? "" : definition.actions[NextIndex];
        public string NextInstruction => CareComplete ? "Review your assessment and hand over." :
            definition.instructions[NextIndex];

        public Encounter(int scenario, bool cert, ScenarioDefinition custom = null)
        {
            if (scenario < 0 || scenario >= ScenarioCatalog.All.Length) throw new ArgumentOutOfRangeException(nameof(scenario));
            definition = custom ?? ScenarioCatalog.All[scenario];
            if (definition.id != scenario || definition.actions == null || definition.instructions == null ||
                definition.actions.Length == 0 || definition.instructions.Length != definition.actions.Length)
                throw new ArgumentException("A case needs a matching definition and one instruction per step.", nameof(custom));
            done = new bool[definition.actions.Length];
            certification = cert;
        }

        float Clock(float value)
        {
            if (!float.IsNaN(value) && !float.IsInfinity(value)) lastTime = Math.Max(lastTime, value);
            return lastTime;
        }

        void Decision(string name, float seconds, bool ok, ActionKind kind, bool risk = false, string detail = "")
        {
            if (!ok) Mistakes++;
            events.Add(new ActionRecord(name, Clock(seconds), ok, kind, true, risk, detail));
        }

        // Keep critical transitions separate from the cap on repeated incidental events.
        public void Note(string label, float seconds, string detail = "", ActionKind kind = ActionKind.Observation)
        {
            if (Finished || string.IsNullOrEmpty(label)) return;
            if (kind != ActionKind.Condition && kind != ActionKind.Milestone)
            {
                if (informational >= 96) return;
                if (events.Count > 0 && events[events.Count - 1].action == label &&
                    seconds - events[events.Count - 1].seconds < 1.5f) return;
                informational++;
            }
            events.Add(new ActionRecord(label, Clock(seconds), true, kind, false, false, detail));
        }

        public bool Has(string action)
        {
            int step = Array.IndexOf(definition.actions, action);
            return step >= 0 && done[step];
        }

        public void PlacementError(string action, float seconds, string note = "")
        {
            if (Finished || Array.IndexOf(ScenarioCatalog.ActionIds, action) < 0) return;
            // A committed placement on the wrong site is a technique error. A miss in
            // empty space, release or tracking loss never reaches this method.
            Decision("placement:" + action, seconds, false, ActionKind.Technique, false, note);
        }

        public bool ChoosePatient(int patient, float seconds)
        {
            if (Finished || patient < 0 || patient > 2 || SelectedPatient == patient) return false;
            bool correct = patient == 0;
            if (InitialPriority < 0) InitialPriority = patient;
            Decision("prioritize:" + patient, seconds, correct, ActionKind.Priority);
            if (correct || certification)
            {
                if (SelectedPatient >= 0) DiagnosedAs = -1;
                SelectedPatient = patient;
            }
            return correct;
        }

        public bool Diagnose(int diagnosis, float seconds)
        {
            if (Finished || SelectedPatient < 0 || diagnosis == DiagnosedAs ||
                diagnosis < 0 || diagnosis >= ScenarioCatalog.All.Length) return false;
            bool correct = diagnosis == definition.id && SelectedPatient == 0;
            if (InitialDiagnosis < 0)
            {
                InitialDiagnosis = diagnosis;
                FirstRecognitionCorrect = correct;
            }
            Decision("diagnose:" + diagnosis, seconds, correct, ActionKind.Diagnosis);
            if (correct || certification) DiagnosedAs = diagnosis;
            return correct;
        }

        // Emergency activation may happen before, during or after the start of care.
        // All other treatment prerequisites retain their authored, condition-specific order.
        public CareDecision Evaluate(string action)
        {
            if (Finished || Array.IndexOf(ScenarioCatalog.ActionIds, action) < 0) return CareDecision.NotReady;
            if (action != "call" && SelectedPatient < 0) return CareDecision.NotReady;
            if (action != "call" && SelectedPatient != 0)
                return action == "monitor" || action == "safety" ? CareDecision.Recheck : CareDecision.WrongPatient;
            if (inaccessible && action == "preserve") return CareDecision.Unsafe;
            if (Has(action))
            {
                if (action == "backblows" || action == "thrusts" || action == "epinephrine")
                    return CareDecision.Unsafe;
                return CareDecision.AlreadyDone;
            }
            int index = Array.IndexOf(definition.actions, action);
            if (index < 0)
            {
                if (action == "water" && definition.id == 4) return CareDecision.Recheck;
                return CareDecision.Unsafe;
            }
            if (action == "call") return CareDecision.Recorded;
            for (int i = 0; i < index; i++)
            {
                if (done[i] || Skip(i)) continue;
                if (definition.actions[i] == "call") continue;
                if (action == "monitor") return CareDecision.Recheck;
                return CareDecision.OutOfOrder;
            }
            return CareDecision.Recorded;
        }

        public bool Perform(string action, float seconds)
        {
            if (Finished) return false;
            LastDecision = Evaluate(action);
            switch (LastDecision)
            {
                case CareDecision.NotReady:
                case CareDecision.AlreadyDone:
                    return false;
                case CareDecision.Recheck:
                    Note("check:" + action, seconds);
                    return false;
                case CareDecision.Recorded:
                    done[Array.IndexOf(definition.actions, action)] = true;
                    Step++;
                    Decision(action, seconds, true, ActionKind.Treatment);
                    return true;
                default:
                    Decision(action, seconds, false, ActionKind.Treatment,
                        LastDecision == CareDecision.Unsafe || LastDecision == CareDecision.WrongPatient,
                        LastDecision.ToString());
                    return false;
            }
        }

        public CaseResult Finish(float seconds, bool timeout = false, bool escalated = false)
        {
            if (frozen != null) return frozen;
            float elapsed = Clock(seconds);
            bool expired = timeout || (certification && elapsed >= definition.timeLimit);
            bool completed = ReadyForHandoff && DiagnosedAs == definition.id && !expired && !escalated;
            var gaps = new List<string>();
            for (int i = 0; i < done.Length; ++i) if (!done[i] && !Skip(i)) gaps.Add(definition.actions[i]);

            frozen = new CaseResult
            {
                scenario = definition.id, mistakes = Mistakes, stepsCompleted = Step, stepsRequired = Required,
                diagnosis = FirstRecognitionCorrect ? 100 : 0, priority = InitialPriority == 0 ? 100 : 0,
                firstPriority = InitialPriority, firstDiagnosis = InitialDiagnosis,
                finalPriority = SelectedPatient, finalDiagnosis = DiagnosedAs,
                seconds = elapsed, timeBudget = definition.timeLimit,
                completed = completed, timedOut = expired, escalated = escalated,
                events = new List<ActionRecord>(events), missingSteps = gaps.ToArray(), incorrectActions = Mistakes,
                patientStabilized = completed, patientWorsened = escalated
            };
            CaseMetrics.Calculate(frozen, certification);
            if (inaccessible && !certification)
            {
                frozen.score = Math.Min(frozen.score,99);
                frozen.ending = "Recovery exercise unavailable";
                frozen.nextPractice = "The kit could not be placed safely. Repeat the workshop for the packing exercise.";
            }
            return frozen;
        }
    }

    public static class PracticeRules
    {
        public static bool CanCertify(int[] scores) => scores!=null && scores.Length==5 && Array.TrueForAll(scores,x=>x==100);
        public static int[] ShuffledOrder(Random random)
        {
            int[] order={0,1,2,3,4};
            for(int i=4;i>0;i--) { int j=random.Next(i+1); int value=order[i];order[i]=order[j];order[j]=value; }
            return order;
        }
    }
}
