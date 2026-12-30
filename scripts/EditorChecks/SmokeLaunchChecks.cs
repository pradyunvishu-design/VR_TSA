// Exercise the production admission check, coroutine and learner methods with
// a disposable scene graph. No Unity or OS preferences are opened here.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CaseResult
{
    public int scenario, mistakes, score;
    public bool completed, patientStabilized;
}
static class Storage
{
    public static int Writes;
    public static void SetInt(string key,int value)=>Writes++;
    public static void Save()=>Writes++;
    public static void DeleteKey(string key)=>Writes++;
}
public partial class PracticeSession
{
    const string PrefPrefix="test-only.";
    class Recording { public bool Receive(CaseResult result)=>throw new Exception("Live recording"); }
    readonly Recording recording=new Recording();
    readonly bool exiting=false;
    public bool isActiveAndEnabled=true;
    public LobbyConnections loadingHub;
    string WriteReport(string folder) { Storage.Writes++; return "spy"; }
}
public sealed class LobbyConnections : Handle
{
    public bool Ready=true, isActiveAndEnabled=true;
    public HubObject gameObject;
}
public sealed class HubObject { public Scene scene; }
public sealed class Scene { public string name; public bool isLoaded=true; }
public partial class PracticeRoom
{
    public HubObject gameObject;
    public bool isActiveAndEnabled=true, Paused;
    public int scenarioId=-1;
}
static class SceneManager
{
    public static Scene active, gallery;
    public static Scene GetActiveScene()=>active;
    public static Scene GetSceneByName(string name)=>name==gallery.name ? gallery : new Scene{isLoaded=false};
}
static class ScenarioCatalog { public const string Hub="TrainingHub"; }
static class Mathf { public static int Clamp(int i,int a,int b)=>Math.Clamp(i,a,b); }

partial class SmokeChecks : Handle
{
    const string History="Design/PracticeDevelopment/runtime-verification.txt";
    static readonly Dictionary<string,string> evidence=new();
    static PracticeRoom[] rooms;
    static SmokeChecks queued;
    GameObject gameObject;
    bool persistent, destroyedComponent, destroyedHost;
    sealed class GameObject
    {
        public GameObject(string name) { }
        public T AddComponent<T>() where T:SmokeChecks,new()
        {
            var item=new T{gameObject=this};
            queued=item;
            return item;
        }
    }
    void DontDestroyOnLoad(object item) { Need(item==gameObject,"Unexpected owner"); persistent=true; }
    void Destroy(object item)
    {
        destroyedHost|=item==gameObject;
        destroyedComponent|=item==this;
        if (queued==this) queued=null;
    }
    static T FindAnyObjectByType<T>() where T:class=>queued as T;
    static T[] FindObjectsByType<T>()=>rooms.Cast<T>().ToArray();
    static CaseResult Perfect()=>new CaseResult{score=100,completed=true,patientStabilized=true};
    static void Hub()
    {
        queued=null;
        Debug.messages.Clear();
        EditorApplication.isPlaying=EditorApplication.isPlayingOrWillChangePlaymode=true;
        EditorApplication.isPaused=false;
        Time.timeScale=1;
        SceneManager.active=new Scene{name=ScenarioCatalog.Hub};
        SceneManager.gallery=new Scene{name="FIRST180_Lobby"};
        var host=new HubObject{scene=SceneManager.active};
        rooms=new[]{new PracticeRoom{gameObject=host}};
        var session=PracticeSession.Instance=PracticeSession.Live;
        session.isActiveAndEnabled=true;
        session.testMode=session.Presenting=session.loading=session.dashboard=session.certification=false;
        session.pendingId=-1;
        session.loadingHub=new LobbyConnections{gameObject=host};
    }
    static void Admissions()
    {
        var live=PracticeSession.Live;
        var best=live.best;
        var invalid=new (Action change,string cause)[]
        {
            (()=>EditorApplication.isPlaying=false,"Play Mode"),
            (()=>EditorApplication.isPlayingOrWillChangePlaymode=false,"Play Mode"),
            (()=>EditorApplication.isPaused=true,"Resume Play Mode"),
            (()=>Time.timeScale=0,"normal speed"),
            (()=>PracticeSession.Instance=null,"active practice session"),
            (()=>live.isActiveAndEnabled=false,"active practice session"),
            (()=>live.testMode=true,"idle session"),
            (()=>live.Presenting=true,"idle session"),
            (()=>live.certification=true,"idle session"),
            (()=>live.dashboard=true,"idle session"),
            (()=>live.loading=true,"finish loading"),
            (()=>live.pendingId=2,"finish loading"),
            (()=>SceneManager.active.name="Training_Airway","TrainingHub"),
            (()=>SceneManager.active.isLoaded=false,"TrainingHub"),
            (()=>rooms=Array.Empty<PracticeRoom>(),"TrainingHub"),
            (()=>rooms=new[]{rooms[0],new PracticeRoom{scenarioId=3}},"TrainingHub"),
            (()=>rooms[0].scenarioId=0,"TrainingHub"),
            (()=>rooms[0].isActiveAndEnabled=false,"TrainingHub"),
            (()=>rooms[0].gameObject.scene=new Scene{name="Other"},"TrainingHub"),
            (()=>rooms[0].Paused=true,"paused TrainingHub"),
            (()=>live.loadingHub=null,"unavailable"),
            (()=>live.loadingHub.gameObject=new HubObject(),"unavailable"),
            (()=>live.loadingHub.Ready=false,"unavailable"),
            (()=>SceneManager.gallery.isLoaded=false,"unavailable")
        };
        foreach (bool capture in new[]{false,true})
        foreach (bool delayed in new[]{false,true})
        foreach (var (change,cause) in invalid)
        {
            Hub();
            if (delayed) Need(TryQueue(capture),"Idle queue");
            change();
            var flags=(live.Presenting,live.testMode,live.dashboard,live.certification,live.pendingId,live.loading);
            var playing=EditorApplication.isPlaying;
            if (delayed)
            {
                var runner=queued;
                Need(!runner.Start().MoveNext() && runner.destroyedHost && !runner.persistent,"Late rejection");
                runner.OnDisable();
            }
            else Need(!TryQueue(capture),"Rejected "+cause);
            Need(Debug.messages.Single().StartsWith("PRACTICE_RUNTIME_SMOKE=FAIL") &&
                Debug.messages.Single().Contains(cause) && queued==null && playing==EditorApplication.isPlaying &&
                (live.Presenting,live.testMode,live.dashboard,live.certification,live.pendingId,live.loading)==flags &&
                live.best==best && live.results.Single()==PracticeSession.Prior && !Directory.Exists("output"),
                "A rejected context changed the learner or editor: "+cause);
        }
        Hub();
        var attached=new SmokeChecks{gameObject=new GameObject("Unrelated host")};
        Need(!attached.Start().MoveNext() && !attached.destroyedHost && attached.destroyedComponent &&
            EditorApplication.isPlaying && !live.testMode,"Unowned host was taken over");
        Hub();
        Need(TryQueue(false),"Initial command");
        var first=queued;
        Need(!TryQueue(true) && queued==first && !first.documentCorrection,"Replaced a pending command");
        Console.WriteLine($"PASS {invalid.Length*4} command and startup rejections, duplicate and accidental attachment");
    }

