using UnityEngine;

namespace First180.Practice
{
    public class PracticePortal : MonoBehaviour
    {
        public const float SelectionRange = 12f;
        public int scenarioId;
        public string label;
        public bool certification, returnToHub;
        public void Use()
        {
            var session=PracticeSession.Get();
            var room=FindAnyObjectByType<PracticeRoom>();
            if(session.loading || session.Presenting || session.dashboard || (room && (room.Paused || room.result!=null))) return;
            if(returnToHub)
            {
                if (!session.certification) session.BackToHub();
                else if (room) room.OfferReturn();
            }
            else if(certification) session.StartCertification();
            else session.StartTraining(scenarioId);
        }
        internal bool CanSelect(float distance) => distance <= SelectionRange;

        void OnTriggerEnter(Collider other)
        {
            if(other.GetComponentInParent<PracticePlayer>()!=null) Use();
        }
    }
}
