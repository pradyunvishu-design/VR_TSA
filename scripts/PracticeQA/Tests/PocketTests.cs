using System;
using First180.Practice;
using Phase = First180.Practice.PocketMechanism.State;

static partial class PulseTests
{
    static void Pocket()
    {
        foreach(int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach(int side in new[]{0,1})
        foreach(bool assisted in new[]{false,true})
        {
            var z=new PocketMechanism();
            bool permitted=z.Access(true,true,0,true);
            Check(!z.Access(false,true,0,true) && !z.Access(true,false,0,true) &&
                !z.Access(true,true,1,true) && !z.Access(true,true,0,false) && permitted,"Access guard");
            Check(!z.Assisted(false) && !z.Take(side,false,.032f,0),"No consent");
            Check(!z.Take(-1,true,.002f,0) && !z.Take(side,true,float.NaN,0) &&
                !z.Take(side,true,.051f,0),"Bad zipper tracking");
            Check(z.Take(side,true,.032f,.04f) && !z.Take(1-side,true,0,0),"Hand owns zipper");
            Check(!z.Draw(1-side,true,.8f,0) && z.Open==0,"Wrong hand");
            z.Draw(side,true,.81f,.098f);
            Check(z.Phase==Phase.Rewind,"Off track");
            for(int i=0;i<hz;++i) z.Tick(1f/hz);
            Check(z.Phase==Phase.Closed && z.Open==0,"Return after dropout");
            if(assisted) Check(z.Assisted(true),"Accessible zip");
            else
            {
                Check(z.Take(side,true,.032f,.05f),"Second grip");
                for (int i=0;i<=hz;++i) z.Draw(side,true,.05f+.96f*i/hz,.031f);
                Check(z.Phase==Phase.Folding && z.Hand<0 && !z.Ready,"Fold");
            }
            int times=0;
            for(int i=0;i<hz*2;++i) if(z.Tick(1f/hz)) ++times;
            Check(z.Ready && z.Open==1 && times==1,"Single owner confirmation");
            z.Interrupt();
            Check(z.Open==1 && !z.Take(side,true,0,0),"Do not hide the device during use");
        }
        Console.WriteLine("PASS wearer permission, slider grip, interrupted travel and assisted access at nine frame rates");
    }
}
