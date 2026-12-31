using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        GUIStyle titleStyle, textStyle, smallStyle, buttonStyle, statStyle;
        readonly List<Rect> drawnPanels = new List<Rect>(8);
        readonly Texture2D[] buttonFills = new Texture2D[3];
        GUIStyle hintStyle, panelCaption;
        Texture2D pulseWordmark;
        static float HudScale => Mathf.Max(.01f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
        static float HudLeft => (Screen.width - 1600f * HudScale) * .5f;
        static float HudHeight => Screen.height / HudScale;
        readonly Color ink=new Color(0.04f,0.08f,0.10f,0.97f);
        readonly Color plate=new Color(0.07f,0.14f,0.17f,0.96f);
        readonly Color accent=new Color(0.31f,0.82f,0.78f);
        bool showingReassessment, choosingHands;
        PracticePlayer desktopPlayer;
        void Styles()
        {
            if(titleStyle!=null) return;
            pulseWordmark=Resources.Load<Texture2D>("PulseWordmark");
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=true};titleStyle.normal.textColor=Color.white;
            textStyle=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true};textStyle.normal.textColor=new Color(0.86f,0.91f,0.95f);
            smallStyle=new GUIStyle(textStyle){fontSize=17};
            panelCaption=new GUIStyle(smallStyle){fontStyle=FontStyle.Bold,wordWrap=false};
            panelCaption.normal.textColor=accent;
            hintStyle=new GUIStyle(smallStyle){alignment=TextAnchor.MiddleCenter, wordWrap=false};
            statStyle=new GUIStyle(titleStyle){fontSize=42};statStyle.normal.textColor=accent;
            buttonStyle=new GUIStyle(GUI.skin.button){fontSize=19,alignment=TextAnchor.MiddleLeft,wordWrap=true,border=new RectOffset(),padding=new RectOffset(15,12,3,3)};
            buttonFills[0]=ButtonFill(new Color(.11f,.22f,.26f));
            buttonFills[1]=ButtonFill(new Color(.16f,.34f,.36f));
            buttonFills[2]=ButtonFill(new Color(.14f,.42f,.40f));
            SetButtonState(buttonStyle.normal,buttonFills[0]);
            SetButtonState(buttonStyle.hover,buttonFills[1]);
            SetButtonState(buttonStyle.focused,buttonFills[1]);
            SetButtonState(buttonStyle.active,buttonFills[2]);
        }
        static Texture2D ButtonFill(Color color)
        {
            var texture=new Texture2D(1,1){hideFlags=HideFlags.HideAndDontSave};
            texture.SetPixel(0,0,color);
            texture.Apply(false,true);
            return texture;
        }
        static void SetButtonState(GUIStyleState state,Texture2D background)
        {
            state.background=background;
#if UNITY_EDITOR
            state.scaledBackgrounds=Array.Empty<Texture2D>();
#endif
            state.textColor=Color.white;
        }
        void OnDestroy()
        {
            foreach(var fill in buttonFills) if(fill) Destroy(fill);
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
            Fill(rect,ink);
        }
        void Sheet(float x,float y,float w,float h)
        {
            Panel(new Rect(x,y,w,h));
            Fill(new Rect(x,y,w,3),accent);
            Fill(new Rect(x,y+h-3,w,3),accent);
            Fill(new Rect(x,y,3,h),accent);
            Fill(new Rect(x+w-3,y,3,h),accent);
        }
        void Label(float x,float y,float w,float h,string text,GUIStyle style=null) { GUI.Label(new Rect(x,y,w,h),text,style??textStyle); }
        bool Button(float x,float y,float w,float h,string text,bool available=true)
        {
            // A locally enabled row must never override a disabled parent page.
            bool previous=GUI.enabled;
            try
            {
                GUI.enabled=previous && available;
                bool pressed=GUI.Button(new Rect(x,y,w,h),text,buttonStyle);
                if (!pressed || !GUI.enabled) return false;
                if (audioSystem) audioSystem.SelectSound();
                return true;
            }
            finally { GUI.enabled=previous; }
        }
        void OnGUI()
        {
            if(session==null || session.Presenting || VRInteractionManager.Active) return;
            if(session.dashboard && TryGetComponent<SpatialPanel>(out var world) && world.DesktopReport) return;
            Styles();
            if(Event.current.type==EventType.Repaint) drawnPanels.Clear();
            var previous=GUI.matrix;
            try
            {
                GUI.matrix=Matrix4x4.TRS(new Vector3(HudLeft,0,0),Quaternion.identity,new Vector3(HudScale,HudScale,1));
                DrawDesktop();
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
            Panel(new Rect(left,0,width,74));
            GUI.DrawTexture(new Rect(28,12,180,50),pulseWordmark,ScaleMode.ScaleToFit);
            string mode=session.dashboard?"Certification results":scenarioId<0?"Training hub":
                session.certification?"Certification  ·  case "+(session.round+1)+" of 5":"Training  ·  "+Definition.title;
            Label(254,21,980,35,mode);
            if(Button(1370,15,200,44,session.muted?"Sound off":"Sound on")) session.ToggleMute();

            if (scenarioId>=0 && EmergencyActive && result==null && !session.loading)
                DrawIncidentEdge(left,width);
            bool modal=session.loading || Paused || session.dashboard || result!=null;
            float footer=HudHeight-60;
            Panel(new Rect(left,footer,width,60));
            string look=desktopPlayer && desktopPlayer.MouseLookActive?"Mouse   Look    Tab   Menu cursor":"Click floor or Tab   Mouse look";
            string controls=modal?"Personal practice simulation. Times and scores are for this exercise.":
                look+"     WASD   Move (Shift brisk)     ← →   Turn     I / K   Look up / down     "+
                (scenarioId<0?"Walk up or E / click   Enter":"E   Inspect / pick up    F   Check / use    H   Ask ROOK    Q   Return")+"     Esc   Pause";
            Label(28,footer+15,1540,32,controls,smallStyle);
            if(session.loading)
            {
                Panel(new Rect(left,74,width,footer-74));
                Label(580,HudHeight*.48f,520,70,scenarioId<0?"Opening the gallery…":"Loading location…",titleStyle);
                return;
            }
            if(Paused) { DrawPause();return; }
            if(session.dashboard) { DrawDashboard();return; }
            if(scenarioId<0) DrawHub();
            else
            {
                bool prior=GUI.enabled;
                try
                {
                    if (Talk && Talk.OwnsInput) GUI.enabled=false;
                    DrawCase();
                }
                finally { GUI.enabled=prior; }
                DrawConversation();
                if (CaseOpen && !session.certification && result==null) DrawStepRail();
            }
            if(!modal) DrawInteractionHint();
        }
        void DrawInteractionHint()
        {
            if (Talk && Talk.ControlsOpen) return;
            float y=HudHeight*.5f;
            if (!desktopPlayer) desktopPlayer=FindAnyObjectByType<PracticePlayer>();
            bool locked=!string.IsNullOrEmpty(desktopPlayer?desktopPlayer.targetLabel:null) ||
                (scenarioId>=0 && TryGetComponent<TreatmentManager>(out var aimedCare) && aimedCare.AimedArea.Length>0);
            float arm=locked?11f:7f;
            Color tick=locked?accent:new Color(.92f,.97f,.96f,.92f);
            Fill(new Rect(800-arm,y-1,6,2),tick);
            Fill(new Rect(794+arm,y-1,6,2),tick);
            Fill(new Rect(799,y-arm,2,6),tick);
            Fill(new Rect(799,y-6+arm,2,6),tick);
            Fill(new Rect(799,y-1,2,2),locked?accent:Color.white);
            if (scenarioId>=0 && TryGetComponent<TreatmentManager>(out var care) && care.Checking && care.progress>0)
            {
                Fill(new Rect(749,y+13,102,6),new Color(.012f,.035f,.045f,.85f));
                Fill(new Rect(750,y+14,100*care.progress,4),accent);
            }
            string area=scenarioId>=0 && TryGetComponent<TreatmentManager>(out var aiming)?aiming.AimedArea:"";
            if (area.Length==0 && (!desktopPlayer || string.IsNullOrEmpty(desktopPlayer.targetLabel))) return;
            string hint=area.Length>0 ? "Pointing at    /    "+area : desktopPlayer.targetLabel;
            float w=Mathf.Min(560,hintStyle.CalcSize(new GUIContent(hint)).x+38);
            var rect=new Rect(800-w*.5f,y+24,w,38);
            Panel(rect);
            GUI.Label(rect,hint,hintStyle);
        }
        void DrawStepRail()
        {
            if (encounter==null || Definition==null || Definition.actions==null) return;
            int n=Definition.actions.Length;
            Panel(new Rect(28,196,430,28+n*28));
            Label(48,202,390,24,"Care steps",panelCaption);
            for(int i=0;i<n;i++)
            {
                string action=Definition.actions[i];
                bool done=encounter.Has(action);
                bool current=!done && encounter.NextAction==action;
                float y=228+i*28;
                Fill(new Rect(48,y+6,10,10),done?accent:current?new Color(.95f,.78f,.42f):new Color(.18f,.28f,.30f));
                Label(66,y,370,26,(done?"Done   " : current?"Now    ":"Next   ")+ScenarioCatalog.Label(action),
                    current?textStyle:smallStyle);
            }
        }
        void DrawIncidentEdge(float left,float width)
        {
            float pulse=session.reducedMotion?.28f:.22f+.10f*Mathf.Sin(Time.unscaledTime*3.1f);
            var tone=new Color(.72f,.22f,.16f,pulse);
            Fill(new Rect(left,74,width,6),tone);
            Fill(new Rect(left,HudHeight-66,width,6),tone);
            Fill(new Rect(left,74,6,HudHeight-140),tone);
            Fill(new Rect(left+width-6,74,6,HudHeight-140),tone);
        }
        void DrawHandRow(TreatmentManager care)
        {
            bool free=care && !care.held && !care.Checking;
            if (!free) choosingHands=false;
            Label(1173,453,193,28,choosingHands?"Hand poses":"Equipment",panelCaption);
            if (free && Button(1373,452,182,31,choosingHands?"Back":"Hand poses")) choosingHands=!choosingHands;
            if (!choosingHands)
            {
                string state=free && CoachHands ? "Choose Hand poses to practice at the patient’s side." :
                    care?care.status:"Loading equipment...";
                Label(1173,488,380,73,state,smallStyle);
                return;
            }
            for (int i=0;i<TreatmentManager.HandActionCount;i++)
            {
                if (!Button(1173+194*(i%2),487+39*(i/2),188,35,TreatmentManager.HandLabel(i))) continue;
                var eye=Camera.main;
                if (eye && !PracticeInput.Held(KeyCode.F) && !PracticeInput.Held(KeyCode.R))
                    care.TakeHandAction(i,eye.transform);
                choosingHands=false;
                break;
            }
        }

        void DrawHub()
        {
            Panel(new Rect(1150,103,430,690));
            Label(1173,125,375,45,"Training scenarios",titleStyle);
            Label(1173,174,375,68,"Walk to a glowing window, or start a case here. Tab looks around. E enters.");
            for(int i=0;i<5;i++)
            {
                float y=250+i*65;
                if(Button(1173,y,383,54,ScenarioCatalog.All[i].title+"   ·   "+session.best[i]+"%")) session.StartTraining(i);
                if (session.best[i]>0) Fill(new Rect(1173,y+51,383*Mathf.Clamp01(session.best[i]/100f),3),accent);
                Fill(new Rect(1173,y+8,8,8),session.best[i]==100?accent:new Color(.18f,.28f,.30f));
            }
            bool ready=session.CanCertify;
            if(Button(1173,597,383,56,ready?"Start certification":"Certification locked",ready)) session.StartCertification();
            Label(1173,671,378,100,session.CanCertify?"Unlocked. Five cases, random order. No robot or correction hints.":"Finish each training case with 100% and no errors to unlock the independent run.");
            Panel(new Rect(28,103,315,76));
            int mastered = Array.FindAll(session.best, mark => mark == 100).Length;
            Label(48,111,280,31,"Training record",textStyle);
            Label(48,145,275,26,mastered+" of 5 scenarios mastered",smallStyle);
            if (Stations && Stations.ProgressReady)
            {
                Panel(new Rect(28,188,315,63));
                if (Button(37,196,297,47,"H    Back to gallery")) ToggleGallery();
            }
            // The Field Guide lives in the south wing; show it here too so a
            // learner using the HUD-only route still knows the map grew.
            if (session.wing != null)
            {
                Panel(new Rect(28,260,315,88));
                Label(48,267,280,28,"Field Guide   "+session.wing.Logged+" / "+FieldWingProgress.Count,textStyle);
                Label(48,298,280,44,session.wing.NextHint,smallStyle);
            }
        }
        void DrawCase()
        {
            Panel(new Rect(28,103,430,82));
            Label(48,114,389,34,Definition.location,titleStyle);
            Label(48,152,389,27,CaseOpen?"Patient records" : "Observation",smallStyle);
            if(result!=null) { DrawResult();return; }
            Panel(new Rect(1150,103,430,CaseOpen?690:session.certification?280:360));
            Fill(new Rect(1150,103,430,3),accent);
            if(!CaseOpen)
            {
                Label(1173,120,375,31,OrientationLabel,panelCaption);
                Label(1173,156,375,92,LocationBrief);
                if (!session.certification)
                {
                    Label(1173,250,375,52,ArrivalHint,smallStyle);
                    if (Button(1173,308,382,40,"H    Ask ROOK")) AskRook();
                }
                return;
            }

            Label(1173,118,380,30,PatientPanelIdentity,panelCaption);
            string phase=SelectingPatient?"Who needs help first?":
                SelectingCondition?"What fits what you saw?":"Patient care";
            Label(1173,151,385,47,phase,titleStyle);
            string readout=session.certification
                ?"Elapsed "+elapsed.ToString("0")+" s   /   Limit "+Definition.timeLimit+" s"
                :"Training   /   "+encounter.Mistakes+(encounter.Mistakes==1?" error":" errors");
            Label(1173,199,375,34,readout,smallStyle);
            Fill(new Rect(1173,242,382,1),new Color(.2f,.35f,.39f));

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
                    if(inspected==patient) Fill(new Rect(1173,y,4,42),accent);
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
                Fill(new Rect(1173,448,382,1),new Color(.2f,.35f,.39f));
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

        void DrawResult()
        {
            Sheet(400,200,800,520);
            Fill(new Rect(400,200,800,56),plate);
            Label(424,210,760,36,session.certification?"Case complete":"Training debrief",titleStyle);
            if(!session.certification)
            {
                Label(424,280,220,80,result.score+"%",statStyle);
                Label(660,292,500,70,result.score==100?"Perfect run saved. This scenario counts toward certification.":"Retry with no errors and finish every step to earn 100%.");
                Label(424,368,752,36,"Errors  "+result.mistakes+"     Actions  "+result.stepsCompleted+"/"+result.stepsRequired+"     Time  "+result.seconds.ToString("0.0")+" s",smallStyle);
                Label(424,408,752,48,CareFocus.Takeaway(scenarioId),smallStyle);
                string next=string.IsNullOrEmpty(result.nextPractice)?"Complete each step without an error.":result.nextPractice;
                if(result.missingSteps!=null && result.missingSteps.Length>0)
                    next="Missed  ·  "+ScenarioCatalog.Label(result.missingSteps[0])+".  "+next;
                Label(424,460,752,64,next,smallStyle);
                if(Button(424,548,360,52,"Retry this case")) session.StartTraining(scenarioId);
                if(Button(800,548,360,52,"Back to hub")) session.BackToHub();
            }
            else
            {
                Label(424,300,752,120,ReviewTotals.NextStep(session.round));
                if(Button(424,548,736,58,session.round==4?"View final results":"Continue to next case")) session.Next();
            }
        }
        void DrawDashboard()
        {
            Sheet(80,112,1440,672);
            var totals=ReviewTotals.Read(session.results,session.certification);
            bool passed=totals.practicePass;
            Fill(new Rect(80,112,1440,64),plate);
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
                if(i%2==0) Fill(new Rect(103,y-2,1388,39),plate);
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
            if(Button(465,694,330,50,"Export JSON")) session.Export();
            Label(820,687,650,67,session.exportStatus,smallStyle);
        }
        internal int settingsPage;
        string rehearsalNotice;
        void DrawPause()
        {
            Sheet(96,72,1408,756);
            Fill(new Rect(96,72,1408,56),plate);
            Label(120,82,280,36,"Settings",titleStyle);
            Label(1180,86,292,32,"Paused",panelCaption);
            Fill(new Rect(360,128,2,680),new Color(.18f,.32f,.34f));
            for (int i=0;i<PracticeOptions.Pages;++i)
            {
                float y=148+i*56;
                if (i==settingsPage) Fill(new Rect(112,y,256,48),plate);
                if (Button(120,y,240,48,PracticeOptions.Sections[i])) { CancelPauseDecision(); settingsPage=i; }
                if (i==settingsPage) Fill(new Rect(112,y,4,48),accent);
            }
            if (Button(120,340,240,50,"Resume")) { TogglePause(); return; }
            if (Button(120,400,240,50,session.muted?"Sound on":"Sound off")) session.ToggleMute();
            if (Button(120,460,240,50,PauseAction))
            {
                PressPauseAction();
                return;
            }
            if (TrainingHub && !session.testMode)
            {
                if (Button(120,520,240,50,"Rehearse  2:30"))
                {
                    CancelPauseDecision();
                    if (RecordingDirector.TryBegin(this)) return;
                    rehearsalNotice="Desktop only. Check the camera, headset and build scene list.";
                }
                Label(120,580,240,160,rehearsalNotice??
                    "Four cases run first. Start recording at the countdown. Esc cancels. No credit.",smallStyle);
            }
            Label(392,148,1040,36,PracticeOptions.Sections[settingsPage],titleStyle);
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                Choice key=PracticeOptions.At(settingsPage,i);
                int y=204+i*68;
                Fill(new Rect(384,y,1088,56),plate);
                Label(404,y,500,56,PracticeOptions.Name(key));
                if (Button(980,y+4,52,48,"-")) { CancelPauseDecision(); session.Adjust(key,-1); }
                Label(1040,y,280,56,session.options.Value(key),hintStyle);
                if (Button(1328,y+4,52,48,"+")) { CancelPauseDecision(); session.Adjust(key,1); }
            }
            string detail=AskingForConfirmation ? PauseQuestion : PracticeOptions.Details(settingsPage,false);
            Label(392,560,1080,88,detail,smallStyle);
            Label(392,660,1080,40,"Saved on this device. Esc resumes.",smallStyle);
        }
    }
}
