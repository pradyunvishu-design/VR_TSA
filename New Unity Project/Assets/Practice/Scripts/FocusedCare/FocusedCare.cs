using UnityEngine;

namespace First180.Practice
{
    // A presentation state within the running case. No extra encounter clock or patient.
    [DisallowMultipleComponent, DefaultExecutionOrder(670)]
    public sealed partial class FocusedCare : MonoBehaviour
    {
        PracticeRoom room;
        TreatmentManager care;
        PracticeSession session;
        PracticeAudio sound;
        Camera eye;
        int focused = -1, steppedBack = -1;
        bool established;
        float blend;

        public bool Active => focused >= 0 && Ready && Patient == focused;
        public bool Ready => Eligible && Near(3.15f);
        int Patient => room && room.encounter != null ? room.encounter.SelectedPatient : -1;
        bool Eligible => isActiveAndEnabled && room && session && care && room.EmergencyActive &&
            !room.Suspended && !session.Presenting && !session.dashboard &&
            !room.SelectingPatient && !room.SelectingCondition &&
            room.patients != null && (uint)Patient < (uint)room.patients.Length && room.patients[Patient];

        void Awake()
        {
            room = GetComponent<PracticeRoom>();
            tint = new MaterialPropertyBlock();
            Fade = Shader.PropertyToID("_FocusFade");
            care = GetComponent<TreatmentManager>();
            sound = GetComponent<PracticeAudio>();
            session = PracticeSession.Instance;
            eye = Camera.main;
        }

        bool Near(float metres)
        {
            if (!eye) return false;
            var direction = room.patients[Patient].transform.position - eye.transform.position;
            direction.y = 0;
            return direction.sqrMagnitude <= metres * metres;
        }

        public void Enter()
        {
            if (!Ready || Active) return;
            steppedBack = -1;
            focused = Patient;
            ResetSelection();
            EnsureTray();
            EnsureAudience();
            if (room.Routine) room.Routine.ClearWorkingArea(room.patients[focused].transform.position);
            if (!established)
            {
                established = true;
                BeginOverview();
            }
        }

        public void StepBack()
        {
            // Explicit exit is sticky. Opening a phone or taking a small step must not undo it.
            steppedBack = Patient;
            Exit();
        }

        void Exit()
        {
            focused = -1;
            ResetSelection();
            StopOverview();
        }

        void LateUpdate()
        {
            if (!room || !session || !care) return;
            if (!eye) eye = Camera.main;
            if (steppedBack >= 0 && steppedBack != Patient) steppedBack = -1;
            if (room.Paused)
            {
                StopOverview();
                return;
            }
            if (focused >= 0 && !Active) Exit();
            if (focused < 0 && !session.testMode && steppedBack < 0 && Eligible && Near(2.25f) &&
                !(room.Talk && room.Talk.OwnsInput))
                Enter();

            bool working = Active;
            if (working || carried) TrackStock(working);
            if (room.result != null || session.loading) EmptyTray();
            if (working)
            {
                UpdateOverview();
                RefreshSelection();
            }

            // Talking is always available. Bring the witnesses back into view when addressing them.
            bool isolate = working && !(room.Talk && room.Talk.OwnsInput);
            float target = isolate ? 1f : 0f;
            blend = session.reducedMotion ? target :
                Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime * (isolate ? 2.4f : 5f));
            if (sound && blend > 0) sound.SettleVenue(blend);
            UpdateAudience(blend);
            UpdatePortrait(blend);
        }

        void OnDisable()
        {
            Exit();
            blend = 0;
            ReleasePortrait();
            RestoreAudience();
            EmptyTray();
        }
    }

    public partial class PracticeAudio
    {
        // Called after the room bus has computed fresh per-source gains for this frame.
        // Leave incident cues, voices, patient, tools and kit-delivery sounds untouched.
        internal void SettleVenue(float mix)
        {
            if (!isActiveAndEnabled) return;
            float gain = Mathf.Lerp(1f, .32f, mix);
            if (ambience) ambience.volume *= gain;
            if (spots == null) return;
            foreach (var spot in spots)
                if (spot?.point != null && spot.point.source) spot.point.source.volume *= gain;
        }
    }
}
