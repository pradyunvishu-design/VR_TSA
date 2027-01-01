using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void Progression()
    {
        var player = new ResponderProgress();
        var result = new CaseResult { scenario=0, completed=true, patientStabilized=true, score=86, mistakes=1, seconds=32 };
        Check(player.Accept(result,"a",false,false,"Desktop") && player.XP==100 &&
              player.Unlocked(0) && !player.Owns(0),"A successful correction earns only story credit");
        Check(!player.Accept(result,"a",false,false,"Desktop") && player.history.Count==1,"Duplicate record rejected");
        result.score=100;
        player.Accept(result,"b",false,false,"Desktop");
        Check(player.XP==100,"Mistakes block cosmetic mastery even with rounded score");
        result.mistakes=0;
        player.Accept(result,"c",true,false,"Desktop");
        Check(player.XP==100 && player.Recent(0,true).Contains("100%"),"Certification has separate records");
        result.timedOut=true;
        player.Accept(result,"d",false,true,"Desktop");
        Check(player.XP==100 && player.observed==0,"Timeout cannot award an observation");
        result.timedOut=false;
        result.patientStabilized=false;
        player.Accept(result,"e",false,false,"Desktop");
        Check(player.XP==100,"Incomplete stabilization prevented mastery");
        result.patientStabilized=true;
        for(int i=0;i<5;i++)
        {
            result.scenario=i;
            for(int j=0;j<7;j++) player.Accept(result,"clean"+i+"."+j,false,true,"Desktop");
            Check(player.Unlocked(i) && player.Owns(i) && player.XP==200*(i+1),"Two milestones per room");
            Check(player.history.Count(a=>!a.exam && a.room==i)==5,"Keep five comparable attempts");
        }
        player.Accept(result,"vr",false,false,"VR");
        Check(player.history.Count==27 && player.XP==1000 && player.Rank=="Lead","Separate input histories and XP ceiling");
        Check(new ResponderProgress().XP==0 && !player.Owns(5),"Independent profiles and valid styles");
        foreach(string skill in new[]{"epinephrine","backblows","thrusts","pressure","tourniquet","preserve","shelter","protect"})
        foreach(int hz in new[]{11,24,30,60,72,80,90,144})
        {
            var drill=new SkillRehearsal(skill);
            drill.Sample(true,.1f);
            Check(drill.Waiting && !drill.Complete,"Ignore held input on entry");
            for(int i=0;i<30*hz && !drill.Complete;i++) drill.Sample(!drill.ReleaseNeeded,1f/hz);
            Check(drill.Complete && drill.Progress==1,skill+" rehearsal at "+hz+" Hz");
        }
    }
}
