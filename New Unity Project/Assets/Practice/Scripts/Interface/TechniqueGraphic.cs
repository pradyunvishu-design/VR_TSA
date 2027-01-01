using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    // Training-only diagrams read equipment state. They never count strokes or
    // infer quality from animation, and never run during an independent case.
    public partial class TreatmentManager
    {
        internal int PackedSteps => (recovery.Wrapped?1:0)+(recovery.Sealed?1:0)+
            (recovery.Packed?1:0)+(recovery.Cooling?1:0)+(recovery.Complete?1:0);
        internal int Layers => (int)trail.Step;
    }

    internal sealed class TechniquePath
    {
        internal struct Mark { public Vector2 a,b; public Color ink; public float size; }
        internal readonly Mark[] marks=new Mark[80];
        internal int count;
        internal string caption;
        static readonly Color Safe=new Color32(123,232,173,255);

        void LineTo(float x,float y,float u,float v,Color color,float size=4)
        {
            if(Mathf.Abs(x-u)+Mathf.Abs(y-v)<.01f) return;
            marks[count++]=new Mark{a=new Vector2(x,y), b=new Vector2(u,v),ink=color,size=size};
        }

        void Arc(float fraction,Color color)
        {
            Vector2 a=new Vector2(40,7);
            for(int i=1;i<=32;i++)
            {
                float rad=i*Mathf.PI/16;
                var b=new Vector2(40+33*Mathf.Sin(rad),40-33*Mathf.Cos(rad));
                LineTo(a.x,a.y,b.x,b.y,i<=fraction*32+.5f?color:Hairline,6);
                a=b;
            }
        }

        void Progress(int steps,int current)
        {
            for(int i=0;i<steps;i++)
                LineTo(5+72f*i/steps,72,1+72f*(i+1)/steps,72,i<current ? Safe:Hairline,5);
        }

        internal void Read(TreatmentManager tool, TreatmentSkill s)
        {
            count=0;
            var color=s.InZone?Safe:Mint;
            float p=s.Progress;
            caption=s.InZone?"In band":"Adjust";
            switch(s.Action)
            {
                case "backblows":
                case "thrusts":
                    // One motion at a time. No rhythm or target count is disclosed.
                    float sign=s.Action=="backblows"?1:-1;
                    for(int i=0;i<3;i++)
                    {
                        float y=40+sign*(i*18-27+12*p);
                        var lit=i<=p*3?color:Hairline;
                        LineTo(16,y,40,y+14*sign,lit,6);
                        LineTo(40,y+14*sign,64,y,lit,6);
                    }
                    caption=p>=.999f?"Release":s.InZone?"Aligned":"Aim";
                    break;
                case "pressure":
                    LineTo(4,19,76,19,Hairline,2);
                    LineTo(4,58,76,58,Hairline,2);
                    var trace=s.ContactTrace;
                    for(int i=1;i<trace.Length;i++)
                        LineTo(5+3*(i-1),58-39*trace[i-1],5+3*i,58-39*trace[i],color,3.5f);
                    LineTo(5,70,75,70,Hairline);
                    LineTo(5,70,5+70*p,70,color);
                    caption=tool.PressureTransferred?"Supported":tool.DirectPressure?"Steady":"Contact";
                    break;
                case "tourniquet":
                    Arc(p,color);
                    float a=s.Value*Mathf.PI;
                    float x=Mathf.Cos(a)*21,y1=Mathf.Sin(a)*21;
                    LineTo(40-x,40-y1,40+x,40+y1,Paper,7);
                    break;
                case "preserve":
                    int k=tool.PackedSteps;
                    LineTo(10,27,10,58,Mint);LineTo(10,58,70,58,Mint);LineTo(70,58,70,27,Mint);
                    LineTo(8,25,71,k==5?25:7,Paper);
                    LineTo(22,41,58,41,k>=3?Safe:Hairline,17);
                    Progress(5,k);
                    caption=k+" / 5 packed";
                    break;
                case "shelter":
                case "protect":
                    float span=tool.Layers==0 ? Mathf.Lerp(7,31,p) : 31;
                    for(int i=0;i<3;i++)
                    {
                        float y=17+14*i;
                        var ink=tool.Layers>i?Safe:Hairline;
                        LineTo(40-span,y,40,y+11,ink,5);
                        LineTo(40,y+11,40+span,y,ink,5);
                    }
                    Progress(4,tool.Layers);
                    caption=tool.Layers switch {0=>"Unfold",1=>"Place",2=>"Separate",3=>"Cover",_=>"Covered"};
                    break;
                default:
                    Arc(p,color);
                    break;
            }
        }
    }

    internal sealed class TechniqueGraphic : MaskableGraphic
    {
        internal readonly TechniquePath path=new TechniquePath();
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for(int i=0;i<path.count;i++)
            {
                var m=path.marks[i];
                Vector2 v=(m.b-m.a).normalized*(m.size*.5f);
                var w=new Vector2(-v.y,v.x);
                int at=mesh.currentVertCount;
                Add(mesh,m.a-v-w,m.ink); Add(mesh,m.a-v+w,m.ink);
                Add(mesh,m.b+v+w,m.ink); Add(mesh,m.b+v-w,m.ink);
                mesh.AddTriangle(at,at+1,at+2);mesh.AddTriangle(at,at+2,at+3);
            }
        }
        static void Add(VertexHelper mesh,Vector2 p, Color c) =>
            mesh.AddVert(new Vector3(p.x,-p.y,0),c,Vector2.zero);
    }
}
