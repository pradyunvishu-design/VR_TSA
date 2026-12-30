// Managed, deterministic lifecycle double for the actual StationStock, StationGesture
// and TreatmentTool code. No Unity rendering, scene import, assets or input devices.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using First180.Practice;

namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off } }
namespace UnityEngine
{
    public class TooltipAttribute : Attribute { public TooltipAttribute(string _){} }
    public class Object
    {
        public static implicit operator bool(Object x) => x != null;
        public static void Destroy(GameObject g) => g.transform.SetParent(null,false);
    }
    public sealed record Vector3(float x,float y,float z)
    {
        public static Vector3 up=>new(0,1,0);
        public static Vector3 zero=>new(0,0,0);
        public static Vector3 one=>new(1,1,1);
        public static Vector3 back=>new(0,0,-1);
        public static Vector3 forward=>new(0,0,1);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator *(float b,Vector3 a)=>a*b;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
    }
    public sealed record Quaternion(float x,float y,float z)
    {
        public static Quaternion identity=>new(0,0,0);
        public static Quaternion Euler(float x,float y,float z)=>new(x,y,z);
        public static float Angle(Quaternion a,Quaternion b)=>a==b ? 0f : 180f;
        // Labels and pivots in the fixture use a Y turn followed by a single X tilt.
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new(a.x+b.x,a.y+b.y,0);
        public static Vector3 operator *(Quaternion a,Vector3 v)
        {
            var q=System.Numerics.Quaternion.CreateFromYawPitchRoll(a.y*MathF.PI/180,a.x*MathF.PI/180,0);
            var d=System.Numerics.Vector3.Transform(new System.Numerics.Vector3(v.x,v.y,v.z),q);
            return new Vector3(d.X,d.Y,d.Z);
        }
    }
    public static class Application { public static bool isPlaying=true; }
    public class UnityException : Exception {}
    public static class Debug { public static void LogWarning(string message, Object context){} }
    public sealed class Scene
    {
        public Dictionary<string,GameObject> roots = new();
        public GameObject[] GetRootGameObjects()=>roots.Values.ToArray();
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public string name { get=>gameObject.name; set=>gameObject.name=value; }
        public T GetComponent<T>() where T: Component => gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T result) where T: Component => result=GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inactive) where T:Component => gameObject.Tree()
            .Where(g=>inactive || g.activeInHierarchy).SelectMany(g=>g.parts.OfType<T>()).ToArray();
        public T GetComponentInChildren<T>(bool inactive) where T:Component =>
            GetComponentsInChildren<T>(inactive).FirstOrDefault();
        internal void Signal(string eventName) =>
            GetType().GetMethod(eventName,BindingFlags.NonPublic|BindingFlags.Instance)?.Invoke(this,null);
        internal bool awake;
    }
    public class GameObject : Object
    {
        public static Scene world=new();
        public string name;
        public Scene scene=>world;
        public Transform transform;
        public bool activeSelf=true;
        public bool activeInHierarchy=>activeSelf && (!transform.parent || transform.parent.gameObject.activeInHierarchy);
        public List<Component> parts=new();
        public GameObject(string label)
        {
            name=label;
            transform=new Transform{gameObject=this};
            parts.Add(transform);
        }
        public IEnumerable<GameObject> Tree()
        {
            yield return this;
            foreach (var child in transform.children)
                foreach(var item in child.gameObject.Tree()) yield return item;
        }
        public T GetComponent<T>() where T:Component => parts.OfType<T>().FirstOrDefault();
        public T AddComponent<T>() where T:Component,new()
        {
            var obj=new T{gameObject=this};
            parts.Add(obj);
            if (obj is TextMesh) AddComponent<MeshRenderer>();
            if (activeInHierarchy) { obj.Signal("Awake"); obj.awake=true; }
            return obj;
        }
        public void SetActive(bool active)
        {
            activeSelf=active;
            if (!activeInHierarchy) return;
            foreach(var part in Tree().SelectMany(g=>g.parts).Where(p=>!p.awake))
            {
                part.Signal("Awake");
                part.awake=true;
            }
        }
    }
    public class Transform : Component, IEnumerable<Transform>
    {
        public Transform parent;
        public List<Transform> children=new();
        public Vector3 localScale=Vector3.one, localPosition=Vector3.zero;
        public Vector3 lossyScale=>localScale;
        public Quaternion localRotation=Quaternion.identity;
        public IEnumerator<Transform> GetEnumerator()=>children.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
        public Transform Find(string name)=>name.Split('/').Aggregate(this,
            (parent,id)=>parent?.children.FirstOrDefault(t=>t.name==id));
        public void SetParent(Transform root,bool keep)
        {
            if (keep) throw new InvalidOperationException();
            parent?.children.Remove(this);
            parent=root;
            parent?.children.Add(this);
            foreach (var part in gameObject.parts) part.Signal("OnTransformParentChanged");
        }
        public void SetLocalPositionAndRotation(Vector3 p,Quaternion q){ localPosition=p; localRotation=q; }
    }
    public class MonoBehaviour:Component {}
    public class Collider:Component { public bool enabled=true; }
    public class BoxCollider:Collider { public Vector3 center,size; public bool isTrigger; }
    public class Camera:Component { public float fieldOfView=70f; }
    public class Material:Object {}
    public class Mesh:Object {}
    public class Font:Object {}
    public class Color { public static Color white=>new(); }
    public class Renderer:Component
    {
        public bool forceRenderingOff;
        public Material sharedMaterial;
        public Rendering.ShadowCastingMode shadowCastingMode;
    }
    public class MeshRenderer:Renderer {}
    public class MeshFilter:Component { public Mesh sharedMesh; }
    public enum TextAnchor { MiddleCenter }
    public enum TextAlignment { Center }
    public class TextMesh:Component
    {
        public Font font;
        public TextAnchor anchor;
        public TextAlignment alignment;
        public int fontSize;
        public float characterSize;
        public string text;
        public Color color;
    }
    public static class Resources
    {
        public static bool missing;
        public static T GetBuiltinResource<T>(string name) where T:class,new()=>missing?null:new();
    }
}

