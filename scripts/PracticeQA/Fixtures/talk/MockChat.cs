// Minimal managed room. Test the actual conversation logic with synthetic input and actors.
// There is no microphone, sound, visual output, native device lifecycle or renderer in this test.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using First180.Practice;
using V=System.Numerics.Vector3;

namespace UnityEngine
{
    public sealed class DisallowMultipleComponent:Attribute {}
    public enum KeyCode { C,V,G,T,Backspace,Return,Alpha0=48,Alpha1 }
    static class Time { public static int frameCount => (int)(time*90); public static float time, deltaTime; public static float unscaledTime=>time; }
    static class Application { public static bool isFocused=true; }
    public class Object
    {
        public static List<Object> entities=new();
        public static implicit operator bool(Object o)=>o!=null;
        public static T FindAnyObjectByType<T>() where T:Object=>entities.OfType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>() where T:Object=>entities.OfType<T>().ToArray();
    }
    public class GameObject:Object
    {
        public int scene=>0;
        public bool activeInHierarchy=true;
        public void SetActive(bool active)=>activeInHierarchy=active;
        public T AddComponent<T>() where T:MonoBehaviour,new()
        {
            var obj=new T();
            entities.Add(obj);
            return obj;
        }
    }
    public class Transform:Object
    {
        public GameObject gameObject=new();
        public Vector3 position,forward=new(0,0,1);
        public bool IsChildOf(Transform p)=>ReferenceEquals(this,p);
    }
    public class MonoBehaviour:Object
    {
        public bool isActiveAndEnabled=true;
        public Transform transform=new();
        public GameObject gameObject=>transform.gameObject;
        public T GetComponent<T>() where T:Object=>FindAnyObjectByType<T>();
    }
    public class Camera:MonoBehaviour { public static Camera main=new(); }
    public struct Vector3
    {
        public V value;
        public Vector3(float x,float y,float z){value=new V(x,y,z);}
        public float sqrMagnitude=>value.LengthSquared();
        public static Vector3 up=>new(0,1,0);
        public static Vector3 zero=>default;
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(){value=a.value+b.value};
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new(){value=a.value-b.value};
        public static Vector3 operator*(Vector3 a,float b)=>new(){value=a.value*b};
        public static float Dot(Vector3 a,Vector3 b)=>V.Dot(a.value,b.value);
    }
    public static class Mathf { public static float Min(float x,float y)=>Math.Min(x,y); }
    public struct Ray { public Vector3 origin,direction; public Ray(Vector3 a,Vector3 d){origin=a;direction=d;} }
    public enum QueryTriggerInteraction { Ignore, Collide }
    public struct Hit { public Transform transform; }
    public static class Physics
    {
        public const int DefaultRaycastLayers=-1;
        public static Transform block,aim;
        public static bool Linecast(Vector3 a,Vector3 b,out Hit hit,int mask,QueryTriggerInteraction mode)
        { hit=new(){transform=block}; return block; }
        public static bool Raycast(Ray ray,out Hit hit,float distance,int mask,QueryTriggerInteraction mode)
        { hit=new(){transform=aim}; return aim; }
    }
}

