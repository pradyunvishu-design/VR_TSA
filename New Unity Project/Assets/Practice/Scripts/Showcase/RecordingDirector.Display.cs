using System.Globalization;
using UnityEngine;
using static First180.Practice.RecordingReadout;

namespace First180.Practice
{
    internal sealed partial class RecordingDirector
    {
        static readonly Color Night=new(.022f,.063f,.084f,1);
        static readonly Color Plate=new(.022f,.066f,.089f,.955f);
        static readonly Color Strip=new(.063f,.139f,.164f);
        static readonly Color Paper=new(.943f,.975f,.980f);
        static readonly Color Light=new(.69f,.81f,.84f);
        static readonly Color Mint=new(.42f,.96f,.84f);
        static readonly Color Honey=new(1f,.76f,.41f);
        const float Width=1600,Height=900;
        GUIStyle type;
        readonly GUIContent text=new();
        Texture2D mark;

        static void Box(float x,float y,float w,float h,Color ink)
        {
            if (w<=0 || h<=0) return;
            GUI.color=ink;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Line(string copy,float x,float y,float w,float h,int size,Color tint,bool bold=false,
            TextAnchor align=TextAnchor.MiddleLeft)
        {
            if (string.IsNullOrWhiteSpace(copy)) return;
            text.text=copy;
            type.normal.textColor=tint;
            type.alignment=align;
            type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            type.fontSize=size;
            while (type.fontSize>17 && type.CalcHeight(text,w)>h) type.fontSize--;
            GUI.Label(new Rect(x,y,w,h),text,type);
        }

        void Brand(float x,float y)
        {
            if (mark) GUI.DrawTexture(new Rect(x,y,162,45),mark,ScaleMode.ScaleToFit);
            else Line("PULSE",x,y,162,45,32,Mint,true);
        }

        void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint || !started || !session || !run.Started ||
                !Flat(Camera.main) || Screen.width<1 || Screen.height<1) return;
            // The read-only assessment board has its own calibrated lens.
            if (!leaving && !session.loading && view!=null && run.Part.kind==RecordingKind.Results) return;
            if (type==null)
            {
                type=new GUIStyle(GUI.skin.label) { wordWrap=true,richText=false,clipping=TextClipping.Clip };
                type.padding=new RectOffset();
                mark=Resources.Load<Texture2D>("PulseWordmark");
            }
            var matrix=GUI.matrix;
            var colour=GUI.color;
            int depth=GUI.depth;
            float scale=Mathf.Min(Screen.width/Width,Screen.height/Height);
            float left=(Screen.width-Width*scale)*.5f;
            float top=(Screen.height-Height*scale)*.5f;
            try
            {
                GUI.color=Color.white;
                GUI.depth=-12;
                GUI.matrix=Matrix4x4.TRS(new Vector3(left,top),Quaternion.identity,new Vector3(scale,scale,1));
                if (leaving || session.loading || view==null)
                {
                    Box(-left/scale,-top/scale,Screen.width/scale,Screen.height/scale,Night);
                    Intermission();
                    return;
                }
                if (timeline.CountIn) { Countdown(timeline.Count);return; }
                if (run.Part.kind==RecordingKind.Coach && run.Recorded)
                {
                    Box(-left/scale,-top/scale,Screen.width/scale,Screen.height/scale,Night);
                    Review();
                    return;
                }
                Header();
                if (run.Part.kind==RecordingKind.Prepare) Preparation();
                else if (run.Part.kind==RecordingKind.Gallery || run.Part.OnlyView) Place();
                else Interaction();
            }
            finally { GUI.matrix=matrix;GUI.depth=depth;GUI.color=colour; }
        }

        void Intermission()
        {
            Brand(718,351);
            string title=leaving ? "Returning to the gallery" : Stage(run.Part);
            string line=leaving ? completed?
                string.Format(CultureInfo.InvariantCulture,"Automated run   /   {0:0.00} seconds   /   No credit",timeline.Elapsed) :
                reason : Phase(run.Part.kind)+"   /   AUTOMATED REHEARSAL";
            if (NeedsRetry)
            {
                title="Gallery unavailable";
                line="Press Return to retry. Scores remain protected.";
            }
            Line(title,200,416,1200,68,48,Paper,true,TextAnchor.MiddleCenter);
            Line(line,200,499,1200,65,23,Light,false,TextAnchor.UpperCenter);
        }

