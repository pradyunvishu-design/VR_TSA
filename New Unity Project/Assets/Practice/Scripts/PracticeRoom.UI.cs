using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        GUIStyle titleStyle, textStyle, smallStyle, buttonStyle, statStyle;
        readonly List<Rect> drawnPanels = new List<Rect>(8);
        GUIStyle hintStyle, panelCaption;
        Texture2D pulseWordmark;
        static float HudScale => Mathf.Max(.01f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
        static float HudLeft => (Screen.width - 1600f * HudScale) * .5f;
        static float HudHeight => Screen.height / HudScale;
        readonly Color ink=PulseSurface.Ink;
        readonly Color plate=PulseSurface.Deep;
        readonly Color accent=PulseSurface.Mint;
        bool showingReassessment, choosingHands;
        PracticePlayer desktopPlayer;
        void Styles()
        {
            if(titleStyle!=null) return;
            pulseWordmark=Resources.Load<Texture2D>("PulseWordmark");
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=true};titleStyle.normal.textColor=Color.white;
            textStyle=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true};textStyle.normal.textColor=PulseSurface.Paper;
            smallStyle=new GUIStyle(textStyle){fontSize=17};smallStyle.normal.textColor=PulseSurface.Dim;
            panelCaption=new GUIStyle(smallStyle){fontStyle=FontStyle.Bold,wordWrap=false};
            panelCaption.normal.textColor=accent;
            hintStyle=new GUIStyle(smallStyle){alignment=TextAnchor.MiddleCenter, wordWrap=false};
            statStyle=new GUIStyle(titleStyle){fontSize=42};statStyle.normal.textColor=accent;
            StyleControls();
        }
        GUIStyle centreButton, actionButton, tabStyle, valueStyle;
        bool overControl;
        static readonly Color night=PulseSurface.Rail;

        void StyleControls()
        {
            buttonStyle=new GUIStyle(textStyle){alignment=TextAnchor.MiddleLeft,padding=new RectOffset(14,12,1,1)};
            buttonStyle.hover.textColor=buttonStyle.active.textColor=buttonStyle.focused.textColor=Color.white;
            centreButton=new GUIStyle(buttonStyle){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(4,4,1,1)};
            tabStyle=new GUIStyle(buttonStyle){padding=new RectOffset(52,6,1,1)};
            valueStyle=new GUIStyle(centreButton){fontStyle=FontStyle.Bold};
            valueStyle.normal.textColor=PulseSurface.Paper;
            actionButton=new GUIStyle(valueStyle);
            actionButton.normal.textColor=actionButton.hover.textColor=actionButton.active.textColor=actionButton.focused.textColor=night;
        }

        // All drawing coordinates are in the same 1600 x 900 space as the input tests.
        static void Round(Rect box,Color tint,float radius=9f,float stroke=0f)
        {
            if (Event.current.type!=EventType.Repaint) return;
            GUI.DrawTexture(box,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,stroke,radius);
        }
        static void Disc(float x,float y,float r,Color tint,float stroke=0)
            => Round(new Rect(x-r,y-r,2*r,2*r),tint,r,stroke);

        static void Stroke(float x,float y,float dx,float dy,Color tint,float weight=2)
        {
            if (Event.current.type!=EventType.Repaint) return;
            var prior=GUI.matrix;
            try
            {
                // Compose in HUD space before scaling to Retina or ultrawide pixels.
                GUI.matrix=prior*Matrix4x4.TRS(new Vector3(x,y,0),
                    Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg),Vector3.one);
                Round(new Rect(-weight*.5f,-weight*.5f,Mathf.Sqrt(dx*dx+dy*dy)+weight,weight),tint,weight*.5f);
            }
            finally { GUI.matrix=prior; }
        }

        static void Symbol(int kind,float x,float y,Color c)
        {
            void L(float a,float b,float u,float v)=>Stroke(x+a,y+b,u-a,v-b,c);
            switch(kind)
            {
                case 0: // Four directions
                    L(0,-11,0,11);L(-11,0,11,0);
                    for (int i=-1;i<=1;i+=2)
                    {
                        L(-3,i*8,0,i*11);L(0,i*11,3,i*8);
                        L(i*8,-3,i*11,0);L(i*11,0,i*8,3);
                    }
                    break;
                case 1: // Access
                    Disc(x,y-9,3,c);L(-10,-3,0,-1);L(0,-1,10,-3);L(0,-1,0,4);
                    L(0,4,-6,11);L(0,4,6,11);break;
                case 2: // Sound
                    for(int k=-2;k<=2;k++){float h=k==0?11:Mathf.Abs(k)==1?6:3;L(k*5,-h,k*5,h);}
                    break;
                case 3: L(-6,-6,6,6);L(-6,6,6,-6);break;
                case 4: case 5:
                    float side=kind==4?-1:1;
                    L(-side*3,-6,side*3,0);L(side*3,0,-side*3,6);break;
                case 6: L(-7,0,-2,5);L(-2,5,8,-6);break;
            }
        }

        void PaintPanel(Rect r)
        {
            bool band=r.width>=1599;
            if(band){ Fill(r,night);return; }
            float radius=Mathf.Min(26f,Mathf.Min(r.width,r.height)*.32f);
            Round(r,ink,radius);
            Round(r,PulseSurface.Hairline,radius,1.25f);
        }

        enum Face { Row, Centre, Action, Tab, Quiet, Danger }
        GUIStyle PaintButton(float x,float y,float w,float h,Face role,int glyph)
        {
            var box=new Rect(x,y,w,h);
            bool selectable=GUI.enabled;
            bool hot=selectable && !CursorLocked && box.Contains(Event.current.mousePosition);
            if (Event.current.type==EventType.Repaint)
            {
                drawnPanels.Add(box);
                overControl|=hot;
                bool down=hot && PracticeInput.MouseHeld(0);
                var color=role==Face.Action?accent:role==Face.Danger?new Color(.42f,.22f,.19f):
                    role==Face.Quiet || role==Face.Tab?Color.clear:PulseSurface.Sea;
                if(!selectable) color=PulseSurface.Deep;
                else if(hot) color=role==Face.Action?Color.Lerp(accent,PulseSurface.Paper,down?.8f:.4f):
                    Color.Lerp(color==Color.clear?ink:color,accent,down?.32f:.14f);
                bool circular=glyph>=0 && role==Face.Centre;
                float radius=circular?h*.5f:Mathf.Min(16f,h*.30f);
                Round(box,color,radius);
                if (hot)
                {
                    float mark=Mathf.Min(48f,w*(circular?.25f:.42f));
                    Round(new Rect(x+(w-mark)*.5f,y+h-(circular?7:5),mark,3),role==Face.Action?night:accent,1.5f);
                }
                if (glyph>=0) Symbol(glyph,role==Face.Tab?x+26:x+w*.5f,y+h*.5f,hot?accent:PulseSurface.Paper);
            }
            return role==Face.Action && selectable?actionButton:role==Face.Tab?tabStyle:
                role==Face.Row?buttonStyle:centreButton;
        }
        bool CursorLocked=>desktopPlayer && desktopPlayer.MouseLookActive && !Paused && result==null && !session.dashboard;
        void Pointer()
        {
            if (!overControl || CursorLocked || !Application.isFocused) return;
            var p=Event.current.mousePosition;
            float size=PracticeInput.MouseHeld(0)?6:9;
            Disc(p.x,p.y,size+1,night,3);
            Disc(p.x,p.y,size,accent,2);
        }

        static void Fill(Rect rect,Color color)
        {
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=old;
        }
        void Panel(Rect rect)
        {
            if (Event.current.type==EventType.Repaint) drawnPanels.Add(rect);
            PaintPanel(rect);
        }
        void Sheet(float x,float y,float w,float h) => Panel(new Rect(x,y,w,h));
        void Label(float x,float y,float w,float h,string text,GUIStyle style=null) { GUI.Label(new Rect(x,y,w,h),text,style??textStyle); }
        bool Button(float x,float y,float w,float h,string text,bool available=true,Face role=Face.Row,int glyph=-1)
        {
            bool previous=GUI.enabled;
            try
            {
                GUI.enabled=previous && available;
                var style=PaintButton(x,y,w,h,role,glyph);
                bool pressed=GUI.Button(new Rect(x,y,w,h),text,style);
                if (!pressed || !GUI.enabled || CursorLocked) return false;
                if (audioSystem) audioSystem.SelectSound();
                return true;
            }
            finally { GUI.enabled=previous; }
        }
        void OnGUI()
        {
            if(session==null || session.Presenting || VRInteractionManager.Active || RhythmDrill.BlockInput) return;
            if(session.dashboard && TryGetComponent<SpatialPanel>(out var world) && world.DesktopReport) return;
            Styles();
            if(Event.current.type==EventType.Repaint) { drawnPanels.Clear();overControl=false; }
            var previous=GUI.matrix;
            try
            {
                GUI.matrix=Matrix4x4.TRS(new Vector3(HudLeft,0,0),Quaternion.identity,new Vector3(HudScale,HudScale,1));
                DrawDesktop();
                if(Event.current.type==EventType.Repaint) Pointer();
            }
            finally { GUI.matrix=previous; }
        }
        void DrawDesktop()
        {
            float width=Screen.width/HudScale;
            float left=(1600-width)*.5f;
            if (scenarioId<0 && GalleryVisible && !session.loading && !Paused && !session.dashboard)
            {
                DrawOpenGallery(left,width);
                return;
            }
            if (Paused && !session.loading)
            {
                Fill(new Rect(left,0,width,HudHeight),new Color(0f,.045f,.06f,.40f));
                DrawPause();
                return;
            }
            if (!session.loading && !session.dashboard && (scenarioId<0 || result!=null))
            {
                Fill(new Rect(left,0,width,HudHeight),new Color(.015f,.04f,.07f,.38f));
                if (scenarioId<0) DrawHub(); else DrawResult();
                return;
            }
            Panel(new Rect(left,0,width,74));
            GUI.DrawTexture(new Rect(28,12,180,50),pulseWordmark,ScaleMode.ScaleToFit);
            string mode=session.dashboard?"Certification results":scenarioId<0?"Training hub":
                session.certification?"Certification  ·  case "+(session.round+1)+" of 5":"Training  ·  "+Definition.title;
            Label(254,21,980,35,mode);
            if(Button(1370,15,200,44,session.muted?"Unmute":"Mute")) session.ToggleMute();

            bool modal=session.loading || session.dashboard;
            float footer=HudHeight-60;
            Panel(new Rect(left,footer,width,60));
            string look=desktopPlayer && desktopPlayer.MouseLookActive?"Tab   Free cursor":"Tab   Mouse look";
            string controls=modal?"Personal practice simulation. Times and scores are for this exercise.":
                look+"      WASD   Walk      Arrows   Walk / turn      "+
                (scenarioId<0?"Walk up or press E to enter":CanScout?"E   Inspect      C   Talk      M   Scout route      H   Ask ROOK":"E   Inspect / pick up      F   Check / use      Q   Return"+
                    (session.certification?"":"      H   Ask ROOK"))+"      Esc   Pause";
            Label(28,footer+15,1540,32,controls,smallStyle);
            if(session.loading)
            {
                Panel(new Rect(left,74,width,footer-74));
                Label(580,HudHeight*.48f,520,70,scenarioId<0?"Opening the gallery…":"Loading location…",titleStyle);
                return;
            }
            if(session.dashboard) { DrawDashboard();return; }
            {
                bool prior=GUI.enabled;
                try
                {
                    if (Talk && Talk.OwnsInput) GUI.enabled=false;
                    DrawCase();
                }
                finally { GUI.enabled=prior; }
                DrawConversation();
            }
            DrawTechnique();
            if(!modal) DrawInteractionHint();
        }
        void DrawInteractionHint()
        {
            if (Talk && Talk.ControlsOpen) return;
            float y=HudHeight*.5f;
            if(CursorLocked || !PointerOverUI(PracticeInput.Pointer))
            {
                Disc(800,y,7,night,3);
                Disc(800,y,6,accent,1.8f);
                Disc(800,y,1.65f,Color.white);
            }
            if (scenarioId>=0 && TryGetComponent<TreatmentManager>(out var care) && care.Checking && care.progress>0)
            {
                Fill(new Rect(749,y+13,102,6),new Color(.012f,.035f,.045f,.85f));
                Fill(new Rect(750,y+14,100*care.progress,4),accent);
            }
            if (!desktopPlayer) desktopPlayer=FindAnyObjectByType<PracticePlayer>();
            var aiming=scenarioId>=0 ? GetComponent<TreatmentManager>() : null;
            string area=aiming ? aiming.AimedArea : "";
            string hint=desktopPlayer ? desktopPlayer.targetLabel : "";
            // During a procedure the tool's own step controls take precedence.
            // A generic use/inspect prompt can contradict a cap, grip or release.
            if(aiming && (aiming.held || aiming.Checking))
                hint=area.Length>0 ? "Aiming at    /    "+area : "";
            if(string.IsNullOrEmpty(hint)) return;
            float w=Mathf.Min(560,hintStyle.CalcSize(new GUIContent(hint)).x+38);
            // This hint is passive. It must not swallow a click on the
            // person or block the sightline used to detect an incident.
            float top=scenarioId<0 ? HudHeight-148 : Mathf.Min(y+115,HudHeight-344);
            var rect=new Rect(800-w*.5f,top,w,38);
            PaintPanel(rect);
            GUI.Label(rect,hint,hintStyle);
        }
        void DrawHandRow(TreatmentManager care,float row=452)
        {
            bool free=care && !care.held && !care.Checking;
            if (!free) choosingHands=false;
            Label(1173,row+1,193,28,choosingHands?"Hand poses":"Equipment",panelCaption);
            if (free && Button(1373,row,182,35,choosingHands?"Back":"Hand poses")) choosingHands=!choosingHands;
            if (!choosingHands)
            {
                string state=free && CoachHands ? "Choose Hand poses to practice at the patient’s side." :
                    care?care.status:"Loading equipment...";
                Label(1173,row+37,380,73,state,smallStyle);
                return;
            }
            for (int i=0;i<TreatmentManager.HandActionCount;i++)
            {
                if (!Button(1173+194*(i%2),row+39+39*(i/2),188,35,TreatmentManager.HandLabel(i))) continue;
                var eye=Camera.main;
                if (eye && !PracticeInput.Held(KeyCode.F) && !PracticeInput.Held(KeyCode.R))
                    care.TakeHandAction(i,eye.transform);
                choosingHands=false;
                break;
            }
        }

        void DrawHub()
        {
            float y=(HudHeight-584)*.5f;
            if(shelf!=Shelf.Cases){DrawShelf(y);return;}
            Sheet(315,y,970,584);
            Round(new Rect(327,y+12,304,560),night,17);
            Label(351,y+26,254,42,session.PlayerName,titleStyle);
            Label(351,y+72,254,32,session.RankLine,panelCaption);
            int mastered=0;
            foreach(int value in session.best) if(value==100) mastered++;
            Label(351,y+122,250,58,mastered+" / 5",statStyle);
            Label(351,y+178,246,40,"Scenarios mastered",smallStyle);
            for(int i=0;i<5;i++) Round(new Rect(351+i*51,y+226,43,6),session.best[i]==100?accent:PulseSurface.Line,3);
            if(session.wing!=null)
            {
                Label(351,y+304,250,30,"Field guide   "+session.wing.Logged+" / "+FieldWingProgress.Count,panelCaption);
                if(Button(349,y+340,258,55,"Stories & records"))OpenShelf(Shelf.Visits);
                if(Button(349,y+248,258,55,"Players & ROOK"))OpenShelf(Shelf.People);
            }
            if(Button(349,y+424,258,55,"CPR practice",true,Face.Centre))
            {
                RhythmDrill.Open(this);
                return;
            }
            if(session.GalleryUnavailable)
            {
                if (Button(349,y+493,258,55,"Retry gallery")) session.BackToHub();
            }
            else if(Stations && Stations.ProgressReady && Button(349,y+493,258,55,"H    Back to gallery")) ToggleGallery();
            Label(661,y+41,563,47,"Choose a scenario",titleStyle);
            Label(661,y+88,570,42,session.GalleryUnavailable?"Gallery unavailable. Choose a case or retry.":"Your best score appears beside each case.",smallStyle);
            for(int i=0;i<5;i++)
            {
                float row=y+141+60*i;
                if(Button(661,row,585,51,ScenarioCatalog.All[i].title,true,Face.Tab)) {session.StartTraining(i);return;}
                Label(674,row+12,45,29,"0"+(i+1),panelCaption);
                Label(1162,row+7,74,37,session.best[i]+"%",hintStyle);
            }
            bool ready=session.CanCertify;
            if(Button(661,y+457,585,54,ready?"Start certification":"Certification locked",ready,Face.Action)) session.StartCertification();
            Label(664,y+526,578,41,ready?"Five cases in random order. No hints.":"Score 100% on all five cases to unlock certification.",smallStyle);
        }

        bool careDetails;
        void CompactCare()
        {
            var care=GetComponent<TreatmentManager>();
            bool exam=session.certification;
            float top=103;
            float height=exam?358:303;
            Panel(new Rect(1150,top,430,height));
            Label(1173,top+18,370,32,PatientPanelIdentity,panelCaption);
            string state=exam?"Time left   "+Mathf.CeilToInt(Mathf.Max(0,Definition.timeLimit-elapsed))+" s":
                encounter.Step+" of "+encounter.RequiredSteps+" steps complete";
            Label(1173,top+55,385,34,state);
            float ratio=exam?1-elapsed/Mathf.Max(1,Definition.timeLimit):(float)encounter.Step/Mathf.Max(1,encounter.RequiredSteps);
            Round(new Rect(1173,top+95,382,5),PulseSurface.Line,2);
            if(ratio>0) Round(new Rect(1173,top+95,382*Mathf.Clamp01(ratio),5),accent,2);
            DrawHandRow(care,top+113);
            if(Button(1173,top+238,183,47,"Details",true,Face.Centre)) { careDetails=true;showingReassessment=false; }
            if(Button(1365,top+238,190,47,"Condition",true,Face.Centre)) ReviewDiagnosis();
            if(exam)
            {
                if(Button(1173,top+294,382,47,HandoffLabel,true,Face.Centre)) RequestHandoff();
                if (!string.IsNullOrEmpty(feedback) &&
                    !(care!=null && care.status=="Interaction recorded." && feedback=="Action recorded."))
                {
                    Panel(new Rect(1150,top+height+9,430,87));
                    Label(1173,top+height+21,382,66,feedback,smallStyle);
                }
            }
            else if (Button(1150,top+height+9,430,50,"H    Repeat ROOK guidance",true,Face.Centre)) RepeatInstruction();
        }

        void DrawCase()
        {
            Panel(new Rect(28,103,430,82));
            Label(48,114,389,34,Definition.location,titleStyle);
            Label(48,152,389,27,CaseOpen?"Patient records" : "Observation",smallStyle);
            if (CaseOpen && !SelectingPatient && !SelectingCondition && !careDetails) { CompactCare();return; }
            string goal = CaseOpen ? "" : ArrivalObjective;
            bool hasGoal = !string.IsNullOrEmpty(goal);
            Panel(new Rect(1150,103,430,CaseOpen?690:(CanScout?280:217)+(hasGoal?72:0)));

            if(!CaseOpen)
            {
                Label(1173,120,375,31,OrientationLabel,panelCaption);
                Label(1173,156,375,92,LocationBrief);
                float y = hasGoal ? 328 : 256;
                if (hasGoal) Label(1173,246,382,74,"Optional   ·   "+goal,smallStyle);
                bool skip = CanSkipTutorial;
                if (!session.certification && Button(1173,y,skip?182:382,48,"H    Ask ROOK")) AskRook();
                if (skip && Button(1365,y,190,48,"Skip warm-up",true,Face.Centre)) SkipTutorial();
                if (CanScout && Button(1173,y+59,382,48,"M    "+RouteAction,true,Face.Centre)) ToggleScout();
                return;
            }

            Label(1173,118,380,30,PatientPanelIdentity,panelCaption);
            string phase=SelectingPatient?"Patient assessment":
                SelectingCondition?"Identify the condition":"Patient care";
            Label(1173,151,385,47,phase,titleStyle);
            if (!SelectingPatient && !SelectingCondition && Button(1407,123,148,44,"Collapse",true,Face.Centre)) {careDetails=false;return;}
            string readout=session.certification
                ?"Elapsed "+elapsed.ToString("0")+" s   /   Limit "+Definition.timeLimit+" s"
                :"Training   /   "+encounter.Mistakes+(encounter.Mistakes==1?" error":" errors");
            Label(1173,199,375,34,readout,smallStyle);
            Fill(new Rect(1173,242,382,1),PulseSurface.Line);

            if(SelectingPatient)
            {
                for(int slot=0;slot<3;slot++)
                {
                    int patient=PatientInSlot(slot);
                    float y=259+slot*49;
                    bool known=Identified(patient);
                    bool present=known && CanObserve(patients[patient].transform);
                    bool saved=!present && CanReview(patient);
                    string label=known?(saved?"Review patient ":"Inspect patient ")+patientLabels[patient]:"No record";
                    if(Button(1173,y,382,42,label,present || saved)) Inspect(patient);
                    if(inspected==patient) Fill(new Rect(1336,y+38,56,3),accent);
                }
                Label(1173,419,375,30,"Findings",panelCaption);
                Label(1173,457,380,126,SearchFindings);
                if(Button(1173,604,382,54,inspected<0?"Choose a patient first":"Prioritize patient "+patientLabels[inspected],
                    CanPrioritize(inspected))) ChoosePatient(inspected);
                if (RevisingPriority && Button(1173,664,382,44,"Keep current selection")) ReturnToCare();
            }
            else if(SelectingCondition)
            {
                Label(1173,257,375,30,"Findings",panelCaption);
                Label(1173,296,380,115,observation);
                for(int i=0;i<5;i++) if(Button(1173,414+i*50,382,44,ScenarioCatalog.All[i].title)) Diagnose(i);
                if (Button(1173,666,184,44,"Change patient")) ReviewPatient();
                if (Button(1365,666,190,44,"Continue care")) ReturnToCare();
            }
            else
            {
                string heading=showingReassessment?"Patient record":session.certification?"Case record":TrainingStepLabel;
                Label(1173,257,375,30,heading,panelCaption);
                string detail=showingReassessment?RecordedFinding:session.certification?"Your actions are being recorded.":CurrentTrainingInstruction;
                Label(1173,301,380,130,detail);
                Fill(new Rect(1173,448,382,1),PulseSurface.Line);
                DrawHandRow(GetComponent<TreatmentManager>());
                if (Button(1173,566,184,40,"Change patient")) ReviewPatient();
                if (Button(1365,566,190,40,"Condition")) ReviewDiagnosis();
                if(Button(1173,612,382,40,showingReassessment?"Back to task":"View patient record"))
                {
                    showingReassessment=!showingReassessment;
                }
                if(session.certification && Button(1173,662,382,46,HandoffLabel)) RequestHandoff();
            }
            if(session.certification) Label(1173,724,375,48,feedback,smallStyle);
            else if (Button(1173,724,382,46,"H    Repeat ROOK guidance")) RepeatInstruction();
        }

        // Both displays identify the same person after the clinical roles are shuffled.
        internal string PatientPanelIdentity
        {
            get
            {
                int id=SelectingPatient?inspected:encounter.SelectedPatient;
                if(id<0) return "Scene assessment";
                return "Patient "+patientLabels[id]+(!SelectingPatient?"  ·  selected":"  ·  inspected");
            }
        }
        internal string TrainingStepLabel => "Training  ·  "+encounter.Step+" of "+encounter.RequiredSteps+" complete";
        internal bool CoachHands => !Assessment && encounter != null && encounter.NextAction is "backblows" or "thrusts";
        internal string CurrentTrainingInstruction => GuardOutstanding(out var kit) ? kit.InspectionHint :
            encounter.NextAction is "safety" or "monitor" ? ContactInstruction : encounter.NextInstruction;

        // Shared by the desktop debrief and the spatial card. A replay never
        // demotes existing credit, and the shortcut never starts certification.
        internal int NextPractice
        {
            get
            {
                if (session.certification || result==null || result.score!=100 || scenarioId<0) return -1;
                for (int step=1;step<session.best.Length;++step)
                {
                    int id=(scenarioId+step)%session.best.Length;
                    if (session.best[id]<100) return id;
                }
                return -1;
            }
        }

        internal void ContinuePractice()
        {
            int next=NextPractice;
            if (next<0 || session.loading || session.Presenting || Paused) return;
            // No gallery doorway was crossed for the next case.
            session.hasHubReturn=false;
            session.StartTraining(next);
        }

        void DrawRepeat()
        {
            float y=(HudHeight-523)*.5f;
            Sheet(420,y,760,523);
            Label(456,y+25,678,36,"ROOK    /    Unscored practice",panelCaption);
            Label(456,y+68,676,54,RehearsalTitle,titleStyle);
            DrawMotion(480,y+126);
            Label(456,y+282,680,84,RehearsalPrompt,textStyle);
            Round(new Rect(456,y+382,688,9),PulseSurface.Line,4);
            Round(new Rect(456,y+382,688*RehearsalProgress,9),accent,4);
            if(Button(456,y+428,336,58,"Back to result",true,Face.Action))EndRehearsal();
            if(Button(808,y+428,336,58,"Restart exercise",true,Face.Centre))BeginRehearsal();
        }
        void DrawResult()
        {
            if(Rehearsing){DrawRepeat();return;}
            bool exam=session.certification;
            float height=exam?400:result.precision>=0?548:460;
            float y=(HudHeight-height)*.5f;
            Sheet(420,y,760,height);
            Label(456,y+28,657,34,exam?"Certification   /   Case "+(session.round+1)+" of 5":"Training   /   "+Definition.title,panelCaption);
            Label(456,y+79,558,54,exam?ReviewTotals.Receipt(result):result.score==100?"Scenario mastered":"Training debrief",titleStyle);
            if (!exam)
            {
                Label(1003,y+61,157,72,result.score+"%",statStyle);
                Fill(new Rect(456,y+140,688,1),PulseSurface.Line);
                string[] names={"Actions","Errors","Time"};
                string[] totals={result.stepsCompleted+" / "+result.stepsRequired,result.mistakes.ToString(),result.seconds.ToString("0.0")+" s"};
                for(int i=0;i<3;i++)
                {
                    Label(456+i*231,y+163,221,30,names[i],smallStyle);
                    Label(456+i*231,y+195,221,36,totals[i]);
                }
                if(result.precision>=0)
                {
                    DrawTechniqueResult(y+240);
                    y+=88;
                }
                int next=NextPractice;
                string note=next>=0 ? "Up next   /   "+ScenarioCatalog.All[next].title :
                    result.score==100 ? "All five scenarios mastered. Certification is ready in the hub." :
                    string.IsNullOrEmpty(result.nextPractice) ? "Complete every step without errors to earn 100%." : result.nextPractice;
                Label(456,y+249,686,57,note,smallStyle);
                Label(456,y+311,688,43,session.Earned,panelCaption);
                y+=60;
                if(CanRehearse && next<0)
                {
                    if(Button(456,y+311,248,55,"Practice this action",true,Face.Action))BeginRehearsal();
                    if(Button(716,y+311,210,55,"New full case",true,Face.Centre))session.StartTraining(scenarioId);
                    if(Button(938,y+311,206,55,"Back to hub",true,Face.Centre))session.BackToHub();
                    return;
                }
                if(Button(456,y+311,next>=0?208:333,55,"Retry this case",true,result.score==100?Face.Centre:Face.Action))
                    session.StartTraining(scenarioId);
                if(Button(next>=0?676:804,y+311,next>=0?208:340,55,"Back to hub",true,
                    result.score==100 && next<0?Face.Action:Face.Centre)) session.BackToHub();
                if(next>=0 && Button(896,y+311,248,55,"Next scenario",true,Face.Action)) ContinuePractice();
            }
            else
            {
                Label(456,y+162,676,118,ReviewTotals.NextStep(session.round));
                if(Button(456,y+311,688,55,session.round==4?"View final results":"Continue to next case",true,Face.Action)) session.Next();
            }
        }
        void DrawDashboard()
        {
            Sheet(80,112,1440,672);
            var totals=ReviewTotals.Read(session.results,session.certification);
            bool passed=totals.practicePass;
            Round(new Rect(82,114,1436,62),plate,16);
            Fill(new Rect(91,124,5,40),passed?accent:new Color(1f,.7f,.39f));
            Label(114,122,1340,44,totals.Title(session.certification)+
                (session.certification?"  ·  practice assessment":""),titleStyle);
            int n=session.results.Count;float p=0,d=0,q=0,e=0;
            foreach(var r in session.results) { p+=r.priority;d+=r.diagnosis;q+=r.quality;e+=r.efficiency; }
            string[] labels={"Prioritization","Diagnosis","Treatment","Time"};
            float[] values={p,d,q,e};
            for(int i=0;i<4;i++)
            {
                float x=114+i*340, score=n>0?values[i]/n:0;
                Label(x,196,325,28,labels[i],smallStyle);
                Label(x,226,325,58,score.ToString("0")+"%",statStyle);
                Fill(new Rect(x,292,286,4),new Color(.18f,.26f,.28f));
                Fill(new Rect(x,292,286*Mathf.Clamp01(score/100),4),accent);
            }
            float[] columnX = {114,555,740,915,1060,1250};
            string[] headings = {"Scenario","Priority","Diagnosis","Quality","Time","Errors"};
            for(int i=0;i<headings.Length;i++) Label(columnX[i],330,175,32,headings[i],panelCaption);
            for(int i=0;i<n;i++)
            {
                var r=session.results[i];float y=372+i*42;
                if(i%2==0) Round(new Rect(103,y-2,1388,39),plate,11);
                Label(114,y,410,37,ScenarioCatalog.All[r.scenario].title);
                Label(555,y,145,37,r.priority+"%");Label(740,y,145,37,r.diagnosis+"%");Label(915,y,130,37,r.quality+"%");
                Label(1060,y,150,37,r.seconds.ToString("0.0")+"s");Label(1250,y,180,37,r.mistakes+(r.escalated?" / escalated":r.timedOut?" / timeout":""));
            }
            int correct=0,wrong=0,critical=0,worsened=0,responded=0;
            float response=0;
            foreach(var r in session.results)
            {
                correct+=r.correctActions;wrong+=r.incorrectActions;critical+=r.criticalMistakes;
                if(r.patientWorsened) worsened++;
                if(r.firstActionSeconds>=0) { response+=r.firstActionSeconds; responded++; }
            }
            string average=responded>0?(response/responded).ToString("0.0")+" s":"—";
            Label(114,600,1365,30,"Correct "+correct+"     Incorrect "+wrong+"     Critical "+critical+"     Worsened "+worsened+
                "     First response "+average+" ("+responded+"/"+n+")",smallStyle);
            Label(114,636,1365,32,!session.certification?"Return to the hub to retry a training case.":
                !totals.assessmentComplete?"Complete five different cases for a practice result.":
                passed?"You completed all five cases and met the practice criteria.":
                "Use the priority, diagnosis and quality columns to pick a case to practice again.",smallStyle);
            if(Button(114,694,330,50,"Back to hub")) session.BackToHub();
            if(!session.Guest && Button(465,694,330,50,"Export JSON")) session.Export();
            Label(820,687,650,67,session.exportStatus,smallStyle);
        }
        internal int settingsPage;
        string rehearsalNotice;
        void DrawPause()
        {
            float offset=(HudHeight-900f)*.5f;
            float top=102+offset;
            Sheet(223,top,1154,696);
            Round(new Rect(236,top+13,278,670),night,17);
            GUI.DrawTexture(new Rect(259,top+36,139,39),pulseWordmark,ScaleMode.ScaleToFit);
            string mode=session.certification?"Certification":scenarioId<0?"Training hub":"Training";
            Label(263,top+84,222,30,mode+"   /   Paused",smallStyle);
            for (int i=0;i<PracticeOptions.Pages;++i)
            {
                float y=top+143+i*61;
                if (i==settingsPage)
                {
                    var tab=new Rect(251,y,248,53);
                    Round(tab,PulseSurface.RailPick,15);
                    Round(new Rect(303,y+47,48,3),accent,1.5f);
                    Symbol(i,277,y+26,accent);
                    Label(303,y+12,186,32,PracticeOptions.Sections[i],panelCaption);
                }
                else if (Button(251,y,248,53,PracticeOptions.Sections[i],true,Face.Tab,i))
                { CancelPauseDecision(); settingsPage=i; }
            }
            Fill(new Rect(260,top+348,230,1),PulseSurface.Line);
            if (Button(251,top+371,248,47,session.muted?"Unmute audio":"Mute audio")) { CancelPauseDecision(); session.ToggleMute(); }
            if (Button(251,top+426,248,47,PauseAction,true,AskingForConfirmation?Face.Danger:Face.Row))
            {
                PressPauseAction();
                return;
            }
            if (TrainingHub && !session.testMode && !session.GalleryUnavailable)
            {
                if (Button(251,top+481,248,47,"Rehearse   2:30"))
                {
                    CancelPauseDecision();
                    if (RecordingDirector.TryBegin(this)) return;
                    rehearsalNotice="Desktop only. Check the camera, headset and build scene list.";
                }
                Label(261,top+535,226,117,rehearsalNotice??
                    "Four cases run first. Record from the countdown. Esc cancels. No credit.",smallStyle);
            }
            Label(552,top+36,482,44,PracticeOptions.Sections[settingsPage],titleStyle);
            if(Button(1298,top+32,46,46,"",true,Face.Centre,3)){TogglePause();return;}
            Fill(new Rect(552,top+98,792,1),PulseSurface.Line);
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                Choice key=PracticeOptions.At(settingsPage,i);
                float y=top+116+i*76;
                if(i>0) Fill(new Rect(552,y-5,792,1),PulseSurface.Line);
                Label(572,y+18,387,35,PracticeOptions.Name(key));
                if (Button(980,y+8,51,49,"",true,Face.Centre,4)) { CancelPauseDecision();session.Adjust(key,-1); }
                Label(1035,y+6,241,53,session.options.Value(key),valueStyle);
                if (Button(1281,y+8,51,49,"",true,Face.Centre,5)) { CancelPauseDecision();session.Adjust(key,1); }
            }
            string detail=AskingForConfirmation ? PauseQuestion : PracticeOptions.Details(settingsPage,false);
            Label(554,top+503,776,82,detail,AskingForConfirmation?textStyle:smallStyle);
            Fill(new Rect(552,top+587,792,1),PulseSurface.Line);
            Label(554,top+619,499,40,"Saved on this device. Esc resumes.",smallStyle);
            if (Button(1105,top+608,238,56,"Resume",true,Face.Action)) TogglePause();
        }
    }
}