namespace UnityEngine.XR
{
    public enum XRNode { RightHand }
    public static class CommonUsages { public static int primaryButton=>0; }
    public class SimDevice
    {
        public bool isValid=true,down;
        public bool TryGetFeatureValue(int button,out bool pressed){pressed=down;return isValid;}
    }
    public static class InputDevices
    {
        public static SimDevice right=new(),left=new(){isValid=false};
        public static SimDevice GetDeviceAtXRNode(XRNode node)=>right;
    }
}
namespace First180.Practice
{
    static class PracticeInput
    {
        public static KeyCode? key;
        public static bool Held(KeyCode k)=>key==k;
        public static bool Down(KeyCode k)=>key==k;
    }
    public class PracticePlayer:MonoBehaviour { public void ReleaseView(){} }
    static class VRInteractionManager { public static bool Active; }
    public partial class PracticeSession
    {
        public static PracticeSession instance=new();
        public static PracticeSession Get()=>instance;
        public bool dashboard,testMode,voiceInput=true,captions=true,CanHearDialogue=true;
        internal int readyHands=>(UnityEngine.XR.InputDevices.right.isValid?2:0) | (UnityEngine.XR.InputDevices.left.isValid?1:0);
        internal int wristHand;
        internal int talkHands=>readyHands & ((UnityEngine.XR.InputDevices.right.down?2:0) | (UnityEngine.XR.InputDevices.left.down?1:0));
    }
    sealed class PulseSpeechInput:MonoBehaviour
    {
        public event Action<string> FinalTranscript,StatusChanged;
        public bool IsBusy;
        public int count;
        public bool IsListening=>IsBusy;
        public string Status=>"Listening";
        public void SetPhrases(string[] values){if(values.Length<600)throw new Exception("Empty grammar");}
        public void Cancel()=>IsBusy=false;
        public bool denied;
        public bool Begin(){count++;if (denied) return false;IsBusy=true;StatusChanged?.Invoke(Status);return true;}
        public void End(){}
        public void Inject(string text){if(IsBusy){IsBusy=false;FinalTranscript?.Invoke(text);}}
    }
    public class PracticePatient:MonoBehaviour {}
    public class PulseCastActor:MonoBehaviour
    {
        public CastMember Member;
        public Transform Head=>transform;
        internal Reply last;
        internal int SpeechToken, stopCount;
        internal void Respond(Reply r,Transform subject){SpeechToken++;last=r;}
        internal void StopSpeech(int token){if(token==SpeechToken) {SpeechToken++;stopCount++;}}
    }
    public class CrowdBystander:MonoBehaviour
    {
        public PulseCastActor Cast;
        public WitnessResponse Response;
        public bool SawIncident=>Response.SawOnset;
    }
    public class Cast:MonoBehaviour
    {
        public Dictionary<Transform,PulseCastActor> roles=new();
        public PulseCastActor ActorFor(Transform anchor)=>roles[anchor];
    }
    public class ScenarioRoutine:MonoBehaviour
    {
        public event Action<CrowdBystander,WitnessDuty,bool> DutyFinished;
        public bool CanAssist(CrowdBystander who,WitnessDuty duty)=>who.Response.CanStart(duty);
        public bool AssignDuty(CrowdBystander who,WitnessDuty duty)=>who.Response.Start(duty);
        public bool MeetResponders(CrowdBystander who,Vector3 entry)=>AssignDuty(who,WitnessDuty.MeetResponders);
        public void Finish(CrowdBystander who,bool success)
        {
            var duty=who.Response.Duty;
            who.Response.FinishDuty();
            DutyFinished?.Invoke(who,duty,success);
        }
    }
    public partial class TreatmentManager:MonoBehaviour
    {
        public bool route=true;
        public bool RequestSupplies(CrowdBystander helper)=>route && helper.Response.Start(WitnessDuty.CollectKit);
        public bool HasPersonalDevice=true;
        public string DeviceState="Covered";
        public Tool held;
        public class Tool:MonoBehaviour{public string actionId;}
    }
    public partial class PracticeRoom:MonoBehaviour
    {
        public int scenarioId;
        public bool Suspended,EmergencyActive,RevisingPriority,Acknowledged;
        internal void AcknowledgeSituation(){ if(EmergencyActive) Acknowledged=true; }
        public ScenarioRoutine Routine=new();
        public PracticePatient[] patients={new(),new(),new()};
        public string[] patientLabels={"C","A","B"};
        public Cast CastStage=new();
        public VisitPlan Visit;
        public ScenarioDefinition Definition=>encounter.definition;
        public Encounter encounter;
        public PatientCourse Primary;
        public float elapsed=>Time.time;
        public bool SelectingPatient=>encounter.SelectedPatient<0;
        public int inspected=-1;
        public void Inspect(int n)=>inspected=n;
        public bool TryAction(string id)=>encounter.Perform(id,elapsed);
#if !PULSE_CONSENT_STUDY
        internal void ConsentGranted(int id){}
#endif
    }
    public sealed partial class RoomTalk
    {
        sealed class Display { public Transform root=new(); }
        Display menu=new(),subtitles=new();
        void UpdateChoices(){}
        void RefreshTranscript(){}
        void PositionMenu(){}
        internal void Frame(float delta)
        {
            Time.deltaTime=delta;
            Time.time+=delta;
            Update();
        }
        internal PulseSpeechInput Speech=>speech;
        internal void TearDown(){ OnDisable(); OnDestroy(); }
    }
}
