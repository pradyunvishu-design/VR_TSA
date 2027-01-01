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
        [System.NonSerialized] public Encounter encounter;
        [System.NonSerialized] public CaseResult result;
        public float elapsed, calmTime;
        public bool Paused { get; private set; }
        public void TogglePause()
        {
            CancelPauseDecision();
            handoff.Cancel();
            Paused=!Paused;
            if (audioSystem)
            {
                if (Paused) audioSystem.SelectSound();
                else audioSystem.BackSound();
            }
            opportunity=default;
            settingsPage=0;
            if (Paused && Talk) Talk.CancelInput();
            if (Paused && TryGetComponent<TreatmentManager>(out var care)) care.SuspendTouch();
        }
        // Leaving a window or headset cannot spend the learner's response time.
        internal void HoldForFocus()
        {
            if (RhythmDrill.Active || !session || session.testMode || session.Presenting || session.loading || Paused || result!=null || session.dashboard) return;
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
                FixtureFit.Apply(this);
                var bounds = config ? new IncidentBounds(config.onsetSeconds.x, config.onsetSeconds.y,
                    config.deteriorationPerSecond.x, config.deteriorationPerSecond.y, config.allowEarlyResponseVariant)
                    : IncidentBounds.Standard;
                Visit = session.DrawVisit(scenarioId, bounds);
                runtimeDefinition = Visit.CreateDefinition(config ? config.certificationSeconds : 180f);
                earlyResponse = Visit.earlyResolution;
                encounter = new Encounter(scenarioId, session.certification, Definition);
                session.RegisterVisit(Visit,encounter);
                calmTime = Visit.openingSeconds;
                foreach(var p in patients)
                {
                    var state=p.GetComponent<PatientManager>();if(!state)state=p.gameObject.AddComponent<PatientManager>();
                    state.Initialize(this,p);
                    if (p.patientId == 0) Primary = state;
                }
                if (!session.certification)
                {
                    feedback = RookBrief.Opening(scenarioId);
                    instructor = gameObject.AddComponent<RookInstructor>();
                    FitRook();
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
                    if (Assessment && !StationStock.Install(this, care))
                        Debug.LogWarning("PULSE retained the original cart setup. Review stock before assessment.", this);
                }
                VenueWayfinding.Apply(this);
                InstrumentDeck.Install(this);
                ArrivalCourt.Install(this, session);
                StartStory();
                Talk=gameObject.AddComponent<RoomTalk>();
                Talk.Install(this);
                if (session.Presenting) Talk.UseScriptedControls();
                if (audioSystem) audioSystem.Connect(Talk);
                focusCare=gameObject.AddComponent<FocusedCare>();
            }
            if(incidentRoot) incidentRoot.SetActive(false);
        }
        void Update()
        {
            if (RhythmDrill.BlockInput) return;
            if (scenarioId>=0)
            {
                bool wasRehearsing=Rehearsing;
                TickRehearsal();
                if (wasRehearsing || Rehearsing) return;
                if (!session.loading && !Paused && !session.Presenting && !session.certification && result==null) TickStory();
            }
            else if (!Paused && !session.Presenting) ShowCelebration();
            if (!session.Presenting && scenarioId<0 && !Paused && !session.dashboard && !session.loading &&
                !EditingName && PracticeInput.Down(KeyCode.H)) ToggleGallery();
            if (!session.Presenting && PracticeInput.Down(KeyCode.Escape) && !session.loading)
            {
                if (Talk && Talk.ControlsOpen) Talk.CloseControls();
                else TogglePause();
            }
            if(scenarioId<0 || Paused || result!=null || session.loading) return;
            if (!session.Presenting && instructor && PracticeInput.Down(KeyCode.H) && !(Talk && Talk.OwnsInput))
            {
                if (CaseOpen) RepeatInstruction();
                else instructor.Ask();
            }
            if (Layer) Layer.Step(Time.deltaTime);
            if (ExploreStep()) return;
            TickVisit();
            CheckPendingInspection();
        }
        void TickVisit()
        {
            bool ongoing=EmergencyActive;
            if (!CaseOpen) WalkOrientation();
            // The first frame of the incident is still time zero. A hidden
            // incident must continue to age while the visitor finds the person.
            if (!ongoing) return;
            elapsed+=Time.deltaTime;
            if(session.certification && elapsed>=Definition.timeLimit) Complete(true);
        }
        public void BeginEmergency()
        {
            if(scenarioId<0 || EmergencyActive) return;
            CloseRoute();
            if (Talk) Talk.EndOrdinaryConversation();
            if (routine) routine.InterruptForCare();
            EmergencyActive=true;elapsed=0;
            observationLeft=0;
            contacted=false;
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
            if (actor && actor.Head && actor.Chest)
                return Visible(actor.Head.position) || Visible(actor.Chest.position);
            return Visible(person.position+Vector3.up*(onset?1.28f:1.2f));

            bool Visible(Vector3 subject)
            {
                Vector3 origin=eye.transform.position;
                if (!onset && (subject-origin).sqrMagnitude>3.2f*3.2f) return false;
                Vector3 screen=eye.WorldToViewportPoint(subject);
                if (screen.z<=eye.nearClipPlane) return false;
                if (onset ? screen.x<.27f || screen.x>.71f || screen.y<.15f || screen.y>.83f :
                    screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1) return false;
                if (IncidentWindow.Screened(scenarioId,Position3(origin),Position3(subject)) ||
                    onset && BlockedAtArrival(eye,subject)) return false;
                return !Physics.Linecast(origin,subject,out var hit,eye.cullingMask,QueryTriggerInteraction.Ignore) ||
                    hit.transform.IsChildOf(person);
            }
        }

        internal void RepeatInstruction()
        {
            if (instructor && !session.certification) instructor.Repeat();
        }
        internal void AskRook()
        {
            if (instructor && !session.certification) instructor.Ask();
        }
        internal bool AskRookInView(Transform eye, out string hint)
        {
            hint="";
            if (!eye || !instructor || session.certification || result!=null) return false;
            var audio=GetComponent<PracticeAudio>();
            var body=audio ? audio.robot : null;
            if (!body || !body.gameObject.activeInHierarchy) return false;
            Vector3 to=body.position-eye.position;
            float range=to.magnitude;
            if (range<0.4f || range>4.2f) return false;
            if (Vector3.Dot(eye.forward,to/range)<.91f) return false;
            hint="H / E  Ask ROOK";
            return true;
        }
        void PresentInstruction(RookGesture cue=RookGesture.Explain)
        {
            if (!instructor || session.certification) return;
            instructor.Present(feedback,cue);
        }
        public const string SearchPrompt = "Walk up to someone and inspect them to record what you see.";
        public string SearchFindings => string.IsNullOrEmpty(observation) ? SearchPrompt : observation;

        public bool CanObserve(Transform person) => Sight(Camera.main,person,false);

        public void InspectBystander(CrowdBystander bystander)
        {
            if (!bystander || Suspended || !SelectingPatient) return;
            inspected = -1;
            if (!EmergencyActive) { observation=OrdinaryFinding(bystander.transform); return; }
            bool present=CanObserve(bystander.transform);
            if (present) AcknowledgeSituation();
            observation = present ? bystander.Observation : SearchPrompt;
        }
        public void Inspect(int id)
        {
            if(Suspended || id<0 || id>2 || encounter==null) return;
            if(!SelectingPatient && encounter.SelectedPatient!=id) return;
            if (!EmergencyActive) { observation=OrdinaryFinding(patients[id].transform); return; }
            if (!CanObserve(patients[id].transform))
            {
                if (SelectingPatient) inspected = CanReview(id) ? id : -1;
                observation = inspected < 0 ? SearchPrompt : lastFindings.Recall(id);
                if (CanReview(id))
                    encounter.Note("review:" + id, elapsed, "Reviewed earlier findings for patient " + patientLabels[id]);
                return;
            }
            AcknowledgeSituation();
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
