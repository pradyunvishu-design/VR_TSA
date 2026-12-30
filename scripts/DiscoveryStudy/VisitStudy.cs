// Runs the unmodified director, cast selection, mix defaults and untreated course.
// The second partial class is emitted into a temporary directory from ScenarioRoutine.
using System;
using System.Globalization;
using System.Numerics;
using First180.Practice;

internal static partial class VisitStudy
{
    static Vector3 Floor(float x, float z) => new Vector3(x, 0, z);
    static float Clamp01(float v) => Math.Clamp(v, 0, 1);
    static Vector3 Project(Vector3 a, Vector3 normal) => a - Vector3.Dot(a, normal) * normal;
    static Vector3 Move(Vector3 a, Vector3 b, float delta)
    {
        var d = b - a;
        return d.Length() <= delta ? b : a + Vector3.Normalize(d) * delta;
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int count = int.Parse(args[0]);
        int seed = int.Parse(args[1]);
        var options = new PracticeOptions();
        foreach (var scene in ScenarioCatalog.All)
        foreach (bool scored in new[] { false, true })
        {
            int id = scene.id;
            var director = new EmergencyDirector(seed + 37 * id + (scored ? 1 : 0));
            for (int j=0; j<count; ++j)
            {
                var plan = director.Next(id, scored, Bounds[id]);
                var positions = new Vector3[3];
                int Index(int n) => 2*plan.marks[n] + plan.variants[n];
                for (int n=0; n<3; ++n) positions[n] = Marks[id][Index(n)];
                int other = CastRoster.OtherErrand(id);
                var first = Journey(id, 0, positions, plan.firstCounter ? 0 : other);
                var second = Journey(id, 1, positions, plan.firstCounter ? other : 0);
                SpaceCrossingPaths(first, second);
                float ready = Math.Max(first.startDelay+first.Duration, second.startDelay+second.Duration);
                float begin = Math.Max(plan.openingSeconds, ready+ActivityCadence.MinimumActivity(id,plan.reactionSeconds));
                float decline = float.NaN, critical = float.NaN, halt = float.NaN;
                if (scored)
                {
                    var patient = new PatientCourse(plan);
                    patient.Begin();
                    var definition = plan.CreateDefinition(Seconds[id]);
                    for (float t=.25f; t<=definition.timeLimit; t+=.25f)
                    {
                        patient.Advance(.25f);
                        if (patient.Worsened && float.IsNaN(decline)) decline=t;
                        if (patient.Stage == PatientStage.Critical && float.IsNaN(critical)) critical=t;
                        if (patient.Escalated) { halt=t; break; }
                    }
                }
                Console.WriteLine(string.Join("\t",id,scored?1:0,j,plan.seed,plan.cast[0].name,plan.Identifier(0),
                    Index(0),Index(other),Index(3-other),plan.firstCounter?1:0,plan.story,(int)plan.sound,
                    plan.openingSeconds,plan.reactionSeconds,ready,begin,decline,critical,halt,
                    plan.RequiresSight(false)?1:0,plan.RequiresSight(true)?1:0,options.Speed,
                    options.Mix(Choice.Master),options.Mix(Choice.World),plan.cast[other].name,
                    plan.cast[3-other].name));
            }
        }
    }
}