namespace First180.Practice
{
    public class WorldSignAtlas : MonoBehaviour { public TextMesh[] signs; }
    public class PracticeRoom : MonoBehaviour
    {
        public int scenarioId;
        public bool Assessment=true,EmergencyActive;
    }
    public sealed class TreatmentManager : MonoBehaviour
    {
        public TreatmentTool held,PersonalTrainer;
        public bool HasPersonalDevice;
        public readonly ResponseKit[] cases=new ResponseKit[2];
        public ResponseKit Kit(int i)=>cases[i];
    }
    public class ResponseKit : MonoBehaviour { public Transform Handle; public bool CanSend=true; }
    public class ResponderHand : MonoBehaviour { public Transform ToolAnchor; public Transform Palm=>transform; public bool Valid=true; }
    public class FieldInstrument : MonoBehaviour
    {
        public Transform ContactPoint=>transform;
        public bool raised;
        public static int failAt,count,throwAt;
        public void SetHeld(bool held)=>raised=held;
        public static FieldInstrument Mount(TreatmentTool tool)
        {
            if (++count==failAt) return null;
            if (count==throwAt) throw new UnityException();
            var actor=new GameObject("Model");
            actor.transform.SetParent(tool.transform,false);
            actor.AddComponent<MeshRenderer>();
            return actor.AddComponent<FieldInstrument>();
        }
    }
}

// Simulate an active scene after personal and recovery alternatives were installed.
// The calibrated survey checks the on-disk scenes independently.
static class StockChecks
{
    static readonly string[] maps = {
        "safety call epinephrine monitor water",
        "safety call backblows thrusts monitor water",
        "safety call pressure tourniquet monitor water loosen",
        "safety call pressure tourniquet preserve monitor water loosen",
        "safety call shelter protect monitor water rub"
    };
    static readonly string[] uniform="rub loosen thrusts backblows water call protect shelter safety monitor pressure tourniquet".Split();
    static int checks,cycles;
    static void Require(bool ok,string test)
    {
        checks++;
        if (!ok) throw new Exception(test);
    }

