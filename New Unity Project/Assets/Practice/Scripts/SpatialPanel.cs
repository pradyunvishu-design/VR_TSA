using System;
using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    // Side cards stay where they were opened. Recalling them is explicit.
    // The visible plane and the pointable plane are always the same surface.
    public partial class SpatialPanel : MonoBehaviour
    {
        PracticeRoom room;
        PracticeSession session;
        TreatmentManager treatment;
        Transform content;
        Texture2D pulseWordmark;
        PulseSurface card;
        PanelMode stage;
        PanelFlow flow;
        Text routeTitle,body,patientIdentity,equipment,taskTitle,priorityLabel,handoffLabel,recordToggle;
        bool introButton;
        Text arrivalGoal;
        Image fill;
        SpatialButton prioritize;
        readonly SpatialButton[] inspectButtons = new SpatialButton[3];
        readonly Text[] recordNames = new Text[3];
        readonly Image[] selected = new Image[3];
        float nextRefresh;

        void Start()
        {
            room=GetComponent<PracticeRoom>();
            session=PracticeSession.Get();
            treatment=GetComponent<TreatmentManager>();
            pulseWordmark=Resources.Load<Texture2D>("PulseWordmark");
            content=new GameObject("Spatial decision panel").transform;
            content.SetParent(transform,true);
            content.gameObject.SetActive(false);
        }

        public void Recall()
        {
            if (!room || !content) return;
            if (room.scenarioId<0 && !session.dashboard && !room.Paused) room.ToggleGallery();
            else if (!room.Assessment && !room.Suspended) room.RepeatInstruction();
            flow.Recall();
            RefreshPanel(true);
            Recenter();
        }

        public void Recenter()
        {
            if (!content || !Camera.main) return;
            Transform head=Camera.main.transform;
            var horizontal=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if (horizontal.sqrMagnitude<.001f) horizontal=Vector3.Cross(head.right,Vector3.up);
            if (session.dashboard && room.scenarioId < 0 && !room.Paused)
            {
                PositionReview(head, horizontal);
                return;
            }
            bool modal=room.Paused || room.result!=null || session.dashboard;
            var toward=modal ? horizontal.normalized : Quaternion.AngleAxis(27f,Vector3.up)*horizontal.normalized;
            content.SetPositionAndRotation(head.position+toward*(modal?1.62f:1.85f)-Vector3.up*.04f,
                Quaternion.LookRotation(toward));
        }

        void Update()
        {
            if (Time.unscaledTime>=nextRefresh || session.dashboard && room.scenarioId<0)
            {
                nextRefresh=Time.unscaledTime+.12f;
                RefreshPanel(VRInteractionManager.Active);
            }
            if (session.dashboard || desktopLens) UpdateReviewInput();
        }

        internal void RefreshPanel(bool visible)
        {
            if (!content) return;
            if (RhythmDrill.BlockInput)
            {
                if (content.gameObject.activeSelf) content.gameObject.SetActive(false);
                return;
            }
            bool dashboard=session.dashboard && room.scenarioId<0 && !session.loading;
            visible=flow.Show(visible || (dashboard && !room.Paused),room.Paused,dashboard,room.result!=null,room.scenarioId<0,
                room.GalleryVisible,room.CaseOpen,room.SelectingPatient,room.SelectingCondition,
                session.landingPreview || room.Talk && room.Talk.ControlsOpen);
            if (content.gameObject.activeSelf!=visible)
            {
                content.gameObject.SetActive(visible);
                if (visible) Recenter();
            }
            if (!visible) return;
            if (stage!=flow.Current || (stage==PanelMode.Hub && shelfVersion!=room.panelRevision) ||
                (stage==PanelMode.Recorded && showingRepeat!=room.Rehearsing) || stage==PanelMode.Arrive && introButton!=room.CanSkipTutorial)
            {
                bool changedStage=stage!=flow.Current;
                stage=flow.Current;
                if (changedStage) Recenter();
                Build();
            }
            if (stage==PanelMode.Hub && previewIcon) previewIcon.uvRect=room.PreviewUV;
            if (stage==PanelMode.Recorded && room.Rehearsing && exercisePrompt)
            {
                exercisePrompt.text=room.RehearsalPrompt;
                exerciseBar.rectTransform.sizeDelta=new Vector2(870*room.RehearsalProgress,12);
            }
            if (stage==PanelMode.Paused)
            {
                if (exitLabel && exitLabel.text!=room.PauseAction) RefreshSettings();
                return;
            }
            if (stage==PanelMode.Review) { RefreshReview(); return; }
            if (patientIdentity) patientIdentity.text=room.PatientPanelIdentity;
            if (stage==PanelMode.Arrive && body)
            {
                body.text=room.LocationBrief;
                if (routeTitle) routeTitle.text=room.RouteAction;
                if (arrivalGoal) arrivalGoal.text="Optional   ·   "+room.ArrivalObjective;
            }
            if (stage==PanelMode.Triage) RefreshPatients();
            if (stage==PanelMode.Decide) body.text=room.SearchFindings;
            if (stage==PanelMode.Care) { RefreshCare();RefreshSupplies(); }
        }

        void Build()
        {
            foreach (Transform child in content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            shelfVersion=room.panelRevision;
            showingRepeat=room.Rehearsing;
            exercisePrompt=null;previewIcon=null;
            overlay=null;
            trayPlane=null;
            tray=instrument=null;
            card=null;
            prioritize=null;
            patientIdentity=body=equipment=taskTitle=priorityLabel=handoffLabel=recordToggle=null;
            fill=null;
            if (stage==PanelMode.Paused) { BuildSettings();return; }
            if (stage==PanelMode.Review) { BuildReview();return; }
            if (stage==PanelMode.Care && !flow.CareDetails)
            {
                BuildCompactCare();
                BuildCareTools();
                overlay=FocusSurface.Mount(card,true);
                return;
            }
            string chapter=stage==PanelMode.Hub ? room.ProfileLabel :
                room.Assessment ? "Certification  ·  "+(session.round+1)+" of 5" : "Training";
            string title=stage switch {
                PanelMode.Hub=>room.ShelfTitle,
                PanelMode.Recorded when showingRepeat=>room.RehearsalTitle,
                PanelMode.Arrive=>room.Definition.location,
                PanelMode.Triage=>"Assess patients",
                PanelMode.Decide=>"Identify the condition",
                PanelMode.Care=>"Patient care",
                _=>room.Assessment?"Case recorded":"Training debrief"
            };
            string objective = stage==PanelMode.Arrive ? room.ArrivalObjective : "";
            float extra = string.IsNullOrEmpty(objective) ? 0 : 86;
            introButton=stage==PanelMode.Arrive && room.CanSkipTutorial;
            float height=stage==PanelMode.Arrive?(room.CanScout||introButton?566:472)+extra:stage==PanelMode.Recorded?(room.Assessment?600:700):876;
            card=new PulseSurface(content,title,Vector3.zero,flow.Personal?.0013f:.00114f,1000,height);
            card.Strip("Header",40,88,920,2,Line);
            card.Frame();
            card.Picture("PULSE",40,25,144,40,pulseWordmark);
            if (stage==PanelMode.Care)
            {
                Fit("Chapter",chapter,214,20,456,50,26,Mint);
                Select("Compact care","Compact",712,11,248,68,ToggleCareSize,out _);
            }
            else Fit("Chapter",chapter,215,20,745,50,26,Dim,false,TextAnchor.MiddleRight);
            Fit("Page title",title,40,100,920,60,43,Paper,true);
            card.Strip("Divider",40,170,920,2,Line);
            switch(stage)
            {
                case PanelMode.Hub: BuildHub(); break;
                case PanelMode.Arrive:
                    body=Fit("Location",room.LocationBrief,40,185,920,144,31,Paper);
                    arrivalGoal=extra>0 ? Fit("Optional goal","Optional   ·   "+objective,40,327,920,76,28,Mint) : null;
                    if (room.CanScout)
                        Select("Scout route",room.RouteAction,40,335+extra,introButton?570:920,78,room.ToggleScout,out routeTitle,true);
                    if (introButton) Button("Skip warm-up",room.CanScout?624:40,335+extra,room.CanScout?336:920,78,room.SkipTutorial);
                    ContactRow((room.CanScout||introButton?445:355)+extra);
                    break;
                case PanelMode.Triage: BuildPatients();break;
                case PanelMode.Decide: BuildDecision();break;
                case PanelMode.Care: BuildCare();BuildCareTools();break;
                case PanelMode.Recorded: if(showingRepeat) BuildRepeat(); else BuildRecord();break;
            }
            overlay=FocusSurface.Mount(card,true);
        }

        Text Fit(string name,string value,float x,float y,float w,float h,int size,Color tint,
            bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var text=card.Print(name,value,x,y,w,h,size,tint,bold,align,true);
            text.resizeTextForBestFit=true;
            text.resizeTextMaxSize=size;
            text.resizeTextMinSize=Math.Min(size,24);
            return text;
        }

        SpatialButton Select(string name,string label,float x,float y,float w,float h,Action run,
            out Text caption,bool primary=false,bool available=true)
        {
            var button=card.Press(name,x,y,w,h,primary?Mint:Sea,()=>
            {
                if (session.loading) return;
                run();
                if (!session.loading) RefreshPanel(true);
            });
            // Kept for editor dispatch verification. The seen plane itself
            // owns pointing, so a nearby table cannot block its buttons.
            button.GetComponent<Collider>().enabled=false;
            button.SetAvailable(available);
            caption=Fit("Label",label,x+16,y+5,w-32,h-10,31,!available?Dim:primary?Ink:Paper,primary,TextAnchor.MiddleCenter);
            return button;
        }

        SpatialButton Button(string name,float x,float y,float w,float h,Action run,bool primary=false,bool available=true)
            =>Select(name,name,x,y,w,h,run,out _,primary,available);

        void ContactRow(float y)
        {
            // The assessment has no coach. Keep both independent controls
            // available without exposing a disabled hint or an empty slot.
            bool guided=!room.Assessment;
            Button("Talk or use phone",40,y,guided?360:454,78,()=>room.Talk?.ToggleControls());
            if (guided) Button("Ask ROOK",412,y,248,78,room.AskRook);
            Select("Hide panel","Hide   ·   B / Y",guided?672:506,y,guided?288:454,78,()=>flow.Fold(),out _);
        }
        internal bool Covers(Vector3 from,Vector3 subject) => overlay && overlay.isActiveAndEnabled && card!=null &&
            FocusSurface.Between(card.root,from,subject);
        internal RectTransform CaptionObstacle => overlay && overlay.isActiveAndEnabled ? card?.root : null;
        internal bool OwnsSurface(Collider hit)=>hit && content && hit.transform.IsChildOf(content);
    }
}
