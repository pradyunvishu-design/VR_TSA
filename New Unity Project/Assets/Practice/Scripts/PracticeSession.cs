using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public partial class PracticeSession : MonoBehaviour
    {
        public static PracticeSession Instance { get; private set; }
        public bool certification, dashboard;
        public EmergencyDirector director { get; private set; } = new EmergencyDirector();

#if UNITY_EDITOR
        // Isolated Editor checks replay the same visit draws, independent of the
        // date. This API never ships in a Player and never grants mastery.
        public void SeedVerification(int seed)
        {
            if (!testMode || loading) throw new InvalidOperationException("Set up checks in an idle test session.");
            director = new EmergencyDirector(seed);
        }

        public void VerifySingleCase(int id)
        {
            if (!testMode || loading || (uint)id>=5u) throw new InvalidOperationException("Invalid test visit.");
            certification=true;
            dashboard=false;
            results.Clear();
            round=0;
            order=new int[5];
            for (int i=0;i<order.Length;i++) order[i]=(id+i)%order.Length;
            pendingId=id;
            hasHubReturn=false;hubReturnScenario=-1;hubReturnLatched=false;
            Load(ScenarioCatalog.All[id].scene);
        }
#endif
        bool transitioning;
        internal bool LastLoadComplete { get; private set; }
        internal LobbyConnections loadingHub;
        public bool loading => transitioning || (loadingHub && !loadingHub.Ready);
#if !PULSE_TESTS
        float travelFx;
        string travelLabel;
        bool travelArrival;
#endif
        [NonSerialized] public bool testMode;
        // The gallery doorway (or staffed station) the learner last used to start
        // a room. It survives the scene reload so leaving a case returns them to
        // the same entrance instead of the hub overview spawn.
        [NonSerialized] public bool hasHubReturn;
        [NonSerialized] public Vector3 hubReturnPosition;
        [NonSerialized] public float hubReturnYaw;
        // Scenario of the exhibit doorway that was restored, or -1 for the
        // staffed station. A restored doorway ignores entry until the learner
        // has stepped out of its volume, so returning never bounces them back.
        [NonSerialized] public int hubReturnScenario = -1;
        [NonSerialized] public bool hubReturnLatched;
        internal const float DoorwayStandOff = 2.85f;
        internal const float StationStandOff = 1.65f;
        public int pendingId=-1, round;
        public int[] order;
        public int[] best = new int[5];
        public readonly List<CaseResult> results = new List<CaseResult>();
        public string exportStatus="";
        public const string PrefPrefix="First180Practice.v1.training.";
        public const string WingPrefPrefix="First180Practice.v1.wing.";
        public FieldWingProgress wing=new FieldWingProgress();
        [NonSerialized] public int latestWingNote=-1;
        [NonSerialized] public float wingNoticeUntil;
        public bool WingComplete => wing.Complete;
        public bool CollectWingNote(int id)
        {
            if (Presenting || !wing.Collect(id)) return false;
            if (!testMode)
            {
                PlayerPrefs.SetInt(WingPrefPrefix+id,1);
                PlayerPrefs.Save();
            }
            latestWingNote=id;
            wingNoticeUntil=Time.realtimeSinceStartup+7f;
            return true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance=null; }
        public static PracticeSession Get()
        {
            if(Instance==null) new GameObject("Practice Session (persistent)").AddComponent<PracticeSession>();
            return Instance;
        }
        void Awake()
        {
            if(Instance!=null && Instance!=this) { Destroy(gameObject);return; }
            Instance=this;
            DontDestroyOnLoad(gameObject);
            LoadSettings();
            for(int i=0;i<5;i++) best[i]=Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix+i,0),0,100);
            int notes=0;
            for(int i=0;i<FieldWingProgress.Count;i++) if(PlayerPrefs.GetInt(WingPrefPrefix+i,0)==1) notes|=1<<i;
            wing.Restore(notes);
        }
        public bool CanCertify => !Presenting && PracticeRules.CanCertify(best);
        public void StartTraining(int id)
        {
            if(Presenting || loading || id<0 || id>=5) return;
            certification=false;dashboard=false;results.Clear();exportStatus="";pendingId=id;
            hubReturnLatched=false;
            CaptureGalleryEntrance(id);
            Load(ScenarioCatalog.All[id].scene);
        }
        public bool StartCertification()
        {
            if(!CanCertify || loading) return false;
            certification=true;dashboard=false;results.Clear();exportStatus="";round=0;
            order=PracticeRules.ShuffledOrder(new System.Random());pendingId=order[round];
            hubReturnLatched=false;
            CaptureCertificationEntrance();
            Load(ScenarioCatalog.All[pendingId].scene);
            return true;
        }
        // Walking through a doorway or pressing its prompt records that exact
        // exhibit. Selecting a room from the training record or HUD resolves
        // the same doorway so the return trip always reads as "back outside
        // this room" rather than an unexplained teleport across the gallery.
        internal void RememberHubEntrance(PracticePortal portal)
        {
            if (!portal || portal.returnToHub || portal.certification) return;
            Vector3 position = portal.transform.TransformPoint(new Vector3(0f, .1f, -DoorwayStandOff));
            hubReturnPosition = position;
            // Exhibits face outward into the hall, so standing in front of one
            // to re-enter the gallery means looking back along its own forward
            // axis. Face the learner into the hall instead of at the glass.
            hubReturnYaw = portal.transform.eulerAngles.y + 180f;
            hubReturnScenario = portal.scenarioId;
            hubReturnLatched = false;
            hasHubReturn = true;
        }
        void CaptureGalleryEntrance(int id)
        {
            foreach (var portal in FindObjectsByType<PracticePortal>())
            {
                if (portal && !portal.certification && !portal.returnToHub && portal.scenarioId == id)
                {
                    RememberHubEntrance(portal);
                    return;
                }
            }
        }
        void CaptureCertificationEntrance()
        {
            var station = GameObject.Find("Gallery | training record");
            hubReturnScenario = -1;
            hubReturnLatched = false;
            if (!station)
            {
                // Certification launched outside the gallery has no station to
                // return to. Fall back to the hub's authored overview spawn.
                hasHubReturn = false;
                return;
            }
            hubReturnPosition = station.transform.TransformPoint(new Vector3(0f, .1f, -StationStandOff));
            hubReturnYaw = station.transform.eulerAngles.y + 180f;
            hasHubReturn = true;
        }
        internal bool IsLatchedReturnDoorway(PracticePortal portal) =>
            hubReturnLatched && hasHubReturn && portal && !portal.returnToHub && !portal.certification &&
            hubReturnScenario >= 0 && portal.scenarioId == hubReturnScenario;
        internal void ReleaseHubReturnLatch() => hubReturnLatched = false;
        internal void RestoreHubEntrance(PracticePlayer player)
        {
            if (!player || !hasHubReturn || dashboard) return;
            Vector3 position = hubReturnPosition;
            if (Physics.Raycast(position + Vector3.up * 1.25f, Vector3.down, out var floor, 6f,
                    ~0, QueryTriggerInteraction.Ignore))
                position.y = floor.point.y + .1f;
            player.Teleport(position, hubReturnYaw);
            hubReturnLatched = hubReturnScenario >= 0;
        }
        public void Record(CaseResult result)
        {
            if (Presenting)
            {
                if (!exiting && !recording.Receive(result))
                    throw new InvalidOperationException("The recording rejected an unrelated or duplicate result.");
                return;
            }
            if (result == null || result.scenario < 0 || result.scenario >= best.Length || dashboard) return;
            if (certification && (order == null || round >= order.Length || results.Count != round ||
                order[round] != result.scenario || results.Exists(x => x.scenario == result.scenario))) return;
            if (!certification && results.Count != 0) return;
            results.Add(result);
            if(!certification)
            {
                int earned = result.completed && result.patientStabilized && result.mistakes == 0 ?
                    result.score : Math.Min(99, result.score);
                best[result.scenario] = Mathf.Clamp(Math.Max(best[result.scenario], earned), 0, 100);
                if(!testMode){PlayerPrefs.SetInt(PrefPrefix+result.scenario,best[result.scenario]);PlayerPrefs.Save();}
            }
            Export();
        }
        public void Next()
        {
            if (Presenting || loading || dashboard || results.Count == 0 || (certification && results.Count != round + 1)) return;
            if(certification && ++round<5)
            {
                pendingId=order[round];Load(ScenarioCatalog.All[pendingId].scene);
            }
            else { dashboard=true;Load(ScenarioCatalog.Hub); }
        }
        public void BackToHub()
        {
            if(Presenting || loading) return;
            certification=false;dashboard=false;pendingId=-1;Load(ScenarioCatalog.Hub);
        }
        public void Load(string scene)
        {
            if(Presenting || loading) return;
            StartCoroutine(LoadAsync(scene));
        }
        System.Collections.IEnumerator LoadAsync(string scene)
        {
            transitioning=true;
            LastLoadComplete=false;
#if !PULSE_TESTS
            travelArrival=false;
            travelLabel = TravelLabel(scene);
            travelFx=0f;
#endif
            try
            {
                TravelSound();
                yield return null;
#if !PULSE_TESTS
                if (!testMode)
                {
                    while (travelFx < 1f)
                    {
                        travelFx = Mathf.MoveTowards(travelFx, 1f, Time.unscaledDeltaTime / .32f);
                        yield return null;
                    }
                }
#endif
                float latest=Time.realtimeSinceStartup+.16f;
                while (uiSounds && uiSounds.ScoreFading && Time.realtimeSinceStartup<latest) yield return null;
                var operation=SceneManager.LoadSceneAsync(scene);
                if (operation==null) yield break;
                while (!operation.isDone) yield return null;
                LastLoadComplete=true;
#if !PULSE_TESTS
                travelArrival=true;
                travelFx=1f;
#endif
#if !PULSE_TESTS
                if (!testMode)
                {
                    while (travelFx > 0f)
                    {
                        travelFx = Mathf.MoveTowards(travelFx, 0f, Time.unscaledDeltaTime / .42f);
                        yield return null;
                    }
                }
#endif
            }
            finally
            {
                transitioning=false;
#if !PULSE_TESTS
                travelFx=0f;
                travelArrival=false;
#endif
            }
        }