    static Transform Node(string name,Transform parent=null)
    {
        var node=new GameObject(name).transform;
        if (parent) node.SetParent(parent,false);
        else GameObject.world.roots.Add(name,node.gameObject);
        return node;
    }
    static TreatmentTool Tool(Transform parent,string action)
    {
        var part=Node(action,parent);
        part.gameObject.AddComponent<BoxCollider>();
        var tool=part.gameObject.AddComponent<TreatmentTool>();
        tool.actionId=action;
        return tool;
    }

    static void Exercise(TreatmentTool item,Transform checkout,Transform hand)
    {
        var mesh=item.Art.GetComponent<MeshRenderer>();
        var origin=item.transform.parent;
        var pivot=item.transform.localPosition;
        var orientation=item.transform.localRotation;
        var collider=item.GetComponent<BoxCollider>();
        bool desktop=hand.GetComponent<Camera>();
        bool gloved=!desktop && hand.GetComponent<ResponderHand>();
        Require(origin==checkout && item.Accessible && collider.enabled && collider.isTrigger,"initial pickup");
        Require(mesh.forceRenderingOff==item.Gesture,"resting gesture visible");
        item.Grab(hand);
        Require(item.Held && !item.Accessible && !collider.enabled && item.Desktop==desktop,"held state");
        Require(item.Art.raised && !mesh.forceRenderingOff && item.Art.gameObject.activeSelf==!(gloved && item.Gesture),
                "held model conflicts with responder glove");
        item.Release();
        Require(!item.Held && item.Accessible && collider.enabled && item.transform.parent==origin,"release");
        Require(item.transform.localPosition==pivot && item.transform.localRotation==orientation,"return to slot");
        Require(!item.Art.raised && item.Art.gameObject.activeSelf && mesh.forceRenderingOff==item.Gesture,"return visibility");
        cycles++;
    }

    static void Eligibility(int id)
    {
        var visit=new Encounter(id,true);
        foreach(string action in uniform)
            Require((visit.Evaluate(action)==CareDecision.Recorded)==(action=="call"),"before selection");
        visit.ChoosePatient(1,0);
        foreach(string action in uniform)
            Require((visit.Evaluate(action)==CareDecision.Recorded)==(action=="call"),"wrong patient");
        visit.ChoosePatient(0,1);
        visit.Diagnose(id,1);
        foreach(string step in visit.definition.actions)
        {
            // A call may overlap the next physical intervention.
            string next=visit.definition.actions.FirstOrDefault(x=>x!="call" && !visit.Has(x));
            foreach(string action in uniform)
            {
                bool allowed=action==next || action=="call" && !visit.Has(action);
                Require((visit.Evaluate(action)==CareDecision.Recorded)==allowed,"care eligibility "+id+" "+step+" "+action);
            }
            Require(visit.Perform(step,visit.Step+2),"original treatment unavailable");
        }
        foreach(string action in uniform)
            Require(visit.Evaluate(action)!=CareDecision.Recorded,"repeat after completion");
    }

