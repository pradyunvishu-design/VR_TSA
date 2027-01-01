using System;
using First180.Practice;

// Exercise production update ordering, the route text and the incident gate
// with an injected camera, rather than assuming that pointer movement continues.
partial class OrientationChecks
{
    record Vector3(float x,float y,float z)
    {
        internal static Vector3 up=>new(0,1,0);
        internal float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float s)=>new(a.x*s,a.y*s,a.z*s);
    }
    class Camera
    {
        public static Camera main=new();
        public Camera transform=>this;
        public Vector3 position=new(0,1.28f,-10), forward=new(0,0,1);
        public static implicit operator bool(Camera c)=>c!=null;
    }
    static class Time { public static float deltaTime; }
    class State
    {
        public bool landingPreview, BusyAtArrival, ReadyForIncident=true,certification=true;
        public float reactionSeconds=>0;
        public float timeLimit=>180f;
        public static implicit operator bool(State s)=>s!=null;
        public void Present(string s)=>throw new Exception("Assessment instruction");
    }
    readonly State session=new(),Talk=new(),routine=new(),Visit=new(),Definition=new();
    readonly State instructor=null;
    readonly Camera[] patients={new Camera()};
    static class ActivityCadence { public static float MinimumActivity(int id,float r)=>0; }
    int scenarioId,events;
    bool EmergencyActive,contacted,promptedToLook,ArrivalNeedsSight;
    bool introActive => false;
    bool StepIntro(Camera camera,float dt)=>throw new Exception("Tutorial started in assessment");
    bool CaseOpen=>EmergencyActive && contacted;
    bool LeadInView(Camera camera)=>false;
    void BeginEmergency() { events++; EmergencyActive=true; elapsed=0; }
    void Complete(bool timeout)=>throw new Exception("Unexpected timeout");
    readonly OrientationWalk walk=new();
    IncidentWindow opportunity;
    string observation="",loopNote="";
    float calmTime=6,elapsed,observationLeft,readySeconds,observationWait;

    internal static void Verify()
    {
        foreach (int hz in new[]{15,30,60,72,90,120,144})
        {
            var pace = new TutorialPace();
            float dt = 1f/hz;
            for (int i=0;i<hz*4;i++)
                if (pace.Step(48f+(i%2)*.08f,dt)) throw new Exception("Head jitter held the opening");
            if (!pace.Step(46f,dt) || pace.Step(48f,dt)) throw new Exception("Wrong approach direction");
            for (int i=0;i<hz*3;i++) pace.Step(46f,dt);
            if (pace.Step(46f,dt)) throw new Exception("Stationary player blocked onset");
            if (!pace.Step(45f,dt)) throw new Exception("Cannot resume approach");
            for (int i=0;i<hz*18;i++) pace.Step(45f-i*dt,dt);
            if (!pace.Expired || pace.Step(15f,dt)) throw new Exception("Warm-up exceeded the time limit");
        }
        Console.WriteLine("PASS adaptive warm-up timing at 7 frame rates including jitter, reversals and expiration");
        int trials=0;
        foreach(int id in new[]{0,1,2,3,4})
        foreach(int hz in new[]{15,30,60,72,90,120,144})
        {
            var room=new OrientationChecks {scenarioId=id};
            Time.deltaTime=1f/hz;
            var camera=Camera.main=new();
            room.ArrivalNeedsSight=true;
            for(int i=0;i<hz*7;i++) room.TickVisit();
            if(room.events!=0 || room.loopNote=="") throw new Exception("Unseen emergency with audio unavailable");
            room.ArrivalNeedsSight=false;
            while(room.events==0 && room.readySeconds<9) room.TickVisit();
            if(room.events!=1 || room.elapsed!=0) throw new Exception("Onset clock");
            string note=room.loopNote;
            float calm=room.calmTime;
            float ready=room.readySeconds;
            camera.forward=new(0,0,-1);
            room.TickVisit();
            if(room.loopNote==note) throw new Exception("Frozen bearing discloses onset");
            note=room.loopNote;
            camera.position=new(3,1.28f,-8.5f);
            room.Talk.BusyAtArrival=room.session.landingPreview=true;
            room.TickVisit();
            if(room.loopNote!=note) throw new Exception("Updated bearing during interruption");
            room.Talk.BusyAtArrival=room.session.landingPreview=false;
            room.TickVisit();
            if(room.loopNote==note) throw new Exception("Frozen range");
            note=room.loopNote;
            room.contacted=true;
            camera.forward=new(0,0,1);
            for(int i=0;i<hz*3;i++) room.TickVisit();
            if(room.loopNote!=note || room.events!=1 || room.elapsed<3 || room.calmTime!=calm ||
               room.readySeconds!=ready || room.observation!="")
                throw new Exception("Duplicate onset, stale card or clinical clock stopped");
            ++trials;
        }
        Console.WriteLine($"PASS {trials} unseen assessment onsets with moving bearings, interruption and first contact");
    }
}
