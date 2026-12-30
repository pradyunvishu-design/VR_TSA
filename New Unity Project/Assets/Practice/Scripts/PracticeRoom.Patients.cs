using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        // Remember which eligible adult was seen last across visits in this play session.
        static readonly System.Collections.Generic.Dictionary<int, bool> lastCastSwap = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCastHistory()
        {
            lastCastSwap.Clear();
        }

        void AssignPatientCast()
        {
            var lead = patients[0].GetComponent<CasePatientAnimation>();
            // Each case has two supplied adult actors and one pediatric bystander.
            int otherAdult = scenarioId == 1 || scenarioId == 2 ? 1 : 2;
            var alternate = patients[otherAdult].GetComponent<CasePatientAnimation>();
            if (!lead || !alternate) return;
            bool swap = session.Presenting ? (Visit.seed&1)!=0 : lastCastSwap.TryGetValue(scenarioId, out bool previous) ? !previous : Random.value < .5f;
            if (swap && !lead.ExchangeAppearance(alternate))
            {
                Debug.LogError("Eligible adult cast could not be bound to the case skeleton.", this);
                return;
            }
            if (!session.Presenting) lastCastSwap[scenarioId] = swap;
        }

        // Pairs of floor marks for the left, middle and right aisles as seen from the entrance.
        // Keep the equipment station, treatment approaches and alpine shelter doorway clear.
        static readonly Vector2[,] patientMarks =
        {
            { new(-4.7f, .2f), new(-3.7f, 1.4f), new(-.6f, -1.4f), new(.75f, .75f), new(4.7f, 1.8f), new(4.1f, -.8f) },    // Café
            { new(-5f, .55f), new(-4.4f, -.95f), new(-.6f, 1.85f), new(.7f, -.45f), new(4.85f, .7f), new(3.6f, -1.65f) }, // Dining
            { new(-4.35f, .45f), new(-5.2f, -.8f), new(-.8f, 1.4f), new(.7f, -1.35f), new(4.65f, 1.6f), new(4f, -1.3f) },  // Road
            { new(-4.5f, 1.25f), new(-3.75f, -1.55f), new(-.55f, -.85f), new(.55f, 1.6f), new(3.85f, 1.7f), new(4.9f, -.8f) }, // Workshop
            { new(-4.75f, -.55f), new(-3.5f, -1.6f), new(-.8f, -.6f), new(.65f, 1.8f), new(4.7f, .7f), new(3.8f, -1.2f) }     // Trail
        };

        public Vector3 PatientMark(int slot, int variation)
        {
            if (slot == 3)
                return variation == 0 ? new Vector3(-3f, 0f, -15f) : new Vector3(3f, 0f, -21f);
            var mark = patientMarks[scenarioId, slot * 2 + variation];
            return new Vector3(mark.x, 0f, mark.y);
        }

        void PlacePatients()
        {
            AssignPatientCast();
            // Shuffle the visual assignment independently of clinical IDs and anatomy.
            foreach (var patient in patients)
            {
                int id = patient.patientId;
                patient.transform.position = PatientMark(Visit.marks[id], Visit.variants[id]);
                string label = Visit.Identifier(id);
                patientLabels[patient.patientId] = label;
                var marker = patient.transform.Find("Patient marker");
                if (marker && marker.TryGetComponent<TextMesh>(out var text)) text.text = "PATIENT " + label;
            }
            Physics.SyncTransforms();
        }
    }
}
