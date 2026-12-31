using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        ConfirmPress pauseDecision;
        bool TrainingHub => scenarioId<0 && !session.dashboard;
        bool RecordedAndDone => session.dashboard || result!=null && !session.certification;
        internal bool AskingForConfirmation => Paused && pauseDecision.Ready(Time.unscaledTime);
        internal string PauseQuestion => TrainingHub ?
            "Erase all five training scores? Resume to keep them." :
            session.certification ?
            "Leave all five cases? This certification run will end. Resume to keep going." :
            "Leave this case? This attempt will end. Resume to keep going.";
        internal string PauseAction => TrainingHub ?
            AskingForConfirmation ? "Confirm reset" : "Reset scores" :
            AskingForConfirmation ? "Confirm leave" : "Return to hub";

        internal void CancelPauseDecision() => pauseDecision.Cancel();

        // A click, grip, or crossing any return volume is just the first
        // gesture. Never let a second physics event confirm a destructive exit.
        // Training rooms use it for the care-card shortcut, certification for
        // a walk-in return door; both land on the same guarded pause prompt.
        internal void OfferReturn()
        {
            if (!session || session.dashboard || session.loading ||
                session.Presenting || scenarioId<0 || Paused || result!=null) return;
            TogglePause();
            pauseDecision.Confirm(Time.unscaledTime,.65f);
        }

        internal void PressPauseAction()
        {
            if (!Paused || !session || session.loading || session.Presenting) return;
            if (!RecordedAndDone && !pauseDecision.Confirm(Time.unscaledTime,.65f)) return;
            if (TrainingHub) session.ResetTraining();
            else { TogglePause(); session.BackToHub(); }
        }
    }
}
