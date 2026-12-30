using UnityEngine;

namespace First180.Practice
{
    [RequireComponent(typeof(PracticeAudio))]
    public partial class PracticeRoom : MonoBehaviour
    {
        public int scenarioId=-1;
        public ScenarioConfig config;
        public bool earlyResponse;
        public string[] patientLabels={"A","B","C"};
        public GameObject incidentRoot;
        public PracticePatient[] patients;
        public Encounter encounter;
        [System.NonSerialized] public CaseResult result;
        public float elapsed, calmTime;
        public bool Paused { get; private set; }
        public void TogglePause()
        {
            resetConfirm=leaveConfirm=false;
            handoff.Cancel();
            Paused=!Paused;
            settingsPage=0;
            if (Paused && Talk) Talk.CancelInput();
            if (Paused && TryGetComponent<TreatmentManager>(out var care)) care.SuspendTouch();
        }
        // Leaving a window or headset cannot spend the learner's response time.
        internal void HoldForFocus()
        {
            if (!session || session.testMode || session.loading || Paused || result!=null || session.dashboard) return;
            TogglePause();
        }
        void OnApplicationFocus(bool active) { if (!active) HoldForFocus(); }
        void OnApplicationPause(bool paused) { if (paused) HoldForFocus(); }
        public bool EmergencyActive { get; private set; }
        public bool Suspended => Paused || result != null || (session && session.loading);
        public PatientManager Primary { get; private set; }
        public ScenarioRoutine Routine => routine;
        public RoomTalk Talk { get; private set; }
        public bool RevisingPriority { get; private set; }
        public bool RevisingDiagnosis { get; private set; }
        public bool SelectingPatient => encounter != null && (encounter.SelectedPatient < 0 || RevisingPriority);
        public bool SelectingCondition => encounter != null && !SelectingPatient &&
            (encounter.DiagnosedAs < 0 && !diagnosisDeferred || RevisingDiagnosis);
        ScenarioDefinition runtimeDefinition;
        public ScenarioDefinition Definition => scenarioId<0?null:runtimeDefinition??ScenarioCatalog.All[scenarioId];
        public string feedback="", observation="";
        public int PatientInSlot(int slot)
        {
            // Both interfaces list patient records alphabetically.
            return System.Array.IndexOf(patientLabels, ((char)('A' + slot)).ToString());
        }
        public int inspected=-1;
        public bool showHelp=true;
        float lastActionAt = -1f;
        string lastActionId;
        PracticeSession session;
        PracticeAudio audioSystem;
        RookInstructor instructor;
        ScenarioRoutine routine;
        public PulseCastStage CastStage { get; private set; }
        public VisitPlan Visit { get; private set; }
        float readySeconds;
        float visibleSeconds;
        float observationWait;
        bool promptedToLook;
        void Awake()
        {
            if (scenarioId < 0 || patients == null || patients.Length != 3) return;
            CastStage = gameObject.AddComponent<PulseCastStage>();
            CastStage.Capture(this);
        }
        void Start()
        {
            result=null;
            session=PracticeSession.Get();audioSystem=GetComponent<PracticeAudio>();
            if(scenarioId>=0)
            {
                VenueDesign.Apply(this);
                var bounds = config ? new IncidentBounds(config.onsetSeconds.x, config.onsetSeconds.y,
                    config.deteriorationPerSecond.x, config.deteriorationPerSecond.y, config.allowEarlyResponseVariant)
                    : IncidentBounds.Standard;
                Visit = session.director.Next(scenarioId, session.certification, bounds);
                runtimeDefinition = Visit.CreateDefinition(config ? config.certificationSeconds : 180f);
                earlyResponse = Visit.earlyResolution;
                encounter = new Encounter(scenarioId, session.certification, Definition);
                calmTime = Visit.openingSeconds;
                foreach(var p in patients)
                {
                    var state=p.GetComponent<PatientManager>();if(!state)state=p.gameObject.AddComponent<PatientManager>();
                    state.Initialize(this,p);
                    if (p.patientId == 0) Primary = state;
                }
                if (!session.certification)
                {
                    feedback = "Observe the room. I’ll guide you when someone needs help.";
                    instructor = gameObject.AddComponent<RookInstructor>();
                    instructor.Present(feedback,RookGesture.Attend);
                }
                PlacePatients();
                routine = ScenarioRoutine.StartFor(this);
                if (CastStage) CastStage.Mount(routine, Visit);
                InstallLayer();
                if (routine) routine.ConnectCast();
                if (TryGetComponent<TreatmentManager>(out var care))
                {
                    care.InstallCases(this);
                    care.FitPersonalGear(this);
                    if (scenarioId == 3) care.PrepareWorkshop(this);
                }
                VenueWayfinding.Apply(this);
                Talk=gameObject.AddComponent<RoomTalk>();
                Talk.Install(this);
            }
            if(incidentRoot) incidentRoot.SetActive(false);
        }
        void Update()
        {
            if (scenarioId<0 && !Paused && !session.dashboard && !session.loading &&
                PracticeInput.Down(KeyCode.H)) ToggleGallery();
            if (PracticeInput.Down(KeyCode.Escape) && !session.loading)
            {
                if (Talk && Talk.ControlsOpen) Talk.CloseControls();
                else TogglePause();
            }
            if(scenarioId<0 || Paused || result!=null || session.loading) return;
            if (instructor && PracticeInput.Down(KeyCode.H) && !(Talk && Talk.OwnsInput)) RepeatInstruction();
            if (Layer) Layer.Step(Time.deltaTime);
            if(!EmergencyActive)
            {
                calmTime -= Time.deltaTime;
                if (!routine || routine.ReadyForIncident) readySeconds += Time.deltaTime;
                if (calmTime <= 0f && readySeconds >= Visit.reactionSeconds)
                {
                    // A muted certification run also needs a perceptible first cue.
                    bool needsSight = Visit.RequiresSight(session.CanHearIncident && audioSystem && audioSystem.isActiveAndEnabled);
                    if (needsSight)
                    {
                        var eye = Camera.main;
                        visibleSeconds = LeadInView(eye) ? visibleSeconds + Time.deltaTime : 0f;
                        observationWait += Time.deltaTime;
                        if (instructor && eye && !promptedToLook && observationWait > 5f)
                        {
                            Vector3 relative = eye.transform.InverseTransformPoint(patients[0].transform.position);
                            string direction = relative.z < 0f ? "behind you" : relative.x < 0f ? "to your left" : "to your right";
                            instructor.Present("Explore the area " + direction + ". Watch how people move and breathe.");
                            promptedToLook = true;
                        }
                    }
                    if (!needsSight || visibleSeconds >= .15f) BeginEmergency();
                }
                return;
            }
            elapsed+=Time.deltaTime;
            if(session.certification && elapsed>=Definition.timeLimit) Complete(true);
        }
        public void BeginEmergency()
        {
            if(scenarioId<0 || EmergencyActive) return;
            if (routine) routine.InterruptForCare();
            EmergencyActive=true;elapsed=0;
            observation="";
            inspected = -1;
            foreach (var patient in patients) patient.GetComponent<PatientManager>().Begin();
            if (incidentRoot && !session.certification)
            {
                incidentRoot.transform.position = patients[0].transform.position + Vector3.up * 3.4f;
                incidentRoot.SetActive(true);
            }
            if (audioSystem) audioSystem.SignalIncident(patients[0].transform);
            if (Layer) Layer.Incident();
            feedback = session.certification ? "" : "Watch for a change in breathing, movement or appearance. Approach and check the person who needs help most.";
            PresentInstruction(RookGesture.Attend);
        }
        bool LeadInView(Camera eye)
        {
            if (!eye) return false;
            Transform patient = patients[0].transform;
            return Sight(eye,patient,true);
        }

