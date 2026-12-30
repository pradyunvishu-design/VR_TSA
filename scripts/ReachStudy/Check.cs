using System;
using System.IO;
using First180.Practice;
using Result = First180.Practice.AirwayPractice.Result;

// Small adapters for testing the real aim, proximity and stance snippets.
// No PhysX, animation or engine code executes. Visible is an explicit input.
readonly struct Vector3
{
    readonly float x, y, z;
    public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
    public static Vector3 up => new Vector3(0, 1, 0);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
    public static Vector3 operator -(Vector3 v) => new Vector3(-v.x,-v.y,-v.z);
    public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x*b,a.y*b,a.z*b);
    public static float Dot(Vector3 a, Vector3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
    public static Vector3 ProjectOnPlane(Vector3 value, Vector3 normal) => value - normal * Dot(value, normal);
    public float sqrMagnitude => Dot(this, this);
    public Vector3 normalized => sqrMagnitude > 1e-10f ? this * (1 / MathF.Sqrt(sqrMagnitude)) : default;
}
static class Mathf { internal static float Sqrt(float value) => MathF.Sqrt(value); }
struct Ray { public Vector3 origin, direction; }
struct Frame { public bool assisted, pressed; public Ray pointer; }
sealed class Actor
{
    internal float DinerBend;
    public static implicit operator bool(Actor x) => x != null;
}
sealed class Transform
{
    internal Vector3 position;
    internal Transform transform => this;
    public static implicit operator bool(Transform x) => x != null;
}
sealed class TreatmentTarget
{
    internal int patientId = 0;
    internal string actionId;
    internal Transform transform = new Transform();
    internal bool isActiveAndEnabled = true, preserve, visible = true;
    internal bool Accepts(string id) => actionId == id || preserve && id == "preserve";
    public static implicit operator bool(TreatmentTarget x) => x != null;
}
sealed class Room
{
    internal Room encounter => this;
    internal int SelectedPatient = 0;
    internal bool Assessment, SupportDiner, Suspended;
    internal bool EmergencyActive = true;
    internal int reports;
    internal void CoachTechnique(string text) => reports++;
    public static implicit operator bool(Room x) => x != null;
}