        void Countdown(int count)
        {
            Box(505,276,590,348,Plate);
            Box(505,276,590,4,Mint);
            Line("READY FOR DESKTOP CAPTURE",530,308,540,44,22,Mint,true,TextAnchor.MiddleCenter);
            Line(count.ToString(),530,354,540,158,129,Paper,true,TextAnchor.MiddleCenter);
            Line("Start your recorder now. Esc cancels.",530,530,540,56,23,Paper,false,TextAnchor.MiddleCenter);
        }

        void Header()
        {
            Box(32,28,590,77,Plate);
            Brand(48,44);
            Box(228,44,1,44,Strip);
            Line(Phase(run.Part.kind),248,39,354,29,22,Paper,true);
            Line("AUTOMATED REHEARSAL",248,69,354,25,19,Mint,true);
            if (!timeline.Running) return;
            Box(1368,28,201,77,Plate);
            Line(Stamp(timeline.Elapsed)+" / 02:30",1374,35,188,56,23,Paper,true,TextAnchor.MiddleCenter);
            Box(1368,101,201*Mathf.Clamp01((float)(timeline.Elapsed/RecordingRun.Seconds)),4,
                timeline.Drift>.02?Honey:Mint);
        }

        void Preparation()
        {
            Box(32,693,824,174,Plate);
            Line("CASE "+(run.Index+1)+" OF 4     /     "+Stage(run.Part),57,704,765,41,23,Mint,true);
            Line("Preparing real assessment results",57,749,780,53,32,Paper,true);
            Line("The timed section starts at the gallery. Esc cancels. No credit.",57,810,780,38,22,Light);
            for(int i=0;i<4;i++) Box(32+i*208,863,200,4,i<run.Index ? Mint : i==run.Index ? Honey : Strip);
        }

        void Place()
        {
            if (run.Part.kind==RecordingKind.Gallery && timeline.Local>=4.75) return;
            Box(32,736,666,131,Plate);
            Box(32,736,5,131,Mint);
            bool home=run.Part.kind==RecordingKind.Gallery;
            Line(home?"EMERGENCY RESPONSE SIMULATOR":"LOCATION   /   0"+(1+run.Part.place),
                62,750,600,38,21,Mint,true);
            Line(Stage(run.Part),62,789,600,60,37,Paper,true);
        }

        void Interaction()
        {
            if (!room || !room.Talk) return;
            var talk=room.Talk;
            if (run.Recorded)
            {
                Box(958,738,610,129,Plate);
                var report=room.result;
                Line("HANDOVER   /   CASE RECORDED",980,754,562,33,19,Mint,true);
                Line(report.patientStabilized?"Patient stabilized":report.ending,980,792,562,54,30,Paper,true);
                return;
            }
            string title="",message="";
            if (talk.dial.Open || talk.WaitingForCall)
            {
                bool location=talk.dial.Page==PracticeDial.Mode.ShareLocation;
                title="SIMULATED PHONE";
                message=talk.WaitingForCall ? "Connecting…" :
                    location ? talk.dial.Display+"    /    "+Stage(run.Part) :
                    talk.dial.Display.Length>0 ? talk.dial.Display : "Keypad";
            }
            else if (talk.ShowingCaption)
            {
                title=talk.Speaker;
                message=talk.Caption;
            }
            else talk.Subtitle(out title,out message);
            if (!string.IsNullOrEmpty(message))
            {
                Box(880,126,688,147,Plate);
                Box(880,126,4,147,Mint);
                Line(title,906,137,640,32,20,Mint,true);
                Line(message,906,171,640,90,26,Paper);
            }
            if (!room.EmergencyActive || responder==null || responder.Inputs==0) return;
            var visit=room.encounter;
            int who=visit.SelectedPatient;
            var bar=Decision(responder.Latest,visit,(uint)who<room.patientLabels.Length ?
                room.patientLabels[who]:"",who>=0 && talk.HasConsent(who));
            if (string.IsNullOrEmpty(bar)) return;
            // Keep the lower centre clear when the prop or responder glove
            // is in the foreground. A diagnosis needs the longer readout.
            bool hands=responder.Latest.action is TakeAction.Take or TakeAction.ContactFrame;
            float x=hands ? 1120 : 883;
            Box(x,771,1568-x,92,Plate);
            Line("RESPONDER",x+23,781,1510-x,28,18,Light,true);
            Line(bar,x+23,811,1517-x,41,25,Paper,true);
        }
    }
}
