// Inert substitutes for Unity objects used by the guard methods. The fixture is
// compiled outside the project in a disposable process with its own filesystem.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    static class Application
    {
        public static bool runInBackground;
        public static string dataPath => Path.Combine(Environment.CurrentDirectory,"Project","Assets");
        public static string persistentDataPath => Path.GetFullPath("learner");
    }
    static class Time { public static float timeScale=1, realtimeSinceStartup; }
    static class Random { public static int state=11; }
    public struct Vector3 { public float x,y,z; }
    static class Debug
    {
        public static readonly List<string> messages=new List<string>();
        public static void Log(string text)=>messages.Add(text);
        public static void LogError(string text)=>messages.Add(text);
        public static void LogWarning(string text)=>messages.Add(text);
        public static void LogException(Exception error)=>messages.Add(error.Message);
    }
}
namespace UnityEditor
{
    static class EditorApplication
    {
        public static bool isPlaying=true, isPlayingOrWillChangePlaymode=true, isPaused;
    }
}

public class Handle { public static implicit operator bool(Handle value)=>value!=null; }
public class EmergencyDirector { }
public partial class PracticeSession : Handle
{
    public static readonly CaseResult Prior=new CaseResult{scenario=2};
    public static readonly PracticeSession Live=new PracticeSession();
    public static PracticeSession Instance=Live;
    public bool testMode, certification, dashboard, muted, loading;
    bool Guest => false;
    int Slot => 1;
    string Key(string key)=>key;
    void SettleProgress(CaseResult r,bool found) { }
    void WriteStat(string key,int value){ if(!testMode && !Guest) { Storage.SetInt(key,value); Storage.Save(); } }
    public bool Presenting { get; set; }
    public int pendingId=-1, round;
    public string exportStatus="prior";
    public int[] best={96,99,0,100,55}, order={1,2,3,4,0};
    public readonly List<CaseResult> results=new List<CaseResult>{Prior};
    public EmergencyDirector director {get; private set;}=new EmergencyDirector();
    public bool hasHubReturn;
    public Vector3 hubReturnPosition;
    public float hubReturnYaw;
    public int hubReturnScenario=-1;
    public bool hubReturnLatched;
    public First180.Practice.FieldWingProgress wing=new First180.Practice.FieldWingProgress();
    public int latestWingNote=-1;
    public float wingNoticeUntil;
}
public class Transform : Handle
{
    public Transform parent;
    public ResponderHand glove;
    public bool IsChildOf(Transform other)=>this==other || parent!=null && parent.IsChildOf(other);
    public T GetComponentInChildren<T>(bool includeInactive) where T:class=>glove as T;
}
public class ResponderHand : Handle { public Transform ToolAnchor; public bool Valid=true; }
public class TreatmentTool : Handle
{
    public string actionId="preserve";
    public bool Held, StationGrip, Accessible=true;
    public Transform transform=new Transform();
    public Handle Art=new Handle();
    public ResponderHand Glove;
}
public class Station : Handle { public bool Valid=true; }
public class TreatmentManager
{
    public Station RecoveryStation;
    public TreatmentTool RecoveryHandle;
    public bool AvailableTool(TreatmentTool item)=>item.Accessible && !item.Held;
}
public partial class PracticeRoom : Handle
{
    public PracticeRoom encounter=>this;
    public bool secured, RecoveryRequired;
    public readonly List<(string action,int sample)> events=new List<(string,int)>();
    public bool Has(string action)=>action=="tourniquet" && secured;
}

partial class SmokeChecks
{
    static void Need(bool ok,string reason) { if (!ok) throw new Exception(reason); }
    static void Throws<T>(Action run,string reason) where T:Exception
    {
        try { run(); }
        catch (T error) when (error.Message.Contains(reason)) { return; }
        throw new Exception("Expected rejection: "+reason);
    }

