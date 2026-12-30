// Offline .NET checks linked against the production sampler. No engine assembly.
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using First180.Practice;

static class Tests
{
    static int samples, points, aimed;
    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static void Check(RookPose p)
    {
        samples++;
        Require(p.Body.Length() < 21.4f && p.Head.Length() < 27f, "Head or body envelope");
        Require(Math.Abs(p.Lift) <= .03001f && Math.Abs(p.Feet) <= 12.5f, "Lift or kick envelope");
        Require(p.Blink >= 0 && p.Blink <= 1f && p.Smile >= 0 && p.Smile <= 1f, "Eye shape");
        Require(p.Glow >= .26f && p.Glow <= .93f && p.Heart >= 1f && p.Heart <= 1.071f, "Badge");
        foreach (var direction in new[] { p.NegativeUpper, p.NegativeLower, p.PositiveUpper, p.PositiveLower })
            Require(Math.Abs(direction.Length() - 1f) < .00001f, "Invalid arm direction");
    }

    static void Point(Vector3 target, int previous, bool reduced)
    {
        int side = RookPose.ChooseArm(previous, target);
        if (Math.Abs(target.X) > .15f * target.Length()) Require(side * target.X > 0, "Wrong arm");
        var p = RookPose.Sample(RookGesture.Point, 1.73f, .45f, reduced, target, side);
        Check(p);
        points++;
        const float rad = MathF.PI / 180f;
        var rotation = Quaternion.CreateFromYawPitchRoll(p.Body.Y * rad, p.Body.X * rad, p.Body.Z * rad);
        var local = Vector3.Transform(target - p.Lift * Vector3.UnitY, Quaternion.Conjugate(rotation));
        var lower = side > 0 ? p.PositiveLower : p.NegativeLower;
        var upper = side > 0 ? p.PositiveUpper : p.NegativeUpper;
        var elbow = new Vector3(side * .096f, -.043f, .006f) + .05752391f * upper;
        var tip = elbow + .06815f * lower;
        Require(tip.X * side > .12f && tip.Y < -.036f, "Tip conflicts with head or body");
        Require(lower.Y <= .4601f && lower.X * side >= -.2301f, "Unsafe elbow angle");
        var d = local - elbow;
        var expected = Vector3.Normalize(d);
        float span = MathF.Sqrt(expected.X * expected.X + expected.Z * expected.Z);
        if (d.LengthSquared() >= .0001f && span > .001f && expected.Y <= .46f && expected.Y >= -.995f &&
            expected.X * side >= -.23f * span &&
            expected.X * side >= .41f - .47f * Math.Abs(expected.Z + elbow.Z / .06815f))
        {
            Require(Vector3.Dot(expected, lower) > .99999f, "Lost direction within reach");
            aimed++;
        }
    }

    static object Sample(string label, RookGesture gesture, float age, bool reduced = false,
        Vector3 target = default, float start = 0f)
    {
        var pose = RookPose.Sample(RookGesture.Idle, start, 0f, reduced, default, 0);
        var side = RookPose.ChooseArm(0, target);
        for (int frame = 1; frame <= MathF.Round(60 * age); ++frame)
        {
            float a = frame / 60f;
            var step = RookPose.Sample(gesture, a + start, a, reduced, target, side);
            pose = reduced ? step : RookPose.Blend(pose, step, 1f - MathF.Exp(-13f / 60f));
        }
        return new { label, reduced, pose.Body, pose.Head, pose.NegativeUpper, pose.NegativeLower,
            pose.PositiveUpper, pose.PositiveLower, pose.Lift, pose.Feet, pose.Heart, pose.Blink, pose.Smile, pose.Glow };
    }

    static void Main(string[] args)
    {
        var t = new Vector3(.88f, -.24f, -.49f);
        foreach (RookGesture g in Enum.GetValues(typeof(RookGesture)))
        {
            var still = RookPose.Sample(g, 0, 0, true, t, 1);
            Require(still.Lift == 0 && still.Feet == 0 && still.Blink == 0 && still.Heart == 1f,
                "Reduced motion offsets");
            for (int i = 0; i <= 900; ++i)
            {
                float time = i / 90f;
                var a = RookPose.Sample(g, time, time, false, t, 1);
                var b = RookPose.Sample(g, time, time, true, t, 1);
                Check(a); Check(b);
                Require(still.Equals(b), "Reduced motion must be time invariant");
            }
        }
        Require(RookPose.ChooseArm(-1, new Vector3(.1f, 0, -1)) == -1 &&
                RookPose.ChooseArm(1, new Vector3(-.1f, 0, -1)) == 1, "Centerline arm jitter");
        var random = new Random(180);
        float Range() => 2f * (float)random.NextDouble() - 1f;
        foreach (var reduced in new[] { false, true })
        {
            foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
                foreach (var depth in new[] { -.015f, .015f, .11f, -3f, 3f })
                    Point(axis * depth, 0, reduced);
            for (int i = 0; i < 10000; ++i)
                Point(new Vector3(Range(), Range(), Range()) * (.02f + Math.Abs(Range()) * 12f), i % 3 - 1, reduced);
        }
        Require(aimed > 9000, "Too few in-range probes");
        // Cross the centerline, switch target hemispheres and interrupt gestures
        // at irregular frame times. No per-frame allocations in the pose math.
        var previous = RookPose.Sample(RookGesture.Idle, 0, 0, false, default, 0);
        int side = 0;
        float now = 0;
        for (int i = 0; i < 4096; ++i)
        {
            var target = new Vector3(Range(), Range(), Range());
            side = RookPose.ChooseArm(side, target);
            float dt = .005f + .095f * Math.Abs(Range());
            now += dt;
            var g = i % 10 < 5 ? RookGesture.Point : (RookGesture)(i % 5);
            var goal = RookPose.Sample(g, now, dt, false, target, side);
            previous = RookPose.Blend(previous, goal, 1f - MathF.Exp(-13f * dt));
            Check(previous);
        }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; ++i)
        {
            var goal = RookPose.Sample(RookGesture.Point, i/90f, .43f, false, t, 1);
            previous = RookPose.Blend(previous, goal, .127f);
        }
        Require(GC.GetAllocatedBytesForCurrentThread() == before, "Heap allocation in pose math");
        Check(previous);
        Console.WriteLine("PASS 10,000 unboxed point and blend steps with zero managed bytes in .NET");
        var cases = new List<object>
        {
            Sample("Idle", RookGesture.Idle, 1.12f),
            Sample("Attend", RookGesture.Attend, .46f),
            Sample("Explain", RookGesture.Explain, .46f),
            Sample("Correct", RookGesture.Correct, .64f),
            Sample("Celebrate", RookGesture.Celebrate, .46f),
            Sample("Point", RookGesture.Point, .8f, false, t),
            Sample("Reduced", RookGesture.Point, .8f, true, new Vector3(-.93f, -.42f, -.16f)),
            Sample("Blink", RookGesture.Idle, .5f, false, default, 3.01f),
            Sample("Overhead", RookGesture.Point, .75f, false, new Vector3(.2f, 2f, -.2f)),
            Sample("Behind", RookGesture.Point, .75f, false, new Vector3(-.2f, -.3f, 1f)),
            Sample("Below", RookGesture.Point, .75f, false, new Vector3(0f, -1f, 0f))
        };
        File.WriteAllText(args[0], JsonSerializer.Serialize(cases,
            new JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));
        Console.WriteLine($"PASS {samples:N0} pose samples, {points:N0} target checks, {aimed:N0} in-range bearings.");
    }
}
