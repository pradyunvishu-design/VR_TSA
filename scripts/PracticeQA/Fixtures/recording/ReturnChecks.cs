using System;
using UnityEngine;

namespace First180.Practice
{
    // Offline checks for the gallery doorway anchor. Uses the real PracticeSession
    // and PracticePortal code with the recording fixture's inert Unity doubles.
    static class ReturnChecks
    {
        static int checks;
        static void Need(bool ok,string message)
        {
            ++checks;
            if(!ok) throw new Exception(message);
        }
        static bool Near(float a,float b,float tolerance=.005f)=>MathF.Abs(a-b)<=tolerance;
        internal static void Run()
        {
            var session=new PracticeSession { testMode=true };
            session.Activate();
            MonoBehaviour.active=null;
            MonoBehaviour.display=null;

            var door=new PracticePortal { scenarioId=2, label="Parcel Exchange" };
            door.transform.position=new Vector3(4,0,9);
            door.transform.eulerAngles=new Vector3(0,30,0);
            var expected=door.transform.TransformPoint(new Vector3(0,.1f,-PracticeSession.DoorwayStandOff));
            Need(PracticeSession.DoorwayStandOff>=2.75f,"Doorway standoff leaves room outside the entry trigger");

            session.RememberHubEntrance(door);
            Need(session.hasHubReturn && session.hubReturnScenario==2 && !session.hubReturnLatched,"Doorway anchor remembered for the exhibit");
            Need(Near(session.hubReturnPosition.x,expected.x) && Near(session.hubReturnPosition.z,expected.z),
                "Doorway anchor sits in front of the exhibit at the standoff distance");
            Need(Near(MathfDelta(session.hubReturnYaw,door.transform.eulerAngles.y),180f),
                "Return yaw faces the hall, away from the exhibit glass");

            var player=new PracticePlayer();
            session.RestoreHubEntrance(player);
            Need(player.Teleported && Near(player.At.x,expected.x) && Near(player.At.z,expected.z) &&
                Near(player.Yaw,session.hubReturnYaw),"Restore teleports the player back to the exact doorway pose");
            Need(session.IsLatchedReturnDoorway(door),"Restored doorway is latched against immediate re-entry");

            door.Use();
            Need(!session.loading && session.pendingId==-1 && session.hasHubReturn,
                "Selecting the latched doorway immediately after return is ignored");

            session.ReleaseHubReturnLatch();
            Need(!session.IsLatchedReturnDoorway(door),"Leaving the doorway arms it again");
            door.Use();
            Need(session.pendingId==2 && session.loading && !session.IsLatchedReturnDoorway(door),
                "After leaving the volume the doorway enters its exhibit again");
            session.EndLoad();

            // Starting another room while no gallery portal exists (for example a
            // retry from inside a case) must not erase the doorway already recorded.
            session.StartTraining(3);
            Need(session.pendingId==3 && session.loading,"Retry outside the gallery still loads the room");
            Need(session.hubReturnScenario==2 && Near(session.hubReturnPosition.x,expected.x),
                "Retry keeps the earlier exhibit doorway");
            session.EndLoad();

            // A certification start without the training-record station falls back
            // to the authored hub spawn instead of reusing a stale training doorway.
            session.best=new[]{100,100,100,100,100};
            Need(session.StartCertification() && session.pendingId>=0,"Certification starts with mastery");
            Need(!session.hasHubReturn && session.hubReturnScenario==-1 && !session.hubReturnLatched,
                "Certification without the station clears the stale doorway");
            session.EndLoad();

            Console.WriteLine($"PASS {checks} doorway return anchor, inward facing and re-entry latch checks");
        }
        static float MathfDelta(float yaw,float baseYaw)
        {
            float delta=(yaw-baseYaw)%360f;
            if(delta<0) delta+=360f;
            return delta;
        }
    }
}
