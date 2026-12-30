// Compiled in a private temporary directory by check.py. Synthetic timings are test data only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using First180.Practice;
using static First180.Practice.FrameStudy;

static class StudyTests
{
    static int tests;
    static void Check(bool passed, string label)
    {
        ++tests;
        if (!passed) throw new InvalidOperationException(label);
    }

    static Sample Make(int id, bool south, int late = 0, int count = 720, int unfocused = 0,
                       bool stable = true, int probes = 48, int observed = 48)
    {
        var frames = Enumerable.Repeat(Budget, count - late).Concat(Enumerable.Repeat(40d, late)).ToList();
        var row = new Sample
        {
            id = id, scene = id == -1 ? "FIRST180_Lobby" : ScenarioCatalog.All[id].scene,
            width = 1600, height = 1000, concourse = south, mark = south ? 3 : 0, view = 0,
            visitSeed = 1, variant = 0, eyeX = 0, eyeY = 1.67f, eyeZ = -2.75f,
            peakNear = 1, peakFar = 1, loadSeconds = 1, arrivalSeconds = 1,
            castCount = id < 0 ? 5 : 12, probes = probes, leadSeen = observed
        };
        row.Summarize(frames, count - unfocused, stable);
        return row;
    }

    static Report Run()
    {
        var r = new Report
        {
            testMode = true, lobby = Make(-1, false), utc = "fixture", unity = "", platform = "",
            processor = "", gpu = "", api = "", quality = "", windowMode = "", reducedMotion = false,
            desktopWidth = 1600, desktopHeight = 1000, desktopHz = 60, originalFrameLimit = -1, originalVSync = 1
        };
        for (int id = 0; id < Places; ++id)
        {
            r.rooms.Add(Make(id, true));
            r.rooms.Add(Make(id, false));
        }
        return r;
    }

    static void Safeguards()
    {
        const string flag = "-first180-frame-benchmark", mono = "-no-xr", lobby = "-first180-lobby-only";
        Check(Parse(Array.Empty<string>()) == Request.Off && Parse(new[]{mono,lobby}) == Request.Off, "inert");
        Check(Parse(new[]{flag + "x",mono}) == Request.Off, "no prefix matching");
        Check(Parse(new[]{flag}) == Request.Unsafe, "explicit mono required");
        foreach (string key in new[] {"-batchmode","-nographics","-quit"})
            Check(Parse(new[]{flag,mono,key}) == Request.Unsafe, key);
        Check(Parse(new[]{flag,mono,lobby}) == Request.Lobby && Parse(new[]{mono,flag}) == Request.Full, "scope");

        var one = Make(1, false, 36);
        Check(one.valid && one.pass60AtP95 && one.p95ms == Budget && one.p99ms == 40 &&
              one.framesWithinBudgetPercent == 95 && one.peakMs == 40, "nearest rank at exactly five percent");
        Check(!Make(1, false, 37).pass60AtP95, "one extra slow interval");
        Check(!Make(1, false, count:719).valid && !Make(1, false, count:0).valid, "duration");
        Check(!Make(1, false, unfocused:1).valid && !Make(2, true, stable:false).valid, "focus or size");
        Check(!Make(3, true, probes:35, observed:35).valid && !Make(3, true, observed:35).valid &&
              Make(3, true, observed:36).valid, "probe rate and visibility");
        foreach (double bad in new[] {double.NaN, double.PositiveInfinity, -1, 0})
        {
            bool rejected = false;
            try { new Sample().Summarize(new List<double>{bad}, 1, true); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "invalid frame interval");
        }
        var r = Run();
        Check(r.Close(null) == 0 && r.fullPass && r.complete && r.valid, "full coverage");
        r = Run(); r.rooms.RemoveAt(9);
        Check(r.Close(null) == 2 && !r.fullPass && !r.complete, "missing room");
        r = Run(); r.rooms[2] = Make(1,false);
        Check(r.Close(null) == 2 && !r.valid, "repeated wing");
        r = Run(); r.rooms[5].mark=3;
        Check(r.Close(null) == 2, "incorrect physical mark");
        r = Run(); r.rooms[5].width=1601;
        Check(r.Close(null) == 2, "cross-scene resize");
        r = Run(); r.rooms[3] = Make(1, false, 37);
        Check(r.Close(null) == 3 && !r.fullPass && r.valid && r.complete, "valid budget miss");
        r = Run(); r.rooms[7] = Make(3, false, observed:0);
        Check(r.Close(null) == 2 && !r.fullPass, "unseen patient");
        r = Run(); r.errors = 1;
        Check(r.Close(null) == 2, "Unity error");
        r = Run(); r.testMode = false;
        Check(r.Close(null) == 2, "isolation off");
        r = Run(); r.benchmarkVSync = 1;
        Check(r.Close(null) == 2, "pacing changed");
        r = Run(); r.lobbyOnly=true; r.rooms.Clear();
        Check(r.Close(null) == 0 && r.valid && !r.fullPass, "lobby-only scope");
        r = Run();
        Check(r.Close("abort") == 2 && !r.complete && !r.fullPass, "abort");

        string root = Path.GetFullPath("synthetic-cache");
        string existing = Path.Combine(root,"First180Practice","latest-training.json");
        Directory.CreateDirectory(Path.GetDirectoryName(existing));
        using (var output = File.Open(existing, FileMode.CreateNew)) output.WriteByte(99);
        string a = WriteOnce(root,"one"), b = WriteOnce(root,"two");
        Check(a != b && Path.GetDirectoryName(a) != Path.GetDirectoryName(b) &&
            Path.GetRelativePath(root,a).StartsWith("PulseFrameStudy" + Path.DirectorySeparatorChar) &&
            File.ReadAllText(a) == "one" && File.ReadAllText(b) == "two" &&
            File.ReadAllBytes(existing).SequenceEqual(new byte[]{99}), "unique output and sentinel intact");
        bool refused = false;
        try { WriteOnce("", ""); } catch (IOException) { refused = true; }
        Check(refused, "no unscoped writes");
    }

    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Safeguards();
        var director = new EmergencyDirector(Seed);
        foreach (var caseData in ScenarioCatalog.All)
        {
            int id = caseData.id;
            var first = director.Next(id, false, IncidentBounds.Standard);
            var second = director.Next(id, false, IncidentBounds.Standard);
            Check(!first.pairedReturn && second.pairedReturn && first.InConcourse != second.InConcourse,
                "director must visit both wings");
            foreach (var draw in new[]{first,second})
                Console.WriteLine($"VISIT {id} {draw.seed} {draw.marks[0] * 2 + draw.variants[0]}");
        }
        while (Console.ReadLine() is string line)
        {
            var row = line.Split(' ');
            int id = int.Parse(row[0]), index = int.Parse(row[1]);
            float x = float.Parse(row[2]), z = float.Parse(row[3]);
            var chest = new Vector3(x,1.20f,z);
            var head = new Vector3(x,1.54f,z);
            for (int i = 0; i < ViewCount; ++i)
            {
                var p = Eye(x,z,i);
                Check(Vector3.Distance(p,chest) < 3.2 && Vector3.Distance(p,head) < 3.2,"eye too distant");
                bool blocked = IncidentWindow.Screened(id,p,chest) || IncidentWindow.Screened(id,p,head);
                Console.WriteLine($"VIEW {id} {index} {i} {p.X:R} {p.Y:R} {p.Z:R} {(blocked ? 1 : 0)}");
            }
        }
        Console.WriteLine($"PASS {tests} portable checks including synthetic timing gates. No hardware timings.");
    }
}
