using System;
using System.Collections.Generic;
using First180.Practice;
using Device = First180.Practice.InjectorPractice.Phase;
using BandStep = First180.Practice.BandPractice.Step;
using Winter = First180.Practice.TrailPractice.Stage;
using Pad = First180.Practice.PressurePractice.State;

static partial class PulseTests
{
    static void Demonstrations()
    {
        var frames = new HashSet<string>();
        foreach (bool exam in new[] { false, true })
        for (int id = 0; id < ScenarioCatalog.All.Length; ++id)
        {
            var v = new Encounter(id, exam);
            int t = 0;
            string held = null;
            void Frame(string clip, int n = 0, Device device = default, bool brace = false,
                Pad pad = default, BandStep strap = default, bool wrap = false, bool bag = false,
                Winter winter = default)
            {
                foreach (bool blocked in new[] { false, true })
                {
                    var f = TechniqueFrame.For(v,blocked,held,device,brace,pad,strap,wrap,bag,winter);
                    if (exam || blocked || clip == null)
                        Check(!f.Valid, "Instruction leaked or jumped ahead at " + id + " " + v.NextAction);
                    else
                    {
                        Check(f.Clip == clip && f.Index == n, "Unexpected still " + f.Clip + " / " + f.Index);
                        frames.Add(f.Clip + n);
                    }
                }
            }
            void Do(string action) => Check(v.Perform(action, ++t), "Demonstration path " + action);
            foreach (string item in ScenarioCatalog.ActionIds) { held = item; Frame(null); }
            if (!exam) { v.ChoosePatient(2, ++t); Frame(null); }
            Check(v.ChoosePatient(0,++t),"Training subject");
            foreach (string item in ScenarioCatalog.ActionIds) { held = item; Frame(null); }
            Do("safety");
            held = null;
            Frame(null);
            if (id != 0) Do("call");
            if (id == 0)
            {
                held = "epinephrine";
                Frame(held); Frame(held,1,Device.Pulling); Frame("thigh",0,Device.Ready);
                Frame("thigh",0,Device.Activated);
                Frame(null,0,Device.Spent); // incomplete hold cannot prompt guard check
                Frame(null,0,Device.Lift);
                Do(held);
                Frame("thigh",1,Device.Lift); Frame("thigh",1,Device.Guard);
                Frame(null,0,Device.Spent);
                Do("call");
            }
            else if (id == 1)
            {
                foreach (var motion in new[] { "backblows", "thrusts" })
                {
                    held=motion;
                    Frame(motion);
                    Frame(motion,1,brace:true);
                    Do(motion);
                }
            }
            else if (id == 2 || id == 3)
            {
                held = "pressure";
                Frame(held); Frame(held,1,pad:Pad.Contact); Frame(held,1,pad:Pad.Pressing);
                Do(held);
                held = "tourniquet";
                Frame(null);
                Frame(held,0,strap:BandStep.Pull); Frame(held,1,strap:BandStep.Turn);
                Frame(held,2,strap:BandStep.Clip); Frame(held,2,strap:BandStep.Time);
                Do(held);
                if (id == 3)
                {
                    held = "preserve";
                    Frame(held); Frame(held,1,wrap:true); Frame(held,2,wrap:true,bag:true); Do(held);
                }
            }
            else
            {
                held = "shelter"; Frame(held); Frame(held,1,winter:Winter.Open); Do(held);
                held = "protect"; Frame(held,0,winter:Winter.Insulated); Frame(held,1,winter:Winter.Separated); Do(held);
            }
            held=null;
            Frame(null);
            Do("monitor");
            Frame(null);
        }
        Check(frames.Count==20,"Each of the twenty frames needs an actual state");
        var lost = new Encounter(3,false);
        lost.ChoosePatient(0,0);
        foreach(var a in new[] {"safety","call","pressure","tourniquet"}) lost.Perform(a,1);
        Check(lost.RecoveryBlocked(2) &&
            !TechniqueFrame.For(lost,false,"preserve",default,false,default,default,false,false,default).Valid,
            "No collection image if safe recovery cannot happen");
    }
}
