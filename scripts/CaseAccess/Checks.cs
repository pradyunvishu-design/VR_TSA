// Unit-scale identity cart, constant frame interval and a controlled flat floor.
// The visual and geometry checks use the actual world positions separately.
using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

namespace UnityEngine
{
    public static class Time { public static float deltaTime=1/90f; }
    public static class Mathf
    {
        public const float Rad2Deg=180f/MathF.PI;
        public static float Clamp01(float f)=>Math.Clamp(f,0,1);
        public static float Sin(float f)=>MathF.Sin(f);
        public static float Cos(float f)=>MathF.Cos(f);
        public static float Abs(float f)=>MathF.Abs(f);
        public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
    }
    public enum QueryTriggerInteraction { Ignore }
    public class Hit { public Vector3 point,normal=Vector3.up; }
    public static class Physics
    {
        public const int DefaultRaycastLayers=0;
        public static bool blocked;
        public static bool Raycast(Vector3 a,Vector3 dir,out Hit hit,float length,int mask,QueryTriggerInteraction q)
        {
            hit=new Hit{point=new Vector3(a.x,0,a.z)};
            return !blocked;
        }
        public static bool CheckBox(Vector3 c,Vector3 size,Quaternion yaw,int mask,QueryTriggerInteraction q)=>blocked;
    }
}

namespace First180.Practice
{
    internal readonly struct GroundPoint
    {
        public readonly float x,z;
        public GroundPoint(float x,float z){this.x=x;this.z=z;}
        public float SquaredDistance(GroundPoint b)=>(x-b.x)*(x-b.x)+(z-b.z)*(z-b.z);
    }
    internal class PracticeRoutine:MonoBehaviour
    {
        public Func<bool> claim;
        public Func<Vector3,DeliveryPoint,bool,bool> drop;
        public int WitnessCount=>0;
        public Transform GetWitnessTransform(int i)=>null;
        public bool RequestKit(CrowdBystander b,Transform t,Func<bool> start,Func<Vector3,DeliveryPoint,bool,bool> end)
        {
            claim=start;
            drop=end;
            return true;
        }
    }
    public class PracticeRoom:MonoBehaviour
    {
        public int scenarioId;
        public bool Suspended,EmergencyActive=true;
        internal PracticeRoutine Routine;
        public Transform[] patients=Array.Empty<Transform>();
        public void EmitLocalCue(string key,Vector3 at){}
    }
    public class ScenarioProp:MonoBehaviour
    {
        public string Prompt;
        public void Bind(string name,Action use,float r,Func<bool> active,Func<float> time){}
    }
    public class CrowdBystander:MonoBehaviour {}
    public class ResponderHand:MonoBehaviour
    {
        public bool Valid=>true;
        public Transform ToolAnchor=>transform;
        public Transform Palm=>transform;
    }
    public class FieldInstrument:MonoBehaviour
    {
        public Transform ContactPoint=>transform;
        public Transform LidPivot,LidGrip;
        public static bool bad;
        public readonly Transform[] positions=new Transform[6];
        public Transform Slot(int i)=>positions[i];
        public void SetHeld(bool value){}
        public void SetOpen(float fraction)
        {
            LidGrip.localPosition=Quaternion.Euler(fraction*104,0,0)*new Vector3(0,.113f,-.379f);
        }
        public static FieldInstrument Mount(TreatmentTool tool)=>Check.At("Equipment",tool.transform).gameObject.AddComponent<FieldInstrument>();
        public static FieldInstrument Create(string id,Transform mount)
        {
            var art=Check.At(id,mount).gameObject.AddComponent<FieldInstrument>();
            art.LidPivot=Check.At("Hinge",art.transform);
            art.LidPivot.localPosition=new Vector3(0,.076f,.212f);
            art.LidGrip=Check.At("Handle",art.LidPivot);
            art.SetOpen(0);
            for(int i=0;i<6;i++)
            {
                var slot=art.positions[i]=Check.At("Slot"+i,art.transform);
                slot.localPosition=new Vector3((i%3-1)*.202f,bad && i==5?.117f:.114f,i<3?-.094f:.094f);
            }
            return art;
        }
    }
}

