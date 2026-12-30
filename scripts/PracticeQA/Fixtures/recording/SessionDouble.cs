using System;
using System.Collections;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute:Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType phase) {}
    }
    public class Collider { public T GetComponentInParent<T>() where T:class=>null; }
    public class GameObject
    {
        public GameObject(string name) {}
        public static object added;
        public T AddComponent<T>() where T:new()
        {
            var value=new T();added=value;return value;
        }
    }
    public class MonoBehaviour
    {
        public GameObject gameObject=new("Host");
        internal static object active,display;
        public T GetComponent<T>() where T:class=>null;
        public bool TryGetComponent<T>(out T value) where T:class,new()
        {
            value=new T();
            return true;
        }
        public static T FindAnyObjectByType<T>() where T:class => active as T ?? display as T;
        public bool Pending=>job!=null;
        protected static void DontDestroyOnLoad(object o) {}
        protected static void Destroy(object o) {}
        IEnumerator job;
        protected void StartCoroutine(IEnumerator run)
        {
            if (job!=null || !run.MoveNext()) throw new InvalidOperationException("Overlapping load or missing wait");
            job=run;
        }
        public void EndMissing()
        {
            if (job==null || job.MoveNext()) throw new Exception("Expected a rejected scene");
            job=null;
        }
        public void EndLoad()
        {
            try
            {
                if (!job.MoveNext()) throw new InvalidOperationException("Missed scene wait");
                SceneManager.current.isDone=true;
                if (job.MoveNext()) throw new InvalidOperationException("Missed completion");
            }
            finally { job=null; }
        }
        public static implicit operator bool(MonoBehaviour b)=>b!=null;
    }
    public static class Mathf
    {
        public static int Clamp(int a,int b,int c)=>Math.Clamp(a,b,c);
    }
    public static class PlayerPrefs
    {
        public static int Writes;
        public static int GetInt(string key,int d)=>d;
        public static void DeleteKey(string key)=>Writes++;
        public static void SetInt(string key,int v)=>Writes++;
        public static void Save()=>Writes++;
    }
    public static class Debug
    {
        public static string latest;
        public static int errors;
        public static void LogWarning(string value)=>throw new Exception(value);
        public static void Log(string value)=>latest=value;
        public static void LogException(Exception error,object context) { errors++; latest=error.Message; }
    }
    public static class Application
    {
        public static bool isFocused=true, streamed=true;
        public static bool CanStreamedLevelBeLoaded(string name)=>streamed;
        public static string persistentDataPath=>throw new Exception("Unexpected export");
    }
    public static class JsonUtility { public static string ToJson(object o,bool pretty)=>throw new Exception("Unexpected export"); }
    public static class Time { public static float realtimeSinceStartup=>0; public static float timeScale=1,unscaledTime,deltaTime=.05f;
        public static double realtimeSinceStartupAsDouble; }
    public static class Random { public struct State { public int index; } public static State state; }
}

namespace UnityEngine.SceneManagement
{
    public static class SceneManager
    {
        public static bool fail, returnNull;
        public static string latest;
        public sealed class Operation { public bool isDone; }
        public static Operation current;
        public static Operation LoadSceneAsync(string name)
        {
            if (fail) throw new InvalidOperationException("Simulated missing scene");
            if (returnNull) return null;
            latest=name;
            return current=new Operation();
        }
    }
}

namespace First180.Practice
{
    public class PracticePlayer:UnityEngine.MonoBehaviour { public void ReleaseView(){} }
    public partial class PracticeRoom:UnityEngine.MonoBehaviour
    {
        public PracticeSession session;
        public bool Paused;
        public int scenarioId;
        public CaseResult result;
        public Encounter encounter;
        public VisitPlan Visit;
        public TreatmentManager Talk=new(),Primary=new();
        public bool EmergencyActive;
        public float elapsed;
        public void TogglePause() { CancelPauseDecision(); Paused=!Paused; }
    }
    public sealed class LobbyConnections:UnityEngine.MonoBehaviour { public bool Ready,Adding; }
    public static class VRInteractionManager { public static bool Active; }
    public partial class PracticeSession
    {
        class Mute:UnityEngine.MonoBehaviour { public bool ScoreFading=>false; }
        Mute uiSounds=>null;
        void TravelSound() {}
        public void Activate() { Instance=this; }
    }
}
