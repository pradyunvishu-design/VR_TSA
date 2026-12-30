using System;
using First180.Practice;
using Stage = First180.Practice.TrailPractice.Stage;
using Signal = First180.Practice.TrailPractice.Signal;

static partial class PulseTests
{
    static void Trail()
    {
        foreach(int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach(bool assist in new[]{false,true})
        {
            var care = new TrailPractice();
            Signal Press(bool primary=false,bool second=false,float span=.115f,bool person=true,bool site=true,
                bool support=true,bool dry=true) =>
                care.Touch(dry,assist,primary,second,person,site,support,span,1f/hz);
            for(int i=0;i<hz;++i) Press(true,true,dry:false);
            Check(care.Step==Stage.Folded,"Covered before shelter");
            Press();
            for(int i=0;i<hz;++i) Press(true);
            Check(care.Step==Stage.Folded,"Did not unfold");
            Press();
            if (!assist)
            {
                Check(Press(false,true,span:.9f)==Signal.None,"Edge out of reach");
                Press(false,true);
                for(int i=0;i<hz;++i) Press(false,true);
                Check(care.Step==Stage.Folded && care.HoldingEdge,"Squeezing without movement");
                Check(Press(false,true,span:float.NaN)==Signal.Slipped,"Lost span");
                Press();
            }
            Check(Press(false,true)==Signal.Edge,"Edge");
            Check(Press()==Signal.Slipped,"Interrupted");
            Press(false,true);
            for(int i=0;i<hz;++i) Press(false,true,.291f);
            for(int i=0;i<hz;++i) Press(true,true);
            Check(care.Step==Stage.Open,"Unfold-release gap");
            Press();
            for(int i=0;i<hz;++i) Press(true,true,site:false);
            Check(care.Step==Stage.Open,"Placed off target");
            Press();
            if (!assist)
            {
                for(int i=0;i<hz;++i) Press(true,true,support:false);
                Check(care.Step==Stage.Open,"Support needed");
            }
            for(int i=0;i<hz;++i) Press(true,true);
            Check(care.HasDrape && !care.HasPads,"Drape");
            care.Stop(false);
            for(int i=0;i<hz;++i) Press(true,true,dry:false);
            Check(care.HasPads && care.Step==Stage.Separated,"Same gesture covered, missing separate release");
            care.Stop(true);
            for(int i=0;i<hz;++i) Press(true,true,dry:false);
            Check(care.Step==Stage.Separated,"Unexpected resume");
            Press(dry:false);
            for(int i=0;i<hz;++i) Press(true,true,dry:false);
            Check(care.Step==Stage.Covered && care.HasPads && care.HasDrape,"Final cover");
        }
        Console.WriteLine("PASS trail spread, insulation, separation, cover and release at nine frame rates");
    }
}
