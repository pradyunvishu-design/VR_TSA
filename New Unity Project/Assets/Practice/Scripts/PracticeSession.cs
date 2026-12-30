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
            Load(ScenarioCatalog.All[id].scene);
        }
#endif
        bool transitioning;
        internal bool LastLoadComplete { get; private set; }
        internal LobbyConnections loadingHub;
        public bool loading => transitioning || (loadingHub && !loadingHub.Ready);
        [NonSerialized] public bool testMode;
        public int pendingId=-1, round;
        public int[] order;
        public int[] best = new int[5];
        public readonly List<CaseResult> results = new List<CaseResult>();
        public string exportStatus="";
        public const string PrefPrefix="First180Practice.v1.training.";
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
        }
        public bool CanCertify => !Presenting && PracticeRules.CanCertify(best);
        public void StartTraining(int id)
        {
            if(Presenting || loading || id<0 || id>=5) return;
            certification=false;dashboard=false;results.Clear();exportStatus="";pendingId=id;
            Load(ScenarioCatalog.All[id].scene);
        }
        public bool StartCertification()
        {
            if(!CanCertify || loading) return false;
            certification=true;dashboard=false;results.Clear();exportStatus="";round=0;
            order=PracticeRules.ShuffledOrder(new System.Random());pendingId=order[round];
            Load(ScenarioCatalog.All[pendingId].scene);
            return true;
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
            try
            {
                TravelSound();
                float latest=Time.realtimeSinceStartup+.16f;
                yield return null;
                while (uiSounds && uiSounds.ScoreFading && Time.realtimeSinceStartup<latest) yield return null;
                var operation=SceneManager.LoadSceneAsync(scene);
                if (operation==null) yield break;
                while (!operation.isDone) yield return null;
                LastLoadComplete=true;
            }
            finally { transitioning=false; }
        }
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
