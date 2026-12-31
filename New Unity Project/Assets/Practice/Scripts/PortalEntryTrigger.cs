using UnityEngine;

namespace First180.Practice
{
    public class PortalEntryTrigger : MonoBehaviour
    {
        public PracticePortal portal;
        PracticeSession session;
        bool inside;
        float clearFor;

        void Start() { session = PracticeSession.Get(); }

        bool RestoredDoorway => session && session.IsLatchedReturnDoorway(portal);

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PracticePlayer>()) Enter();
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.GetComponentInParent<PracticePlayer>()) return;
            inside = false;
            clearFor = 0f;
            // Stepping back out of a restored doorway arms it for a later,
            // deliberate visit. Returning to the hub must never bounce.
            if (RestoredDoorway) session.ReleaseHubReturnLatch();
        }

        void Update()
        {
            if (!session) session = PracticeSession.Get();
            if (!RestoredDoorway) { inside = false; clearFor = 0f; return; }
            if (inside) { clearFor = 0f; return; }
            clearFor += Time.deltaTime;
            if (clearFor >= .3f) session.ReleaseHubReturnLatch();
        }

        internal void Enter()
        {
            if (!session) session = PracticeSession.Get();
            if (RestoredDoorway) { inside = true; clearFor = 0f; return; }
            if (portal) portal.Use();
        }
    }
}