#if !PULSE_TESTS
        string TravelLabel(string scene)
        {
            if (scene == ScenarioCatalog.Hub) return dashboard ? "TRAINING RECORD" : "TRAINING LOBBY";
            for (int i = 0; i < ScenarioCatalog.All.Length; i++)
                if (ScenarioCatalog.All[i].scene == scene) return ScenarioCatalog.All[i].title.ToUpperInvariant();
            return "NEXT LOCATION";
        }
#endif

#if !PULSE_TESTS
        void OnGUI()
        {
            if (travelFx <= .001f || testMode) return;
            float t = Mathf.Clamp01(travelFx);
            Color prev = GUI.color;
            var full = new Rect(0, 0, Screen.width, Screen.height);
            GUI.color = new Color(.01f, .03f, .05f, .82f * t);
            GUI.DrawTexture(full, Texture2D.whiteTexture);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float size = Mathf.Lerp(140f, 280f, travelArrival ? 1f - t : t);
            var ring = new Rect(Screen.width * .5f - size * .5f, Screen.height * .5f - size * .5f, size, size);
            GUI.color = new Color(.20f, .92f, .84f, (.16f + .10f * pulse) * t);
            GUI.DrawTexture(ring, Texture2D.whiteTexture);
            float scan = Mathf.Repeat(Time.unscaledTime * .55f, 1f);
            GUI.color = new Color(.45f, .96f, .90f, .18f * t);
            GUI.DrawTexture(new Rect(0, Screen.height * scan, Screen.width, 3f), Texture2D.whiteTexture);
            var inner = new Rect(ring.x + 10, ring.y + 10, ring.width - 20, ring.height - 20);
            GUI.color = new Color(.01f, .03f, .05f, .92f * t);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);
            GUI.color = new Color(.20f, .92f, .84f, .95f * t);
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };
            label.normal.textColor = new Color(.72f, 1f, .96f, .98f * t);
            GUI.Label(new Rect(0, Screen.height * .5f - 54, Screen.width, 28), travelArrival ? "ARRIVING" : "DEPLOYING", label);
            var title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 28, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(.95f, .99f, 1f, .98f * t);
            GUI.Label(new Rect(0, Screen.height * .5f - 20, Screen.width, 40), travelLabel ?? "", title);
            var sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            sub.normal.textColor = new Color(.62f, .82f, .84f, .9f * t);
            GUI.Label(new Rect(0, Screen.height * .5f + 24, Screen.width, 24), travelArrival ? "Scan the scene and act fast" : "Preparing simulation", sub);
            GUI.color = prev;
        }
