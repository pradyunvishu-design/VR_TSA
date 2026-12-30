using UnityEngine;
using Flat = System.Numerics.Vector2;
using Point3 = System.Numerics.Vector3;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        readonly OrientationWalk walk = new OrientationWalk();
        IncidentWindow opportunity;
        SpatialPanel viewPanel;
        string loopNote = "";
        float observationLeft;
        internal bool ShowingWalk => !string.IsNullOrEmpty(loopNote) && string.IsNullOrEmpty(observation);
        internal string OrientationLabel => ShowingWalk ? "VISITOR LOOP" :
            observationLeft > 0 ? "OBSERVATION" : "LOCATION BRIEF";
        public string LocationBrief => !string.IsNullOrEmpty(observation) ? observation :
            ShowingWalk ? loopNote : Definition.normal;

        public bool ArrivalNeedsSight => Visit == null || Visit.RequiresSight(session && session.CanHearIncident &&
            audioSystem && audioSystem.isActiveAndEnabled && !AudioListener.pause && AudioListener.volume > 0);

        void WalkOrientation()
        {
            var camera = Camera.main;
            bool distracted = !camera || session.landingPreview || Talk && Talk.BusyAtArrival;
            float dt = Time.deltaTime;
            if (!distracted)
            {
                var look = camera.transform;
                loopNote = walk.Step(scenarioId, new Flat(look.position.x, look.position.z),
                    new Flat(look.forward.x, look.forward.z), dt);
                if (observationLeft > 0)
                {
                    observationLeft -= dt;
                    if (observationLeft <= 0) observation = "";
                }
            }
            calmTime -= dt;
            if (!routine || routine.ReadyForIncident) readySeconds += dt;
            if (calmTime > 0 || readySeconds < Visit.reactionSeconds) return;

            bool needsSight = ArrivalNeedsSight;
            float distanceSquared = camera ?
                (patients[0].transform.position + Vector3.up * 1.28f - camera.transform.position).sqrMagnitude :
                float.PositiveInfinity;
            bool inSight = !distracted && needsSight && distanceSquared <= IncidentWindow.Radius*IncidentWindow.Radius &&
                LeadInView(camera);
            if (opportunity.Advance(dt, distanceSquared, distracted, needsSight, inSight))
            {
                BeginEmergency();
                return;
            }
            if (instructor && !distracted && !promptedToLook && (observationWait += dt) > 5)
            {
                instructor.Present("Walk the visitor loop. Turn to look at both ends and watch how people move.");
                promptedToLook = true;
            }
        }

        bool BlockedAtArrival(Camera camera, Vector3 point)
        {
            if (!VRInteractionManager.Active)
                return PointerOverUI(camera.WorldToScreenPoint(point));
            if (!viewPanel) TryGetComponent(out viewPanel);
            return viewPanel && viewPanel.Covers(camera.transform.position, point) ||
                instructor && instructor.Covers(camera.transform.position, point);
        }

        static Point3 Position3(Vector3 point) => new Point3(point.x, point.y, point.z);
    }
}