    static void ReportPaths()
    {
        string root=Path.GetFullPath("cache");
        Directory.CreateDirectory(root);
        const string final="latest-certification.json";
        string prior=Path.Combine(root,final);
        File.WriteAllText(prior,"protected");
        var dirs=new HashSet<string>();
        string Write(string folder,string name)
        {
            Need(Path.GetDirectoryName(folder)==root && dirs.Add(folder) &&
                 Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any(),"Private folder");
            string file=Path.Combine(folder,name);
            File.WriteAllText(file,"fixture");
            return file;
        }
        for (int i=0; i<4; ++i)
            Need(TemporaryReport(root,d=>Write(d,final))=="fixture","Full report");
        foreach (string name in new[]{"in-progress-certification.json","latest-training.json"})
            Throws<InvalidDataException>(()=>TemporaryReport(root,d=>Write(d,name)),"five-case");
        Throws<IOException>(()=>TemporaryReport(root,d=>{ Write(d,final); throw new IOException("partial write"); }),
            "partial write");
        Throws<InvalidDataException>(()=>TemporaryReport(root,d=>prior),"five-case");
        Throws<IOException>(()=>TemporaryReport("",d=>prior),"cache");
        Need(!Directory.EnumerateDirectories(root).Any(),"Report directory leaked");
        string extra=null;
        TemporaryReport(root,d=>
        {
            var file=Write(d,final);
            extra=Path.Combine(d,"leave-me-alone");
            File.WriteAllText(extra,"unknown");
            return file;
        });
        Need(File.ReadAllText(extra)=="unknown","Removed unexpected file");
        if (!OperatingSystem.IsWindows())
        {
            string sibling=Path.GetFullPath("other");
            Directory.CreateDirectory(sibling);
            string other=Path.Combine(sibling,final);
            File.WriteAllText(other,"protected sibling");
            Throws<InvalidDataException>(()=>TemporaryReport(root,d=>
            {
                var file=Path.Combine(d,final);
                File.CreateSymbolicLink(file,prior);
                return file;
            }),"five-case");
            Throws<InvalidDataException>(()=>TemporaryReport(root,d=>
            {
                Directory.Delete(d);
                Directory.CreateSymbolicLink(d,sibling);
                return Path.Combine(d,final);
            }),"five-case");
            Need(File.ReadAllText(other)=="protected sibling","Linked directory was followed");
        }
        Need(File.ReadAllText(prior)=="protected","Prior report was touched");
        Console.WriteLine("PASS isolated report success, partial, interruption, outside path, unknown-file and prior-report guards");
    }

