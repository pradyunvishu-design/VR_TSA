// A finite, horizontal floor, one optional wall, and injected volume-query results.
// Unity physics, renderer and XR provider integration are tested separately on device.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=System.Numerics.Vector3;

namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off } }
namespace UnityEngine
{
    public readonly struct Vector3
    {
        internal readonly V v;
        internal Vector3(V data)=>v=data;
        public Vector3(float x,float y,float z)=>v=new V(x,y,z);
        public float x=>v.X;
        public float y=>v.Y;
        public float z=>v.Z;
        public float magnitude=>v.Length();
        public float sqrMagnitude=>v.LengthSquared();
        public Vector3 normalized=>new(V.Normalize(v));
        public static Vector3 right=>new(V.UnitX);
        public static Vector3 up=>new(V.UnitY);
        public static Vector3 down=>new(-V.UnitY);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.v+b.v);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.v-b.v);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.v*b);
        public static Vector3 operator /(Vector3 a,float b)=>new(a.v/b);
        public static float Dot(Vector3 a,Vector3 b)=>V.Dot(a.v,b.v);
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new(V.Cross(a.v,b.v));
    }
    internal static class Mathf
    {
        public const float PI=MathF.PI;
        public static float Sin(float x)=>MathF.Sin(x);
        public static float Cos(float x)=>MathF.Cos(x);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static float Abs(float x)=>MathF.Abs(x);
    }
    public class Object
    {
        public string name;
        public static implicit operator bool(Object x)=>x!=null;
        public static void Destroy(Object obj) { if (obj!=null) obj.name="destroyed"; }
    }
    public class GameObject:Object
    {
        public bool activeInHierarchy=true;
        public GameObject(string label){name=label;}
        public T AddComponent<T>() where T:new()=>new T();
    }
    public class Transform:Object
    {
        public Transform parent;
        public Vector3 localPosition,forward;
        public Vector3 position
        {
            get=>parent ? parent.position+localPosition : localPosition;
            set=>localPosition=parent ? value-parent.position : value;
        }
        public void SetParent(Transform root,bool preserve)=>parent=root;
    }
    public class Component:Object
    {
        public readonly Transform transform=new();
        public bool enabled=true;
        public GameObject gameObject=new("Test object");
    }
    public class Camera:Component {}
    public class Collider:Component
    {
        public bool isTrigger;
        public Component owner;
        public T GetComponentInParent<T>() where T:Component => owner as T;
    }
    public class CharacterController:Collider { public float radius=.25f,height=1.82f; }
    public static class Time { public static float deltaTime; }
    public class Shader:Object { public bool isSupported=true; }
    public static class Resources
    {
        public static bool missing;
        public static T Load<T>(string path) where T:class,new()=>missing?null:new T();
    }
    public sealed record Color(float r,float g,float b);
    public class Material:Object
    {
        public Color color;
        public Material(Shader shader){}
    }
    public class LineRenderer:Component
    {
        public static LineRenderer latest;
        public readonly Vector3[] points=new Vector3[42];
        public Material sharedMaterial;
        public ShadowCastingMode shadowCastingMode;
        public bool receiveShadows,useWorldSpace;
        public float startWidth,endWidth;
        public int positionCount;
        public LineRenderer(){latest=this;}
        public void SetPosition(int i,Vector3 value)=>points[i]=value;
    }
    public enum QueryTriggerInteraction { Ignore,Collide }
    public struct RaycastHit { public Vector3 point,normal;public float distance;public Collider collider; }
    public static class Physics
    {
        internal static readonly Collider floor=new();
        static readonly Collider wall=new(){name="Wall"};
        internal static Collider extra;
        internal static CharacterController body;
        internal static Vector3 normal,capsuleEnd;
        internal static float y,wallZ,edgeZ;
        internal static bool saturated,full,removeFloor;
        public static void Reset(int id,float floorLevel)
        {
            floor.name=id<0?"Inset Floor":id==4?(floorLevel>.1f?"Shelter deck":"Packed snow walking surface"):"Floor";
            extra=null;
            normal=Vector3.up;
            y=floorLevel;
            wallZ=edgeZ=100;
            saturated=full=removeFloor=false;
        }
        public static int RaycastNonAlloc(Vector3 at,Vector3 dir,RaycastHit[] hits,float max,int mask,QueryTriggerInteraction query)
        {
            if (saturated) return hits.Length;
            int n=0;
            if (!removeFloor && dir.y<0)
            {
                float t=(y-at.y)/dir.y;
                var p=at+dir*t;
                if(t>=0 && t<=max && p.z<edgeZ)
                    hits[n++]=new RaycastHit{collider=floor,point=p,normal=normal,distance=t};
            }
            if(dir.z>0)
            {
                float t=(wallZ-at.z)/dir.z;
                if(t>=0 && t<=max)
                    hits[n++]=new RaycastHit{collider=wall,point=at+dir*t,normal=new Vector3(0,0,-1),distance=t};
            }
            hits[n++]=new RaycastHit{collider=body,point=at,normal=Vector3.up,distance=.01f};
            return n;
        }
        public static int OverlapCapsuleNonAlloc(Vector3 bottom,Vector3 top,float radius,Collider[] space,int mask,
            QueryTriggerInteraction query)
        {
            capsuleEnd=top+Vector3.up*radius;
            if (full) return space.Length;
            space[0]=body;
            if (extra==null) return 1;
            space[1]=extra;
            return 2;
        }
    }
}
namespace First180.Practice
{
    public class PracticeRoom:Component { public int scenarioId;public PulseCastStage CastStage;public Transform court; }
    public class PulseCastStage:Component { public readonly List<PulseCastActor> Actors=new(); }
    public class PulseCastActor:Component { public Transform Anchor=>transform; }
    public class PracticePatient:Component {}
    public class CrowdBystander:Component {}
    public class PracticePortal:Component {}
}
