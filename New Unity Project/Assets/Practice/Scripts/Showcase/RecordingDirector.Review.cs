using System.Globalization;
using UnityEngine;

namespace First180.Practice
{
    internal sealed partial class RecordingDirector
    {
        void Review()
        {
            Header();
            var result=run.Coaching;
            if (result==null) return;
            var evt=review.Display;
            int index=review.Current;
            var colour=evt==null || evt.correct ? Mint : Honey;
            bool available=index>=0 && stills[index] && stills[index].IsCreated();
            Line("Switchback Coffee",43,133,910,63,44,Paper,true);
            Line("TRAINING REVIEW     /     NO LEARNER CREDIT",46,202,916,37,19,Light,true);
            Box(43,276,968,550,Strip);
            if (available)
            {
                GUI.DrawTexture(new Rect(46,279,962,544),stills[index],ScaleMode.ScaleToFit);
                Line("GAME VIEW    /    THIS ATTEMPT",45,833,890,32,17,Light,true);
            }
            else
            {
                Line("ATTEMPT LOG",83,308,840,40,23,Light,true);
                float y=388;
                foreach (var entry in result.events)
                {
                    if (RecordingReview.Slot(entry)<0 || y>745) continue;
                    bool selected=ReferenceEquals(entry,evt);
                    Line(entry.seconds.ToString("0.0",CultureInfo.InvariantCulture)+" s",85,y,118,55,24,
                        selected?colour:Light,true);
                    Line(entry.detail,212,y,748,65,25,selected?Paper:Light,selected);
                    y+=89;
                }
                if (y==388) Line(result.ending,85,y,797,210,36,Paper,true);
            }
            Box(1054,277,503,5,colour);
            string step=evt==null ? "CASE RECORDED" : "MOMENT    "+(review.Index+1)+"  /  "+review.Count+
                "      •      "+evt.seconds.ToString("0.0",CultureInfo.InvariantCulture)+" s";
            Line(step,1055,302,498,39,21,colour,true);
            Line(RecordingReadout.Moment(index),1054,352,501,78,39,Paper,true);
            Line(evt?.detail??result.nextPractice,1055,453,496,153,29,Paper,false,TextAnchor.UpperLeft);
            Box(1054,635,503,2,Strip);
            Line("ATTEMPT",1054,661,240,36,19,Light,true);
            Line("MISTAKES",1308,661,244,36,19,Light,true);
            Line(result.score+"%",1054,702,235,76,62,Mint,true);
            Line(result.mistakes.ToString(),1308,702,239,76,62,Paper,true);
            Line(result.completed && result.patientStabilized ? "Patient stabilized" : result.ending,
                1054,789,505,60,23,Light);
        }
    }
}
