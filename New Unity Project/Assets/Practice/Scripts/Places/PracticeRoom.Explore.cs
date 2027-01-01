using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        static readonly string[] FirstStop = { "Book exchange", "Fruit market", "Parcel stacks", "Prototype bench", "Lift deck" };
        static readonly string[] LastStop = { "Coffee counter", "Dining hall", "Dispatch floor", "Assembly floor", "Refuge approach" };
        internal bool CanScout => court && !session.certification && !session.Presenting && !EmergencyActive && !Suspended;
        internal bool Scouting { get; private set; }
        internal string RouteAction => Scouting ? "End walk and train   ·   "+stops+"/3" : stops==3 ? "Replay walk   ·   3/3" :
            stops>0 ? "Resume walk   ·   "+stops+"/3" : "Scout route   ·   Optional";
        internal Vector3 ScoutTarget => stops switch
        {
            0 => court.TransformPoint((Visit.castSeed & 1)==0 ? -2.25f : 2.25f,0,-3.35f),
            1 => new Vector3(-2.95f,0,-20.05f),
            _ => new Vector3(0,0,-4.55f)
        };
        bool AtEntrance => CanScout && atEntrance && string.IsNullOrEmpty(observation);
        bool atEntrance;
        int stops, lastToggle=-1;
        Vector3 lastPoint;
        string routeLabel,routeHint,entranceHint;
        float nextHint;
        ScoutBeacon beacon;

        internal void ToggleScout()
        {
            if (!CanScout || lastToggle==Time.frameCount || session.landingPreview || Talk && Talk.OwnsInput) return;
            lastToggle=Time.frameCount;
            if (Scouting) { ResumeVisit(); return; }
            if (stops==3) stops=0;
            if (!beacon) beacon=gameObject.AddComponent<ScoutBeacon>();
            Scouting=true;
            observation="";
            loopNote="";
            opportunity=default;
            nextHint=0;
            if (audioSystem) audioSystem.SelectSound();
            if (instructor) instructor.Present("Find three gold rings. Walk or teleport into each one. The emergency waits until you finish or leave the walk.");
        }

        void CloseRoute()
        {
            Scouting=false;
            if (beacon) beacon.Hide();
        }

        void ResumeVisit()
        {
            CloseRoute();
            calmTime=Mathf.Max(2.5f,calmTime);
            promptedToLook=false;
            observationWait=0;
            loopNote=observation="";
            if (instructor) instructor.Present(stops==3 ?
                "All three stops found! Training is live. Look around for someone whose behavior changes." :
                "Training is live. Look around and watch for a change in how someone moves.",
                stops==3 ? RookGesture.Celebrate : RookGesture.Attend);
        }

        static string Bearing(Transform eye,Vector3 delta)
        {
            float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.forward,Vector3.up),delta,Vector3.up);
            string side=Mathf.Abs(angle)>135 ? "behind you" : angle>25 ? "right" : angle< -25 ? "left" : "ahead";
            return Mathf.Max(1,Mathf.RoundToInt(delta.magnitude))+" m "+side;
        }

        // Only the optional pre-incident walk defers the scheduler. No scenario time,
        // patient data, stock, scoring, or random draws go through the route.
        bool ExploreStep()
        {
            if (!CanScout) return false;
            if (!VRInteractionManager.Active && PracticeInput.Down(KeyCode.M)) ToggleScout();
            var camera=Camera.main;
            if (!camera) return Scouting;
            var eye=camera.transform;
            var foot=eye.position;
            foot.y=0;
            var door=court.position;
            atEntrance=foot.z<door.z-.55f;
            if (!Scouting)
            {
                if (atEntrance && (Time.time>=nextHint || entranceHint==null))
                {
                    nextHint=Time.time+.15f;
                    entranceHint="Enter through the arch   ·   "+Bearing(eye,door-foot)+"\nOr explore first with Scout route.";
                }
                return false;
            }
            if (session.landingPreview || Talk && Talk.BusyAtArrival) return true;
            var goal=ScoutTarget;
            if ((goal-foot).sqrMagnitude<1.35f*1.35f)
            {
                if (audioSystem) audioSystem.SelectSound();
                if (++stops==3) { ResumeVisit(); return true; }
                if (instructor) instructor.Present(stops==1 ?
                    "First stop found. Look for the blue response cart in the main aisle." :
                    "Remember this cart if you need supplies. Head down the open aisle to the last ring.",RookGesture.Attend);
                goal=ScoutTarget;
                nextHint=0;
            }
            // From either side, guide through the opening before pointing past a wall.
            bool back=stops==0;
            float across=(foot.z-door.z)*(back?-1:1);
            bool arch=across<-.22f || across<.4f && Mathf.Abs(foot.x-door.x)>LandingPolicy.Opening(scenarioId)-.24f;
            bool aisle=stops==2 && foot.z< -16.5f && foot.x<.45f;
            var point=arch ? door+Vector3.forward*(back?-.65f:.65f) :
                aisle ? new Vector3(1.4f,0,-19.7f) : goal;
            beacon.Show(point,eye,session.reducedMotion,arch || aisle);
            if (Time.time>=nextHint || point!=lastPoint)
            {
                lastPoint=point;
                nextHint=Time.time+.12f;
                string name=arch ? "Through the arch" : aisle ? "Open aisle" :
                    stops==0 ? FirstStop[scenarioId] : stops==1 ? "Response cart" : LastStop[scenarioId];
                routeLabel="SCOUT ROUTE      "+stops+" / 3";
                routeHint=name+"   ·   "+Bearing(eye,point-foot)+"\n"+
                    (arch || aisle ? "Follow the gold chevron." : "Step into the gold ring.");
            }
            return true;
        }
    }
}
