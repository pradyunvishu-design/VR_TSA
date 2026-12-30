using UnityEngine;

namespace First180.Practice
{
    /// <summary>Inspector values drive the simulation's animation, sound and handoff.
    /// They do not describe a real patient or an expected physiological timeline.</summary>
    public class PatientManager : MonoBehaviour
    {
        public float heartRate = 76, breathing = 1, bloodLoss, airway = 1, consciousness = 1, pain, severity, stability = 100;
        public bool treated, stabilized, bleedingControlled;
        public string treatmentStatus = "Awaiting assessment";
        public float deteriorationRate = .3f;
        [SerializeField] PatientStage stage;
        public PatientCourse Course { get; private set; }
        public PatientStage Stage => stage;
        public bool Worsened => Course != null && Course.Worsened;
        public bool CanSpeak => Course == null || !room.EmergencyActive || Course.CanSpeak;
        public event System.Action<PatientStage> Changed;
        PracticeRoom room;
        PracticePatient patient;

        public void Initialize(PracticeRoom owner, PracticePatient person)
        {
            room = owner;
            patient = person;
            if (patient.patientId == 0 && room.Visit != null)
            {
                Course = new PatientCourse(room.Visit);
                deteriorationRate = room.Visit.lossRate;
                Synchronize();
            }
        }

        internal void Begin()
        {
            if (Course == null)
            {
                if (patient && patient.patientId == room.Visit.minorInjury)
                {
                    pain = 1.5f;
                    heartRate = 88f;
                    treatmentStatus = "Alert and responsive";
                }
                return;
            }
            Course.Begin();
            Synchronize();
        }

        public void Tick(float dt)
        {
            if (!room || Course == null || !room.EmergencyActive || room.Suspended || room.result != null) return;
            Course.Advance(dt);
            Synchronize();
        }

        void Update() => Tick(Time.deltaTime);

        public void Apply(string action, bool correct)
        {
            if (Course == null || !room || room.result != null || !room.EmergencyActive) return;
            if (correct)
            {
                Course.Apply(action);
                treatmentStatus = ScenarioCatalog.Label(action);
            }
            else if (room.encounter.LastDecision == CareDecision.Unsafe)
            {
                Course.Harm();
                treatmentStatus = "Unsafe attempt recorded";
            }
            Synchronize();
        }

        void Synchronize()
        {
            var previous = stage;
            stage = Course.Stage;
            stability = Course.Stability;
            severity = Course.Severity;
            pain = Course.Pain;
            airway = Course.Airway;
            breathing = Course.Breathing;
            bloodLoss = Course.BloodLoss;
            heartRate = Course.HeartRate;
            consciousness = Course.Responsiveness;
            treated = Course.Treated;
            bleedingControlled = Course.BleedingControlled;
            stabilized = Course.Stable;
            if (previous == stage) return;
            if (room.encounter != null && stage != PatientStage.Ordinary)
                room.encounter.Note("condition:" + stage, room.elapsed,
                    stage == PatientStage.Struggling ? "First visible change" : Course.Change, ActionKind.Condition);
            Changed?.Invoke(stage);
            if (stage == PatientStage.Escalated) room.Complete();
        }
    }
}
