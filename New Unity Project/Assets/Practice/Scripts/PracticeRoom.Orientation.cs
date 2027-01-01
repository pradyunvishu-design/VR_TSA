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
        bool contacted;
        // The clinical clock runs independently. In a scored visit the responder
        // opens their records by checking someone or making an emergency request.
        public bool CaseOpen => EmergencyActive && (!Assessment || contacted ||
            encounter != null && (encounter.SelectedPatient >= 0 || encounter.Has("call")));

        internal void AcknowledgeSituation()
        {
            if (EmergencyActive && !Suspended) contacted = true;
        }

        // Descriptions depend on visible activity and the person rather than
        // whether the scheduler assigned them a clinical record this visit.
        string OrdinaryFinding(Transform person)
        {
            observationLeft = 3.5f;
            if (!CanObserve(person)) return SearchPrompt;
            var actor = CastStage ? CastStage.ActorFor(person) : null;
            if (!actor || actor.Member == null) return "They look over and respond normally.";
            if (actor.Member.Infant) return "The child is alert and looking around.";
            if (actor.Seated) return "They remain seated and look toward you.";
            if (actor.IsTalking) return "Their voice is clear and their breathing looks regular.";
            string name = actor.Member.name;
            int variant = (int)((uint)(Visit.castSeed + name.Length + (name.Length > 0 ? name[0] : 0)) % 4u);
            return variant switch
            {
                0 => "They glance your way and carry on.",
                1 => "They are alert and breathing comfortably.",
                2 => "They look toward you. Their breathing looks regular.",
                _ => "They respond and continue with what they were doing."
            };
        }

        internal bool ShowingWalk => !string.IsNullOrEmpty(loopNote) && string.IsNullOrEmpty(observation);
        internal string OrientationLabel => Scouting ? routeLabel : AtEntrance ? "FIRST MOVE" : HasIntroBrief ? "OPTIONAL WARM-UP" : ShowingWalk ? "VISITOR LOOP" :
            observationLeft > 0 ? "OBSERVATION" : "LOCATION BRIEF";
        public string LocationBrief => Scouting ? routeHint : AtEntrance ? entranceHint : !string.IsNullOrEmpty(observation) ? observation :
            HasIntroBrief ? introBrief : ShowingWalk ? loopNote : Definition.normal;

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
            // Keep the neutral bearings live while an unseen assessed incident
            // develops. Never restart an event or count down an opening twice.
            if (EmergencyActive) return;
            calmTime -= dt;
            if (!routine || routine.ReadyForIncident) readySeconds += dt;
            if (!session.certification && StepIntro(camera, dt))
            {
                opportunity = default;
                return;
            }
            if (calmTime > 0 || readySeconds < ActivityCadence.MinimumActivity(scenarioId, Visit.reactionSeconds)) return;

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
            if (instructor && !distracted && !introActive && !promptedToLook && (observationWait += dt) > 5)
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