        bool Sight(Camera eye,Transform person,bool onset)
        {
            if (!eye || !person) return false;
            var actor=CastStage ? CastStage.ActorFor(person) : null;
            if (actor && ((actor.Head && Visible(actor.Head.position)) ||
                (actor.Chest && Visible(actor.Chest.position)))) return true;
            return Visible(person.position+Vector3.up*(onset?1.28f:1.2f));

            bool Visible(Vector3 subject)
            {
                Vector3 origin=eye.transform.position;
                if (!onset && (subject-origin).sqrMagnitude>3.2f*3.2f) return false;
                Vector3 screen=eye.WorldToViewportPoint(subject);
                if (screen.z<=eye.nearClipPlane) return false;
                if (onset ? screen.x<.27f || screen.x>.71f || screen.y<.15f || screen.y>.83f :
                    screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1) return false;
                return !Physics.Linecast(origin,subject,out var hit,eye.cullingMask,QueryTriggerInteraction.Ignore) ||
                    hit.transform.IsChildOf(person);
            }
        }

        internal void RepeatInstruction()
        {
            if (instructor && !session.certification) instructor.Repeat();
        }
        void PresentInstruction(RookGesture cue=RookGesture.Explain)
        {
            if (!instructor || session.certification) return;
            instructor.Present(feedback,cue);
        }
        public const string SearchPrompt = "Walk up to someone and inspect them to record what you see.";
        public string SearchFindings => string.IsNullOrEmpty(observation) ? SearchPrompt : observation;
        public string LocationBrief => string.IsNullOrEmpty(observation) ? Definition.normal : observation;

        public bool CanObserve(Transform person) => Sight(Camera.main,person,false);

        public void InspectBystander(CrowdBystander bystander)
        {
            if (!bystander || Suspended || !SelectingPatient) return;
            inspected = -1;
            observation = CanObserve(bystander.transform) ? bystander.Observation : SearchPrompt;
        }
        public void Inspect(int id)
        {
            if(Suspended || id<0 || id>2 || encounter==null) return;
            if(!SelectingPatient && encounter.SelectedPatient!=id) return;
            if (!CanObserve(patients[id].transform))
            {
                if (SelectingPatient) inspected = CanReview(id) ? id : -1;
                observation = inspected < 0 ? SearchPrompt : lastFindings.Recall(id);
                if (CanReview(id))
                    encounter.Note("review:" + id, elapsed, "Reviewed earlier findings for patient " + patientLabels[id]);
                return;
            }
            if (!EmergencyActive)
            {
                observation = "They respond to you and continue with what they were doing.";
                return;
            }
            inspected=id;
            observation = lastFindings.Save(id,AtPatient(id));
            encounter.Note("inspect:" + id, elapsed, "Observed patient " + patientLabels[id]);
        }
        public bool PointerOverUI(Vector3 point)
        {
            if (Paused || result!=null || (session && (session.dashboard || session.loading))) return true;
            var hudPoint=new Vector2((point.x-HudLeft)/HudScale,(Screen.height-point.y)/HudScale);
            for(int i=0;i<drawnPanels.Count;i++) if(drawnPanels[i].Contains(hudPoint)) return true;
            if (!instructor) return false;
            var display=instructor.transform.Find("ROOK instructor display");
            if(!display || !display.GetComponent<Canvas>().isActiveAndEnabled) return false;
            var card=display.Find("Guidance") as RectTransform;
            return card && RectTransformUtility.RectangleContainsScreenPoint(card,point);
        }
    }
}
