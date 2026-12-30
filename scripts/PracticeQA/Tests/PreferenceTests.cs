using First180.Practice;

static partial class PulseTests
{
    static void Preferences()
    {
        var local=new PracticeOptions();
        Check(local.Enabled(Choice.Captions) && local.Enabled(Choice.Vibration) && !local.Enabled(Choice.Voice),"Manual first");
        Check(local.Angle==30 && System.Math.Abs(local.EyeHeight-1.65f)<.001f,"Default height and snap");
        var written=new System.Collections.Generic.HashSet<Choice>();
        for (int p=0;p<PracticeOptions.Pages;++p)
        {
            Check(PracticeOptions.Sections[p].Length>0 && PracticeOptions.Details(p,true).Length<=145 &&
                PracticeOptions.Details(p,false).Length<=145,"Settings board text");
            for(int r=0;r<PracticeOptions.Rows;++r)
            {
                var key=PracticeOptions.At(p,r);
                Check(written.Add(key),"Duplicate control");
                int start=local.Read(key);
                foreach (int invalid in new[]{-1,int.MinValue,100,int.MaxValue})
                {
                    local.Restore(key,invalid);
                    Check(local.Read(key)==start,"Restore an invalid preference");
                }
                for (int n=0;n<30;++n)
                {
                    int current=local.Read(key);
                    Check(PracticeOptions.Name(key).Length<=20 && local.Value(key).Length<=16,"Control width limit");
                    var copy=new PracticeOptions();
                    copy.Restore(key,current);
                    Check(copy.Value(key)==local.Value(key),"Independent save");
                    local.Cycle(key,-1);
                    Check(local.Cycle(key,1)==current,"Reversible");
                    local.Cycle(key,1);
                    Check(local.Angle is 15 or 30 or 45 && local.Speed>=.5f && local.Speed<=1f &&
                        local.EyeHeight>=1.2f && local.EyeHeight<=1.801f,"Usable movement settings");
                    if (key>=Choice.Master) Check(local.Mix(key)>=0 && local.Mix(key)<=1,"Volume limits");
                }
                local.Restore(key,start);
            }
        }
        Check(written.Count==PracticeOptions.Count,"Unreachable setting");
    }
}
