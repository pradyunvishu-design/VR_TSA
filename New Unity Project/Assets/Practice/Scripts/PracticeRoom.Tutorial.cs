using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        TutorialPace introPace;
        ScoutBeacon introArrow;
        bool introClosed, introActive, introPointed, introClose, introMismatch, firstVisit;
        string introBrief;
        float introRefresh;
        ScenarioProp introTarget;
        Collider introHit;

        bool IntroBusy => Suspended || Scouting || session.landingPreview ||
            Talk && (Talk.BusyAtArrival || Talk.ReservedForReply) || !string.IsNullOrEmpty(observation);
        internal bool CanSkipTutorial => introActive && !EmergencyActive && !Scouting && !Suspended;
        internal string ArrivalObjective => !EmergencyActive && !Assessment && !session.Presenting &&
            session.ChallengeActive(scenarioId) ? StoryObjective : "";
        bool HasIntroBrief => CanSkipTutorial && !IntroBusy && !AtEntrance && !string.IsNullOrEmpty(introBrief);

        // A prop selection isn't necessarily a success. A rejected parcel,
        // a printing ticket and a bracket in flight are all incomplete.
        (ScenarioProp target, bool done) ReadIntro() => Layer switch
        {
            CafeActivity cafe => (cafe.IntroControl, cafe.IntroDone),
            DiningActivity dining => (dining.IntroControl, dining.IntroDone),
            ParcelActivity parcel => (parcel.IntroControl, parcel.IntroDone),
            WorkshopActivity shop => (shop.IntroControl, shop.IntroDone),
            TrailActivity trail => (trail.IntroControl, trail.IntroDone),
            _ => default
        };

        static readonly string[] IntroSuccess =
        {
            "Ticket collected. Look up and watch the customers.",
            "Order handled. Look around the tables and watch the diners.",
            "Slip filed. Stay in the walking lane and watch the crew.",
            "Bracket seated. Step back and watch the workers.",
            "Gauge reset. Look along the trail and watch the hikers."
        };
        static readonly string[] IntroInvite =
        {
            "See the arrow over the till? Print a ticket and take it when the paper stops.",
            "Try the lunch counter. Select a roll to put it on the tray.",
            "Find the filing rack in the walking lane. Match a slip to its pocket.",
            "Try the bench under the arrow. Seat the bracket on its pins.",
            "Stand in front of the wind gauge. Reset the peak and watch the needle."
        };

        internal void SkipTutorial()
        {
            if (!CanSkipTutorial) return;
            CloseIntro(IntroBusy ? null : "Watch the people around you. Look for a change in how they move.");
        }

        void CloseIntro(string message)
        {
            introClosed = true;
            introActive = false;
            if (introArrow) introArrow.Hide();
            if (message != null && instructor) instructor.Present(message, RookGesture.Attend);
        }

        // Scout bypasses the normal arrival update. Clear the marker on the
        // same frame as a route, conversation, pause or externally forced onset.
        void LateUpdate()
        {
            if (introArrow && (!introActive || EmergencyActive || IntroBusy)) introArrow.Hide();
        }

        bool StepIntro(Camera camera, float dt)
        {
            if (introClosed || session.Presenting || session.testMode || Assessment ||
                EmergencyActive || !camera || !Layer || !Layer.isActiveAndEnabled || IntroBusy) return false;
            if (!introActive)
            {
                if (session.Learned(scenarioId) || session.Player.Unlocked(scenarioId) || session.StoryActive(scenarioId))
                {
                    introClosed = true;
                    return false;
                }
                introActive = true;
                firstVisit = !session.Player.history.Exists(a => !a.exam && a.room == scenarioId);
            }

            var (target, done) = ReadIntro();
            if (done)
            {
                session.Learn(scenarioId);
                CloseIntro(IntroSuccess[scenarioId]);
                promptedToLook = false;
                observationWait = 0;
                return false;
            }
            if (!target || !target.gameObject.activeInHierarchy)
            {
                CloseIntro(null);
                return false;
            }
            if (introTarget != target)
            {
                introTarget = target;
                introHit = target.GetComponent<Collider>();
                introRefresh = 0;
                introClose = false;
            }
            var eye = camera.transform;
            Vector3 point = introHit && introHit.enabled ? introHit.bounds.center : target.transform.position;
            Vector3 delta = point - eye.position;
            bool protect = introPace.Step(Vector3.ProjectOnPlane(delta, Vector3.up).magnitude, dt);
            if (introPace.Expired)
            {
                CloseIntro(null);
                return false;
            }

            bool ready = target.Available(delta.magnitude);
            bool mismatch = Layer is ParcelActivity parcel && parcel.IntroMismatch;
            if (!AtEntrance && (introRefresh <= introPace.Age || mismatch != introMismatch))
            {
                introRefresh = introPace.Age + .2f;
                string action = target.Prompt;
                string control = VRInteractionManager.Active ? "Point and squeeze the trigger" : "Aim and press E or click";
                string where = scenarioId == 4 && delta.z < 0 && delta.magnitude < 3.5f ?
                    "Move to the front of the gauge" : Bearing(eye, Vector3.ProjectOnPlane(delta, Vector3.up));
                introBrief = action + "\n" + (ready ? control : where);
                if (mismatch && !introMismatch)
                {
                    introMismatch = true;
                    instructor?.Present("That slip came back. Match its number to the pocket.", RookGesture.Correct);
                }
                else if (ready && !introClose)
                {
                    introClose = true;
                    instructor?.Present(action + ". " + control + ".", RookGesture.Point);
                }
                else if (!introPointed && !introClose && introPace.Idle > 3f)
                {
                    introPointed = true;
                    instructor?.Present(IntroInvite[scenarioId], RookGesture.Point);
                }
            }
            if (!AtEntrance && (!introClose || ready))
            {
                if (!introArrow) introArrow = gameObject.AddComponent<ScoutBeacon>();
                // The existing occluded Scout chevron has its tip .56 m
                // above the reference point. Leave the actual target clear.
                introArrow.Show(point - Vector3.up * .42f, eye, session.reducedMotion, true);
            }
            else if (introArrow) introArrow.Hide();
            return firstVisit && protect;
        }
    }
}
