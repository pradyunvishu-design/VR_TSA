using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        // One set of strokes serves desktop and world-space UI. The left frame
        // comes from ROOK's existing lesson pack. Changes are driven by the
        // learner's input, never by wall time or an artificial target tempo.
        TechniqueGraphic motionStrip;
        RawImage motionSample;
        readonly TechniquePath repeatPath=new TechniquePath();
        bool MotionFrame(out Texture2D atlas,out Rect uv) =>
            RookLessons.TryFrame(repeat.Clip,repeat.Frame,out atlas,out uv);

        internal void DrawMotion(float x,float y)
        {
            if (!Rehearsing || Event.current.type!=EventType.Repaint) return;
            Fill(new Rect(x,y,640,150),Rail);
            if (MotionFrame(out var atlas,out var uv))
                GUI.DrawTextureWithTexCoords(new Rect(x+12,y+7,173,136),atlas,uv);
            Diagram(repeatPath);
            for(int i=0;i<repeatPath.count;i++)
            {
                var m=repeatPath.marks[i];
                Stroke(x+m.a.x,y+m.a.y,m.b.x-m.a.x,m.b.y-m.a.y,m.ink,m.size);
            }
        }

        internal void DrawMotion(PulseSurface surface,float x,float y)
        {
            if (!Rehearsing || surface==null) return;
            if (motionStrip && motionStrip.transform.parent==surface.root) { UpdateMotionPanel(); return; }
            surface.Strip("Technique replay",x,y,640,150,Rail);
            motionSample=surface.Picture("ROOK demonstration",x+12,y+7,173,136,null);
            var node=new GameObject("Practice motion",typeof(RectTransform),typeof(CanvasRenderer));
            node.layer=surface.root.gameObject.layer;
            var r=(RectTransform)node.transform;
            r.SetParent(surface.root,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);
            r.sizeDelta=new Vector2(640,150);
            motionStrip=node.AddComponent<TechniqueGraphic>();
            motionStrip.raycastTarget=false;
            UpdateMotionPanel();
        }

        void UpdateMotionPanel()
        {
            if (!motionStrip || !motionSample || !Rehearsing) return;
            bool visible=MotionFrame(out var atlas,out var uv);
            motionSample.enabled=visible;
            if (visible)
            {
                motionSample.texture=atlas;
                motionSample.uvRect=uv;
            }
            Diagram(motionStrip.path);
            motionStrip.SetVerticesDirty();
        }

        void Diagram(TechniquePath path)
        {
            path.count=0;
            void Mark(float x,float y,float u,float v,Color color,float size=5)
            {
                if (Mathf.Abs(u-x)+Mathf.Abs(v-y)<.01f) return;
                path.marks[path.count++]=new TechniquePath.Mark
                    { a=new Vector2(x,y),b=new Vector2(u,v),ink=color,size=size };
            }

            float p=repeat.Motion;
            float done=repeat.Progress;
            Color live=repeat.Complete ? Mint : Paper;
            Mark(200,14,200,136,Hairline,2);
            switch (repeat.Action)
            {
                case "epinephrine":
                    bool capped=repeat.Clip=="epinephrine";
                    float tip=478+(capped ? 0 : 23);
                    Mark(tip-158,72,tip,72,Paper,29);
                    Mark(tip-122,72,tip-42,72,Hairline,13);
                    Mark(tip-122,72,tip-122+80*p,72,Mint,9);
                    Mark(tip+14,72,tip+35,72,Brass,28);
                    if (capped)
                    {
                        float cap=tip-185-44*p;
                        Mark(cap,72,cap+5,72,new Color32(109,177,241,255),32);
                        Mark(cap-27,60,cap-40,72,Mint);
                        Mark(cap-27,84,cap-40,72,Mint);
                    }
                    else Mark(554,30,554,114,Mint,8);
                    break;
                case "backblows":
                case "thrusts":
                    bool up=repeat.Action=="thrusts";
                    for(int i=0;i<4;i++)
                    {
                        float x=306+i*70, y=up ? 100-i*17 : 73;
                        Color tint=i<=3*p ? Mint : Hairline;
                        Mark(x-14,y-19,x+7,y,tint,9);
                        Mark(x-14,y+19,x+7,y,tint,9);
                    }
                    Mark(560,27,560,115,live,8);
                    break;
                case "pressure":
                    Mark(272,104,552,104,Hairline,8);
                    Mark(340,91,484,91,Paper,15);
                    float gap=33+36*Mathf.Min(1,p*3);
                    Mark(360,gap,464,gap,Mint,12);
                    for(int i=0;i<3;i++)
                    {
                        float x=378+i*34;
                        Mark(x,gap-17,x,gap-31,live,3);
                    }
                    break;
                case "tourniquet":
                    Mark(271,72,550,72,Hairline,25);
                    Mark(306,72,520,72,Deep,9);
                    Mark(496,46,496,98,Brass,7);
                    float angle=done*Mathf.PI*2;
                    float dx=53*Mathf.Cos(angle), dy=53*Mathf.Sin(angle);
                    Mark(411-dx,72-dy,411+dx,72+dy,live,11);
                    Mark(410,72,412,72,Mint,17);
                    break;
                case "preserve":
                    Mark(317,57,317,112,Mint,7);
                    Mark(317,112,507,112,Mint,7);
                    Mark(507,57,507,112,Mint,7);
                    Mark(315,48,509,done<.32f||repeat.Complete ? 48 : 14,live,7);
                    float package=done>.62f ? 83 : 74;
                    Mark(353,package,471,package,done>.62f ? Paper : Hairline,23);
                    break;
                default:
                    for(int i=0;i<3;i++)
                    {
                        float span=65+58*done-i*18;
                        float y=34+i*27;
                        var color=done*3>=i ? Mint : Hairline;
                        Mark(412-span,y,412,y+22,color,8);
                        Mark(412,y+22,412+span,y,color,8);
                    }
                    break;
            }
            Mark(252,137,572,137,Hairline,3);
            Mark(252,137,252+320*done,137,Mint,4);
        }
    }
}