    static void Sample(int id,string variant)
    {
        GameObject.world=new Scene();
        Resources.missing=variant=="font";
        var root=Node("Room").gameObject;
        var room=root.AddComponent<PracticeRoom>();
        var care=root.AddComponent<TreatmentManager>();
        room.scenarioId=id;
        room.Assessment=variant!="training";
        var art=Node("Location art");
        var south=Node("South response station",Node("South concourse",art));
        var carts=new Transform[2];
        var shelves=new Transform[2];
        var originals=new List<GameObject>();
        if (id==0 && variant!="owner")
        {
            care.HasPersonalDevice=true;
            care.PersonalTrainer=Tool(root.transform,"epinephrine");
            care.PersonalTrainer.PersonalDevice=true;
            care.PersonalTrainer.Prepare();
            care.PersonalTrainer.SetAccessible(false);
        }
        for(int j=0;j<2;j++)
        {
            var cart=carts[j]=Node("Response cart",j==0 ? art : south);
            var shelf=shelves[j]=j==0 ? Node("Interactive response equipment") : Node("South response equipment",south);
            var top=Node("Instrument worktop",cart);
            top.localScale=new Vector3(2.62f,.09f,2.05f);
            top.localPosition=Vector3.up*.85f;
            if (j==1 && variant=="size") top.localScale=Vector3.one;
            var mobile=Node("Case",cart);
            mobile.localPosition=new Vector3(.85f,.897f,.65f);
            mobile.localRotation=Quaternion.Euler(0,180,0);
            var kit=care.cases[j]=mobile.gameObject.AddComponent<ResponseKit>();
            kit.Handle=Node("Lid",mobile);
            if (j==1 && variant=="case") care.cases[j]=null;
            originals.Add(shelf.gameObject);
            foreach(string key in maps[id].Split())
            {
                var old=Tool(shelf,key);
                if (j==1 && variant=="future" && key=="water") old.actionId="future-action";
                if ((key=="epinephrine" && care.HasPersonalDevice) || key=="preserve")
                    old.gameObject.SetActive(false);
                var text=Node("Equipment label",shelf).gameObject;
                text.AddComponent<TextMesh>().text=key;
                text.GetComponent<MeshRenderer>().sharedMaterial=new Material();
                var plate=Node(key+" tray label",cart).gameObject;
                plate.AddComponent<MeshFilter>().sharedMesh=new Mesh();
                plate.AddComponent<MeshRenderer>().sharedMaterial=new Material();
                if (j==1 && variant=="plate" && key=="call") plate.GetComponent<MeshFilter>().sharedMesh=null;
                if (j==1 && variant=="lettering" && key=="call") text.GetComponent<MeshRenderer>().sharedMaterial=null;
                originals.Add(plate);
            }
        }
        FieldInstrument.count=0;
        FieldInstrument.failAt=variant=="model" ? 24 : -1;
        FieldInstrument.throwAt=variant=="exception" ? 20 : -1;
        bool ok=variant=="valid";
        Require(StationStock.Install(room,care)==ok,"install "+id+" "+variant);
        Require(originals.All(g=>g.activeSelf!=ok),"partial swap");
        if (!ok)
        {
            Require(carts.All(c=>!c.Find("Assessment supplies")),"staged items leaked");
            Require(shelves.All(s=>s.GetComponentsInChildren<TextMesh>(true).Select(t=>t.text)
                .SequenceEqual(maps[id].Split())),"fallback labels changed");
            return;
        }
        Require(StationStock.Install(room,care) && FieldInstrument.count==24,"second install made duplicate tools");
        if (care.HasPersonalDevice) Require(!care.PersonalTrainer.Accessible,"owner availability changed");
        var mouse=Node("Camera");
        mouse.gameObject.AddComponent<Camera>();
        var glove=Node("Glove");
        glove.gameObject.AddComponent<ResponderHand>().ToolAnchor=Node("Anchor",glove);
        var plain=Node("Plain");
        foreach(var cart in carts)
        {
            var stock=cart.Find("Assessment supplies");
            var all=stock.GetComponentsInChildren<TreatmentTool>(true);
            Require(all.Select(t=>t.actionId).SequenceEqual(uniform),"inventory");
            Require(stock.GetComponent<WorldSignAtlas>().signs.All(l=>l.font && l.text.Length>0),"type");
            foreach(var item in all)
                foreach(var grip in new[]{mouse,glove,plain,mouse}) Exercise(item,stock,grip);
            var band=all.Single(x=>x.actionId=="tourniquet");
            band.Grab(glove);
            band.RemainAt(glove);
            band.Release();
            Require(band.Fitted && !band.GetComponent<BoxCollider>().enabled && !band.Art.gameObject.activeSelf,"fitted band");
        }
    }

    public static void Main()
    {
        for(int i=0;i<maps.Length;i++)
        {
            Eligibility(i);
            foreach(var mode in new[]{"training","case","size","font","plate","lettering","future","model","exception","valid"}) Sample(i,mode);
        }
        Sample(0,"owner");
        Console.WriteLine($"PASS {checks} assertions, {cycles} grab/return cycles, 51 installation checks and 5 repeated calls");
    }
}
