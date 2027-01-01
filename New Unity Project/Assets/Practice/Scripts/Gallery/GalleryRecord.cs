using System;

namespace First180.Practice
{
    internal sealed class GalleryRecord
    {
        static readonly string[] ItemNames = {
            "Protective gloves", "Pressure pad", "Windlass trainer",
            "Practice phone", "Dry gauze", "Observation card"
        };
        readonly int[] saved={-1,-1,-1,-1,-1};
        public int Count { get; private set; }
        public int Next { get; private set; }
        public bool Available => Count==5;
        public int At(int i) => saved[i];
        public bool Read(int[] marks)
        {
            bool changed=false;
            Count=0;
            Next=-1;
            bool valid=marks!=null && marks.Length==saved.Length;
            for(int i=0;i<saved.Length;++i)
            {
                int value=valid && marks[i]>=0 && marks[i]<=100 ? marks[i] : 0;
                if (value!=saved[i]) changed=true;
                saved[i]=value;
                if (value==100) ++Count;
                else if (Next<0 || value<saved[Next]) Next=i;
            }
            return changed;
        }
        public string Hint => Available ? "All five mastered. Take the assessment when ready." :
            "Reach 100% in each room to unlock certification.";
        public static string Equipment(int index) =>
            (uint)index<ItemNames.Length ? ItemNames[index] : "Case contents";

        public static string Explain(int index) => index switch
        {
            0=>"A barrier for contact with blood or other body fluids.",
            1=>"A flat pad for firm, direct pressure at a wound.",
            2=>"Inspect the strap, rod, retaining clip and time tab.",
            3=>"For simulated calls only. It cannot contact emergency services.",
            4=>"Soft, dry layers to help protect injured skin.",
            5=>"Use this to record visible changes at the next check.",
            _=>"Return each item to its fitted slot."
        };
    }
}