#endif
        [Serializable] class Report
        {
            public string generatedUtc,mode,scope="PULSE practice simulation. No medical qualification is issued.";
            public ReviewTotals totals;
            public int[] trainingBest;
            public List<CaseResult> cases;
        }
        public void Export()
        {
            if(Presenting || testMode)return;
            try
            {
                string path=Path.Combine(Application.persistentDataPath,"First180Practice");
                exportStatus=WriteReport(path);
            }
            catch(Exception error) { exportStatus="Export failed: "+error.Message;Debug.LogWarning(exportStatus); }
        }
        internal string WriteReport(string directory)
        {
            if (Presenting) throw new InvalidOperationException("A demonstration cannot export a learner report.");
            Directory.CreateDirectory(directory);
            var report=new Report
            {
                generatedUtc=DateTime.UtcNow.ToString("o"),
                mode=certification?"Certification":"Training",
                trainingBest=best,
                cases=results,
                totals=ReviewTotals.Read(results,certification)
            };
            // Do not replace a complete five-case debrief when a later run has only just started.
            string stem=!certification ? "latest-training" :
                report.totals.assessmentComplete ? "latest-certification" : "in-progress-certification";
            string file=Path.Combine(directory,stem+".json");
            File.WriteAllText(file,JsonUtility.ToJson(report,true));
            return file;
        }
        public void ResetTraining()
        {
            if (Presenting) return;
            for(int i=0;i<5;i++) { best[i]=0; if (!testMode) PlayerPrefs.DeleteKey(PrefPrefix+i); }
            if (!testMode) PlayerPrefs.Save();
        }
    }
}
