using System;
using First180.Practice;
using Signal = First180.Practice.AirwayPractice.Result;

static partial class PulseTests
{
    static void Airway()
    {
        foreach (int hz in new[] {15, 24, 30, 60, 72, 80, 90, 120, 144})
        foreach (bool abdominal in new[] {true,false})
        {
            var test = new AirwayPractice();
            Signal Move(float inward = -.09f, float up = 0f, bool press = true, bool correct = true,
                bool stance = true, bool supported = true, bool assist = false) =>
                test.Step(abdominal, assist, press, true, correct, stance, supported, inward, up, 0, 1f/hz);
            void Release() { for (int i=0; i<hz/4+1; i++) Move(press:false); }
            foreach (var bad in new[] {Signal.Site,Signal.Stance,Signal.Support})
            {
                int count=0;
                for (int i=0; i<hz; ++i)
                {
                    var result=Move(correct:bad!=Signal.Site,stance:bad!=Signal.Stance,supported:bad!=Signal.Support);
                    if (result!=Signal.Waiting) { Check(result==bad,"Mislabeled airway control issue"); ++count; }
                }
                Check(count==1 && test.Count==0 && !test.Armed,"Error was counted repeatedly");
                Release();
            }
            Check(Move()==Signal.Prime,"No start");
            for (int i=0;i<hz;++i) Move(float.NaN);
            Check(!test.Armed && test.Count==0,"Nonfinite input");
            Release();
            for (int i=0;i<hz*3;i++) Move();
            Check(test.Count==0,"Static trigger cannot substitute for a motion");
            Release();
            for (int i=0;i<hz/2;i++) Move(-.09f+.055f*i/(hz/2),0);
            Check(test.Count==(abdominal ? 0:1),"Inward only");
            Release();
            for (int j=0;j<5;j++)
            {
                int before=test.Count;
                Check(Move()==Signal.Prime,"Return could not arm");
                int contacts=0;
                for (int i=0; i<hz; i++)
                {
                    float t=Math.Min(1,i*3f/hz);
                    var result=Move(-.09f+.06f*t, abdominal?.05f*t:0);
                    if (result==Signal.Contact) contacts++;
                    Check(test.Fraction>=0 && test.Fraction<=1,"Gesture progress range");
                }
                Check(contacts==1 && test.Count==before+1,"Contact was repeated");
                Release();
            }
            int previous=test.Count;
            test.Cancel(true);
            for (int i=0;i<hz;i++) Move(assist:true);
            Check(test.Count==previous,"Neutral trigger after loss");
            Release();
            for (int i=0;i<hz;i++) Move(assist:true);
            Check(test.Count==previous+1,"Assisted hold counted multiple gestures");
        }
        Console.WriteLine("PASS supported rehearsal gestures, direction and separate contacts at nine frame rates");
    }
}
