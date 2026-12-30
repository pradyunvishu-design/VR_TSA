using System;
using System.IO;
using First180.Practice;
using First180.Practice.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Exercise the same guard and actual catalogue without starting the Editor.
namespace UnityEditor
{
    internal static class EditorApplication
    {
        internal static bool isPlaying, isPlayingOrWillChangePlaymode;
    }
}

namespace UnityEngine
{
    internal static class Application { internal static bool isBatchMode; }
}

namespace UnityEngine.SceneManagement
{
    internal struct Scene { internal string name; internal bool isDirty; }
    internal static class SceneManager
    {
        internal static Scene[] open;
        internal static int sceneCount => open.Length;
        internal static Scene GetSceneAt(int i) => open[i];
    }
}

namespace UnityEditor.SceneManagement
{
    internal static class StageUtility
    {
        internal static int stage;
        internal static int GetMainStageHandle() => 1;
        internal static int GetCurrentStageHandle() => stage;
    }
    internal sealed class SceneSetup
    {
        internal string path;
        internal bool isLoaded, isActive;
    }
    internal static class EditorSceneManager
    {
        internal static SceneSetup[] setup, restored;
        internal static SceneSetup[] GetSceneManagerSetup() => setup;
        internal static void RestoreSceneManagerSetup(SceneSetup[] s) => restored = s;
    }
}

internal class TestSceneSafety
{
    static int count;
    static void Check(bool ok, string why)
    {
        if (!ok) throw new Exception(why);
        count++;
    }
    static void Denied(Action a, string text)
    {
        try { a(); }
        catch (InvalidOperationException e)
        {
            Check(e.Message.Contains(text), "Wrong reason " + e.Message);
            return;
        }
        throw new Exception("Should refuse " + text);
    }

    static void TestRequests()
    {
        bool ran = false;
        string path = Path.Combine(Environment.CurrentDirectory,"pending.json");
        File.WriteAllText(path,"original");
        Application.isBatchMode = true;
        Check(!PracticeSceneSafety.Claim(path,"mac-hub"),"Batch consumed interactive request");
        Application.isBatchMode = false;
        foreach (string id in new[] { null, "", " ", "\t\n" })
            Check(!PracticeSceneSafety.Claim(path,id),"Blank token accepted");
        foreach (string id in new[] { "mac-hub", "capture-2", "inspect-3" })
        {
            Check(PracticeSceneSafety.Claim(path,id),"New action skipped");
            for (int i = 0; i < 10; i++)
                Check(!PracticeSceneSafety.Claim(path,id),"Duplicate request replayed");
        }
        Check(File.ReadAllText(path)=="original","Request file modified");
        // Failure is also final. A subsequent Editor load must not revisit a rejected action.
        SceneManager.open = new[] { new Scene(), new Scene { name="Notes", isDirty=true } };
        Check(PracticeSceneSafety.Claim(path,"unsafe"),"Missing request");
        Denied(()=>PracticeSceneSafety.WithSavedSetup(()=>ran=true),"Notes");
        SceneManager.open[1].isDirty = false;
        Check(!ran && !PracticeSceneSafety.Claim(path,"unsafe"),"Rejected request became live after save");
    }

    static void TestRestoration()
    {
        bool ran = false;
        var layout = EditorSceneManager.setup = new[] {
            new SceneSetup {path="Assets/A.unity", isLoaded=true},
            new SceneSetup {path="Assets/B.unity", isLoaded=true, isActive=true},
            new SceneSetup {path="Assets/C.unity", isLoaded=false}
        };
        for(int c=1; c<=7; ++c)
        {
            SceneManager.open = new Scene[c];
            for(int mask=0;mask<(1<<c);mask++)
            {
                for (int i=0;i<c;i++) SceneManager.open[i] = new Scene {name="Room"+i,isDirty=(mask & (1 << i))!=0};
                ran = false;
                EditorSceneManager.restored = null;
                Action verify = () => PracticeSceneSafety.WithSavedSetup(()=>ran=true);
                if(mask==0)
                {
                    verify();
                    Check(ran && ReferenceEquals(layout, EditorSceneManager.restored),"Saved layout lost");
                }
                else
                {
                    Denied(verify,"Room");
                    Check(!ran && EditorSceneManager.restored==null,"Affected another open scene");
                }
            }
        }
        SceneManager.open = new Scene[2];
        EditorSceneManager.restored = null;
        Denied(()=>PracticeSceneSafety.WithSavedSetup(()=>{
            EditorSceneManager.setup=Array.Empty<SceneSetup>();
            throw new InvalidOperationException("fixture failure");
        }),"fixture failure");
        var after = EditorSceneManager.restored;
        Check(ReferenceEquals(layout,after) && after[1].isActive && after[0].isLoaded && !after[2].isLoaded,
            "Failure lost original active scene or load states");
        EditorSceneManager.setup = layout;
        EditorSceneManager.restored = null;
        Denied(()=>PracticeSceneSafety.WithSavedSetup(()=>{
            SceneManager.open[0] = new Scene { name="New edit", isDirty=true };
        }), "New edit");
        Check(EditorSceneManager.restored==null,"Closed a scene dirtied by a callback");
        SceneManager.open = new Scene[1];
        foreach (var start in new[] { Array.Empty<SceneSetup>(), new[] { new SceneSetup {path=""} } })
        {
            EditorSceneManager.setup=start;
            ran=false;
            Denied(()=>PracticeSceneSafety.WithSavedSetup(()=>ran=true),"saved scene");
            Check(!ran,"Untitled scene discarded");
            Application.isBatchMode=true;
            PracticeSceneSafety.WithSavedSetup(()=>ran=true);
            Check(ran && EditorSceneManager.restored==null,"Empty batch scene blocked or improperly restored");
            Application.isBatchMode=false;
        }
    }

    static void Main(string[] args)
    {
        StageUtility.stage=1;
        string[] legal={ "FIRST180_Lobby", ScenarioCatalog.Hub };
        foreach (var name in legal) Check(File.Exists(Path.Combine(args[0],PracticeSceneSafety.PathFor(name))),name);
        foreach (var room in ScenarioCatalog.All)
            Check(File.Exists(Path.Combine(args[0],PracticeSceneSafety.PathFor(room.scene))),room.scene);
        foreach (var name in new[] { null,"","invalid","TrainingHub.unity","../Scenes/TrainingHub","/Other","first180_lobby" })
            Denied(()=>PracticeSceneSafety.PathFor(name),"Choose");
        EditorApplication.isPlaying=true;
        Denied(PracticeSceneSafety.RequireClean,"Edit Mode");
        EditorApplication.isPlaying=false;
        EditorApplication.isPlayingOrWillChangePlaymode=true;
        Denied(PracticeSceneSafety.RequireClean,"Edit Mode");
        EditorApplication.isPlayingOrWillChangePlaymode=false;
        StageUtility.stage=2;
        Denied(PracticeSceneSafety.RequireClean,"prefab");
        StageUtility.stage=1;
        TestRequests();
        TestRestoration();
        Console.WriteLine("PASS "+count+" managed scene safeguards, including 254 scene combinations, callback edits, reloads and exceptions.");
    }
}
