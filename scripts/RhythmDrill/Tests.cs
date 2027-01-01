using System;
using First180.Practice;

static class RhythmTests
{
    static int checks;
    static void Assert(bool ok, string message)
    {
        ++checks;
        if (!ok) throw new Exception(message);
    }

    static void Constant(int bpm, int fps)
    {
        var round = new CadenceRound();
        double next = .08;
        for (int frame = 0; frame <= fps*30; ++frame)
        {
            double t = frame / (double)fps;
            if (t >= next)
            {
                Assert(round.Advance(next, true), "Tap dropped");
                Assert(!round.Advance(next, true), "Duplicate trigger");
                if (round.Count > 0) Assert(Math.Abs(round.Rate-bpm) < .0001, "Rate changed");
                next += 60d / bpm;
            }
            round.Advance(t, false);
        }
        Assert(round.Complete && round.Elapsed == 30, "Duration");
        Assert(!round.Advance(31, true), "Late tap");
        bool match = bpm >= 100 && bpm <= 120;
        Assert(round.Percent == (match ? 100 : 0), "Incorrect boundary");
        Assert(round.Longest == (match ? round.Count : 0), "Streak");
        Assert(round.Count == (bpm+1)/2 - 1, "Wrong sample count");
        double saved = round.Elapsed;
        round.Interrupt();
        Assert(round.Rate == 0 && round.Elapsed == saved && round.Streak == 0, "Bad interrupt");
    }

    static void Motion(int fps, int bpm)
    {
        var stroke = new AirStroke();
        int n = 0;
        for (int frame = 0; frame <= fps*20; ++frame)
        {
            double x = frame*2*Math.PI/fps*bpm/60;
            if (stroke.Sample(1f + .054f*(float)Math.Cos(x), true)) n++;
        }
        Assert(Math.Abs(n - bpm / 3d) < 1, "Motion counted twice");
        for (int i = 0; i < 85; i++)
            Assert(!stroke.Sample(.89f, false), "Ungrabbed hand");
        for (int i = 0; i < 110; i++)
            Assert(!stroke.Sample(.95f + (i%3) * .006f, true), "Jitter counted");
    }

    static void Main()
    {
        foreach (int fps in new[] {24,30,60,72,90,120,144})
        foreach (int bpm in new[] {90,99,100,101,110,119,120,121,130})
        {
            Constant(bpm,fps);
            Motion(fps,bpm);
        }
        var round = new CadenceRound();
        Assert(!round.Advance(double.NaN,true) && !round.Advance(double.PositiveInfinity,true), "Nonfinite");
        Assert(!round.Advance(-.1,true) && round.Count == 0, "Rewound");
        Assert(round.Advance(.1,true) && !round.Advance(.22,true), "Noise");
        Assert(round.Advance(.65,true) && round.Matched == 1, "Valid");
        round.Interrupt();
        Assert(round.Advance(.8,true) && round.Count == 1, "Pause generated an extra beat");
        round.Advance(1.35,true);
        round.Advance(2.5,true);
        Assert(round.Longest == 1 && round.Streak == 0 && round.Percent == 67, "Scoring");
        round.Advance(5,false);
        Assert(round.Rate == 0, "Stale rate");
        round.Reset();
        round.Advance(30,false);
        Assert(round.Complete && round.Percent == 0 && round.Count == 0, "No-input run");
        round.Reset();
        for (int n=0; n<180000; ++n) round.Advance(n / 6000d,true);
        Assert(round.Count > 160 && round.Count < round.Intervals.Length, "Sample capacity");
        RhythmDrill.Probe();
        Console.WriteLine($"PASS {checks} checks, 63 cadence and 63 air movement runs, interruptions and no-input cases.");
    }
}
