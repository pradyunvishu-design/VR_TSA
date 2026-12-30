namespace First180.Practice
{
    public partial class PracticeRoom
    {
        bool awaitingInspection;
        internal bool GuardOutstanding(out TreatmentManager kit)
        {
            kit=null;
            return !Assessment && scenarioId==0 && TryGetComponent(out kit) && kit.InspectionDue;
        }

        // Continue to accept the patient's response and observations. An
        // interrupted equipment check is a task to resume, not a second dose.
        void FinishTraining()
        {
            awaitingInspection=false;
            if (!CanRevise || Assessment || !encounter.ReadyForHandoff) return;
            if (GuardOutstanding(out var kit))
            {
                awaitingInspection=true;
                CoachTechnique(kit.InspectionHint);
                return;
            }
            Complete();
        }

        void CheckPendingInspection()
        {
            if (awaitingInspection && !GuardOutstanding(out _)) FinishTraining();
        }
    }
}
