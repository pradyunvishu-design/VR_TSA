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
        readonly Color ink=new Color(0.035f,0.065f,0.10f,0.97f);
        readonly Color accent=new Color(0.24f,0.88f,0.77f);
        bool resetConfirm, showingReassessment, choosingHands;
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
            buttonFills[0]=ButtonFill(new Color(.105f,.195f,.23f));
            buttonFills[1]=ButtonFill(new Color(.16f,.33f,.37f));
            buttonFills[2]=ButtonFill(new Color(.12f,.41f,.4f));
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
            string mode=session.dashboard?"CERTIFICATION RESULTS":scenarioId<0?"TRAINING HUB":
                session.certification?"CERTIFICATION   /   CASE "+(session.round+1)+" OF 5":"TRAINING   /   "+Definition.title.ToUpperInvariant();
            Label(254,21,980,35,mode);
            if(Button(1370,15,200,44,session.muted?"Sound off":"Sound on")) session.ToggleMute();

            bool modal=session.loading || Paused || session.dashboard || result!=null;
            float footer=HudHeight-60;
            Panel(new Rect(left,footer,width,60));
            string look=desktopPlayer && desktopPlayer.MouseLookActive?"Mouse   Look    Tab   Menu cursor":"Click floor or Tab   Mouse look";
            string controls=modal?"Personal practice simulation. Times and scores are for this exercise.":
                look+"     WASD   Move     ← →   Turn     I / K   Look up / down     "+
                (scenarioId<0?"Walk up or E / click   Enter":"E   Inspect / pick up    F   Check / use    Q   Return")+"     Esc   Pause";
            Label(28,footer+15,1540,32,controls,smallStyle);
            if(session.loading)
            {
                Panel(new Rect(left,74,width,footer-74));
                Label(580,HudHeight*.48f,520,70,scenarioId<0?"Opening the gallery…":"Loading location…",titleStyle);
                return;
            }
            if(Paused) { DrawPause();return; }
            resetConfirm=false;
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
            }
            if(!modal) DrawInteractionHint();
        }
        void DrawInteractionHint()
        {
            if (Talk && Talk.ControlsOpen) return;
            float y=HudHeight*.5f;
            Fill(new Rect(796,y-4,8,8),new Color(.012f,.035f,.045f,.85f));
            Fill(new Rect(798,y-2,4,4),Color.white);
            if (scenarioId>=0 && TryGetComponent<TreatmentManager>(out var care) && care.Checking && care.progress>0)
            {
                Fill(new Rect(749,y+13,102,6),new Color(.012f,.035f,.045f,.85f));
                Fill(new Rect(750,y+14,100*care.progress,4),accent);
            }
            if (!desktopPlayer) desktopPlayer=FindAnyObjectByType<PracticePlayer>();
            string area=scenarioId>=0 && TryGetComponent<TreatmentManager>(out var aiming)?aiming.AimedArea:"";
            if (area.Length==0 && (!desktopPlayer || string.IsNullOrEmpty(desktopPlayer.targetLabel))) return;
            string hint=area.Length>0 ? "Pointing at    /    "+area : desktopPlayer.targetLabel;
            float w=Mathf.Min(560,hintStyle.CalcSize(new GUIContent(hint)).x+38);
            var rect=new Rect(800-w*.5f,y+24,w,38);
            Panel(rect);
            GUI.Label(rect,hint,hintStyle);
        }
        void DrawHandRow(TreatmentManager care)
        {
            bool free=care && !care.held && !care.Checking;
            if (!free) choosingHands=false;
            Label(1173,453,193,28,choosingHands?"HAND POSES":"EQUIPMENT",panelCaption);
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
            Label(1173,174,375,65,"Choose a case here or walk up to its exhibit in the gallery.");
            for(int i=0;i<5;i++)
            {
                float y=250+i*65;
                if(Button(1173,y,383,54,ScenarioCatalog.All[i].title+"   ·   "+session.best[i]+"%")) session.StartTraining(i);
                if (session.best[i]>0) Fill(new Rect(1173,y+51,383*Mathf.Clamp01(session.best[i]/100f),3),accent);
            }
            bool ready=session.CanCertify;
            if(Button(1173,597,383,56,ready?"Start certification":"Certification locked",ready)) session.StartCertification();
            Label(1173,671,378,100,session.CanCertify?"Unlocked. Five cases, random order. No robot or correction hints.":"Earn 100% in all five training cases to unlock certification.");
            Panel(new Rect(28,103,315,76));
            int mastered = Array.FindAll(session.best, mark => mark == 100).Length;
            Label(48,111,280,31,"Training record",textStyle);
            Label(48,145,275,26,mastered+" of 5 scenarios mastered",smallStyle);
            if (Stations && Stations.ProgressReady)
            {
                Panel(new Rect(28,188,315,63));
                if (Button(37,196,297,47,"H    Back to gallery")) ToggleGallery();
            }
        }
        void DrawCase()
        {
            Panel(new Rect(28,103,430,82));
            Label(48,114,389,34,Definition.location,titleStyle);
            Label(48,152,389,27,CaseOpen?"PATIENT RECORDS" : "OBSERVATION",smallStyle);
            if(result!=null) { DrawResult();return; }
            Panel(new Rect(1150,103,430,CaseOpen?690:218));
            Fill(new Rect(1150,103,430,3),accent);
            if(!CaseOpen)
            {
                Label(1173,120,375,31,OrientationLabel,panelCaption);
                Label(1173,168,375,130,LocationBrief);
                return;
            }

            Label(1173,118,380,30,PatientPanelIdentity,panelCaption);
            string phase=SelectingPatient?"Patient assessment":
                SelectingCondition?"Identify the condition":"Patient care";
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
                Label(1173,419,375,30,"FINDINGS",panelCaption);
                Label(1173,457,380,126,SearchFindings);
                if(Button(1173,604,382,54,inspected<0?"Choose a patient first":"Prioritize patient "+patientLabels[inspected],
                    CanPrioritize(inspected))) ChoosePatient(inspected);
                if (RevisingPriority && Button(1173,664,382,44,"Keep current selection")) ReturnToCare();
            }
            else if(SelectingCondition)
            {
                Label(1173,257,375,30,"FINDINGS",panelCaption);
                Label(1173,296,380,115,observation);
                for(int i=0;i<5;i++) if(Button(1173,414+i*50,382,44,ScenarioCatalog.All[i].title)) Diagnose(i);
                if (Button(1173,666,184,44,"Change patient")) ReviewPatient();
                if (Button(1365,666,190,44,"Continue care")) ReturnToCare();
            }
            else
            {
                string heading=showingReassessment?"PATIENT RECORD":session.certification?"CASE RECORD":TrainingStepLabel;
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
                if(id<0) return "SCENE ASSESSMENT";
                return "PATIENT "+patientLabels[id]+(!SelectingPatient?"  /  SELECTED":"  /  INSPECTED");
            }
        }
        internal string TrainingStepLabel => "TRAINING  /  "+encounter.Step+" OF "+encounter.RequiredSteps+" COMPLETE";
        internal bool CoachHands => !Assessment && encounter != null && encounter.NextAction is "backblows" or "thrusts";
        internal string CurrentTrainingInstruction => encounter.NextAction is "safety" or "monitor" ?
            ContactInstruction : encounter.NextInstruction;

        void DrawResult()
        {
            Panel(new Rect(415,220,770,490));
            Label(450,251,700,62,session.certification?ReviewTotals.Receipt(result):"TRAINING DEBRIEF",titleStyle);
            if(!session.certification)
            {
                Label(450,325,230,75,result.score+"%",statStyle);
                Label(695,325,440,115,result.score==100?"Perfect training run saved. This scenario counts toward certification.":"Attempt saved. Retry with no errors and complete every step to earn 100%.");
                Label(450,450,660,70,"Errors: "+result.mistakes+"   |   Actions: "+result.stepsCompleted+"/"+result.stepsRequired+"   |   Time: "+result.seconds.ToString("0.0")+"s");
                if(Button(450,552,320,52,"Retry this training case")) session.StartTraining(scenarioId);
                if(Button(790,552,320,52,"Return to training hub")) session.BackToHub();
            }
            else
            {
                Label(450,345,680,115,ReviewTotals.NextStep(session.round));
                if(Button(450,532,660,58,session.round==4?"View final analytics":"Continue to next case")) session.Next();
            }
        }
        void DrawDashboard()
        {
            Panel(new Rect(80,112,1440,672));
            var totals=ReviewTotals.Read(session.results,session.certification);
            bool passed=totals.practicePass;
            Fill(new Rect(91,134,5,56),passed?accent:new Color(1f,.7f,.39f));
            Label(114,137,1340,60,totals.Title(session.certification)+
                (session.certification?" / PRACTICE ASSESSMENT":""),titleStyle);
            int n=session.results.Count;float p=0,d=0,q=0,e=0;
            foreach(var r in session.results) { p+=r.priority;d+=r.diagnosis;q+=r.quality;e+=r.efficiency; }
            string[] labels={"PATIENT PRIORITIZATION","DIAGNOSIS","TREATMENT QUALITY","TIME EFFICIENCY"};
            float[] values={p,d,q,e};
            for(int i=0;i<4;i++)
            {
                float x=114+i*340, score=n>0?values[i]/n:0;
                Label(x,217,325,32,labels[i],smallStyle);
                Label(x,249,325,62,score.ToString("0")+"%",statStyle);
                Fill(new Rect(x,316,286,4),new Color(.18f,.26f,.28f));
                Fill(new Rect(x,316,286*Mathf.Clamp01(score/100),4),accent);
            }
            float[] columnX = {114,555,740,915,1060,1250};
            string[] headings = {"SCENARIO","PRIORITY","DIAGNOSIS","QUALITY","TIME","ERRORS"};
            for(int i=0;i<headings.Length;i++) Label(columnX[i],350,175,36,headings[i],smallStyle);
            for(int i=0;i<n;i++)
            {
                var r=session.results[i];float y=400+i*42;
                if(i%2==0) Fill(new Rect(103,y-2,1388,39),new Color(.10f,.15f,.185f));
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
            Label(114,615,1365,34,"Correct "+correct+"    /    Incorrect "+wrong+"    /    Critical mistakes "+critical+"    /    Worsened "+worsened+
                "    /    Mean first response "+average+" ("+responded+"/"+n+" cases)",smallStyle);
            Label(114,652,1365,33,!session.certification?"Return to the hub to retry a training case.":
                !totals.assessmentComplete?"Complete five different cases for a practice result.":
                passed?"You completed all five cases and met the practice certification criteria.":
                "Review the priority, diagnosis and quality columns. Each error or timeout identifies a case to practice again.",smallStyle);
            if(Button(114,694,330,50,"Return to hub")) session.BackToHub();
            if(Button(465,694,330,50,"Export analytics JSON")) session.Export();
            Label(820,687,650,67,session.exportStatus,smallStyle);
        }
        internal int settingsPage;
        void DrawPause()
        {
            Panel(new Rect(266,116,1068,656));
            Fill(new Rect(266,116,1068,4),accent);
            Label(302,146,280,34,"PULSE   /   PAUSED",panelCaption);
            Label(302,188,269,52,"Settings",titleStyle);
            string detail=resetConfirm ?
                "Confirm to erase all five saved training scores. Resume to keep them." :
                "Settings are saved on this device. Press Esc to resume.";
            Label(302,247,260,102,detail);
            if (Button(302,367,266,57,"Resume")) { TogglePause(); return; }
            if (Button(302,438,266,56,session.muted?"Enable sound":"Mute sound")) session.ToggleMute();
            if (scenarioId>=0 || session.dashboard)
            {
                if (Button(302,509,266,56,result!=null || session.dashboard?"Back to hub":"Leave case for hub"))
                {
                    if (result!=null || session.dashboard)
                    {
                        TogglePause();
                        session.BackToHub();
                        return;
                    }
                    leaveConfirm=true;
                }
                if (leaveConfirm && Button(302,580,266,56,"Confirm abandon attempt"))
                {
                    TogglePause();
                    session.BackToHub();
                    return;
                }
            }
            else if (Button(302,509,266,62,resetConfirm?"Confirm reset":"Reset training scores"))
            {
                if (resetConfirm) { session.ResetTraining();resetConfirm=false; }
                else resetConfirm=true;
            }
            Fill(new Rect(600,156,1,574),new Color(.22f,.34f,.37f));
            for (int i=0;i<PracticeOptions.Pages;++i)
            {
                int x=632+i*223;
                if (Button(x,157,208,51,PracticeOptions.Sections[i])) settingsPage=i;
                if (i==settingsPage) Fill(new Rect(x,209,208,3),accent);
            }
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                Choice key=PracticeOptions.At(settingsPage,i);
                int y=241+i*72;
                Label(635,y,245,52,PracticeOptions.Name(key));
                if (Button(892,y,54,50,"–")) session.Adjust(key,-1);
                Label(957,y,264,50,session.options.Value(key),hintStyle);
                if (Button(1232,y,54,50,"+")) session.Adjust(key,1);
                Fill(new Rect(635,y+60,651,1),new Color(.17f,.28f,.3f));
            }
            Label(636,606,642,96,PracticeOptions.Details(settingsPage,false));
            Label(636,704,646,34,"Local preferences    /    Training progress is stored separately",smallStyle);
        }
        bool leaveConfirm;
    }
}
