// Managed call trace for routing, lifetime, placement and pause. No DSP emulation.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public bool dead;
        public static implicit operator bool(Object o)=>o!=null && !o.dead;
        public static void Destroy(Object obj) { if (obj!=null) obj.dead=true; }
    }

    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x;this.y=y;this.z=z; }
        public static Vector3 up=>new Vector3(0,1,0);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 v,float a)=>new(a*v.x,a*v.y,a*v.z);
        public static Vector3 operator /(Vector3 v,float a)=>v*(1f/a);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
    }

    public class GameObject:Object
    {
        public Transform transform;
        public Scene scene;
        public bool activeInHierarchy=true;
        readonly List<MonoBehaviour> attachments=new();
        public void SetActive(bool on)=>activeInHierarchy=on;
        public GameObject(string name)
        {
            this.name=name;
            transform=AddComponent<Transform>();
        }
        public T AddComponent<T>() where T:MonoBehaviour,new()
        {
            T item=new T {gameObject=this};
            attachments.Add(item);
            return item;
        }
        public T GetComponent<T>() where T:MonoBehaviour=>attachments.OfType<T>().FirstOrDefault();
    }
    public class MonoBehaviour:Object
    {
        public bool enabled=true;
        public bool isActiveAndEnabled=>enabled && gameObject.activeInHierarchy;
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:MonoBehaviour=>gameObject.GetComponent<T>();
    }
    public class Camera:MonoBehaviour
    {
        public static Camera main=new GameObject("Ears").AddComponent<Camera>();
    }
    public class Transform:MonoBehaviour
    {
        public Transform parent;
        public List<Transform> children=new();
        public Vector3 localPosition;
        public Vector3 position
        {
            get=>parent ? parent.position+localPosition : localPosition;
            set=>localPosition=parent ? value-parent.position : value;
        }
        public void SetParent(Transform p,bool world=false)
        {
            var old=position;
            if (parent) parent.children.Remove(this);
            parent=p;
            if (parent) parent.children.Add(this);
            if (world) position=old;
        }
        public bool IsChildOf(Transform t)=>this==t || parent && parent.IsChildOf(t);
        public Transform Find(string name)=>children.FirstOrDefault(t=>t.gameObject.name==name);
    }
    public enum AudioRolloffMode {Linear}
    public enum AudioClipLoadType { DecompressOnLoad,CompressedInMemory,Streaming }
    public static class Application { public static string dataPath; }
    public enum AudioDataLoadState {Loaded,Failed,Loading,Unloaded}
    public class AudioSource:MonoBehaviour
    {
        public int priority,timeSamples,starts,shots;
        public double scheduled,scheduledEnd;
        public void PlayScheduled(double t) { scheduled=t; Play(); }
        public void SetScheduledEndTime(double t) { scheduledEnd=t; }
        public AudioMixerGroup outputAudioMixerGroup;
        public AudioClip clip,last;
        public bool loop,playOnAwake,isPlaying,paused;
        public float volume=1,spatialBlend,dopplerLevel,minDistance,maxDistance,pitch=1;
        public AudioRolloffMode rolloffMode;
        public void Play() { isPlaying=clip; paused=false; ++starts; }
        public void PlayOneShot(AudioClip c,float trim=1f)
        {
            if (!c || c.dead || trim<0 || trim>1) throw new Exception("bad shot");
            last=c; isPlaying=true; ++shots;
        }
        public void Stop() { paused=isPlaying=false; }
        public void Pause() { paused=isPlaying; isPlaying=false; }
        public void UnPause() { if (paused) isPlaying=true; paused=false; }
    }
    public class AudioLowPassFilter:MonoBehaviour { public float lowpassResonanceQ,cutoffFrequency; }
    public static class AudioListener { public static float volume; }
    public static class AudioSettings { public static double dspTime; }
    public class AudioClip:Object
    {
        public int samples,channels,frequency;
        public AudioDataLoadState loadState;
        public AudioClipLoadType loadType;
        public bool GetData(float[] dest,int start)
        {
            if (data==null) return false;
            Array.Copy(data,start,dest,0,dest.Length);
            return true;
        }
        public float length=>(float)samples/frequency;
        public float[] data;
        public static AudioClip Create(string name,int count,int channels,int rate,bool stream)=>
            new() {name=name,samples=count,channels=channels,frequency=rate};
        public bool SetData(float[] samples,int offset)
        {
            if (samples.Length!=this.samples*channels || offset!=0) throw new Exception("bad clip");
            data=samples; return true;
        }
    }
    public static class Resources
    {
        public static Dictionary<string,Object> store=new();
        public static int gets;
        public static T Load<T>(string path) where T:Object
        { gets++; return store.TryGetValue(path,out var asset)?asset as T:null; }
    }
    public static class Time
    {
        public static float deltaTime=1/60f;
        public static float unscaledDeltaTime=>deltaTime;
    }
    public static class Mathf
    {
        public const float PI=MathF.PI;
        public static float Sin(float f)=>MathF.Sin(f);
        public static float Abs(float f)=>MathF.Abs(f);
        public static float Exp(float f)=>MathF.Exp(f);
        public static float Max(float f,float a)=>MathF.Max(f,a);
        public static float Min(float f,float a)=>MathF.Min(f,a);
        public static float Clamp(float f,float a,float b)=>Math.Clamp(f,a,b);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Math.Clamp(t,0,1);
        public static float MoveTowards(float a,float b,float dt)=>a+Math.Clamp(b-a,-dt,dt);
    }
    public class Collider:MonoBehaviour { public Bounds bounds; }
    public struct Bounds { public Vector3 size; }
    public struct RaycastHit
    {
        public Collider collider;
        public Transform transform=>collider.transform;
    }
    public enum QueryTriggerInteraction {Ignore}
    public static class Physics
    {
        public const int DefaultRaycastLayers=-5;
        public static Collider barrier;
        public static int rays;
        public static int RaycastNonAlloc(Vector3 at,Vector3 direction,RaycastHit[] hits,float distance,
            int mask,QueryTriggerInteraction triggers)
        {
            if (hits.Length==0 || mask!=DefaultRaycastLayers || triggers!=QueryTriggerInteraction.Ignore ||
                distance<=0 || MathF.Abs(direction.magnitude-1)>.0002f) throw new Exception("probe");
            ++rays;
            if (!barrier) return 0;
            hits[0]=new RaycastHit{collider=barrier};
            return 1;
        }
    }
}

namespace UnityEngine.Audio
{
    public class AudioMixerGroup:Object {}
    public class AudioMixer:Object
    {
        public AudioMixerGroup[] FindMatchingGroups(string name)=>
            new[] {new AudioMixerGroup{name=name+"2"},new AudioMixerGroup{name=name}};
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public GameObject[] roots;
        public bool isLoaded;
        public GameObject[] GetRootGameObjects()=>roots??Array.Empty<GameObject>();
    }
    public static class SceneManager
    {
        public static Scene gallery;
        public static Scene GetSceneByName(string name)=>name=="FIRST180_Lobby"?gallery:default;
    }
}