static class Check
{
    static int total;
    static void Test(bool expected,string message)
    {
        ++total;
        if(!expected) throw new Exception(message);
    }
    public static Transform At(string name,Transform parent)
    {
        var item=new GameObject(name).transform;
        item.SetParent(parent,false);
        return item;
    }
    static void Mode(string name)
    {
        var root=new GameObject("Scene");
        var scene=root.AddComponent<PracticeRoom>();
        scene.Routine=root.AddComponent<PracticeRoutine>();
        var helper=root.AddComponent<CrowdBystander>();
        if (name=="hub") scene.scenarioId=-1;
        var cart=At("Cart",root.transform);
        var top=At("Instrument worktop",cart);
        top.gameObject.AddComponent<MeshFilter>().sharedMesh=new Mesh();
        top.gameObject.AddComponent<MeshRenderer>().sharedMaterial=new Material();
        if(name!="missing") At("Enamel drawer housing",cart).gameObject.AddComponent<MeshRenderer>().sharedMaterial=new Material();
        FieldInstrument.bad=name=="shift";
        var kit=ResponseKit.Install(scene,cart,new Vector3(0,.897f,0),0);
        var art=kit.GetComponentInChildren<FieldInstrument>(true);
        var home=art.positions.Select(slot=>slot.localPosition).ToArray();
        var tray=art.transform.Find("Retracting case insert");
        bool lift=name=="enabled";
        Test((tray!=null)==lift,"fallback "+name);
        void CheckPose()
        {
            bool extended=lift && !kit.Delivered && kit.Opening>.38f;
            if(lift) Test(tray.gameObject.activeSelf==extended,"insert active");
            for(int i=0;i<6;i++)
            {
                var tool=kit.Item(i);
                var slot=art.Slot(i);
                if(!extended)
                    Test(slot.localPosition==home[i] && slot.localRotation==Quaternion.identity,"slot drift");
                if(kit.Open && extended)
                {
                    Vector3 expected=home[i]+Vector3.up*((i<3?.026f:.104f)-.083f);
                    var seat=slot.localPosition-slot.localRotation*Vector3.up*.083f;
                    Test((seat-expected).sqrMagnitude < 1e-10f,"tray contact");
                    Test(slot.localRotation.x==(i<3?0:-13),"wrong tilt");
                }
                if(!tool.Fitted)
                    Test(tool.Accessible==(kit.Open && !tool.Held),"tool escaped a moving lid");
                var pickup=tool.GetComponent<BoxCollider>();
                Test(pickup.enabled==(!tool.Fitted && tool.Accessible),"pick shape mismatch");
            }
        }

        void Frames(int n)
        {
            for(int i=0;i<n;i++){kit.Signal("Update"); CheckPose();}
        }
        var eye=At("Eye",root.transform);
        eye.gameObject.AddComponent<Camera>();
        CheckPose();
        kit.Toggle();
        Frames(26);
        float before=kit.Opening;
        scene.Suspended=true;
        Frames(6);
        Test(before==kit.Opening,"pause moved lid");
        scene.Suspended=false;
        Frames(35);
        Test(kit.Open && !kit.CanSend,"open state");
        for(int i=0;i<6;i++)
        {
            var item=kit.Item(i);
            item.Grab(eye);
            kit.Toggle();
            Test(item.Held && kit.Open && !kit.Manipulate(1,kit.Handle.position,true,true),"held item must keep lid open");
            item.Release();
            Test(item.transform.parent==art.Slot(i) && item.transform.localPosition==Vector3.zero,"bad item seat");
            CheckPose();
        }
        Test(kit.Manipulate(1,kit.Handle.position,true,true),"manual grip");
        for(int i=9;i>=4;i--)
        {
            var goal=art.LidPivot.position+Quaternion.Euler(i*10.4f,0,0)*new Vector3(0,.113f,-.379f);
            Test(kit.Manipulate(1,goal,true,false),"pull failed");
            CheckPose();
        }
        Test(kit.Opening<.5f && kit.Opening>.39f,"not part-open");
        kit.Interrupt(1);
        Frames(65);
        Test(kit.Open,"manual interruption must restore open state");
        var band=kit.Item(2);
        band.Grab(eye);
        band.RemainAt(eye);
        band.Release();
        Test(!band.GetComponent<BoxCollider>().enabled,"fitted band pickup");
        kit.Toggle();
        Frames(65);
        Test(!kit.Open && kit.CanSend,"closed state");
        foreach(var blocked in new[]{true,false})
        {
            Physics.blocked=blocked;
            Test(kit.Request(helper) && scene.Routine.claim(),"helper must claim the closed case");
            Test(kit.InTransit && !kit.Available,"in transit");
            kit.Toggle();
            CheckPose();
            var spot=new GroundPoint(0,0);
            var plan=new DeliveryPoint(spot,new GroundPoint(0,2),null);
            Test(scene.Routine.drop(new Vector3(0,0,1.2f),plan,true)==!blocked,"return or drop");
            Test(kit.Delivered==!blocked,"delivery flag");
            kit.Toggle();
            Frames(65);
            Test(kit.Open && band.Fitted && band.transform.parent==eye,"delivery revived fitted tool");
            kit.Toggle();
            Frames(65);
        }
    }
    public static void Main()
    {
        foreach(string name in new[]{"enabled","hub","missing","shift"}) Mode(name);
        Console.WriteLine($"PASS {total} lifecycle checks including hold, interrupt, pause, lift, fallback and delivery");
    }
}
