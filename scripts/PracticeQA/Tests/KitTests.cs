using System;
using First180.Practice;

static partial class PulseTests
{
    static void Kit()
    {
        foreach (int hz in new[] { 15, 24, 30, 45, 60, 72, 80, 90, 120, 144 })
        {
            float dt = 1f / hz;
            var lid = new KitMechanism();
            void Settle(bool open)
            {
                int n = 0;
                while (lid.State == KitMechanism.Mode.Guided)
                {
                    Check(!lid.Grab(1, 45, false) && !lid.Lift() && !lid.Toggle(false), "Kit double input");
                    Check(!lid.CanTake && !lid.CanLift && ++n <= hz, "Case remained open or moving");
                    lid.Advance(dt);
                }
                Check(lid.Fraction == (open ? 1 : 0) && lid.CanTake == open && lid.CanLift != open, "Lid endpoint");
            }
            Check(!lid.CanTake && !lid.SetDown(), "Empty case start");
            Check(lid.Lift() && !lid.Lift() && !lid.Toggle(false) && !lid.Grab(0,0,false), "Witness owns case");
            Check(!lid.Advance(dt) && lid.SetDown(), "Set down once");
            Check(!lid.Grab(-1, 0, false) && !lid.Grab(0, float.NaN, false), "Invalid grip");
            Check(lid.Toggle(false), "Assisted use");
            Settle(true);
            Check(!lid.Toggle(true) && !lid.Grab(0,0,true) && !lid.Lift(), "Close on held gear");
            Check(lid.Toggle(false), "Assisted close");
            Settle(false);
            foreach (int side in new[] {0, 1})
            {
                for (int i = 0; i <= 104; i++)
                {
                    Check(lid.Grab(side, 145, false), "Can pick handle");
                    Check(!lid.Pull(1-side, 207) && !lid.Release(1-side), "Second hand cannot steal");
                    float goal = 145+i;
                    if (goal > 180) goal -= 360;
                    Check(lid.Pull(side, goal) && Math.Abs(lid.Fraction - i/104f) < .0001, "Wrapped hinge angle");
                    Check(!lid.Pull(side, float.NaN), "Reject bad sample");
                    bool lostTracking = i%7==0;
                    Check(lid.Release(side, lostTracking), "Handle release");
                    bool opened = i>=52 && !lostTracking;
                    Settle(opened);
                    if (opened)
                    {
                        Check(lid.Grab(side, -111, false) && lid.Pull(side, 145), "Reverse drag");
                        Check(lid.Release(side), "Reversed release");
                        Settle(false);
                    }
                }
            }
        }
        Console.WriteLine("PASS kit hinges across 10 frame rates, both hands, interrupted drags, assisted use and delivery");
    }
}
