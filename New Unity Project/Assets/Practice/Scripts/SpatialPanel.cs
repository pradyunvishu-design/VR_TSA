using System;
using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    // The board stays in the room until recalled. World-space button colliders work with either hand ray.
    public partial class SpatialPanel : MonoBehaviour
    {
        const float Width = 1.36f;
        PracticeRoom room;
        PracticeSession session;
        TreatmentManager treatment;
        Transform content;
        RectTransform typeArea;
        Material backing, buttonFace;
        Font font;
        Texture2D pulseWordmark;
        Text body, patientIdentity;
        SpatialButton prioritize;
        readonly SpatialButton[] inspectButtons = new SpatialButton[3];
        readonly Text[] recordNames = new Text[3];
        readonly bool[] reviewing = new bool[3];
        string stage = "";
        float nextRefresh;
        int page;
        bool showingObservation;

        void Start()
        {
            room=GetComponent<PracticeRoom>();
            session=PracticeSession.Get();
            treatment=GetComponent<TreatmentManager>();
            pulseWordmark=Resources.Load<Texture2D>("PulseWordmark");
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shader=Resources.Load<Shader>("PracticePanelSurface");
            backing=new Material(shader){color=new Color(.025f,.05f,.075f)};
            buttonFace=new Material(shader){color=new Color(.055f,.24f,.27f)};
            content=new GameObject("Spatial decision panel").transform;
            content.SetParent(transform,true);
            content.gameObject.SetActive(false);
        }

        public void Recall()
        {
            if (room && room.scenarioId<0 && !session.dashboard && !room.Paused)
            {
                room.ToggleGallery();
                RefreshPanel(true);
            }
            else if (room && !room.Assessment && !room.Suspended) room.RepeatInstruction();
            Recenter();
        }

        public void Recenter()
        {
            if (!content || !Camera.main) return;
            Transform head=Camera.main.transform;
            var horizontal=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if (horizontal.sqrMagnitude < .001f) horizontal=Vector3.Cross(head.right,Vector3.up);
            bool modal=room.Paused || room.result!=null || session.dashboard;
            var towardBoard=modal ? horizontal.normalized : Quaternion.AngleAxis(24f,Vector3.up)*horizontal.normalized;
            content.SetPositionAndRotation(head.position+towardBoard*(modal?1.62f:1.85f),Quaternion.LookRotation(towardBoard));
        }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh=Time.unscaledTime+.15f;
            RefreshPanel(VRInteractionManager.Active);
        }

        internal void RefreshPanel(bool visible)
        {
            if (!content) return;
            if (room.Talk && room.Talk.ControlsOpen && !room.Suspended) visible=false;
            if (session.landingPreview && !room.Suspended && !session.dashboard) visible=false;
            if (room.scenarioId<0 && room.GalleryVisible && !session.dashboard && !room.Paused)
                visible=false;
            if (content.gameObject.activeSelf!=visible)
            {
                content.gameObject.SetActive(visible);
                if (visible) Recenter();
            }
            if (!visible) return;
            string next=room.Paused?"paused":session.dashboard?"dashboard":room.result!=null?"result":
                room.scenarioId<0?"hub":!room.EmergencyActive?"normal":room.SelectingPatient?"triage":
                room.SelectingCondition?"diagnose":"care";
            if (stage!=next)
            {
                stage=next;
                page=0;
                showingObservation=false;
                Recenter();
                Build();
            }
            if (stage=="paused")
            {
                if (confirm && Time.unscaledTime-armedAt>6) RefreshSettings();
                return;
            }
            if (prioritize) prioritize.SetAvailable(room.CanPrioritize(room.inspected));
            if (stage=="triage")
                for (int id=0; id<inspectButtons.Length; id++)
                {
                    bool present=room.CanObserve(room.patients[id].transform);
                    bool saved=!present && room.CanReview(id);
                    inspectButtons[id].SetAvailable(present || saved);
                    if (saved==reviewing[id]) continue;
                    reviewing[id]=saved;
                    recordNames[id].text=(saved?"Review patient ":"Inspect patient ")+room.patientLabels[id];
                }
            if (patientIdentity) patientIdentity.text=room.PatientPanelIdentity;
            body.text=Body();
        }

        Text Label(string value,float left,float top,float width,float height,int fontSize, bool bold=false)
        {
            var go=new GameObject("Panel label",typeof(RectTransform),typeof(Text));
            var rect=(RectTransform)go.transform;
            rect.SetParent(typeArea,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(left,top);
            rect.sizeDelta=new Vector2(width,height);
            var text=go.GetComponent<Text>();
            text.font=font; text.fontSize=fontSize;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.color=Color.white; text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=24; text.resizeTextMaxSize=fontSize;
            text.text=value;
            return text;
        }

        SpatialButton Button(string label,int row,Action action,bool available=true,int record=-1)
        {
            float y=.055f-row*.117f;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=label;go.transform.SetParent(content,false);
            go.transform.localPosition=new Vector3(0,y,-.02f);
            go.transform.localScale=new Vector3(Width-.12f,.101f,.02f);
            go.GetComponent<Collider>().isTrigger=true;
            go.GetComponent<Renderer>().sharedMaterial=buttonFace;
            var button=go.AddComponent<SpatialButton>(); button.action=action;button.SetAvailable(available);
            var title=Label(label,-575,y*1000+48,1150,96,36);
            title.alignment=TextAnchor.MiddleLeft;
            if(record>=0) { recordNames[record]=title; reviewing[record]=false; }
            return button;
        }

        void Build()
        {
            foreach (Transform child in content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            overlay=null;
            if (stage=="paused") { BuildSettings(); return; }
            prioritize=null;
            patientIdentity=null;
            var bg=GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name="Panel backing";bg.transform.SetParent(content,false);
            bg.transform.localScale=new Vector3(Width,1.33f,.018f);
            bg.GetComponent<Renderer>().sharedMaterial=backing;
            bg.GetComponent<Collider>().isTrigger=true;

            var canvasObject=new GameObject("Panel typography",typeof(RectTransform),typeof(Canvas));
            typeArea=(RectTransform)canvasObject.transform;
            typeArea.SetParent(content,false);typeArea.sizeDelta=new Vector2(1360,1330);
            typeArea.localScale=Vector3.one*.001f;
            typeArea.localPosition=Vector3.back*.034f;
            canvasObject.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            string title=stage switch {
                "hub"=>"Training hub","paused"=>"Paused","normal"=>room.Definition.location,
                "triage"=>"Patient assessment","diagnose"=>"Identify the condition","care"=>session.certification?"Certification":"Guided practice",
                "dashboard"=>page==0?"Certification results":ScenarioCatalog.All[session.results[page-1].scenario].title,
                _=>session.certification?"Case recorded":"Training debrief"
            };
            var logo = new GameObject("PULSE",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            logo.rectTransform.SetParent(typeArea,false);
            logo.rectTransform.anchoredPosition = new Vector2(495,566);
            logo.rectTransform.sizeDelta = new Vector2(216,60);
            logo.texture = pulseWordmark;
            logo.raycastTarget = false;
            Label(title,-600,608,950,82,49,true);
            bool tall=stage=="care"||stage=="result"||stage=="dashboard"||stage=="normal";
            bool hasPatient=stage=="triage" || stage=="diagnose" || stage=="care";
            if (hasPatient)
            {
                patientIdentity=Label(room.PatientPanelIdentity,-595,506,1184,50,32,true);
                patientIdentity.color=new Color(.42f,.94f,.83f);
            }
            float bodyTop=hasPatient?438:497;
            body=Label("",-595,bodyTop,1184,tall?(hasPatient?527:590):(hasPatient?298:363),35);
            if (stage=="hub")
            {
                for(int i=0;i<5;i++){int id=i;Button(ScenarioCatalog.All[i].title+"   "+session.best[i]+"%",i,()=>session.StartTraining(id));}
                Button(session.CanCertify?"Start certification":"Certification locked",5,()=>session.StartCertification(),session.CanCertify);
            }
            else if(stage=="normal")
            {
                Button("Talk and training phone",4,()=>room.Talk?.ToggleControls());
            }
            else if(stage=="triage")
            {
                for(int slot=0;slot<3;slot++)
                {
                    int id=room.PatientInSlot(slot);
                    inspectButtons[id]=Button("Inspect patient "+room.patientLabels[id],slot,()=>{room.Inspect(id);RefreshPanel(true);},record:id);
                }
                prioritize=Button("Prioritize inspected patient",3,()=>room.ChoosePatient(room.inspected),room.CanPrioritize(room.inspected));
                if(room.RevisingPriority) Button("Keep current selection",4,room.ReturnToCare);
                Button("Talk and training phone",5,()=>room.Talk?.ToggleControls());
            }
            else if(stage=="diagnose")
            {
                for(int i=0;i<5;i++){int id=i;Button(ScenarioCatalog.All[i].title,i,()=>room.Diagnose(id));}
                Button("Continue care",5,room.ReturnToCare);
            }
            else if(stage=="care")
            {
                Button("View patient record",2,()=>showingObservation=!showingObservation);
                Button("Change patient",3,room.ReviewPatient);
                Button("Review condition",4,room.ReviewDiagnosis);
                if(session.certification) Button("Finish case and hand over",5,()=>room.Complete());
                else Button("Return to hub",5,()=>session.BackToHub());
            }
            else if(stage=="result")
            {
                if(session.certification) Button(session.round==4?"View final results":"Continue to next case",3,()=>session.Next());
                else {Button("Retry training",3,()=>session.StartTraining(room.scenarioId));Button("Return to hub",4,()=>session.BackToHub());}
            }
            else if(stage=="dashboard")
            {
                if (session.results.Count>0)
                {
                    Button(page==0?"Review first case":page==session.results.Count?"Back to summary":"Review next case",2,()=>{
                        page=(page+1)%(session.results.Count+1);Build();body.text=Body();
                    });
                }
                Button("Export analytics",3,()=>session.Export());
                Button("Return to hub",4,()=>session.BackToHub());
            }
        }

        string Body()
        {
            switch(stage)
            {
                case "hub": return "Earn 100% in every scenario to unlock certification.\n\nWalk up to a scenario or point and press trigger. Move with the left stick, turn with the right. One controller? Move forward or back and tilt sideways to turn. Click either stick to pause. Hold and release to teleport. B or Y recalls the panel.";
                case "normal": return room.LocationBrief+
                    "\n\nFace someone. Tap A or X to talk or use the phone. Hold to speak when enabled. Click a stick for settings.";
                case "triage": case "diagnose": return room.SearchFindings;
                case "care":
                    string detail=showingObservation?"Patient record\n"+room.RecordedFinding:session.certification
                        ?"Elapsed "+room.elapsed.ToString("0")+" s  /  Limit "+room.Definition.timeLimit+" s"
                        :room.TrainingStepLabel+"\n"+room.CurrentTrainingInstruction;
                    string area=treatment.AimedArea;
                    string status=treatment.held?treatment.held.name+(area.Length>0?"    /    "+area:"")+"\n"+treatment.status:"Grip to pick up equipment. Hold the trigger at the body target. Release grip to return it.";
                    return detail+"\n\n"+status;
                case "result": return session.certification?"Case "+(session.round+1)+" of 5 recorded.":"Score  "+room.result.score+"%\nErrors  "+room.result.mistakes+"\nActions  "+room.result.stepsCompleted+" / "+room.result.stepsRequired+"\n\n"+(room.result.score==100?"Scenario mastered.":"Earn 100% to master this scenario.");
                case "dashboard":
                    string result;
                    if(page==0) result=AnalyticsManager.Summary(session.results);
                    else
                    {
                        var r=session.results[page-1];
                        result="Case "+page+" of "+session.results.Count+"\nPrioritization  "+r.priority+"%      Diagnosis  "+r.diagnosis+"%\nTreatment quality  "+r.quality+"%      Efficiency  "+r.efficiency+"%\nCorrect actions  "+r.correctActions+"      Incorrect  "+r.incorrectActions+"\nCritical mistakes  "+r.criticalMistakes+"\nFirst response  "+(r.events.Count==0?"No response":r.firstActionSeconds.ToString("0.0")+" s")+"      Total  "+r.seconds.ToString("0.0")+" s\nPatient  "+(r.patientStabilized?"Stabilized":r.patientWorsened?"Worsened":"Monitored");
                    }
                    if(session.exportStatus.Length>0) result+="\n"+(session.exportStatus.StartsWith("Export failed",StringComparison.Ordinal)?"Export failed.":"Analytics saved on this device.");
                    return result;
                default: return "";
            }
        }

        internal bool OwnsSurface(Collider hit) => hit && hit.transform.parent==content;

        void OnDestroy()
        {
            if (backing) Destroy(backing);
            if (buttonFace) Destroy(buttonFace);
        }
    }
}
