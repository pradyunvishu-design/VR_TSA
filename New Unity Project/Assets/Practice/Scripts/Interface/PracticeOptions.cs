using System;

namespace First180.Practice
{
    internal enum Choice
    {
        Hands,Travel,Snap,EyeHeight,ReducedMotion,
        Captions,Voice,Vibration,Mouse,WalkSpeed,
        Master,Speech,Patient,World,Action
    }

    // Stable keys. Settings live on this device separately from exercise credit.
    internal sealed class PracticeOptions
    {
        internal const int Rows=5, Pages=3, Count=Rows*Pages;
        internal static readonly string[] Sections={"Movement","Access","Sound"};
        static readonly string[] Labels={
            "Hand controls","VR movement","Snap turn","Device eye height","Reduce motion",
            "Dialogue captions","Voice commands","Hand vibration","Mouse look","Walking pace",
            "Master volume","Conversations","Patient sounds","Room sounds","Interactions"
        };
        static readonly int[] Defaults={0,0,1,3,0, 1,0,1,1,1, 4,5,5,5,5};
        static readonly int[] Lengths={2,2,3,5,2, 2,2,2,3,3, 6,6,6,6,6};
        readonly int[] state=(int[])Defaults.Clone();

        internal static Choice At(int page,int row) => (Choice)(page*Rows+row);
        internal static string Name(Choice key) => Labels[(int)key];
        internal int Read(Choice key) => state[(int)key];
        internal void Restore(Choice key,int raw)
        {
            int i=(int)key;
            state[i]=(uint)raw<(uint)Lengths[i]?raw:Defaults[i];
        }
        internal int Cycle(Choice key,int direction)
        {
            int i=(int)key;
            int value=(state[i]+Math.Sign(direction)+Lengths[i])%Lengths[i];
            state[i]=value;
            return value;
        }

        internal bool Enabled(Choice key) => Read(key)==1;
        internal float Mix(Choice key) => Read(key)*.20f;
        internal int Angle => 15*(Read(Choice.Snap)+1);
        internal float EyeHeight => 1.20f+.15f*Read(Choice.EyeHeight);
        internal float Speed => Read(Choice.WalkSpeed) switch {0=>.55f,1=>.80f,_=>1f};
        internal float LookScale => Read(Choice.Mouse) switch {0=>.65f,1=>1f,_=>1.45f};

        internal string Value(Choice key) => key switch
        {
            Choice.Hands=>Enabled(key)?"Assisted":"Automatic",
            Choice.Travel=>Enabled(key)?"Teleport only":"Walk + teleport",
            Choice.Snap=>Angle+"°",
            Choice.EyeHeight=>MathF.Round(EyeHeight*100f)+" cm",
            Choice.Mouse=>Read(key) switch {0=>"Gentle",1=>"Standard",_=>"Quick"},
            Choice.WalkSpeed=>Read(key) switch {0=>"Slow",1=>"Steady",_=>"Brisk"},
            Choice.Master or Choice.Speech or Choice.Patient or Choice.World or Choice.Action=>20*Read(key)+"%",
            _=>Enabled(key)?"On":"Off"
        };
        internal static string Details(int page,bool vr) => page switch
        {
            0 when vr=>"Automatic uses both controllers when available. Assisted uses either hand. Eye height applies only when the headset provides no floor.",
            0=>"VR settings apply when you connect a headset. Device eye height is used only when the headset provides no floor.",
            1 when vr=>"Tap A or X to talk. Hold to speak when enabled. To open the simulated phone, raise your wrist and tap the button shown on the watch.",
            1=>"C opens conversations. Hold V to speak if enabled. Your device may request microphone access. T opens a simulated phone.",
            _=>"Sound levels apply inside PULSE. Muted patients and rooms require a visible incident. Silent responses always have captions."
        };
    }
}
