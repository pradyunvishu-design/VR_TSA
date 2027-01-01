using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        internal FocusedCare focusCare;
        internal bool WorkspaceOpen => focusCare && focusCare.Active;
        bool suppliesFolded;

        float DrawSupplyTray()
        {
            if (!focusCare || !focusCare.Ready || Suspended || !CaseOpen) return 260;
            if (!WorkspaceOpen)
            {
                if (Button(28,260,430,45,"Focus on care",true,Face.Centre)) focusCare.Enter();
                return 313;
            }
            bool expanded=!suppliesFolded;
            Panel(new Rect(28,260,430,expanded?164:56));
            if(Button(37,269,248,38,expanded?"−    "+focusCare.Status:"+    Equipment",true,Face.Row))
                suppliesFolded=!suppliesFolded;
            if(Button(292,269,156,38,"Back to room",true,Face.Centre)) focusCare.StepBack();
            if (!expanded) return 325;
            for (int i=0;i<FocusedCare.SlotCount;i++)
            {
                float x=38+138*(i%3), y=316+50*(i/3);
                if (!Button(x,y,133,44,focusCare.Label(i),focusCare.CanTake(i),Face.Centre)) continue;
                if(Camera.main && !PracticeInput.Held(KeyCode.F) && !PracticeInput.Held(KeyCode.R))
                    focusCare.Take(i,Camera.main.transform);
                break;
            }
            return 433;
        }

        // The skill summary is written after the case outcome has been finalized.
        // It has no route to change treatment, unlock training or mark an action.
        partial void RecordTechnique(CaseResult outcome)
        {
            if (!TryGetComponent<TreatmentManager>(out var care) || session.Presenting) return;
            var skill=care.Skill;
            if (!skill.HasScore) return;
            outcome.precision=skill.Percent;
            outcome.skillStars=skill.Stars;
            outcome.cleanStreak=skill.BestStreak;
            outcome.controlMethod=skill.ControlMethod;
            string key="Pulse.Technique.v1."+outcome.scenario+"."+outcome.controlMethod+(Assessment?".exam":".training");
            int best=session.testMode ? -1 : PlayerPrefs.GetInt(key,-1);
            if (outcome.completed && !outcome.escalated && !outcome.timedOut && outcome.precision>best)
            {
                best=outcome.precision;
                if(!session.testMode)
                {
                    PlayerPrefs.SetInt(key,best);
                    PlayerPrefs.Save();
                }
            }
            outcome.skillBest=best;
        }

        static readonly Color InBand=new Color32(123,232,173,255);
        static readonly Color BandInk=new Color32(35,93,77,255);
        static void Star(float x,float y,float scale,Color color)
        {
            Vector2 a=new Vector2(0,-scale);
            for(int i=1;i<=10;i++)
            {
                float r=(i%2==0?1f:.47f)*scale;
                float angle=i*Mathf.PI/5f;
                Vector2 b=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*r;
                Stroke(x+a.x,y+a.y,b.x-a.x,b.y-a.y,color,2.5f);
                a=b;
            }
        }

        void DrawTechniqueResult(float y)
        {
            Round(new Rect(456,y,688,80),night,10);
            Label(473,y+9,210,28,result.completed?"Precision":"Partial precision",panelCaption);
            Label(473,y+37,102,33,result.precision+"%",titleStyle);
            if(result.completed)
                for(int i=0;i<3;i++) Star(578+33*i,y+52,13,i<result.skillStars?Brass:Hairline);
            Label(702,y+10,215,28,"Longest streak",smallStyle);
            Label(702,y+38,215,32,result.cleanStreak.ToString(),textStyle);
            Label(920,y+10,217,28,result.controlMethod+" best",smallStyle);
            Label(920,y+38,210,32,result.skillBest<0?"—":result.skillBest+"%",textStyle);
        }

        readonly TechniquePath techniquePath=new TechniquePath();

        void DrawTechnique()
        {
            if(!CaseOpen || SelectingPatient || SelectingCondition || Suspended || Talk && Talk.OwnsInput ||
                !TryGetComponent<TreatmentManager>(out var care)) return;
            var skill=care.Skill;
            if (!skill.Active || Event.current.type!=EventType.Repaint) return;
            // The passive gauge does not own the mouse. Keep it clear of the
            // central reticle, ROOK card and right-side decision controls.
            bool guided=!Assessment;
            float x=guided ? 777 : 634, y=HudHeight-205;
            float rail=x+(guided?115:20);
            const float width=221;
            PaintPanel(new Rect(x,y,guided?355:261,114));
            if (guided)
            {
                techniquePath.Read(care,skill);
                for(int i=0;i<techniquePath.count;i++)
                {
                    var m=techniquePath.marks[i];
                    Stroke(x+16+m.a.x,y+16+m.a.y,m.b.x-m.a.x,m.b.y-m.a.y,m.ink,m.size);
                }
                if(skill.Action=="epinephrine")
                    Label(x+19,y+36,74,40,Mathf.RoundToInt(skill.Progress*100)+"%",valueStyle);
            }
            Label(rail,y+9,169,29,skill.Label,panelCaption);
            Label(rail+164,y+9,57,28,Mathf.RoundToInt(skill.Value*100).ToString(),hintStyle);
            Round(new Rect(rail,y+51,width,12),Hairline,5);
            if(guided)
            {
                float start=rail+skill.TargetMin*width;
                Round(new Rect(start,y+47,width*(skill.TargetMax-skill.TargetMin),20),BandInk,4);
                Round(new Rect(start,y+46,3,22),InBand,1);
                Round(new Rect(rail+width-3,y+46,3,22),InBand,1);
            }
            float px=rail+width*Mathf.Clamp01(skill.Value);
            Round(new Rect(px-3,y+40,6,33),Paper,3);
            Label(rail,y+76,width,28,guided?techniquePath.caption+"     ·     Streak  "+skill.Streak:"Input    /    0 – 100",smallStyle);
        }
    }
}