partial class Probe
{
    readonly Room room = new Room();
    readonly TreatmentTarget held = new TreatmentTarget { actionId="backblows" };
    bool Assisted = true;
    readonly TreatmentTarget[] sites = new TreatmentTarget[8];
    static bool Visible(Vector3 point, TreatmentTarget target) => target.visible;
    Probe()
    {
        string[] actions = { "safety","epinephrine","pressure","tourniquet","backblows","thrusts","shelter","protect" };
        for (int i=0; i<sites.Length; i++) sites[i] = new TreatmentTarget { actionId=actions[i] };
    }
    static void Require(bool condition, string failure)
    {
        if (!condition) throw new Exception(failure);
    }
    static Vector3 Point(BinaryReader stream)
    {
        float x = stream.ReadSingle(), z = stream.ReadSingle(), y = stream.ReadSingle();
        return new Vector3(x, y, z);  // FBX Z-up to local Y-up, preserving distances.
    }
    TreatmentTarget At(int id) => id < 0 ? null : sites[id];
    void Compare(string path)
    {
        using var stream = new BinaryReader(File.OpenRead(path));
        int samples = 0, misses = 0;
        while (stream.BaseStream.Position < stream.BaseStream.Length)
        {
            foreach (var target in sites) target.transform.position = Point(stream);
            var origin = Point(stream);
            var eye = Point(stream);
            var point = Point(stream);
            var drift = Point(stream);
            var initial = new Ray { origin = origin, direction = point-origin };
            var shifted = new Ray { origin = origin, direction = drift-origin };
            var exact = At((int)stream.ReadSingle());
            var shiftedExact = At((int)stream.ReadSingle());
            var centre = At((int)stream.ReadSingle());
            var hold = At((int)stream.ReadSingle());
            var fresh = At((int)stream.ReadSingle());
            bool abdominal = stream.ReadSingle() != 0;
            bool stance = stream.ReadSingle() != 0;
            ForgetPoint();
            ++samples;
            // Only compare direct proximity where the supplied point is a true centre.
            if (centre && (point-centre.transform.position).sqrMagnitude<1e-10f)
            {
                var distance = centre.Accepts("backblows") || centre.Accepts("thrusts") ? .142f : .113f;
                Require(Near(point,distance)==centre && Near(drift,distance)==centre,
                    $"Direct target disagreement on trace {samples}");
            }
            if (Aim(initial,exact,2.6f,1)!=centre ||
                Aim(shifted,shiftedExact,2.6f,1)!=hold ||
                Aim(shifted,shiftedExact,2.6f,0)!=fresh ||
                preview!=fresh || (AimedArea=="")!=(fresh==null) ||
                Stance(eye,abdominal,true)!=stance)
            {
                if (++misses < 6) Console.Error.WriteLine($"Mismatched trace {samples}");
            }
        }
        Console.WriteLine($"Aim + stance: {samples} centre, held, release traces, {misses} differences.");
        Require(samples > 0 && misses==0, "Study and runtime disagree");
    }
    void Examples()
    {
        foreach (var site in sites) site.isActiveAndEnabled = false;
        var a = sites[0];
        var b = sites[1];
        a.isActiveAndEnabled = b.isActiveAndEnabled = true;
        var straight = new Ray { direction = new Vector3(0,0,1) };
        var off = new Ray { direction = new Vector3(.011f,0,1) };
        var far = new Ray { direction = new Vector3(.024f,0,1) };
        a.transform.position = straight.direction;
        b.transform.position = straight.direction * .8f;
        a.actionId="backblows";
        b.actionId="thrusts";
        Require(Aim(straight,a,2.6f)==b, "Depth only breaks equal misses");
        Require(AimedArea=="Abdomen","Label is based on the actual area, even for the wrong tool");
        room.Assessment=true;
        Require(AimedArea=="Abdomen","Same label in assessment");
        room.Suspended=true;
        Require(AimedArea=="","Paused label");
        room.Suspended=false;
        room.Assessment=false;
        Assisted=false;
        Require(AimedArea=="","Pointer labels in direct mode");
        Assisted=true;
        held.actionId="call";
        Require(AimedArea=="","Phone label");
        held.actionId="thrusts";
        ForgetPoint();
        Require(AimedArea=="","Cleared area");
        b.transform.position = off.direction;
        Require(Aim(straight,b,2.6f,1)==a && Aim(off,b,2.6f,1)==a, "Uninterrupted hold");
        Require(Aim(off,b,2.6f,2)==b, "New button should break the hold");
        b.visible = false;
        Require(Aim(off,b,2.6f,2)==a, "Occluded previous point");
        b.visible = true;
        Require(Aim(off,b,2.6f)==b && Aim(straight,b,2.6f,1)==a, "Release and restart");
        b.transform.position = far.direction;
        Require(Aim(far,b,2.6f,1)==b, "Intentional move");
        Require(Near(straight.direction,.113f)==a && Near(far.direction,.142f)==b, "Direct contact");
        a.preserve = true;
        b.patientId = 1;
        Require(Near(straight.direction,.113f)==null && Aim(straight,null,2.6f)==null, "Filtered patients and sites");
        foreach (float h in new[] { .9f, 1.2f, 1.65f, 1.85f })
        {
            Require(Stance(new Vector3(.8f,h,0),false,false), "Back, side");
            Require(!Stance(new Vector3(.8f,h,0),true,false), "Abdomen, side");
            Require(!Stance(new Vector3(0,h,.7f),false,true), "Back, directly behind");
            Require(Stance(new Vector3(0,h,.7f),true,true), "Abdomen, behind");
            Require(!Stance(new Vector3(0,h,1.7f),true,false) &&
                    Stance(new Vector3(0,h,1.7f),true,true), "Mode-dependent reach");
        }
    }
    bool SupportEngaged, reachReminder, waitingForPosture;
    float progress;
    string status;
    void Emit(string cue) { }
    void TransitionExamples(bool assessment, bool abdominal)
    {
        var drill = new AirwayPractice();
        room.Assessment = assessment;
        int count = room.reports;
        bool stable = false;
        void Move(float distance, bool brace, bool pressed, bool valid=true)
        {
            var source = new Vector3(0,0,distance);
            var frame = new Frame { assisted=true, pressed=pressed, pointer=new Ray {
                origin=source, direction=new Vector3(0,0,-1)
            }};
            var actor = new Actor { DinerBend=stable==abdominal ? 0 : 1 };
            AssistedTick(frame, actor, abdominal, brace, valid, default, drill);
        }
        Move(2.62f,true,false);
        Require(!SupportEngaged && progress==0,"Range before brace");
        Move(1f,true,true);
        Require(SupportEngaged && progress==0 && !drill.Released,"Press while moving");
        stable = true;
        for (int i=0;i<24;i++) Move(1f,false,true);
        Require(drill.Count==0,"Stale press carried through posture transition");
        Move(1f,false,false);
        for (int i=0;i<24;i++) Move(1f,false,true);
        Require(drill.Count==1,"Deliberate fresh press after settling");
        Move(1f,false,false);
        Move(4f,false,false,false);
        Require(!SupportEngaged && !room.SupportDiner,"Stale brace when leaving range and stance");
        Move(1f,false,false,false);
        Require(!SupportEngaged && !room.SupportDiner,"Support after leaving stance");
        if (assessment)
            Require(room.reports==count && status=="Interaction recorded.","Training cue during assessment");
        else Require(room.reports>count,"No training cue");
    }
    static void Gesture(bool abdominal, bool assist, int hz, float y=0f, float x=0f)
    {
        var test = new AirwayPractice();
        Result Step(bool trigger, float progress, bool stance = true, bool support = true, bool onTarget = true) =>
            test.Step(abdominal,assist,trigger,true,onTarget,stance,support,
                -.071f+.059f*progress,y-.020f+.052f*progress,x,1f/hz);
        foreach (var blocked in new[] { Result.Stance, Result.Site, Result.Support })
        {
            int reports = 0;
            for (int n=0;n<hz;n++)
                if (Step(true,0,blocked!=Result.Stance,blocked!=Result.Support,blocked!=Result.Site)==blocked)
                    reports++;
            Require(reports == 1 && test.Count == 0, "Block and latch " + blocked);
            Step(false,0);
        }
        for (int i=1;i<=2;i++)
        {
            int signals = 0;
            for (int n=0;n<hz;n++) if (Step(true,Math.Min(1f,10f*n/hz))==Result.Contact) ++signals;
            Require(signals == 1 && test.Count == i, "Press and release");
            Step(false,0);
        }
    }
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static void Run(string[] args)
    {
        var probe = new Probe();
        probe.Compare(args[0]);
        probe.Examples();
        Routes(args[1]);
        foreach (bool abdominal in new[] { false,true })
        foreach (bool assessment in new[] { false,true }) new Probe().TransitionExamples(assessment,abdominal);
        foreach (bool abdominal in new[] { false,true })
        foreach (bool assist in new[] { false,true })
        {
            foreach (int hz in new[] { 30,60,72,90,120 })
            {
                Gesture(abdominal,assist,hz);
                if (!assist)
                foreach (float y in new[] { -.034f,.034f })
                foreach (float x in new[] { -.055f,.055f }) Gesture(abdominal,false,hz,y,x);
            }
        }
        Console.WriteLine("PASS direct, occluded, wrong patient, tie, release, stance and 60 gesture sequences");
    }
}
