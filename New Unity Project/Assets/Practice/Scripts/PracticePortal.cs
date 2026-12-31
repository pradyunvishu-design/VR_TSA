using UnityEngine;

namespace First180.Practice
{
    public class PracticePortal : MonoBehaviour
    {
        public const float SelectionRange = 12f;
        public int scenarioId;
        public string label;
        public bool certification, returnToHub;

        // Scenario return doors are solid panels, so walking into one never
        // raised a trigger. Give them a runtime walk-in volume as well as the
        // existing ray selection, keeping the panel itself solid.
        void Awake()
        {
#if !PULSE_TESTS
            if (!GetComponent<PortalGlow>()) gameObject.AddComponent<PortalGlow>();
#endif
            if (!returnToHub || GetComponentInChildren<PortalEntryTrigger>(true)) return;
            var volume = new GameObject("Walk-in exit volume");
            volume.transform.SetParent(transform, false);
            var box = volume.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(2.6f, 2.6f, 2.4f);
            var body = volume.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            volume.AddComponent<PortalEntryTrigger>().portal = this;
        }

        public void Use()
        {
            var session=PracticeSession.Get();
            var room=FindAnyObjectByType<PracticeRoom>();
            if(session.loading || session.Presenting || session.dashboard || (room && room.Paused)) return;
            if(returnToHub)
            {
                // In training the labelled return door still leaves after the
                // debrief is shown. Certification keeps its guarded pause offer
                // (OfferReturn ignores a finished round on its own).
                if (!session.certification) session.BackToHub();
                else if (room) room.OfferReturn();
            }
            else if(certification) session.StartCertification();
            else
            {
                if (session.IsLatchedReturnDoorway(this)) return;
                session.RememberHubEntrance(this); session.StartTraining(scenarioId);
            }
        }
        internal bool CanSelect(float distance) => distance <= SelectionRange;

        void OnTriggerEnter(Collider other)
        {
            if(other.GetComponentInParent<PracticePlayer>()!=null) Use();
        }
    }
}
