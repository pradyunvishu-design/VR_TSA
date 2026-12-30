using System;
using UnityEngine;

namespace First180.Practice
{
    // These doubles move instant poses along the real scheduler's requested segments.
    // No Unity scene, physics contacts, or skinned meshes are simulated.
    public enum VenueActivity { Working, MakeSpace }
    public class PulseCastActor : MonoBehaviour
    {
        public bool Seated;
        public void EndActivity() {}
        public void Act(VenueActivity activity,float time,Transform look = null) {}
    }
    public class CrowdBystander : MonoBehaviour
    {
        public PulseCastActor Cast;
        public WitnessResponse Response;
    }
    public class RoutineWalker
    {
        public Vector3 Position;
        public Vector3 Facing = Vector3.forward;
        public void Rest(float dt) {}
        public void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude > .00001f) Facing = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        }
        public bool Walk(Vector3 to,float speed,float dt)
        {
            var delta = to - Position;
            Face(delta,dt);
            if (delta.magnitude < speed*dt) { Position = to; return true; }
            Position += delta.normalized * (speed*dt);
            return false;
        }
    }
    class Decision { public int SelectedPatient = -1; }
    class Room
    {
        public readonly Decision encounter = new();
        public MonoBehaviour[] patients = { new(), new(), new() };
        public int scenarioId;
    }
    public sealed partial class ScenarioRoutine
    {
        readonly Room room = new();
        readonly Transform viewer = new();
        readonly VenueNavigation navigation = new();
        Witness[] witnesses;
        bool forCare = true;
        float sceneTime;
        Transform Lead => room.patients[0].transform;
        float Between(float a,float b) => a;
        event Action<CrowdBystander, WitnessDuty, bool> DutyFinished;

        static int checks;
        static void Check(bool ok, string message)
        {
            checks++;
            if(!ok) throw new InvalidOperationException(message);
        }

        void Exercise(int scenario,int seed,float dt,int chosen)
        {
            var plan = EmergencyDirector.Rehearse(scenario,true,seed);
            room.scenarioId = scenario;
            var role = new CrowdBystander { Response = new WitnessResponse(plan,plan.helperSlot) };
            var w = new Witness { role = role, walker = new RoutineWalker(), response = role.Response };
            witnesses = new[] {w};
            viewer.position = new(0,1.62f,-2);
            Lead.position = new(4.3f,0,4);
            room.patients[1].transform.position = new(0,0,-.8f);
            room.patients[2].transform.position = new(6.2f,0,-12);
            room.encounter.SelectedPatient = chosen;
            var supplies = new Transform { position = new(-4,.88f,-2) };
            w.walker.Position = new(-6,0,-2);
            var target = chosen==1 ? new GroundPoint(0,-.8f) : new GroundPoint(0,-2);
            int claims=0, drops=0, exits=0;
            bool stock = true, landing = true, delivered = false;
            bool Take() { claims++; return stock; }
            bool Drop(Vector3 point, DeliveryPoint spot, bool done)
            {
                drops++;
                Check(spot.Spot.SquaredDistance(target)<.00001f,"Routing disclosed the wrong patient");
                if (done)
                {
                    float radius = MathF.Sqrt(spot.Spot.SquaredDistance(new GroundPoint(point.x,point.z)));
                    Check(radius>DeliveryPoint.Clear && radius<1.08f,"Delivery must keep space at the request");
                }
                return done && landing;
            }
            void Tick()
            {
                sceneTime+=dt;
                MoveWitness(w,dt);
            }
            void Run()
            {
                for(int step=0;step<60/dt && runner!=null;step++) Tick();
                Check(runner==null && w.stage==ContactState.Normal && !w.delivered,"Unfinished kit job");
            }
            DutyFinished+=(person,duty,ok)=>{ exits++; delivered=ok; };
            void Ask()
            {
                Check(RequestKit(role,supplies,Take,Drop),"Eligible runner refused a repeated job");
                Check(!RequestKit(role,supplies,Take,Drop) && !MeetResponders(role,Vector3.zero),"Duplicate job");
            }
            w.stationed=true;
            Check(!RequestKit(role,supplies,Take,Drop),"Seated person sent to a cart");
            w.stationed=false;
            Ask();
            CancelDelivery(); CancelDelivery();
            Check(!delivered && exits==1 && drops==1 && claims==0,"Cancel before pickup");
            stock=false;
            Ask(); Run();
            Check(!delivered && exits==2 && drops==2 && claims==1,"Player opened the case first");
            stock=true;
            Ask();
            for (int step=0; !w.delivered && step<5/dt; ++step) Tick();
            Check(w.delivered,"Pickup before cancellation");
            CancelDelivery();
            Check(!delivered && exits==3 && drops==3 && claims==2 && !w.delivered,"Cancel during transit");
            landing=false;
            Ask(); Run();
            Check(!delivered && exits==4 && claims==3 && drops==4,"Blocked landing");
            landing=true;
            Ask();
            // A changed mind must not disclose a different patient's location en route.
            room.encounter.SelectedPatient = chosen==1 ? 0 : 1;
            Run();
            Check(delivered && exits==5 && claims==4 && drops==5 && w.atPost && !w.stationed,
                "A second request must still complete");
            Check(CanAssist(role,WitnessDuty.MeetResponders) && CanAssist(role,WitnessDuty.ClearSpace),
                "A runner who changed positions should still be mobile");
        }

        static void Main()
        {
            for(int id=0;id<5;++id)
            foreach(int rate in new[] {15,24,30,60,72,80,90,120})
            foreach(int index in new[] {-1,0,1,2})
                new ScenarioRoutine().Exercise(id,rate,1f/rate,index);
            Console.WriteLine($"PASS {checks} delivery checks across five rosters, four decisions and eight frame rates");
        }
    }
}
