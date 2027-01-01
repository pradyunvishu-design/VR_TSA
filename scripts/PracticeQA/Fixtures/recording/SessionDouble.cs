using System;
using System.Collections;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; }
        public static Vector3 zero=>new Vector3(0,0,0);
        public static Vector3 up=>new Vector3(0,1,0);
        public static Vector3 down=>new Vector3(0,-1,0);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator*(Vector3 a,float f)=>new Vector3(a.x*f,a.y*f,a.z*f);
        public static Vector3 operator*(float f,Vector3 a)=>a*f;
    }
    public struct RaycastHit { public Vector3 point; }
    public class Transform
    {
        public Vector3 position, eulerAngles;
        public void SetParent(Transform parent,bool worldPositionStays) {}
        public Vector3 TransformPoint(Vector3 local)
        {
            float yaw=eulerAngles.y*MathF.PI/180f, c=MathF.Cos(yaw), s=MathF.Sin(yaw);
            return new Vector3(position.x+local.x*c+local.z*s,position.y+local.y,position.z-local.x*s+local.z*c);
        }
    }
    public class BoxCollider { public bool isTrigger; public Vector3 center, size; }
    public class Rigidbody { public bool isKinematic, useGravity; }
    public static class Physics
    {
        public static bool Raycast(Vector3 origin,Vector3 direction,out RaycastHit hit,float distance,int layerMask,
            QueryTriggerInteraction query)
        {
            hit=default;
            return false;
        }
    }
    public class RuntimeInitializeOnLoadMethodAttribute:Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType phase) {}
    }
    public class Collider { public T GetComponentInParent<T>() where T:class=>null; }
    public class GameObject
    {
        public Transform transform=new Transform();
        public GameObject(string name) {}
        public static object added;
        public static GameObject Find(string name)=>null;
        public static implicit operator bool(GameObject value)=>value!=null;
        public T AddComponent<T>() where T:new()
        {
            var value=new T();added=value;return value;
        }
    }
    public class MonoBehaviour
    {
        public GameObject gameObject=new("Host");
        public Transform transform=new Transform();
        internal static object active,display;
        public T GetComponent<T>() where T:class=>null;
        public T GetComponentInChildren<T>(bool includeInactive=false) where T:class=>null;
        public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:class=>Array.Empty<T>();
        public bool TryGetComponent<T>(out T value) where T:class,new()
        {
            value=new T();
            return true;
        }
        public static T FindAnyObjectByType<T>() where T:class => active as T ?? display as T;
        public static T[] FindObjectsByType<T>() where T:class => Array.Empty<T>();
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
    internal static class RhythmDrill { public static bool BlockInput => false; }
    // The recording fixture never raises trigger callbacks; it only needs the
    // type so PracticePortal can look for an existing walk-in volume.
    public class PortalEntryTrigger:UnityEngine.MonoBehaviour { public PracticePortal portal; }
    public class PracticePlayer:UnityEngine.MonoBehaviour
    {
        public bool Teleported;
        public UnityEngine.Vector3 At;
        public float Yaw;
        public void ReleaseView(){}
        public void Teleport(UnityEngine.Vector3 position,float yaw) { Teleported=true; At=position; Yaw=yaw; }
    }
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
    public sealed class LobbyConnections:UnityEngine.MonoBehaviour { public bool Ready,Adding,Failed; }
    public static class VRInteractionManager { public static bool Active; }
    public partial class PracticeSession
    {
        class Mute:UnityEngine.MonoBehaviour { public bool ScoreFading=>false; }
        Mute uiSounds=>null;
        void TravelSound() {}
        public void Activate() { Instance=this; }
    }
}
