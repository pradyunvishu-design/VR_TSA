// Offline sampling only. No Unity session, recording, persistent state or report generation.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using First180.Practice;

internal static partial class VisitStudy
{
    // The other generated partial comes from scripts/DiscoveryStudy/visits.py.
    static Vector3 Floor(float x, float z) => new Vector3(x, 0, z);
    static float Clamp01(float n) => Math.Clamp(n, 0, 1);
    static Vector3 Project(Vector3 v, Vector3 n) => v - Vector3.Dot(v, n) * n;
    static Vector3 Move(Vector3 a, Vector3 b, float delta) =>
        Vector3.Distance(a,b) <= delta ? b : a + delta * Vector3.Normalize(b-a);

    static readonly int[] Rates = { 24, 30, 60, 90 };
    const int Seeds = 4096;
    const float Turn = 180f/220f, FrameAllowance = .1f;
    static float clearDwell;

    static void Need(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static int Mark(VisitPlan visit, int role) => 2*visit.marks[role] + visit.variants[role];

    static float Estimate(VisitPlan visit)
    {
        int id = visit.scenario;
        var positions = new Vector3[3];
        for (int i=0; i<3; ++i) positions[i] = Marks[id][Mark(visit, i)];
        int peer = CastRoster.OtherErrand(id);
        var a = Journey(id, 0, positions, visit.firstCounter ? 0 : peer);
        var b = Journey(id, 1, positions, visit.firstCounter ? peer : 0);
        SpaceCrossingPaths(a,b);
        float travel = Math.Max(a.startDelay + a.Duration, b.startDelay + b.Duration);
        float ready = travel + Turn + ActivityCadence.MinimumActivity(id, visit.reactionSeconds);
        return Math.Max(visit.openingSeconds, ready) + clearDwell + FrameAllowance;
    }

    static void Visibility()
    {
        // Within the gate and already looking at the right place. This is a lower
        // bound on attention cost, not a prediction of how a person explores.
        int tested = 0;
        for (int id=0; id<Marks.Length; ++id)
        {
            foreach (var mark in Marks[id])
            {
                var end = mark + 1.28f*Vector3.UnitY;
                var north = new Vector3(0f,1.65f,-4.55f);
                var south = new Vector3(.45f,1.65f,-13.7f);
                var eye = mark.Z < -11 ? south : north;
                var remote = mark.Z < -11 ? north : south;
                var gate = new IncidentWindow();
                Need(!IncidentWindow.Screened(id, eye, end), $"Blocked nominal sight to {id} {end}");
                float range = Vector3.DistanceSquared(eye, end);
                float far = Vector3.DistanceSquared(remote, end);
                for (int i=0; i<15; ++i)
                    Need(!gate.Advance(.05f, far, false, false, true), "Distant gate accepted");
                for (int i=0; i<15; ++i)
                    Need(!gate.Advance(.05f, range, true, true, true), "Blocked gate accepted");
                for (int i=0; i<15; ++i)
                    Need(!gate.Advance(.05f, range, false, true, false), "Hidden gate accepted");
                int steps=0;
                do { Need(++steps<=20, "Sight gate did not activate"); }
                while (!gate.Advance(.05f, range, false, true, true));
                clearDwell = steps*.05f;
                Need(Math.Abs(clearDwell-.15f)<.001f, "Review the sight dwell");
                tested++;
            }
        }
        Need(tested==40, "Missing approach marks");
        Console.WriteLine($"PASS {tested} marks, nominal incident gate {clearDwell:F2} s");
    }

    static void TimingSweep()
    {
        float minima = 0;
        Console.WriteLine($"Estimated availability in seconds, independent rehearsal seeds 0–{Seeds-1}");
        Console.WriteLine("Location / mode, min, p05, median, p95, max, count over 20 s");
        for (int id=0; id<5; ++id)
        {
            var bounds = Bounds[id];
            var defaults = IncidentBounds.Standard;
            Need(defaults.Equals(bounds), $"Review rehearsal defaults vs configuration in room {id}");
            foreach (bool exam in new[]{false,true})
            {
                var values = new List<float>(Seeds);
                for (int n=0; n<Seeds; n++) values.Add(Estimate(EmergencyDirector.Rehearse(id,exam,n)));
                values.Sort();
                if (exam) minima += values[0];
                float At(double quantile) => values[(int)Math.Round((Seeds-1)*quantile)];
                Console.WriteLine($"{ScenarioCatalog.All[id].location} / {(exam?"A":"T")}, " +
                    $"{values[0]:F2}, {At(.05):F2}, {At(.5):F2}, {At(.95):F2}, {values[^1]:F2}, {values.Count(v=>v>20)}");
            }
        }
        Console.WriteLine($"Sum of room-wise sampled assessment minima before active care: {minima:F2} s");
    }

    static void Procedures()
    {
        int tested = 0;
        foreach (int hz in Rates)
        for (int id=0; id<5; ++id)
        {
            // Branch count covers the original abbreviated and complete pathways,
            // including one to five back contacts OR five plus one to five thrusts.
            var outcomes = new HashSet<(int,int,bool,bool)>();
            foreach (int n in Enumerable.Range(0,128).Concat(new[]{655,1847,1574,1239,3904}))
            {
                var p = EmergencyDirector.Rehearse(id,true,n);
                new Trial(p,hz).Run();
                outcomes.Add((p.backBlows,p.thrusts,p.earlyResolution,p.recoveryAvailable));
                tested++;
            }
            Need(outcomes.Count==new[]{1,10,2,2,1}[id], $"Uncovered assessment branch in room {id}");
            var training = EmergencyDirector.Rehearse(id,false,41);
            new Trial(training,hz).Run();
            tested++;
            if (id==0)
            {
                new Trial(training,hz,Slip.Cap).Run();
                new Trial(training,hz,Slip.Site).Run();
                tested+=2;
            }
        }
        Console.WriteLine($"PASS {tested} assisted procedure trials with both training corrections");
    }

    static void Candidate(int id, int seed, string expectedName, int expectedMark, Slip slip=Slip.None)
    {
        bool exam = id != 0;
        var visit = EmergencyDirector.Rehearse(id,exam,seed);
        int mark = Mark(visit,0);
        Need(visit.cast[0].name==expectedName && mark==expectedMark, "Rehearsal subject or mark changed");
        if (id==1) Need(visit.backBlows==5 && visit.thrusts==2, "Unexpected Relay Hall branch");
        if (id==2) Need(!visit.earlyResolution, "Expected the full band exercise");
        var results = Rates.Select(hz => new Trial(visit,hz,slip).Run()).ToArray();
        float before = Estimate(visit);
        float fastest = results.Min(r=>r.seconds), slowest = results.Max(r=>r.seconds);
        Need(exam ? before+slowest<=40 : before<=20 && slowest<=53, "Outside the planned rehearsal window");
        string issue = "";
        if (slip!=Slip.None)
        {
            var deviations = results.Select(r=>r.events.Single(x=>!x.correct).seconds).ToList();
            issue = $", {slip} detected {deviations.Min():F2}–{deviations.Max():F2} s after onset";
        }
        Console.WriteLine($"{ScenarioCatalog.All[id].location} seed {seed}, {expectedName} {Marks[id][mark]}: " +
            $"{before:F2} s + {fastest:F2}–{slowest:F2} s = {before+fastest:F2}–{before+slowest:F2} s{issue}");
        if (slip!=Slip.Site)
            Console.WriteLine($"SHOT {id} {seed} {mark} {Mark(visit,1)} {Mark(visit,2)}");
    }

    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Visibility();
        TimingSweep();
        Procedures();
        Candidate(0,41,"Amara",7,Slip.Cap);
        Candidate(0,41,"Amara",7,Slip.Site);
        Candidate(1,655,"Evelyn",4);
        Candidate(1,1847,"Daniel",1);
        Candidate(2,1847,"Daniel",6);
    }
}