    static void AnchorsAndRecovery()
    {
        var left=new Transform();
        var right=new Transform();
        var tool=new TreatmentTool{Held=true};
        tool.transform.parent=left;
        Need(AttachedTo(tool,left) && !AttachedTo(tool,right),"Bare grip");
        var anchor=new Transform{parent=new Transform{parent=left}};
        left.glove=tool.Glove=new ResponderHand{ToolAnchor=anchor};
        Need(!AttachedTo(tool,left),"Missed the glove anchor");
        tool.transform.parent=anchor;
        Need(AttachedTo(tool,left) && !AttachedTo(tool,right),"Anchored grip");
        anchor.parent=right;
        Need(!AttachedTo(tool,left),"Cross-hand anchor");
        tool.Held=false;
        Need(!AttachedTo(tool,right),"Returned tool");
        var room=new PracticeRoom();
        var care=new TreatmentManager();
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"secured band");
        room.secured=true;
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"outside");
        room.events.Add(("recovery_unavailable",0));
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"blocked");
        room.RecoveryRequired=true;
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"accessible");
        care.RecoveryStation=new Station();
        care.RecoveryHandle=tool;
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"accessible");
        tool.StationGrip=true;
        tool.Accessible=false;
        Throws<InvalidOperationException>(()=>RequiredRecoveryTool(room,care),"accessible");
        tool.Accessible=true;
        Need(RequiredRecoveryTool(room,care)==tool,"Working station");
        Console.WriteLine("PASS exact hand ownership and required recovery delivery checks");
    }

    readonly object waitMarker=new object();
    int disposed;
    string outcome;
    void StartAndLoad()
    {
        var s=PracticeSession.Live;
        s.loading=true;
        var loading=WaitForLoad(s);
        Need(loading.MoveNext(),"Should wait for a pending scene");
        Time.realtimeSinceStartup+=61;
        Throws<TimeoutException>(()=>loading.MoveNext(),"Pending scenario");
        s.loading=false;
        Need(!WaitForLoad(s).MoveNext(),"Unnecessary scene wait");
    }
    IEnumerator Exercise(PracticeSession s,int[] priorBest)
    {
        try
        {
            Need(s.testMode && s.best.All(x=>x==0) && s.results.Count==0 && s.order==null,"Isolation");
            Need(persistent && priorBest.SequenceEqual(new[]{96,99,0,100,55}),"Wrong baseline or test ownership");
            s.Record(Perfect());
            Need(s.best[0]==100 && s.results.Count==1,"Real mastery path");
            s.Export();
            s.ResetTraining();
            Need(s.best.All(x=>x==0) && Storage.Writes==0,"Real profile write during the test");
            s.results.Clear();
            s.order=null;
            s.certification=s.dashboard=s.muted=true;
            s.pendingId=s.round=4;
            s.exportStatus="fixture";
            Time.timeScale=2;
            Application.runInBackground=true;
            UnityEngine.Random.state=55;
            yield return Inner();
            yield return null;
        }
        finally { disposed++; }
    }
    IEnumerator Inner()
    {
        try
        {
            yield return waitMarker;
            if (outcome=="failure") throw new InvalidOperationException("nested failure");
            if (outcome=="prerequisite") Require(false,"missing tool");
        }
        finally { disposed++; }
    }
    void Run(string outcome)
    {
        var s=PracticeSession.Live;
        var prior=s.best;
        var order=s.order;
        var director=s.director;
        Debug.messages.Clear();
        this.outcome=outcome;
        var run=Start();
        Need(run.MoveNext() && run.Current==waitMarker,"Wait instruction");
        Need(s.testMode && s.best!=prior && s.director!=director,"Bounded test scope");
        Throws<InvalidOperationException>(()=>new PracticeSession.VerificationScope(s),"Another verification");
        if (outcome=="cancel") OnDisable();
        if (outcome=="dispose") ((IDisposable)run).Dispose();
        else while (run.MoveNext()) { }
        OnDisable();
        Need(!s.testMode && s.best==prior && s.best[0]==96 && s.order==order && s.director==director &&
            s.results.SequenceEqual(new[]{PracticeSession.Prior}) && s.pendingId==-1 && s.round==0 && !s.muted &&
            !s.dashboard && !s.certification && s.exportStatus=="prior","Session not restored");
        Need(disposed==2 && Time.timeScale==1 && !Application.runInBackground && UnityEngine.Random.state==11 &&
            !UnityEditor.EditorApplication.isPlaying,
            "Leaked nested state");
        Need(Debug.messages.Contains("PRACTICE_RUNTIME_SMOKE=PASS")== (outcome=="pass"),"Incorrect success");
        Need(Debug.messages.Count(m=>m.StartsWith("PRACTICE_RUNTIME_SMOKE=FAIL"))==(outcome=="pass"?0:1),
            "Missing or repeated failure");
        if (outcome=="prerequisite") Need(Debug.messages.Any(m=>m.Contains("missing tool")),"Missing reason");
        CheckEvidence(outcome);
    }
    static void Main()
    {
        Need(File.Exists("SmokeChecks.dll") && File.Exists("Guards.cs") && !Directory.Exists("Design") && !Directory.Exists("output") &&
            !Directory.Exists("cache") && !Directory.Exists("other"),"Use the isolated test launcher");
        Directory.CreateDirectory("Design/PracticeDevelopment");
        DesktopChecks.Verify();
        OrientationChecks.Verify();
        ReportPaths();
        AnchorsAndRecovery();
        new SmokeChecks().StartAndLoad();
        LaunchChecks();
        Console.WriteLine("PASS nested waits, cancellation, disposal, exceptions, prerequisites and restored session");
    }
}