    static void CheckEvidence(string outcome)
    {
        const string tag="PRACTICE_RUNTIME_REPORT=";
        var logs=Debug.messages.Where(m=>m.StartsWith(tag)).ToArray();
        Need(File.ReadAllText(History)=="prior evidence" && Storage.Writes==0,"Historical or profile write");
        foreach (var item in evidence) Need(File.ReadAllText(item.Key)==item.Value,"Prior smoke output changed");
        if (outcome is "cancel" or "dispose" or "unwritable")
        {
            Need(logs.Length==0,"Incomplete run advertised a report");
            if (outcome=="unwritable") Need(Debug.messages.Any(m=>m.Contains("Could not write smoke results")),"I/O failure hidden");
            return;
        }
        string path=logs.Single().Substring(tag.Length);
        string body=File.ReadAllText(path);
        Need(Path.GetDirectoryName(path)==Path.GetFullPath("output/practice-verification") &&
            Path.GetFileName(path).StartsWith("runtime-verification-") && path.EndsWith(".txt") &&
            body.Contains("Editor automation: "+(outcome=="pass"?"PASS":"FAIL")) &&
            body.Contains("manual controller gestures not tested") &&
            (outcome!="failure" || body.Contains("nested failure")) &&
            (outcome!="prerequisite" || body.Contains("missing tool")),"Evidence path or result");
        evidence.Add(path,body);
    }
    static void LaunchChecks()
    {
        File.WriteAllText(History,"prior evidence");
        // A control learner goes through the same fake storage sinks outside the
        // scope so a disconnected spy cannot accidentally satisfy isolation.
        var control=new PracticeSession();
        control.results.Clear();
        control.Record(Perfect());
        Need(Storage.Writes==3,"Record spy disconnected");
        control.ResetTraining();
        Need(Storage.Writes==9,"Reset spy disconnected");
        Storage.Writes=0;
        Admissions();
        void Test(string outcome,bool capture=false)
        {
            Hub();
            Need(TryQueue(capture) && queued.documentCorrection==capture,"Idle launch");
            queued.Run(outcome);
        }
        File.WriteAllText("output","existing file");
        Test("unwritable");
        Need(File.ReadAllText("output")=="existing file","Replaced an unrelated file");
        File.Delete("output");
        if (!OperatingSystem.IsWindows())
        {
            var other=Path.GetFullPath("private");
            Directory.CreateDirectory(other);
            foreach (var directory in new[]{"output","output/practice-verification"})
            {
                if (directory!="output") Directory.CreateDirectory("output");
                Directory.CreateSymbolicLink(directory,other);
                Test("unwritable");
                Need(!Directory.EnumerateFileSystemEntries(other).Any(),"Linked folder was followed");
                Directory.Delete(directory);
            }
        }
        foreach (var path in new[]{"pass","failure","prerequisite","cancel","dispose"}) Test(path);
        Test("pass",true);
        Need(evidence.Count==4 && Directory.GetFiles("output/practice-verification").Length==4,"Lost prior attempts");
        Console.WriteLine("PASS idle and capture queue, Record/Export/ResetTraining spies, independent reports and output errors");
    }
}
