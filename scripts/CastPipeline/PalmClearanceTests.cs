// Pure managed checks. Uses the same production class compiled in the Unity project.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using First180.Practice;

internal static class PalmClearanceTests
{
    static void Require(bool test, string message)
    {
        if (!test) throw new InvalidOperationException(message);
    }

    static float Sweep(float[][] cases, int loops)
    {
        float sum = 0f;
        for (int i = 0; i < loops; ++i)
            foreach (var c in cases)
                sum += PalmClearance.Offset(c[0], c[1], c[2], c[3], c[4], c[5], c[6]);
        return sum;
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        float coat = PalmClearance.Insulated;
        float shirt = PalmClearance.Standard;
        Require(PalmClearance.Offset(0, .16f, .2f, 0, 0, 0, coat) == 0f, "extended hand");
        Require(PalmClearance.Offset(.17f, .04f, .2f, 0, 0, 0, coat) == 0f, "side of shoulder");
        Require(PalmClearance.Offset(0, .03f, .34f, 0, 0, 0, coat) == 0f, "above collar");
        Require(PalmClearance.Offset(0, .03f, 0, 0, 0, -.04f, coat) == 0f, "rest at side");
        Require(PalmClearance.Offset(0, -.06f, .16f, 0, 0, 0, coat) == 0f, "behind torso");
        Require(PalmClearance.Offset(0, .04f, .21f, 0, 0, 0, coat) >
                PalmClearance.Offset(0, .04f, .21f, 0, 0, 0, shirt), "coat padding");
        Require(PalmClearance.Offset(.15f, .15f, .22f, -.07f, -.06f, 0, shirt) > .025f, "fingertips only");

        var data = Array.ConvertAll(File.ReadAllLines(args[0]),
            line => Array.ConvertAll(line.Split(' '), float.Parse));
        foreach (var c in data)
        {
            Require(c[6] == shirt || c[6] == coat, "Blender and runtime padding disagree");
            float value = PalmClearance.Offset(c[0], c[1], c[2], c[3], c[4], c[5], c[6]);
            Require(Math.Abs(value - c[7]) < .00001f, "Blender and runtime offsets disagree");
            Require(value >= 0f && value < .16f, "out of range");
            Require(Math.Abs(value - PalmClearance.Offset(-c[0], c[1], c[2], -c[3], c[4], c[5], c[6])) < .00001f,
                "asymmetric probes");
        }
        Sweep(data, 24);
        _ = Stopwatch.GetTimestamp();
        _ = GC.GetAllocatedBytesForCurrentThread();
        var time = new double[7];
        float result = 0f;
        for (int i = 0; i < time.Length; ++i)
        {
            const int repeats = 128;
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            result += Sweep(data, repeats);
            long elapsed = Stopwatch.GetTimestamp() - start;
            Require(GC.GetAllocatedBytesForCurrentThread() == before, "probe allocated");
            time[i] = elapsed * 2e9 / (Stopwatch.Frequency * (double)repeats * data.Length);
        }
        Array.Sort(time);
        Require(result > 0f, "no contacts measured");
        Console.WriteLine($"PASS {data.Length} scalar comparisons. Median {time[3]:F1} ns per pair of hand probes.");
        Console.WriteLine("Zero allocations in the probe loop. Excludes Transform access, projection and IK.");
    }
}
