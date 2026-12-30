using System;
using System.Collections;
using System.Collections.Generic;
using First180.Practice.Editor;

static partial class PulseTests
{
    static void NestedChecks()
    {
        var log=new List<string>();
        IEnumerator Sub(string name,int frames, bool fail=false)
        {
            log.Add(name);
            try
            {
                while (frames-->0) yield return null;
                if (fail) throw new InvalidOperationException("child failure");
                log.Add(name+" complete");
            }
            finally { log.Add(name+" disposed"); }
        }

        IEnumerator Run(bool fail)
        {
            try
            {
                yield return Sub("survey",0);
                yield return Sub("dial",2,fail);
                yield return Sub("brace",1);
                yield return null;
                log.Add("all checks");
            }
            finally { log.Add("disposed"); }
        }
        var it=VerificationSteps.Frames(Run(false));
        int ticks=0;
        while (it.MoveNext())
        {
            Check(it.Current==null && ++ticks<10,"A nested iterator escaped the editor pump");
            if (ticks<=2) Check(!log.Contains("dial complete") && !log.Contains("brace"),"Wait ignored");
        }
        Check(ticks==4 && string.Join("/",log)==
            "survey/survey complete/survey disposed/dial/dial complete/dial disposed/brace/brace complete/brace disposed/all checks/disposed",
            "Stepped through every child and wait before reporting success");
        log.Clear();
        it=VerificationSteps.Frames(Run(true));
        bool failed=false;
        try { while (it.MoveNext()) {} }
        catch (InvalidOperationException ex) { failed=ex.Message=="child failure"; }
        Check(failed && !log.Contains("brace") && log[^1]=="disposed","Lost child exception");
        log.Clear();
        it=VerificationSteps.Frames(Run(false));
        Check(it.MoveNext() && log[^1]=="dial","Wrong cancellation point");
        ((IDisposable)it).Dispose();
        Check(log[^2]=="dial disposed" && log[^1]=="disposed","Cancelled child not released");

        IEnumerator Unknown() { yield return 123; }
        bool unsupported=false;
        try { VerificationSteps.Frames(Unknown()).MoveNext(); }
        catch (InvalidOperationException) { unsupported=true; }
        Check(unsupported,"Unknown yield skipped");
    }
}
