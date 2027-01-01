using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        internal FocusedCare focusCare;
        internal bool WorkspaceOpen => focusCare && focusCare.Active;
        float nextScroll;

        float DrawSupplyTray()
        {
            if (!focusCare || !focusCare.Ready || Suspended || !CaseOpen || Talk && Talk.OwnsInput) return 260;
            if (!WorkspaceOpen)
            {
                if (Button(28,260,430,45,"Focus on care",true,Face.Centre)) focusCare.Enter();
                return 313;
            }
            var e = Event.current;
            bool free = focusCare.HasSupplies && !PracticeInput.Held(KeyCode.F) && !PracticeInput.Held(KeyCode.R);
            if (free && e.type == EventType.ScrollWheel && Mathf.Abs(e.delta.y) > .001f)
            {
                if (Time.unscaledTime >= nextScroll)
                {
                    focusCare.Browse(e.delta.y > 0 ? 1 : -1);
                    nextScroll = Time.unscaledTime + .085f;
                }
                e.Use();
            }
            bool open = focusCare.Browsing;
            Panel(new Rect(28,260,430,open ? 238 : 58));
            if (focusCare.HasSupplies)
            {
                Label(46,272,170,33,"Equipment",textStyle);
                if (Button(226,268,93,42,open ? "Close" : "Open",true,Face.Centre))
                    focusCare.Fold(open);
            }
            else Label(46,273,267,32,focusCare.Status,smallStyle);
            if (Button(326,268,122,42,"Step back",true,Face.Centre)) focusCare.StepBack();
            if (!open) return 326;
            Fill(new Rect(46,318,394,1),Line);

            int centre = focusCare.DisplaySlot(0);
            bool multiple=focusCare.DisplaySlot(1)>=0;
            bool pair=focusCare.DisplaySlot(-1)<0 && multiple;
            int direction = 0;
            bool take = free && e.type==EventType.KeyDown && e.keyCode==KeyCode.Return;
            if (take) e.Use();
            for (int offset=-1; offset<=1; offset++)
            {
                int slot=focusCare.DisplaySlot(offset);
                if (slot<0) continue;
                bool main=offset==0;
                float w=main?152:113, h=138;
                float x=pair?154+offset*178:243+offset*138, y=324;
                var rect=new Rect(x-w*.5f,y,w,h);
                if (Button(rect.x,rect.y,w,h,"",free,Face.Quiet))
                {
                    if (main) take=true;
                    else direction=offset;
                }
                if (main) Round(new Rect(x-32,y+h-3,64,3),new Color32(140,218,199,255),1.5f);
                float size=main ? 94+12*focusCare.Reveal : 82;
                var image=focusCare.Preview(slot);
                if (image) GUI.DrawTexture(new Rect(x-size*.5f,y+51-size*.5f,size,size),image);
                Label(rect.x,y+h-39,w,31,focusCare.Label(slot),main?centreButton:hintStyle);
            }
            string takeHint=CursorLocked ? "Enter to pick up" : "Click to pick up";
            Label(39,465,408,27,multiple ? "Scroll to browse    ·    "+takeHint : takeHint,hintStyle);
            if (direction!=0) focusCare.Browse(direction);
            else if (take && Camera.main) focusCare.Choose(centre,Camera.main.transform);
            return 506;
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
