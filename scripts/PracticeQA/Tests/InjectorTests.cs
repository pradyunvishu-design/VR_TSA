using System;
using First180.Practice;
using ActionSignal = First180.Practice.InjectorPractice.Signal;
using Stage = First180.Practice.InjectorPractice.Phase;

static partial class PulseTests
{
    static void Injector()
    {
        foreach (int hz in new [] {15, 24, 30, 60, 72, 80, 90, 120, 144})
        {
            float dt = 1f / hz;
            var trainer = new InjectorPractice();
            ActionSignal Hit(bool trigger = true, bool contact = true, bool site = true, float angle = 1, bool clear = false)
                => trainer.Sample(trigger, contact, site, angle, clear, dt);
            void Wrong(ActionSignal expected)
            {
                int count = 0;
                for (int i = 0; i < hz; ++i)
                {
                    var signal = Hit(true, true, expected != ActionSignal.WrongSite, expected == ActionSignal.Angle ? .74f : 1);
                    Check(signal == ActionSignal.None || signal == expected, "Wrong error category");
                    if (signal == expected) count++;
                }
                Check(count == 1 && !trainer.Used && trainer.RequiresRelease, "Cannot double-count a held error");
                Hit(false);
            }
            Wrong(ActionSignal.Capped);
            Check(trainer.TakeCap(.3f,false) == ActionSignal.None && trainer.Covered, "Distant pinch");
            Check(trainer.TakeCap(.05f,false) == ActionSignal.GripCap, "Pinch");
            Check(trainer.Pull(.01f,.003f,false,dt) == ActionSignal.ResetPull, "Released");
            trainer.TakeCap(0,false);
            Check(trainer.Pull(.06f,.055f,true,dt) == ActionSignal.CapBlocked && trainer.Covered, "Sideways pull");
            trainer.TakeCap(0,false);
            Check(trainer.Pull(-.05f,0,true,dt) == ActionSignal.CapBlocked, "Wrong end");
            trainer.TakeCap(0,false);
            for (int i = 1; i <= 5; i++) Check(trainer.Pull(i*.01f,.001f,true,dt) == ActionSignal.None &&
                trainer.Covered, "Incomplete travel");
            Check(trainer.Pull(.06f,.009f,true,dt) == ActionSignal.CapOff && !trainer.Covered, "Straight pull");
            Check(Hit() == ActionSignal.None && !trainer.Used, "Must release after uncapping");
            Hit(false);
            Wrong(ActionSignal.WrongSite);
            Wrong(ActionSignal.Angle);
            Check(Hit(true,false) == ActionSignal.None && !trainer.Used, "Miss");
            Check(Hit() == ActionSignal.Activated && trainer.Held == 0, "Activation instant");
            Check(trainer.Sample(true,true,true,1,false,10) == ActionSignal.None && trainer.Held <= .1f,
                "No credit for a stalled frame");
            for (int i = 0; i < hz; ++i) Hit();
            Check(trainer.Cancel() == ActionSignal.Interrupted && trainer.State == Stage.Ready && trainer.Held == 0,
                "Tracking loss is not a failed attempt");
            Hit(false);
            Check(Hit() == ActionSignal.Activated, "Restart trainer after loss");
            for (int i = 1; i < 3*hz; ++i)
                Check(Hit() == ActionSignal.None && trainer.State == Stage.Activated, "Early completion");
            ActionSignal final = Hit();
            Check(final == ActionSignal.Lift && trainer.State == Stage.Lift, "Three actual seconds");
            Check(trainer.Check() == ActionSignal.None && Hit(false) == ActionSignal.None,
                "No result before lift");
            Check(Hit(false,false,false,1,true) == ActionSignal.CheckGuard && trainer.State == Stage.Guard,
                "Straight lift");
            Check(trainer.Check() == ActionSignal.Released && trainer.Check() == ActionSignal.None,
                "One guard inspection");
            Check(Hit() == ActionSignal.None && trainer.TakeCap(0,true) == ActionSignal.None, "No reuse");

            foreach (bool fail in new[] {true,false})
            {
                trainer = new InjectorPractice();
                trainer.TakeCap(0,true);
                for (int i = 0; i < hz && trainer.Covered; i++) trainer.Pull(0,0,false,dt);
                Check(!trainer.Covered && trainer.State == Stage.Ready, "Assisted safety operation");
                Hit(false);
                Hit();
                if (fail)
                {
                    Check(Hit(false) == ActionSignal.Incomplete && trainer.Check() == ActionSignal.None &&
                        trainer.State == Stage.Spent && Hit() == ActionSignal.None, "Short activation cannot score");
                }
                else
                {
                    for (int i = 0; i < 3*hz; ++i) Hit();
                    Check(Hit(false,false,false,.25f,true) == ActionSignal.Oblique && trainer.State == Stage.Guard,
                        "Withdrawal review");
                }
            }
        }
        Console.WriteLine("PASS injector trainer • cap axis, placements, three seconds, interruptions, lift and inspection at nine frame rates");
    }
}
